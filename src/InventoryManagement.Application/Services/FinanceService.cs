using System.Globalization;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

/// <summary>Hook invoked after a business document is posted or cancelled (finance postings, CRM updates…).</summary>
public interface IDocumentPostingHook
{
    Task AfterPostAsync(string documentType, DocumentBase doc, CancellationToken ct);
    Task AfterCancelAsync(string documentType, DocumentBase doc, CancellationToken ct);
}

public record VoucherLineInput(Guid AccountId, decimal Debit, decimal Credit, string? PartyType, Guid? PartyId, string? Narration);
public record VoucherInput(DateTime? EntryDate, string VoucherType, string? Narration, List<VoucherLineInput> Lines);

/// <summary>
/// Double-entry accounting: per-organisation chart of accounts, automatic postings from invoices, returns, payments,
/// depreciation, job work and payroll (idempotent by posting key), manual vouchers, reversals, period lock and bank reconciliation.
/// Inventory uses the periodic method – stock value comes from the stock ledger in the financial statements.
/// </summary>
public class FinanceService(IAppDbContext db, PermissionService permissions, ICurrentUser current, NumberingService numbering) : IDocumentPostingHook
{
    public static readonly string[] VoucherTypes = { "Journal", "Payment", "Receipt", "Contra", "Expense", "Sales", "Purchase", "DebitNote", "CreditNote", "Depreciation", "Payroll", "Opening", "Reversal" };

    private record Seed(string Code, string Name, string Type, string? Parent, bool Group, string? SystemCode, bool Bank = false, bool Cash = false);

    private static readonly Seed[] Chart =
    {
        new("1000", "Assets", "Asset", null, true, "G_ASSETS"),
        new("1100", "Current Assets", "Asset", "1000", true, "G_CURRENT_ASSETS"),
        new("1110", "Cash-in-hand", "Asset", "1100", false, "CASH", Cash: true),
        new("1120", "Bank Accounts", "Asset", "1100", true, "G_BANKS"),
        new("1121", "Primary Bank Account", "Asset", "1120", false, "BANK", Bank: true),
        new("1130", "Sundry Debtors", "Asset", "1100", false, "DEBTORS"),
        new("1140", "Stock-in-hand", "Asset", "1100", false, "INVENTORY"),
        new("1150", "Input CGST", "Asset", "1100", false, "INPUT_CGST"),
        new("1151", "Input SGST", "Asset", "1100", false, "INPUT_SGST"),
        new("1152", "Input IGST", "Asset", "1100", false, "INPUT_IGST"),
        new("1153", "Input Cess", "Asset", "1100", false, "INPUT_CESS"),
        new("1160", "Advances & Deposits", "Asset", "1100", false, "ADVANCES"),
        new("1200", "Fixed Assets", "Asset", "1000", true, "G_FIXED_ASSETS"),
        new("1210", "Plant, Machinery & Equipment", "Asset", "1200", false, "FIXED_ASSETS"),
        new("1290", "Accumulated Depreciation", "Asset", "1200", false, "ACC_DEP"),
        new("2000", "Liabilities", "Liability", null, true, "G_LIABILITIES"),
        new("2100", "Current Liabilities", "Liability", "2000", true, "G_CURRENT_LIAB"),
        new("2110", "Sundry Creditors", "Liability", "2100", false, "CREDITORS"),
        new("2120", "Output CGST", "Liability", "2100", false, "OUTPUT_CGST"),
        new("2121", "Output SGST", "Liability", "2100", false, "OUTPUT_SGST"),
        new("2122", "Output IGST", "Liability", "2100", false, "OUTPUT_IGST"),
        new("2123", "Output Cess", "Liability", "2100", false, "OUTPUT_CESS"),
        new("2130", "Salary Payable", "Liability", "2100", false, "SALARY_PAYABLE"),
        new("2131", "PF Payable", "Liability", "2100", false, "PF_PAYABLE"),
        new("2132", "ESI Payable", "Liability", "2100", false, "ESI_PAYABLE"),
        new("2133", "Professional Tax Payable", "Liability", "2100", false, "PT_PAYABLE"),
        new("2134", "TDS Payable", "Liability", "2100", false, "TDS_PAYABLE"),
        new("3000", "Equity", "Equity", null, true, "G_EQUITY"),
        new("3100", "Capital Account", "Equity", "3000", false, "CAPITAL"),
        new("3200", "Retained Earnings", "Equity", "3000", false, "RETAINED"),
        new("3900", "Opening Balance Difference", "Equity", "3000", false, "OPENING_DIFF"),
        new("4000", "Income", "Income", null, true, "G_INCOME"),
        new("4100", "Sales", "Income", "4000", false, "SALES"),
        new("4110", "Sales Returns", "Income", "4000", false, "SALES_RETURNS"),
        new("4200", "Other Income", "Income", "4000", false, "OTHER_INCOME"),
        new("5000", "Expenses", "Expense", null, true, "G_EXPENSES"),
        new("5100", "Purchases", "Expense", "5000", false, "PURCHASES"),
        new("5110", "Purchase Returns", "Expense", "5000", false, "PURCHASE_RETURNS"),
        new("5120", "Job Work Charges", "Expense", "5000", false, "JOB_WORK"),
        new("5200", "Salaries & Wages", "Expense", "5000", false, "SALARY_EXP"),
        new("5210", "Employer PF / ESI Contribution", "Expense", "5000", false, "EMPLOYER_CONTRIB"),
        new("5300", "Depreciation", "Expense", "5000", false, "DEPRECIATION"),
        new("5400", "Freight & Other Charges", "Expense", "5000", false, "OTHER_CHARGES"),
        new("5500", "General Expenses", "Expense", "5000", false, "GENERAL_EXP"),
    };

