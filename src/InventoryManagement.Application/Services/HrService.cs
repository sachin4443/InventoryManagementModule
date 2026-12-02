using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

/// <summary>
/// HRMS flow: holidays &amp; leave types → leave application (employee) → approval (HR / manager) → attendance auto-marked →
/// daily attendance / check-in → monthly payroll (pro-rata, PF, ESI, PT, TDS) → payroll journal → salary payment → payslips.
/// </summary>
public class HrService(IAppDbContext db, PermissionService permissions, NumberingService numbering, ICurrentUser current, FinanceService finance,
    NotificationService notifications, IExportService exporter)
{
    // Statutory parameters (India, configurable later per organisation).
    public const decimal PfRate = 0.12m, PfWageCeiling = 15000m, EsiEmployeeRate = 0.0075m, EsiEmployerRate = 0.0325m, EsiGrossCeiling = 21000m;

    public record LeaveInput(Guid? EmployeeId, Guid LeaveTypeId, DateTime FromDate, DateTime ToDate, bool HalfDay, string? Reason);
    public record DecisionInput(bool Approve, string? Comment);
    public record MarkInput(DateTime Date, List<MarkLine> Lines);
    public record MarkLine(Guid EmployeeId, string Status, string? Remarks);
    public record PayrollInput(int Year, int Month);

    private async Task<EmployeeProfile?> MyEmployeeAsync(CancellationToken ct) =>
        current.UserId is { } uid ? await db.Set<EmployeeProfile>().FirstOrDefaultAsync(e => e.UserId == uid, ct) : null;

    private static DateTime D(DateTime d) => DateTime.SpecifyKind(d.Date, DateTimeKind.Utc);

    // ---------------- leave ----------------
    private async Task<HashSet<DateTime>> HolidaysAsync(DateTime from, DateTime to, CancellationToken ct) =>
        (await db.Set<Holiday>().Where(h => h.HolidayDate >= from && h.HolidayDate <= to && !h.IsOptional).Select(h => h.HolidayDate).ToListAsync(ct)).Select(D).ToHashSet();

    private async Task<decimal> WorkingDaysAsync(DateTime from, DateTime to, bool halfDay, CancellationToken ct)
    {
        if (halfDay) return 0.5m;
        var holidays = await HolidaysAsync(from, to, ct);
        decimal days = 0;
        for (var d = from; d <= to; d = d.AddDays(1)) if (d.DayOfWeek != DayOfWeek.Sunday && !holidays.Contains(d)) days++;
        return days;
    }

    public record LeaveBalance(Guid LeaveTypeId, string Code, string Name, bool IsPaid, decimal Quota, decimal Taken, decimal Pending, decimal Available);

    public async Task<List<LeaveBalance>> BalancesAsync(Guid employeeId, int year, CancellationToken ct)
    {
        var types = await db.Set<LeaveType>().AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync(ct);
        var start = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc); var end = start.AddYears(1);
        var used = await db.Set<LeaveApplication>().Where(l => l.EmployeeId == employeeId && l.FromDate >= start && l.FromDate < end && (l.Status == "Approved" || l.Status == "Pending"))
            .GroupBy(l => new { l.LeaveTypeId, l.Status }).Select(g => new { g.Key.LeaveTypeId, g.Key.Status, days = g.Sum(x => x.Days) }).ToListAsync(ct);
        return types.Select(t =>
        {
            var taken = used.Where(u => u.LeaveTypeId == t.Id && u.Status == "Approved").Sum(u => u.days);
            var pending = used.Where(u => u.LeaveTypeId == t.Id && u.Status == "Pending").Sum(u => u.days);
            return new LeaveBalance(t.Id, t.Code, t.Name, t.IsPaid, t.AnnualQuota, taken, pending, t.AnnualQuota - taken - pending);
        }).ToList();
    }

    public async Task<object> ListLeavesAsync(ListQuery q, bool mine, CancellationToken ct)
    {
        var query = db.Set<LeaveApplication>().AsNoTracking().Include(l => l.Employee).Include(l => l.LeaveType).AsQueryable();
        if (mine)
        {
            await permissions.DemandAsync("hr-self-service", PermissionAction.View, ct);
            var me = await MyEmployeeAsync(ct) ?? throw AppException.Validation("employee", "Your user is not linked to an employee profile.");
            query = query.Where(l => l.EmployeeId == me.Id);
        }
        else await permissions.DemandAsync("leave-applications", PermissionAction.View, ct);
        return await query.SearchIn(q.Search, "Number", "Reason").ApplyFilters(q.Filters).OrderByDescending(l => l.FromDate).ToPagedAsync(q, ct);
    }

    public async Task<LeaveApplication> ApplyLeaveAsync(LeaveInput input, CancellationToken ct)
    {
        Guid employeeId;
        if (input.EmployeeId is { } eid && (await MyEmployeeAsync(ct))?.Id != eid)
        {
            await permissions.DemandAsync("leave-applications", PermissionAction.Add, ct);
            employeeId = eid;
        }
        else
        {
            await permissions.DemandAsync("hr-self-service", PermissionAction.Add, ct);
            employeeId = (await MyEmployeeAsync(ct))?.Id ?? throw AppException.Validation("employeeId", "Your user is not linked to an employee profile.");
        }
        var from = D(input.FromDate); var to = D(input.ToDate);
        if (to < from) throw AppException.Validation("toDate", "To date must be on or after from date.");
        if (input.HalfDay && to != from) throw AppException.Validation("halfDay", "Half-day leave must be for a single date.");
        var type = await db.Set<LeaveType>().FirstOrDefaultAsync(t => t.Id == input.LeaveTypeId && t.IsActive, ct) ?? throw AppException.Validation("leaveTypeId", "Select a leave type.");
        if (!await db.Set<EmployeeProfile>().AnyAsync(e => e.Id == employeeId, ct)) throw AppException.Validation("employeeId", "Employee not found.");
        if (await db.Set<LeaveApplication>().AnyAsync(l => l.EmployeeId == employeeId && (l.Status == "Pending" || l.Status == "Approved") && l.FromDate <= to && l.ToDate >= from, ct))
            throw AppException.Validation("fromDate", "Leave already applied for some of these dates.");
        var days = await WorkingDaysAsync(from, to, input.HalfDay, ct);
        if (days <= 0) throw AppException.Validation("fromDate", "The selected dates are holidays / week-offs.");
        if (type.AnnualQuota > 0)
        {
            var bal = (await BalancesAsync(employeeId, from.Year, ct)).First(b => b.LeaveTypeId == type.Id);
            if (bal.Available < days) throw AppException.Validation("leaveTypeId", $"Insufficient {type.Name} balance ({bal.Available:0.#} day(s) available).");
        }
        var app = new LeaveApplication { Number = await numbering.NextAsync("leave-applications", ct: ct), EmployeeId = employeeId, LeaveTypeId = type.Id, FromDate = from, ToDate = to, HalfDay = input.HalfDay, Days = days, Reason = input.Reason };
        db.Set<LeaveApplication>().Add(app);
        await db.SaveChangesAsync(ct);
        var hr = await notifications.UsersWithModuleAsync(app.OrganisationId, "leave-applications", PermissionAction.Approve, ct);
        await notifications.NotifyAsync(hr, NotificationType.Approval, "Leave application", $"{app.Number}: {days:0.#} day(s) from {from:dd-MMM}", "/app/hr/leaves", app.OrganisationId, ct: ct);
        return app;
    }

    public async Task<object> DecideLeaveAsync(Guid id, DecisionInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("leave-applications", input.Approve ? PermissionAction.Approve : PermissionAction.Reject, ct);
        var app = await db.Set<LeaveApplication>().Include(l => l.LeaveType).Include(l => l.Employee).FirstOrDefaultAsync(l => l.Id == id, ct) ?? throw AppException.NotFound("Leave application");
        if (app.Status != "Pending") throw AppException.Validation("status", $"Application is already {app.Status}.");
        if (app.Employee?.UserId == current.UserId) throw AppException.Validation("status", "You cannot decide your own leave.");
        app.Status = input.Approve ? "Approved" : "Rejected"; app.DecidedBy = current.UserId; app.DecidedAt = DateTime.UtcNow; app.DecisionComment = input.Comment;
        if (input.Approve) await MarkLeaveAttendanceAsync(app, ct);
        await db.SaveChangesAsync(ct);
        if (app.Employee?.UserId is { } uid)
            await notifications.NotifyAsync(new[] { uid }, NotificationType.Approval, $"Leave {app.Status.ToLower()}", $"{app.Number} ({app.FromDate:dd-MMM} – {app.ToDate:dd-MMM})", "/app/hr/me", app.OrganisationId, ct: ct);
        return new { app.Id, app.Status };
    }

    private async Task MarkLeaveAttendanceAsync(LeaveApplication app, CancellationToken ct)
    {
        var holidays = await HolidaysAsync(app.FromDate, app.ToDate, ct);
        var existing = await db.Set<AttendanceRecord>().Where(a => a.EmployeeId == app.EmployeeId && a.AttendanceDate >= app.FromDate && a.AttendanceDate <= app.ToDate).ToDictionaryAsync(a => a.AttendanceDate, ct);
        for (var d = app.FromDate; d <= app.ToDate; d = d.AddDays(1))
        {
            if (d.DayOfWeek == DayOfWeek.Sunday || holidays.Contains(d)) continue;
            var rec = existing.GetValueOrDefault(d) ?? db.Set<AttendanceRecord>().Add(new AttendanceRecord { EmployeeId = app.EmployeeId, AttendanceDate = d }).Entity;
            rec.Status = app.HalfDay ? "HalfDay" : "Leave"; rec.IsPaidLeave = app.LeaveType?.IsPaid ?? true; rec.Remarks = $"Leave {app.Number}";
        }
    }

    public async Task<object> CancelLeaveAsync(Guid id, CancellationToken ct)
    {
        var app = await db.Set<LeaveApplication>().Include(l => l.Employee).FirstOrDefaultAsync(l => l.Id == id, ct) ?? throw AppException.NotFound("Leave application");
        var own = app.Employee?.UserId == current.UserId;
        await permissions.DemandAsync(own ? "hr-self-service" : "leave-applications", PermissionAction.Edit, ct);
        if (app.Status is "Cancelled" or "Rejected") throw AppException.Validation("status", $"Application is already {app.Status}.");
        if (app.Status == "Approved")
        {
            if (await db.Set<PayrollRun>().AnyAsync(r => r.Year == app.FromDate.Year && r.Month == app.FromDate.Month, ct)) throw AppException.Validation("status", "Payroll is already processed for this month.");
            var recs = await db.Set<AttendanceRecord>().Where(a => a.EmployeeId == app.EmployeeId && a.Remarks == $"Leave {app.Number}").ToListAsync(ct);
            db.Set<AttendanceRecord>().RemoveRange(recs);
        }
        app.Status = "Cancelled";
        await db.SaveChangesAsync(ct);
        return new { app.Id, app.Status };
    }

    // ---------------- attendance ----------------
    public async Task<object> CheckInOutAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("hr-self-service", PermissionAction.Add, ct);
        var me = await MyEmployeeAsync(ct) ?? throw AppException.Validation("employee", "Your user is not linked to an employee profile.");
        var today = D(DateTime.UtcNow);
        var rec = await db.Set<AttendanceRecord>().FirstOrDefaultAsync(a => a.EmployeeId == me.Id && a.AttendanceDate == today, ct);
        if (rec is null)
        {
            rec = new AttendanceRecord { EmployeeId = me.Id, AttendanceDate = today, Status = "Present", CheckIn = DateTime.UtcNow, Remarks = "Self check-in" };
            db.Set<AttendanceRecord>().Add(rec);
        }
        else if (rec.CheckOut is null && rec.CheckIn is not null)
        {
            rec.CheckOut = DateTime.UtcNow;
            rec.WorkHours = Math.Round((decimal)(rec.CheckOut.Value - rec.CheckIn.Value).TotalHours, 2);
            if (rec.WorkHours < 4) rec.Status = "HalfDay";
        }
        else throw AppException.Validation("attendance", rec.Status is "Leave" ? "You are on leave today." : "Attendance for today is already complete.");
        await db.SaveChangesAsync(ct);
        return rec;
    }

    public async Task<object> MarkAsync(MarkInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("attendance", PermissionAction.Edit, ct);
        var date = D(input.Date);
        if (date > D(DateTime.UtcNow)) throw AppException.Validation("date", "Attendance cannot be marked for a future date.");
        if (await db.Set<PayrollRun>().AnyAsync(r => r.Year == date.Year && r.Month == date.Month, ct)) throw AppException.Validation("date", "Payroll is already processed for this month.");
        var valid = new[] { "Present", "Absent", "HalfDay", "Leave", "Holiday", "WeekOff" };
        var ids = input.Lines.Select(l => l.EmployeeId).ToList();
        if (await db.Set<EmployeeProfile>().CountAsync(e => ids.Contains(e.Id), ct) != ids.Distinct().Count()) throw AppException.Validation("lines", "Unknown employee.");
        var existing = await db.Set<AttendanceRecord>().Where(a => a.AttendanceDate == date && ids.Contains(a.EmployeeId)).ToDictionaryAsync(a => a.EmployeeId, ct);
        foreach (var l in input.Lines)
        {
            if (!valid.Contains(l.Status)) throw AppException.Validation("lines", $"Invalid status {l.Status}.");
            var rec = existing.GetValueOrDefault(l.EmployeeId) ?? db.Set<AttendanceRecord>().Add(new AttendanceRecord { EmployeeId = l.EmployeeId, AttendanceDate = date }).Entity;
            rec.Status = l.Status; rec.Remarks = l.Remarks; rec.IsPaidLeave = l.Status != "Absent";
        }
        await db.SaveChangesAsync(ct);
        return new { marked = input.Lines.Count };
    }

    /// <summary>Monthly register: one row per employee with a status per day and totals.</summary>
    public async Task<object> RegisterAsync(int year, int month, Guid? employeeId, CancellationToken ct)
    {
        if (employeeId is null) await permissions.DemandAsync("attendance", PermissionAction.View, ct);
        else
        {
            var me = await MyEmployeeAsync(ct);
            await permissions.DemandAsync(me?.Id == employeeId ? "hr-self-service" : "attendance", PermissionAction.View, ct);
        }
        var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc); var end = start.AddMonths(1);
        var emps = await db.Set<EmployeeProfile>().AsNoTracking().Where(e => e.IsActive && (employeeId == null || e.Id == employeeId)).OrderBy(e => e.FullName).ToListAsync(ct);
        var recs = await db.Set<AttendanceRecord>().AsNoTracking().Where(a => a.AttendanceDate >= start && a.AttendanceDate < end && (employeeId == null || a.EmployeeId == employeeId)).ToListAsync(ct);
        var holidays = await HolidaysAsync(start, end.AddDays(-1), ct);
        var daysInMonth = DateTime.DaysInMonth(year, month);
        return new
        {
            year, month, days = daysInMonth, holidays = holidays.Select(h => h.Day),
            rows = emps.Select(e =>
            {
                var mine = recs.Where(r => r.EmployeeId == e.Id).ToDictionary(r => r.AttendanceDate.Day);
                var days = Enumerable.Range(1, daysInMonth).Select(d =>
                {
                    var date = new DateTime(year, month, d, 0, 0, 0, DateTimeKind.Utc);
                    return mine.TryGetValue(d, out var r) ? r.Status : date.DayOfWeek == DayOfWeek.Sunday ? "WeekOff" : holidays.Contains(date) ? "Holiday" : "";
                }).ToList();
                return new { employeeId = e.Id, e.EmployeeCode, e.FullName, days, present = days.Count(x => x == "Present"), absent = days.Count(x => x == "Absent"), halfDay = days.Count(x => x == "HalfDay"), leave = days.Count(x => x == "Leave") };
            })
        };
    }

    // ---------------- payroll ----------------
    public static Payslip Calculate(SalaryStructure s, decimal monthDays, decimal lopDays)
    {
        var paid = Math.Max(0, monthDays - lopDays);
        var f = monthDays == 0 ? 0 : paid / monthDays;
        decimal R(decimal v) => Math.Round(v, 0, MidpointRounding.AwayFromZero);
        var p = new Payslip
        {
            EmployeeId = s.EmployeeId, MonthDays = monthDays, PaidDays = paid, LopDays = lopDays,
            Basic = R(s.Basic * f), Hra = R(s.Hra * f), SpecialAllowance = R(s.SpecialAllowance * f), OtherAllowance = R(s.OtherAllowance * f)
        };
        p.Gross = p.Basic + p.Hra + p.SpecialAllowance + p.OtherAllowance;
        if (s.PfApplicable) { var pfWage = Math.Min(p.Basic, PfWageCeiling); p.PfEmployee = R(pfWage * PfRate); p.PfEmployer = R(pfWage * PfRate); }
        // ESI eligibility is decided on the full monthly gross of the structure.
        var structureGross = s.Basic + s.Hra + s.SpecialAllowance + s.OtherAllowance;
        if (s.EsiApplicable && structureGross <= EsiGrossCeiling) { p.EsiEmployee = Math.Ceiling(p.Gross * EsiEmployeeRate); p.EsiEmployer = Math.Ceiling(p.Gross * EsiEmployerRate); }
        p.ProfessionalTax = paid > 0 ? s.ProfessionalTax : 0;
        p.Tds = paid > 0 ? s.TdsMonthly : 0;
        p.OtherDeduction = paid > 0 ? s.OtherDeduction : 0;
        p.TotalDeductions = p.PfEmployee + p.EsiEmployee + p.ProfessionalTax + p.Tds + p.OtherDeduction;
        p.NetPay = p.Gross - p.TotalDeductions;
        return p;
    }

    public async Task<object> ListRunsAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("payroll", PermissionAction.View, ct);
        return await db.Set<PayrollRun>().AsNoTracking().OrderByDescending(r => r.Year).ThenByDescending(r => r.Month).ToListAsync(ct);
    }

    public async Task<object> GetRunAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("payroll", PermissionAction.View, ct);
        var run = await db.Set<PayrollRun>().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw AppException.NotFound("Payroll run");
        var slips = await db.Set<Payslip>().AsNoTracking().Include(p => p.Employee).Where(p => p.PayrollRunId == id).OrderBy(p => p.Employee!.FullName).ToListAsync(ct);
        return new { run, payslips = slips };
    }

    public async Task<object> ProcessAsync(PayrollInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("payroll", PermissionAction.Add, ct);
        if (input.Month is < 1 or > 12) throw AppException.Validation("month", "Invalid month.");
        var start = new DateTime(input.Year, input.Month, 1, 0, 0, 0, DateTimeKind.Utc); var end = start.AddMonths(1);
        if (start > DateTime.UtcNow) throw AppException.Validation("month", "Payroll cannot be processed for a future month.");
        var existing = await db.Set<PayrollRun>().Include(r => r.Payslips).FirstOrDefaultAsync(r => r.Year == input.Year && r.Month == input.Month, ct);
        if (existing is not null && existing.Status != "Processed") throw AppException.Validation("month", $"Payroll for {input.Month:00}/{input.Year} is already {existing.Status}.");
        var structures = (await db.Set<SalaryStructure>().AsNoTracking().Where(s => s.IsActive && s.EffectiveFrom < end).ToListAsync(ct))
            .GroupBy(s => s.EmployeeId).Select(g => g.OrderByDescending(s => s.EffectiveFrom).First()).ToList();
        if (structures.Count == 0) throw AppException.Validation("salaryStructures", "Define salary structures for employees first.");
        var activeIds = await db.Set<EmployeeProfile>().Where(e => e.IsActive).Select(e => new { e.Id, e.JoiningDate }).ToDictionaryAsync(e => e.Id, e => e.JoiningDate, ct);
        var attendance = await db.Set<AttendanceRecord>().AsNoTracking().Where(a => a.AttendanceDate >= start && a.AttendanceDate < end).ToListAsync(ct);
        var monthDays = (decimal)DateTime.DaysInMonth(input.Year, input.Month);
        var run = existing ?? new PayrollRun { Year = input.Year, Month = input.Month };
        if (existing is not null) db.Set<Payslip>().RemoveRange(existing.Payslips);
        run.Payslips = new();
        foreach (var s in structures.Where(s => activeIds.ContainsKey(s.EmployeeId)))
        {
            var recs = attendance.Where(a => a.EmployeeId == s.EmployeeId).ToList();
            var lop = recs.Count(a => a.Status == "Absent" || (a.Status == "Leave" && !a.IsPaidLeave)) + recs.Count(a => a.Status == "HalfDay" && (!a.IsPaidLeave || a.Remarks == null || !a.Remarks.StartsWith("Leave"))) * 0.5m;
            // Days before joining are loss of pay.
            if (activeIds[s.EmployeeId] is { } joined && joined > start) lop += Math.Min(monthDays, (decimal)(D(joined) - start).TotalDays);
            var slip = Calculate(s, monthDays, Math.Min(lop, monthDays));
            slip.PayrollRunId = run.Id;
            run.Payslips.Add(slip);
        }
        run.TotalGross = run.Payslips.Sum(p => p.Gross); run.TotalDeductions = run.Payslips.Sum(p => p.TotalDeductions);
        run.TotalNet = run.Payslips.Sum(p => p.NetPay); run.TotalEmployerContribution = run.Payslips.Sum(p => p.PfEmployer + p.EsiEmployer);
        run.Status = "Processed";
        if (existing is null) db.Set<PayrollRun>().Add(run);
        await db.SaveChangesAsync(ct);
        return new { run.Id, run.Status, employees = run.Payslips.Count, run.TotalGross, run.TotalNet };
    }

    /// <summary>Posts the payroll journal (salary expense / statutory payables) – the run becomes read-only.</summary>
    public async Task<object> PostAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("payroll", PermissionAction.Approve, ct);
        var run = await db.Set<PayrollRun>().Include(r => r.Payslips).FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw AppException.NotFound("Payroll run");
        if (run.Status != "Processed") throw AppException.Validation("status", $"Payroll is already {run.Status}.");
        var je = await finance.PostPayrollAsync(run, ct);
        run.JournalEntryId = je?.Id; run.Status = "Posted";
        await db.SaveChangesAsync(ct);
        return new { run.Id, run.Status, journal = je?.Number };
    }

    public async Task<object> MarkPaidAsync(Guid id, Guid? bankAccountId, CancellationToken ct)
    {
        await permissions.DemandAsync("payroll", PermissionAction.Approve, ct);
        var run = await db.Set<PayrollRun>().Include(r => r.Payslips).FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw AppException.NotFound("Payroll run");
        if (run.Status != "Posted") throw AppException.Validation("status", "Post the payroll before recording the salary payment.");
        var je = await finance.PostSalaryPaymentAsync(run, bankAccountId, ct);
        run.PaymentJournalId = je?.Id; run.Status = "Paid";
        await db.SaveChangesAsync(ct);
        var users = await db.Set<EmployeeProfile>().Where(e => e.UserId != null && run.Payslips.Select(p => p.EmployeeId).Contains(e.Id)).Select(e => e.UserId!.Value).ToListAsync(ct);
        await notifications.NotifyAsync(users, NotificationType.Info, "Salary credited", $"Your payslip for {run.Month:00}/{run.Year} is available.", "/app/hr/me", run.OrganisationId, ct: ct);
        return new { run.Id, run.Status, journal = je?.Number };
    }

    public async Task<(byte[] content, string fileName)> PayslipPdfAsync(Guid payslipId, CancellationToken ct)
    {
        var slip = await db.Set<Payslip>().AsNoTracking().Include(p => p.Employee).ThenInclude(e => e!.Designation).FirstOrDefaultAsync(p => p.Id == payslipId, ct) ?? throw AppException.NotFound("Payslip");
        var me = await MyEmployeeAsync(ct);
        await permissions.DemandAsync(me?.Id == slip.EmployeeId ? "hr-self-service" : "payroll", PermissionAction.View, ct);
        var run = await db.Set<PayrollRun>().AsNoTracking().FirstAsync(r => r.Id == slip.PayrollRunId, ct);
        if (me?.Id == slip.EmployeeId && run.Status == "Processed") throw AppException.Validation("status", "Payslip will be available once payroll is posted.");
        var s = await db.Set<SalaryStructure>().AsNoTracking().Where(x => x.EmployeeId == slip.EmployeeId).OrderByDescending(x => x.EffectiveFrom).FirstOrDefaultAsync(ct);
        var meta = new Dictionary<string, string>
        {
            ["Employee"] = $"{slip.Employee?.FullName} ({slip.Employee?.EmployeeCode})", ["Designation"] = slip.Employee?.Designation?.Name ?? "-",
            ["Month"] = new DateTime(run.Year, run.Month, 1).ToString("MMMM yyyy"), ["Paid days"] = $"{slip.PaidDays:0.#} / {slip.MonthDays:0}", ["LOP days"] = slip.LopDays.ToString("0.#"),
            ["PAN"] = s?.Pan ?? "-", ["UAN"] = s?.Uan ?? "-", ["Bank A/c"] = s?.BankAccountNo ?? "-"
        };
        var rows = new List<string[]>
        {
            new[] { "Basic", slip.Basic.ToString("0.00"), "Provident Fund", slip.PfEmployee.ToString("0.00") },
            new[] { "HRA", slip.Hra.ToString("0.00"), "ESI", slip.EsiEmployee.ToString("0.00") },
            new[] { "Special allowance", slip.SpecialAllowance.ToString("0.00"), "Professional tax", slip.ProfessionalTax.ToString("0.00") },
            new[] { "Other allowance", slip.OtherAllowance.ToString("0.00"), "TDS", slip.Tds.ToString("0.00") },
            new[] { "", "", "Other deductions", slip.OtherDeduction.ToString("0.00") },
            new[] { "Gross earnings", slip.Gross.ToString("0.00"), "Total deductions", slip.TotalDeductions.ToString("0.00") },
            new[] { "NET PAY", slip.NetPay.ToString("0.00"), "", "" }
        };
        var pdf = BrandingHelper.SimplePdf(exporter, await BrandingHelper.ForOrganisationAsync(db, slip.OrganisationId, ct), "Payslip", meta, new[] { "Earnings", "Amount", "Deductions", "Amount" }, rows);
        return (pdf, $"Payslip-{slip.Employee?.EmployeeCode}-{run.Year}-{run.Month:00}.pdf");
    }

    // ---------------- self-service ----------------
    public async Task<object> MeAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("hr-self-service", PermissionAction.View, ct);
        var me = await db.Set<EmployeeProfile>().AsNoTracking().Include(e => e.Department).Include(e => e.Designation).FirstOrDefaultAsync(e => e.UserId == current.UserId, ct);
        if (me is null) return new { linked = false };
        var today = D(DateTime.UtcNow);
        var payslips = await (from p in db.Set<Payslip>() join r in db.Set<PayrollRun>() on p.PayrollRunId equals r.Id
                              where p.EmployeeId == me.Id && r.Status != "Processed" orderby r.Year descending, r.Month descending
                              select new { p.Id, r.Year, r.Month, p.Gross, p.NetPay, r.Status }).Take(12).ToListAsync(ct);
        return new
        {
            linked = true,
            employee = new { me.Id, me.EmployeeCode, me.FullName, me.Email, me.Mobile, department = me.Department?.Name, designation = me.Designation?.Name, me.JoiningDate },
            today = await db.Set<AttendanceRecord>().AsNoTracking().FirstOrDefaultAsync(a => a.EmployeeId == me.Id && a.AttendanceDate == today, ct),
            balances = await BalancesAsync(me.Id, today.Year, ct),
            holidays = await db.Set<Holiday>().AsNoTracking().Where(h => h.HolidayDate >= today).OrderBy(h => h.HolidayDate).Take(6).ToListAsync(ct),
            payslips
        };
    }
}