    /// <summary>Creates the default chart of accounts and finance settings once per organisation.</summary>
    public async Task EnsureChartAsync(CancellationToken ct = default)
    {
        if (await db.Set<Account>().AnyAsync(a => a.IsSystem, ct)) return;
        var byCode = new Dictionary<string, Account>();
        foreach (var s in Chart)
        {
            var a = new Account
            {
                Code = s.Code, Name = s.Name, AccountType = s.Type, IsGroup = s.Group, IsSystem = true, SystemCode = s.SystemCode, IsBank = s.Bank, IsCash = s.Cash,
                ParentId = s.Parent is null ? null : byCode[s.Parent].Id
            };
            byCode[s.Code] = a;
            db.Set<Account>().Add(a);
        }
        if (!await db.Set<FinanceSetting>().AnyAsync(ct))
            db.Set<FinanceSetting>().Add(new FinanceSetting { DefaultBankAccountId = byCode["1121"].Id, DefaultCashAccountId = byCode["1110"].Id });
        await db.SaveChangesAsync(ct);
    }

    private async Task<Guid> AccountAsync(string systemCode, CancellationToken ct)
    {
        await EnsureChartAsync(ct);
        return await db.Set<Account>().Where(a => a.SystemCode == systemCode).Select(a => a.Id).FirstAsync(ct);
    }

    private async Task<FinanceSetting> SettingsAsync(CancellationToken ct)
    {
        await EnsureChartAsync(ct);
        return await db.Set<FinanceSetting>().FirstAsync(ct);
    }

    // ---------------- posting core ----------------
    private sealed class Builder
    {
        public readonly List<(Guid account, decimal dr, decimal cr, string? partyType, Guid? partyId, string? narration)> Lines = new();
        public void Dr(Guid a, decimal v, string? pt = null, Guid? pid = null, string? n = null) { if (v > 0) Lines.Add((a, Math.Round(v, 2), 0, pt, pid, n)); else if (v < 0) Lines.Add((a, 0, Math.Round(-v, 2), pt, pid, n)); }
        public void Cr(Guid a, decimal v, string? pt = null, Guid? pid = null, string? n = null) => Dr(a, -v, pt, pid, n);
    }

    private async Task<JournalEntry?> PostAsync(string voucherType, DateTime date, string narration, string sourceType, Guid sourceId, string sourceNumber, string postingKey, Builder b, CancellationToken ct)
    {
        if (b.Lines.Count == 0) return null;
        if (await db.Set<JournalEntry>().AnyAsync(j => j.PostingKey == postingKey, ct)) return null; // already posted (idempotent)
        var settings = await SettingsAsync(ct);
        if (settings.LockDate is { } lockDate && date.Date <= lockDate.Date) date = lockDate.Date.AddDays(1); // post in the first open period
        // Balance rounding differences (max few paise) into general expenses.
        var diff = Math.Round(b.Lines.Sum(l => l.dr) - b.Lines.Sum(l => l.cr), 2);
        if (diff != 0)
        {
            if (Math.Abs(diff) > 1) throw new InvalidOperationException($"Unbalanced automatic posting for {sourceNumber} ({diff}).");
            b.Cr(await AccountAsync("GENERAL_EXP", ct), diff, n: "Rounding");
        }
        var je = new JournalEntry
        {
            Number = await numbering.NextAsync("voucher-" + voucherType, ct: ct), EntryDate = date, VoucherType = voucherType, Narration = narration,
            SourceType = sourceType, SourceId = sourceId, SourceNumber = sourceNumber, PostingKey = postingKey, IsAutomatic = true,
            TotalDebit = b.Lines.Sum(l => l.dr), TotalCredit = b.Lines.Sum(l => l.cr)
        };
        foreach (var l in b.Lines) je.Lines.Add(new JournalLine { AccountId = l.account, Debit = l.dr, Credit = l.cr, PartyType = l.partyType, PartyId = l.partyId, Narration = l.narration });
        db.Set<JournalEntry>().Add(je);
        await db.SaveChangesAsync(ct);
        return je;
    }

    /// <summary>Reverses every posted journal of a source (cancellations). History is kept.</summary>
    public async Task ReverseSourceAsync(string sourceType, Guid sourceId, string reason, CancellationToken ct)
    {
        var entries = await db.Set<JournalEntry>().Include(j => j.Lines).Where(j => j.SourceType == sourceType && j.SourceId == sourceId && j.Status == "Posted" && j.VoucherType != "Reversal").ToListAsync(ct);
        foreach (var e in entries) await ReverseEntryAsync(e, reason, ct);
    }

    private async Task<JournalEntry> ReverseEntryAsync(JournalEntry e, string reason, CancellationToken ct)
    {
        var settings = await SettingsAsync(ct);
        var date = DateTime.UtcNow;
        if (settings.LockDate is { } ld && date.Date <= ld.Date) throw AppException.Validation("lockDate", "The accounting period is locked.");
        var rev = new JournalEntry
        {
            Number = await numbering.NextAsync("voucher-Reversal", ct: ct), EntryDate = date, VoucherType = "Reversal", Narration = $"Reversal of {e.Number}: {reason}",
            SourceType = e.SourceType, SourceId = e.SourceId, SourceNumber = e.SourceNumber, ReversalOfId = e.Id, PostingKey = e.PostingKey is null ? null : "REV:" + e.PostingKey,
            IsAutomatic = e.IsAutomatic, TotalDebit = e.TotalCredit, TotalCredit = e.TotalDebit
        };
        foreach (var l in e.Lines) rev.Lines.Add(new JournalLine { AccountId = l.AccountId, Debit = l.Credit, Credit = l.Debit, PartyType = l.PartyType, PartyId = l.PartyId, Narration = l.Narration });
        e.Status = "Reversed";
        db.Set<JournalEntry>().Add(rev);
        await db.SaveChangesAsync(ct);
        return rev;
    }

    // ---------------- document hooks ----------------
    public async Task AfterPostAsync(string type, DocumentBase doc, CancellationToken ct)
    {
        var settings = await SettingsAsync(ct);
        if (!settings.AutoPostDocuments) return;
        var b = new Builder();
        var lines = doc.GetLines().ToList();
        var taxable = lines.Sum(l => l.TaxableValue);
        switch (type)
        {
            case "purchase-invoices":
            {
                var pi = (PurchaseInvoice)doc;
                var productTypes = await db.Set<Product>().Where(p => lines.Select(l => l.ProductId).Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => (p.ProductType, p.Code), ct);
                foreach (var g in lines.GroupBy(l => productTypes.GetValueOrDefault(l.ProductId) is var pt && pt.ProductType == ProductType.Service ? (pt.Code == SubcontractService.JobWorkProductCode ? "JOB_WORK" : "GENERAL_EXP") : "PURCHASES"))
                    b.Dr(await AccountAsync(g.Key, ct), g.Sum(l => l.TaxableValue));
                b.Dr(await AccountAsync("INPUT_CGST", ct), doc.CgstTotal); b.Dr(await AccountAsync("INPUT_SGST", ct), doc.SgstTotal);
                b.Dr(await AccountAsync("INPUT_IGST", ct), doc.IgstTotal); b.Dr(await AccountAsync("INPUT_CESS", ct), doc.CessTotal);
                b.Dr(await AccountAsync("OTHER_CHARGES", ct), doc.OtherCharges);
                b.Cr(await AccountAsync("CREDITORS", ct), doc.GrandTotal, "Supplier", pi.SupplierId);
                await PostAsync("Purchase", doc.DocumentDate, $"Purchase invoice {doc.Number}", type, doc.Id, doc.Number, $"DOC:{type}:{doc.Id:N}", b, ct);
                break;
            }
            case "purchase-returns":
            {
                var pr = (PurchaseReturn)doc;
                b.Dr(await AccountAsync("CREDITORS", ct), doc.GrandTotal, "Supplier", pr.SupplierId);
                b.Cr(await AccountAsync("PURCHASE_RETURNS", ct), taxable);
                b.Cr(await AccountAsync("INPUT_CGST", ct), doc.CgstTotal); b.Cr(await AccountAsync("INPUT_SGST", ct), doc.SgstTotal);
                b.Cr(await AccountAsync("INPUT_IGST", ct), doc.IgstTotal); b.Cr(await AccountAsync("INPUT_CESS", ct), doc.CessTotal);
                b.Cr(await AccountAsync("OTHER_CHARGES", ct), doc.OtherCharges);
                await PostAsync("DebitNote", doc.DocumentDate, $"Debit note / purchase return {doc.Number}", type, doc.Id, doc.Number, $"DOC:{type}:{doc.Id:N}", b, ct);
                break;
            }
            case "sales-invoices":
            {
                var si = (SalesInvoice)doc;
                b.Dr(await AccountAsync("DEBTORS", ct), doc.GrandTotal, "Customer", si.CustomerId);
                b.Cr(await AccountAsync("SALES", ct), taxable);
                b.Cr(await AccountAsync("OUTPUT_CGST", ct), doc.CgstTotal); b.Cr(await AccountAsync("OUTPUT_SGST", ct), doc.SgstTotal);
                b.Cr(await AccountAsync("OUTPUT_IGST", ct), doc.IgstTotal); b.Cr(await AccountAsync("OUTPUT_CESS", ct), doc.CessTotal);
                b.Cr(await AccountAsync("OTHER_INCOME", ct), doc.OtherCharges);
                await PostAsync("Sales", doc.DocumentDate, $"Sales invoice {doc.Number}", type, doc.Id, doc.Number, $"DOC:{type}:{doc.Id:N}", b, ct);
                break;
            }
            case "sales-returns":
            {
                var sr = (SalesReturn)doc;
                b.Dr(await AccountAsync("SALES_RETURNS", ct), taxable);
                b.Dr(await AccountAsync("OUTPUT_CGST", ct), doc.CgstTotal); b.Dr(await AccountAsync("OUTPUT_SGST", ct), doc.SgstTotal);
                b.Dr(await AccountAsync("OUTPUT_IGST", ct), doc.IgstTotal); b.Dr(await AccountAsync("OUTPUT_CESS", ct), doc.CessTotal);
                b.Dr(await AccountAsync("OTHER_INCOME", ct), doc.OtherCharges);
                b.Cr(await AccountAsync("DEBTORS", ct), doc.GrandTotal, "Customer", sr.CustomerId);
                await PostAsync("CreditNote", doc.DocumentDate, $"Credit note {sr.CreditNoteNumber ?? doc.Number}", type, doc.Id, doc.Number, $"DOC:{type}:{doc.Id:N}", b, ct);
                break;
            }
        }
    }

    public async Task AfterCancelAsync(string type, DocumentBase doc, CancellationToken ct)
    {
        if (type is "purchase-invoices" or "purchase-returns" or "sales-invoices" or "sales-returns")
            await ReverseSourceAsync(type, doc.Id, "Document cancelled", ct);
    }

    public async Task<Guid> PaymentAccountAsync(Guid? accountId, string mode, CancellationToken ct)
    {
        var s = await SettingsAsync(ct);
        if (accountId is { } id)
        {
            var a = await db.Set<Account>().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.Validation("accountId", "Account not found.");
            if (!(a.IsBank || a.IsCash)) throw AppException.Validation("accountId", "Select a bank or cash account.");
            return a.Id;
        }
        return mode.Equals("Cash", StringComparison.OrdinalIgnoreCase) ? s.DefaultCashAccountId ?? await AccountAsync("CASH", ct) : s.DefaultBankAccountId ?? await AccountAsync("BANK", ct);
    }

    public async Task PostSupplierPaymentAsync(SupplierPayment p, CancellationToken ct)
    {
        var b = new Builder();
        b.Dr(await AccountAsync("CREDITORS", ct), p.Amount, "Supplier", p.SupplierId);
        b.Cr(await PaymentAccountAsync(p.AccountId, p.Mode, ct), p.Amount, n: p.Reference);
        await PostAsync("Payment", p.PaymentDate, $"Payment {p.Number} {p.Reference}".Trim(), "supplier-payments", p.Id, p.Number, $"PAY:{p.Id:N}", b, ct);
    }

    public async Task PostCustomerPaymentAsync(CustomerPayment p, CancellationToken ct)
    {
        var b = new Builder();
        b.Dr(await PaymentAccountAsync(p.AccountId, p.Mode, ct), p.Amount, n: p.Reference);
        b.Cr(await AccountAsync("DEBTORS", ct), p.Amount, "Customer", p.CustomerId);
        await PostAsync("Receipt", p.PaymentDate, $"Receipt {p.Number} {p.Reference}".Trim(), "customer-payments", p.Id, p.Number, $"RCPT:{p.Id:N}", b, ct);
    }

    public async Task PostDepreciationAsync(DateTime periodEnd, decimal amount, CancellationToken ct)
    {
        if (amount <= 0) return;
        var b = new Builder();
        b.Dr(await AccountAsync("DEPRECIATION", ct), amount);
        b.Cr(await AccountAsync("ACC_DEP", ct), amount);
        await PostAsync("Depreciation", periodEnd, $"Depreciation up to {periodEnd:dd-MM-yyyy}", "asset-depreciation", Guid.Empty, periodEnd.ToString("yyyy-MM-dd"), $"DEP:{periodEnd:yyyyMMdd}:{Guid.NewGuid():N}", b, ct);
    }

    public async Task<JournalEntry?> PostPayrollAsync(PayrollRun run, CancellationToken ct)
    {
        var slips = run.Payslips;
        var b = new Builder();
        b.Dr(await AccountAsync("SALARY_EXP", ct), slips.Sum(s => s.Gross));
        b.Dr(await AccountAsync("EMPLOYER_CONTRIB", ct), slips.Sum(s => s.PfEmployer + s.EsiEmployer));
        b.Cr(await AccountAsync("PF_PAYABLE", ct), slips.Sum(s => s.PfEmployee + s.PfEmployer));
        b.Cr(await AccountAsync("ESI_PAYABLE", ct), slips.Sum(s => s.EsiEmployee + s.EsiEmployer));
        b.Cr(await AccountAsync("PT_PAYABLE", ct), slips.Sum(s => s.ProfessionalTax));
        b.Cr(await AccountAsync("TDS_PAYABLE", ct), slips.Sum(s => s.Tds));
        b.Cr(await AccountAsync("GENERAL_EXP", ct), slips.Sum(s => s.OtherDeduction));
        b.Cr(await AccountAsync("SALARY_PAYABLE", ct), slips.Sum(s => s.NetPay));
        var end = new DateTime(run.Year, run.Month, DateTime.DaysInMonth(run.Year, run.Month), 0, 0, 0, DateTimeKind.Utc);
        return await PostAsync("Payroll", end, $"Payroll {run.Month:00}/{run.Year}", "payroll", run.Id, $"{run.Month:00}/{run.Year}", $"PAYROLL:{run.Id:N}", b, ct);
    }

    public async Task<JournalEntry?> PostSalaryPaymentAsync(PayrollRun run, Guid? bankAccountId, CancellationToken ct)
    {
        var b = new Builder();
        b.Dr(await AccountAsync("SALARY_PAYABLE", ct), run.TotalNet);
        b.Cr(await PaymentAccountAsync(bankAccountId, "Bank", ct), run.TotalNet);
        return await PostAsync("Payment", DateTime.UtcNow, $"Salary payment {run.Month:00}/{run.Year}", "payroll-payment", run.Id, $"{run.Month:00}/{run.Year}", $"PAYROLLPAY:{run.Id:N}", b, ct);
    }

    // ---------------- manual vouchers ----------------
    public async Task<object> ListVouchersAsync(ListQuery q, CancellationToken ct)
    {
        await permissions.DemandAsync("vouchers", PermissionAction.View, ct);
        await EnsureChartAsync(ct);
        var query = db.Set<JournalEntry>().AsNoTracking().SearchIn(q.Search, "Number", "Narration", "SourceNumber").ApplyFilters(q.Filters);
        if (q.DateFrom is { } f) query = query.Where(j => j.EntryDate >= f);
        if (q.DateTo is { } t) query = query.Where(j => j.EntryDate < t.AddDays(1));
        return await query.OrderByDescending(j => j.EntryDate).ThenByDescending(j => j.CreatedAt).ToPagedAsync(q, ct);
    }

    public async Task<object> GetVoucherAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("vouchers", PermissionAction.View, ct);
        return await db.Set<JournalEntry>().AsNoTracking().Include(j => j.Lines).ThenInclude(l => l.Account).FirstOrDefaultAsync(j => j.Id == id, ct) ?? throw AppException.NotFound("Voucher");
    }

    public async Task<JournalEntry> CreateVoucherAsync(VoucherInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("vouchers", PermissionAction.Add, ct);
        var settings = await SettingsAsync(ct);
        var date = input.EntryDate ?? DateTime.UtcNow;
        if (settings.LockDate is { } ld && date.Date <= ld.Date) throw AppException.Validation("entryDate", $"Books are locked up to {ld:dd-MMM-yyyy}.");
        if (!VoucherTypes.Contains(input.VoucherType) || input.VoucherType is "Sales" or "Purchase" or "Reversal" or "Payroll" or "Depreciation")
            throw AppException.Validation("voucherType", "Choose Journal, Payment, Receipt, Contra, Expense, DebitNote, CreditNote or Opening.");
        var lines = input.Lines.Where(l => l.Debit != 0 || l.Credit != 0).ToList();
        if (lines.Count < 2) throw AppException.Validation("lines", "A voucher needs at least two lines.");
        if (lines.Any(l => l.Debit < 0 || l.Credit < 0 || (l.Debit > 0 && l.Credit > 0))) throw AppException.Validation("lines", "Each line must have either a debit or a credit amount (positive).");
        var dr = Math.Round(lines.Sum(l => l.Debit), 2); var cr = Math.Round(lines.Sum(l => l.Credit), 2);
        if (dr != cr) throw AppException.Validation("lines", $"Debits ({dr:0.00}) and credits ({cr:0.00}) must be equal.");
        var ids = lines.Select(l => l.AccountId).Distinct().ToList();
        var accounts = await db.Set<Account>().Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id, ct);
        if (accounts.Count != ids.Count) throw AppException.Validation("lines", "One or more accounts do not exist.");
        if (accounts.Values.Any(a => a.IsGroup)) throw AppException.Validation("lines", "Post to ledger accounts, not to groups.");
        if (input.VoucherType == "Contra" && lines.Any(l => !(accounts[l.AccountId].IsBank || accounts[l.AccountId].IsCash)))
            throw AppException.Validation("lines", "Contra vouchers move money between cash and bank accounts only.");
        foreach (var l in lines.Where(l => l.PartyId is not null))
        {
            var ok = l.PartyType switch
            {
                "Customer" => await db.Set<Customer>().AnyAsync(c => c.Id == l.PartyId, ct),
                "Supplier" => await db.Set<Supplier>().AnyAsync(c => c.Id == l.PartyId, ct),
                "Employee" => await db.Set<EmployeeProfile>().AnyAsync(c => c.Id == l.PartyId, ct),
                _ => false
            };
            if (!ok) throw AppException.Validation("lines", "Invalid party on a voucher line.");
        }
        var je = new JournalEntry
        {
            Number = await numbering.NextAsync("voucher-" + input.VoucherType, ct: ct), EntryDate = date, VoucherType = input.VoucherType, Narration = input.Narration,
            SourceType = "manual", TotalDebit = dr, TotalCredit = cr
        };
        foreach (var l in lines) je.Lines.Add(new JournalLine { AccountId = l.AccountId, Debit = Math.Round(l.Debit, 2), Credit = Math.Round(l.Credit, 2), PartyType = l.PartyType, PartyId = l.PartyId, Narration = l.Narration });
        db.Set<JournalEntry>().Add(je);
        await db.SaveChangesAsync(ct);
        return je;
    }

    public async Task<object> ReverseVoucherAsync(Guid id, string reason, CancellationToken ct)
    {
        await permissions.DemandAsync("vouchers", PermissionAction.Delete, ct);
        if (string.IsNullOrWhiteSpace(reason)) throw AppException.Validation("reason", "Reason is required.");
        var e = await db.Set<JournalEntry>().Include(j => j.Lines).FirstOrDefaultAsync(j => j.Id == id, ct) ?? throw AppException.NotFound("Voucher");
        if (e.Status != "Posted" || e.VoucherType == "Reversal") throw AppException.Validation("status", "Only posted vouchers can be reversed.");
        if (e.IsAutomatic) throw AppException.Validation("voucher", "Automatic postings are reversed by cancelling the source document.");
        var rev = await ReverseEntryAsync(e, reason, ct);
        return new { rev.Id, rev.Number };
    }

    // ---------------- accounts & settings ----------------
    public async Task<object> AccountsTreeAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("chart-of-accounts", PermissionAction.View, ct);
        await EnsureChartAsync(ct);
        var accounts = await db.Set<Account>().AsNoTracking().OrderBy(a => a.Code).ToListAsync(ct);
        var totals = await db.Set<JournalLine>().Where(l => db.Set<JournalEntry>().Any(j => j.Id == l.JournalEntryId)).GroupBy(l => l.AccountId)
            .Select(g => new { g.Key, dr = g.Sum(x => x.Debit), cr = g.Sum(x => x.Credit) }).ToDictionaryAsync(x => x.Key, ct);
        decimal Balance(Account a) => a.OpeningBalance + (totals.TryGetValue(a.Id, out var t) ? t.dr - t.cr : 0);
        decimal Rollup(Account a) => a.IsGroup ? accounts.Where(c => c.ParentId == a.Id).Sum(Rollup) : Balance(a);
        return accounts.Select(a => new { a.Id, a.Code, a.Name, a.AccountType, a.ParentId, a.IsGroup, a.IsSystem, a.SystemCode, a.IsBank, a.IsCash, a.OpeningBalance, a.BankName, a.BankAccountNo, a.Ifsc, a.IsActive, Balance = Rollup(a) });
    }

    public async Task<object> GetSettingsAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("finance-settings", PermissionAction.View, ct);
        return await SettingsAsync(ct);
    }

    public record SettingsInput(DateTime? LockDate, bool AutoPostDocuments, Guid? DefaultBankAccountId, Guid? DefaultCashAccountId);
    public async Task SaveSettingsAsync(SettingsInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("finance-settings", PermissionAction.Edit, ct);
        var s = await SettingsAsync(ct);
        s.LockDate = input.LockDate; s.AutoPostDocuments = input.AutoPostDocuments;
        s.DefaultBankAccountId = input.DefaultBankAccountId; s.DefaultCashAccountId = input.DefaultCashAccountId;
        await db.SaveChangesAsync(ct);
    }

    // ---------------- bank reconciliation ----------------
    public async Task<object> BankLinesAsync(Guid accountId, DateTime? from, DateTime? to, bool unclearedOnly, CancellationToken ct)
    {
        await permissions.DemandAsync("bank-reconciliation", PermissionAction.View, ct);
        var account = await db.Set<Account>().FirstOrDefaultAsync(a => a.Id == accountId && a.IsBank, ct) ?? throw AppException.Validation("accountId", "Select a bank account.");
        var q = from l in db.Set<JournalLine>() join j in db.Set<JournalEntry>() on l.JournalEntryId equals j.Id where l.AccountId == accountId select new { l, j };
        if (from is { } f) q = q.Where(x => x.j.EntryDate >= f);
        if (to is { } t) q = q.Where(x => x.j.EntryDate < t.AddDays(1));
        if (unclearedOnly) q = q.Where(x => x.l.ClearedDate == null);
        var rows = await q.OrderBy(x => x.j.EntryDate).Select(x => new { x.l.Id, x.j.EntryDate, x.j.Number, x.j.VoucherType, x.j.Narration, x.l.Debit, x.l.Credit, x.l.ClearedDate, x.l.BankReference }).ToListAsync(ct);
        var all = await db.Set<JournalLine>().Where(l => l.AccountId == accountId).Select(l => new { l.Debit, l.Credit, l.ClearedDate }).ToListAsync(ct);
        var book = account.OpeningBalance + all.Sum(x => x.Debit - x.Credit);
        var bank = account.OpeningBalance + all.Where(x => x.ClearedDate != null).Sum(x => x.Debit - x.Credit);
        return new { account = new { account.Id, account.Name, account.BankAccountNo }, bookBalance = book, clearedBalance = bank, unreconciled = book - bank, rows };
    }

    public record ClearInput(List<Guid> LineIds, DateTime? ClearedDate, string? BankReference);
    public async Task<object> ClearAsync(ClearInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("bank-reconciliation", PermissionAction.Edit, ct);
        var lines = await db.Set<JournalLine>().Where(l => input.LineIds.Contains(l.Id)).ToListAsync(ct);
        var bankIds = await db.Set<Account>().Where(a => a.IsBank).Select(a => a.Id).ToListAsync(ct);
        foreach (var l in lines.Where(l => bankIds.Contains(l.AccountId))) { l.ClearedDate = input.ClearedDate; l.BankReference = input.BankReference ?? l.BankReference; }
        await db.SaveChangesAsync(ct);
        return new { updated = lines.Count };
    }

    /// <summary>Auto-matches statement rows (date, amount, reference) with uncleared bank lines of the same amount within ±5 days.</summary>
    public async Task<object> ImportStatementAsync(Guid accountId, List<Dictionary<string, string?>> rows, CancellationToken ct)
    {
        await permissions.DemandAsync("bank-reconciliation", PermissionAction.Import, ct);
        var uncleared = await (from l in db.Set<JournalLine>() join j in db.Set<JournalEntry>() on l.JournalEntryId equals j.Id
                               where l.AccountId == accountId && l.ClearedDate == null select new { l, j.EntryDate }).ToListAsync(ct);
        int matched = 0; var unmatched = new List<object>();
        foreach (var r in rows)
        {
            if (!DateTime.TryParse(r.GetValueOrDefault("Date") ?? r.GetValueOrDefault("date"), CultureInfo.GetCultureInfo("en-IN"), DateTimeStyles.AssumeUniversal, out var date)) continue;
            decimal Num(string k) => decimal.TryParse(r.GetValueOrDefault(k) ?? r.GetValueOrDefault(k.ToLower()), NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0;
            var deposit = Num("Deposit"); var withdrawal = Num("Withdrawal"); var amount = Num("Amount");
            if (amount != 0) { if (amount > 0) deposit = amount; else withdrawal = -amount; }
            var match = uncleared.FirstOrDefault(u => u.l.ClearedDate == null && Math.Abs((u.EntryDate - date).TotalDays) <= 5 &&
                ((deposit > 0 && u.l.Debit == deposit) || (withdrawal > 0 && u.l.Credit == withdrawal)));
            if (match is null) { unmatched.Add(new { date, deposit, withdrawal, description = r.GetValueOrDefault("Description") }); continue; }
            match.l.ClearedDate = date.ToUniversalTime(); match.l.BankReference = r.GetValueOrDefault("Reference") ?? r.GetValueOrDefault("Description"); matched++;
        }
        await db.SaveChangesAsync(ct);
        return new { matched, unmatched };
    }

    // ---------------- statements (used by the report engine) ----------------
    public record Balances(Dictionary<Guid, (decimal opening, decimal dr, decimal cr)> ByAccount, List<Account> Accounts);

    public async Task<Balances> BalancesAsync(DateTime? from, DateTime? to, CancellationToken ct)
    {
        await EnsureChartAsync(ct);
        var accounts = await db.Set<Account>().AsNoTracking().OrderBy(a => a.Code).ToListAsync(ct);
        var lines = from l in db.Set<JournalLine>() join j in db.Set<JournalEntry>() on l.JournalEntryId equals j.Id select new { l.AccountId, l.Debit, l.Credit, j.EntryDate };
        var before = from is null ? new Dictionary<Guid, decimal>() : await lines.Where(x => x.EntryDate < from).GroupBy(x => x.AccountId).Select(g => new { g.Key, v = g.Sum(x => x.Debit - x.Credit) }).ToDictionaryAsync(x => x.Key, x => x.v, ct);
        var period = lines.AsQueryable();
        if (from is { } f) period = period.Where(x => x.EntryDate >= f);
        if (to is { } t) period = period.Where(x => x.EntryDate < t.AddDays(1));
        var inPeriod = await period.GroupBy(x => x.AccountId).Select(g => new { g.Key, dr = g.Sum(x => x.Debit), cr = g.Sum(x => x.Credit) }).ToDictionaryAsync(x => x.Key, ct);
        var partyOpening = await PartyOpeningAsync(ct);
        var map = accounts.Where(a => !a.IsGroup).ToDictionary(a => a.Id, a =>
        {
            var op = a.OpeningBalance + before.GetValueOrDefault(a.Id) + (a.SystemCode == "DEBTORS" ? partyOpening.debtors : a.SystemCode == "CREDITORS" ? -partyOpening.creditors : 0);
            return (op, inPeriod.TryGetValue(a.Id, out var p) ? p.dr : 0m, inPeriod.TryGetValue(a.Id, out var p2) ? p2.cr : 0m);
        });
        return new Balances(map, accounts);
    }

    private async Task<(decimal debtors, decimal creditors)> PartyOpeningAsync(CancellationToken ct) =>
        (await db.Set<Customer>().SumAsync(c => (decimal?)c.OpeningBalance, ct) ?? 0, await db.Set<Supplier>().SumAsync(c => (decimal?)c.OpeningBalance, ct) ?? 0);

    /// <summary>Closing stock value as of a date from the stock ledger (periodic inventory).</summary>
    public async Task<decimal> StockValueAsync(DateTime asOf, CancellationToken ct) =>
        await db.Set<StockTransaction>().Where(t => t.TransactionDate < asOf.AddDays(1)).SumAsync(t => (decimal?)(t.Quantity > 0 ? t.TotalCost : -t.TotalCost), ct) ?? 0;
}
