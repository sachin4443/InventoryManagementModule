using InventoryManagement.Application.Abstractions;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

/// <summary>GST returns, financial statements, CRM, HR / payroll and subcontracting reports.</summary>
public partial class ReportService
{
    private static readonly HashSet<string> ErpOverrides = new(StringComparer.OrdinalIgnoreCase) { "purchase-tax", "sales-tax" };

    private static object GstSplit<TLine>(IEnumerable<TLine> lines, decimal rate) where TLine : DocumentLine => new
    {
        Rate = rate, Taxable = lines.Sum(i => i.TaxableValue), Igst = lines.Sum(i => i.IgstAmount), Cgst = lines.Sum(i => i.CgstAmount), Sgst = lines.Sum(i => i.SgstAmount),
        Cess = lines.Sum(i => i.CessAmount), TotalTax = lines.Sum(i => i.IgstAmount + i.CgstAmount + i.SgstAmount + i.CessAmount)
    };

    private static readonly ReportColumn[] GstRateColumns =
    {
        new("Rate", "GST %", "number"), new("Taxable", "Taxable Value", "currency", true), new("Igst", "IGST", "currency", true), new("Cgst", "CGST", "currency", true),
        new("Sgst", "SGST", "currency", true), new("Cess", "Cess", "currency", true), new("TotalTax", "Total Tax", "currency", true)
    };

    private IEnumerable<ReportDefinition> ErpReports()
    {
        // ================= GST =================
        yield return new("purchase-tax", "Purchase Tax (GST) Report", "Purchase", async (f, a, ct) =>
        {
            var docs = await Docs<PurchaseInvoice>(f).Include(d => d.Items).ToListAsync(ct);
            return Data(docs.SelectMany(d => d.Items).GroupBy(i => i.TaxPercent).OrderBy(g => g.Key).Select(g => GstSplit(g, g.Key)), GstRateColumns);
        });
        yield return new("sales-tax", "Sales Tax (GST) Report", "Sales", async (f, a, ct) =>
        {
            var docs = await Docs<SalesInvoice>(f).Include(d => d.Items).ToListAsync(ct);
            return Data(docs.SelectMany(d => d.Items).GroupBy(i => i.TaxPercent).OrderBy(g => g.Key).Select(g => GstSplit(g, g.Key)), GstRateColumns);
        });
        yield return new("gstr1-b2b", "GSTR-1: B2B Invoices (4A)", "GST", async (f, a, ct) =>
        {
            var docs = await Docs<SalesInvoice>(f).Include(d => d.Items).Include(d => d.Customer).Where(d => d.PartyGstin != null && d.PartyGstin != "").OrderBy(d => d.DocumentDate).ToListAsync(ct);
            return Data(docs.SelectMany(d => d.Items.GroupBy(i => i.TaxPercent).Select(g => new
            {
                Gstin = d.PartyGstin, Receiver = d.Customer?.Name, Invoice = d.Number, Date = d.DocumentDate, InvoiceValue = d.GrandTotal,
                PlaceOfSupply = $"{d.PlaceOfSupplyCode}-{GstCalculator.StateName(d.PlaceOfSupplyCode)}", ReverseCharge = "N", Rate = g.Key,
                Taxable = g.Sum(i => i.TaxableValue), Igst = g.Sum(i => i.IgstAmount), Cgst = g.Sum(i => i.CgstAmount), Sgst = g.Sum(i => i.SgstAmount), Cess = g.Sum(i => i.CessAmount)
            })), C("Gstin", "GSTIN of Recipient"), C("Receiver", "Receiver"), C("Invoice", "Invoice No"), D("Date", "Date"), M("InvoiceValue", "Invoice Value", false), C("PlaceOfSupply", "Place of Supply"),
                C("ReverseCharge", "RCM"), N("Rate", "Rate", false), M("Taxable", "Taxable Value"), M("Igst", "IGST"), M("Cgst", "CGST"), M("Sgst", "SGST"), M("Cess", "Cess"));
        }, "gst-compliance");
        yield return new("gstr1-b2c", "GSTR-1: B2C (Large & Small)", "GST", async (f, a, ct) =>
        {
            var docs = await Docs<SalesInvoice>(f).Include(d => d.Items).Where(d => d.PartyGstin == null || d.PartyGstin == "").ToListAsync(ct);
            // B2CL: inter-state invoices above ₹2.5 lakh are reported invoice-wise; everything else is summarised (B2CS).
            var rows = docs.SelectMany(d => d.Items.Select(i => new { d, i }))
                .GroupBy(x => new { Type = x.d.IsInterState && x.d.GrandTotal > 250000 ? "B2CL" : "B2CS", Invoice = x.d.IsInterState && x.d.GrandTotal > 250000 ? x.d.Number : "", Pos = x.d.PlaceOfSupplyCode, Rate = x.i.TaxPercent })
                .Select(g => new
                {
                    g.Key.Type, g.Key.Invoice, PlaceOfSupply = $"{g.Key.Pos}-{GstCalculator.StateName(g.Key.Pos)}", g.Key.Rate, Taxable = g.Sum(x => x.i.TaxableValue),
                    Igst = g.Sum(x => x.i.IgstAmount), Cgst = g.Sum(x => x.i.CgstAmount), Sgst = g.Sum(x => x.i.SgstAmount), Cess = g.Sum(x => x.i.CessAmount)
                }).OrderBy(x => x.Type).ThenBy(x => x.PlaceOfSupply).ThenBy(x => x.Rate);
            return Data(rows, C("Type", "Type"), C("Invoice", "Invoice (B2CL)"), C("PlaceOfSupply", "Place of Supply"), N("Rate", "Rate", false), M("Taxable", "Taxable Value"), M("Igst", "IGST"), M("Cgst", "CGST"), M("Sgst", "SGST"), M("Cess", "Cess"));
        }, "gst-compliance");
        yield return new("gstr1-cdnr", "GSTR-1: Credit Notes (9B)", "GST", async (f, a, ct) =>
        {
            var docs = await Docs<SalesReturn>(f).Include(d => d.Items).Include(d => d.Customer).OrderBy(d => d.DocumentDate).ToListAsync(ct);
            return Data(docs.Select(d => new
            {
                Gstin = d.PartyGstin, Party = d.Customer?.Name, Note = d.CreditNoteNumber ?? d.Number, Date = d.DocumentDate, Type = string.IsNullOrEmpty(d.PartyGstin) ? "CDNUR" : "CDNR",
                Original = d.SourceDocumentNumber, Taxable = d.Items.Sum(i => i.TaxableValue), Igst = d.IgstTotal, Cgst = d.CgstTotal, Sgst = d.SgstTotal, Cess = d.CessTotal, Value = d.GrandTotal
            }), C("Gstin", "GSTIN"), C("Party", "Party"), C("Note", "Credit Note"), D("Date", "Date"), C("Type", "Type"), C("Original", "Original Invoice"),
                M("Taxable", "Taxable"), M("Igst", "IGST"), M("Cgst", "CGST"), M("Sgst", "SGST"), M("Cess", "Cess"), M("Value", "Note Value"));
        }, "gst-compliance");
        yield return new("gstr1-hsn", "GSTR-1: HSN-wise Summary (12)", "GST", async (f, a, ct) =>
        {
            var docs = await Docs<SalesInvoice>(f).Include(d => d.Items).ThenInclude(i => i.Product).ThenInclude(p => p!.Unit).ToListAsync(ct);
            return Data(docs.SelectMany(d => d.Items).GroupBy(i => new { Hsn = i.HsnCode ?? i.Product?.HsnCode ?? "", Uqc = i.Product?.Unit?.Code ?? "NOS", i.TaxPercent })
                .Select(g => new
                {
                    g.Key.Hsn, Description = g.First().Product?.Name, g.Key.Uqc, Quantity = g.Sum(i => i.Quantity), Rate = g.Key.TaxPercent, TotalValue = g.Sum(i => i.Amount),
                    Taxable = g.Sum(i => i.TaxableValue), Igst = g.Sum(i => i.IgstAmount), Cgst = g.Sum(i => i.CgstAmount), Sgst = g.Sum(i => i.SgstAmount), Cess = g.Sum(i => i.CessAmount)
                }).OrderBy(x => x.Hsn), C("Hsn", "HSN"), C("Description", "Description"), C("Uqc", "UQC"), N("Quantity", "Total Qty"), N("Rate", "Rate", false), M("TotalValue", "Total Value"),
                M("Taxable", "Taxable Value"), M("Igst", "IGST"), M("Cgst", "CGST"), M("Sgst", "SGST"), M("Cess", "Cess"));
        }, "gst-compliance");
        yield return new("gstr3b", "GSTR-3B Summary", "GST", async (f, a, ct) =>
        {
            var sales = await Docs<SalesInvoice>(f).Include(d => d.Items).ToListAsync(ct);
            var returns = await Docs<SalesReturn>(f).Include(d => d.Items).ToListAsync(ct);
            var purchases = await Docs<PurchaseInvoice>(f).Include(d => d.Items).ToListAsync(ct);
            var pReturns = await Docs<PurchaseReturn>(f).Include(d => d.Items).ToListAsync(ct);
            GstRow Row(string section, string description, IEnumerable<DocumentBase> plus, IEnumerable<DocumentBase> minus, Func<DocumentLine, bool>? filter = null)
            {
                decimal S(IEnumerable<DocumentBase> docs, Func<DocumentLine, decimal> sel) => docs.SelectMany(d => d.GetLines()).Where(l => filter?.Invoke(l) ?? true).Sum(sel);
                return new GstRow
                {
                    Section = section, Description = description,
                    Taxable = S(plus, l => l.TaxableValue) - S(minus, l => l.TaxableValue), Igst = S(plus, l => l.IgstAmount) - S(minus, l => l.IgstAmount),
                    Cgst = S(plus, l => l.CgstAmount) - S(minus, l => l.CgstAmount), Sgst = S(plus, l => l.SgstAmount) - S(minus, l => l.SgstAmount), Cess = S(plus, l => l.CessAmount) - S(minus, l => l.CessAmount)
                };
            }
            var outward = Row("3.1(a)", "Outward taxable supplies (other than zero rated, nil and exempted)", sales, returns, l => l.TaxPercent > 0);
            var nil = Row("3.1(c)", "Other outward supplies (nil rated, exempted)", sales, returns, l => l.TaxPercent == 0);
            var itc = Row("4(A)(5)", "ITC available – all other ITC", purchases, pReturns, l => l.TaxPercent > 0);
            var payable = new GstRow { Section = "6.1", Description = "Net tax payable (output tax − ITC; negative = carried forward)", Igst = outward.Igst - itc.Igst, Cgst = outward.Cgst - itc.Cgst, Sgst = outward.Sgst - itc.Sgst, Cess = outward.Cess - itc.Cess };
            return Data(new[] { outward, nil, itc, payable }, C("Section", "Table"), C("Description", "Nature of supplies"), M("Taxable", "Taxable Value", false),
                M("Igst", "IGST", false), M("Cgst", "CGST", false), M("Sgst", "SGST", false), M("Cess", "Cess", false));
        }, "gst-compliance");
        yield return new("e-invoice-register", "E-Invoice (IRN) Register", "GST", async (f, a, ct) =>
        {
            var q = _db.Set<EInvoiceRecord>().AsNoTracking().AsQueryable();
            if (f.DateFrom is { } from) q = q.Where(r => r.CreatedAt >= from);
            if (f.DateTo is { } to) q = q.Where(r => r.CreatedAt < to.AddDays(1));
            var rows = await q.OrderByDescending(r => r.CreatedAt).Select(r => new { r.DocumentNumber, r.DocumentType, r.Status, r.Irn, r.AckNo, r.AckDate, r.Source, r.CancelReason, r.Error }).ToListAsync(ct);
            return Data(rows, C("DocumentNumber", "Document"), C("DocumentType", "Type"), C("Status", "Status"), C("Irn", "IRN"), C("AckNo", "Ack No"), D("AckDate", "Ack Date"), C("Source", "Mode"), C("CancelReason", "Cancel reason"), C("Error", "Error"));
        }, "gst-compliance");
        yield return new("eway-bill-register", "E-Way Bill Register", "GST", async (f, a, ct) =>
        {
            var q = _db.Set<EwayBill>().AsNoTracking().AsQueryable();
            if (f.DateFrom is { } from) q = q.Where(r => r.CreatedAt >= from);
            if (f.DateTo is { } to) q = q.Where(r => r.CreatedAt < to.AddDays(1));
            var rows = await q.OrderByDescending(r => r.CreatedAt).Select(r => new { r.DocumentNumber, r.DocumentType, r.Status, r.EwbNo, r.EwbDate, r.ValidUpto, r.VehicleNo, r.DistanceKm, r.TotalValue, r.Source }).ToListAsync(ct);
            return Data(rows, C("DocumentNumber", "Document"), C("DocumentType", "Type"), C("Status", "Status"), C("EwbNo", "EWB No"), D("EwbDate", "EWB Date"), D("ValidUpto", "Valid Upto"),
                C("VehicleNo", "Vehicle"), N("DistanceKm", "Distance (km)", false), M("TotalValue", "Value"), C("Source", "Mode"));
        }, "gst-compliance");
        yield return new("itc-04", "ITC-04 Job Work Register", "GST", async (f, a, ct) =>
        {
            var rows = await _subcontract.Itc04Async(f.DateFrom, f.DateTo, ct);
            return new ReportData
            {
                Columns = new() { D("Date", "Date"), C("Challan", "Challan"), C("Order", "Work order"), C("Job worker", "Job worker"), C("GSTIN", "GSTIN"), C("Nature", "Nature"), C("Item", "Item"), C("HSN", "HSN"), N("Quantity", "Quantity", false), M("Value", "Value") },
                Rows = rows
            };
        }, "subcontract-orders");

        // ================= Finance =================
        yield return new("trial-balance", "Trial Balance", "Finance", async (f, a, ct) =>
        {
            var b = await _finance.BalancesAsync(f.DateFrom, f.DateTo, ct);
            var rows = b.Accounts.Where(x => !x.IsGroup).Select(x =>
            {
                var (op, dr, cr) = b.ByAccount[x.Id];
                var close = op + dr - cr;
                return new { x.Code, Account = x.Name, Type = x.AccountType, OpeningDr = op > 0 ? op : 0, OpeningCr = op < 0 ? -op : 0, Debit = dr, Credit = cr, ClosingDr = close > 0 ? close : 0, ClosingCr = close < 0 ? -close : 0 };
            }).Where(r => r.OpeningDr + r.OpeningCr + r.Debit + r.Credit != 0);
            return Data(rows, C("Code", "Code"), C("Account", "Account"), C("Type", "Type"), M("OpeningDr", "Opening Dr"), M("OpeningCr", "Opening Cr"), M("Debit", "Debit"), M("Credit", "Credit"), M("ClosingDr", "Closing Dr"), M("ClosingCr", "Closing Cr"));
        }, "finance-reports");
        yield return new("profit-loss", "Profit & Loss Statement", "Finance", async (f, a, ct) =>
        {
            var from = f.DateFrom ?? new DateTime(DateTime.UtcNow.Year, 4, 1, 0, 0, 0, DateTimeKind.Utc).AddYears(DateTime.UtcNow.Month >= 4 ? 0 : -1);
            var to = f.DateTo ?? DateTime.UtcNow.Date;
            var b = await _finance.BalancesAsync(from, to, ct);
            return Data(await ProfitLossRows(b, from, to, ct), C("Section", "Section"), C("Particulars", "Particulars"), M("Amount", "Amount", false));
        }, "finance-reports");
        yield return new("balance-sheet", "Balance Sheet", "Finance", async (f, a, ct) =>
        {
            var asOf = f.DateTo ?? DateTime.UtcNow.Date;
            var b = await _finance.BalancesAsync(null, asOf, ct);
            decimal Close(Account x) { var (op, dr, cr) = b.ByAccount[x.Id]; return op + dr - cr; }
            var leaves = b.Accounts.Where(x => !x.IsGroup).ToList();
            var stock = await _finance.StockValueAsync(asOf, ct);
            var introduced = await OpeningStockIntroducedAsync(null, asOf, ct);
            var profit = -leaves.Where(x => x.AccountType is "Income" or "Expense").Sum(Close) + stock - introduced;
            var rows = new List<StatementRow>();
            void Section(string name, IEnumerable<(string p, decimal v)> items)
            {
                var list = items.Where(i => i.v != 0).ToList();
                foreach (var (p, v) in list) rows.Add(new StatementRow(name, p, Math.Round(v, 2)));
                rows.Add(new StatementRow(name, $"Total {name}", Math.Round(list.Sum(i => i.v), 2)));
            }
            var assets = leaves.Where(x => x.AccountType == "Asset" && x.SystemCode != "INVENTORY").Select(x => (x.Name, Close(x))).Append(("Closing stock (stock ledger)", stock + leaves.Where(x => x.SystemCode == "INVENTORY").Sum(Close)));
            Section("Assets", assets);
            var liabilities = leaves.Where(x => x.AccountType == "Liability").Select(x => (x.Name, -Close(x)));
            var equity = leaves.Where(x => x.AccountType == "Equity").Select(x => (x.Name, -Close(x))).Append(("Opening stock introduced", introduced)).Append(("Profit & loss account (current earnings)", profit));
            var totalAssets = assets.Sum(x => x.Item2);
            var totalLe = liabilities.Sum(x => x.Item2) + equity.Sum(x => x.Item2);
            var diff = Math.Round(totalAssets - totalLe, 2);
            if (diff != 0) equity = equity.Append(("Difference in opening balances", diff));
            Section("Liabilities", liabilities);
            Section("Equity", equity);
            return Data(rows, C("Section", "Section"), C("Particulars", "Particulars"), M("Amount", "Amount", false));
        }, "finance-reports");
        yield return new("general-ledger", "General Ledger (Account Statement)", "Finance", async (f, a, ct) =>
        {
            var b = await _finance.BalancesAsync(f.DateFrom, f.DateTo, ct);
            var accountId = f.AccountId ?? b.Accounts.First(x => x.SystemCode == "BANK").Id;
            var account = b.Accounts.First(x => x.Id == accountId);
            var q = from l in _db.Set<JournalLine>().AsNoTracking() join j in _db.Set<JournalEntry>() on l.JournalEntryId equals j.Id where l.AccountId == accountId select new { l, j };
            if (f.DateFrom is { } from) q = q.Where(x => x.j.EntryDate >= from);
            if (f.DateTo is { } to) q = q.Where(x => x.j.EntryDate < to.AddDays(1));
            var lines = await q.OrderBy(x => x.j.EntryDate).ThenBy(x => x.j.CreatedAt).Select(x => new { x.j.EntryDate, x.j.Number, x.j.VoucherType, Narration = x.l.Narration ?? x.j.Narration, x.l.Debit, x.l.Credit }).ToListAsync(ct);
            var running = b.ByAccount.TryGetValue(accountId, out var bal) ? bal.opening : 0;
            var rows = new List<LedgerRow> { new(f.DateFrom, "", "Opening", $"Opening balance – {account.Name}", 0m, 0m, running) };
            foreach (var l in lines) { running += l.Debit - l.Credit; rows.Add(new LedgerRow(l.EntryDate, l.Number, l.VoucherType, l.Narration, l.Debit, l.Credit, running)); }
            return Data(rows, D("Date", "Date"), C("Voucher", "Voucher"), C("Type", "Type"), C("Narration", "Narration"), M("Debit", "Debit"), M("Credit", "Credit"), M("Balance", "Balance (Dr+/Cr−)", false));
        }, "finance-reports");
        yield return new("day-book", "Day Book", "Finance", async (f, a, ct) =>
        {
            var q = from l in _db.Set<JournalLine>().AsNoTracking() join j in _db.Set<JournalEntry>() on l.JournalEntryId equals j.Id join ac in _db.Set<Account>() on l.AccountId equals ac.Id select new { l, j, ac };
            var from = f.DateFrom ?? DateTime.UtcNow.Date;
            q = q.Where(x => x.j.EntryDate >= from);
            if (f.DateTo is { } to) q = q.Where(x => x.j.EntryDate < to.AddDays(1));
            var rows = await q.OrderBy(x => x.j.EntryDate).ThenBy(x => x.j.Number).Select(x => new { Date = x.j.EntryDate, Voucher = x.j.Number, Type = x.j.VoucherType, Account = x.ac.Name, x.j.SourceNumber, x.l.Debit, x.l.Credit, x.j.Narration }).Take(20000).ToListAsync(ct);
            return Data(rows, D("Date", "Date"), C("Voucher", "Voucher"), C("Type", "Type"), C("Account", "Account"), C("SourceNumber", "Source"), M("Debit", "Debit"), M("Credit", "Credit"), C("Narration", "Narration"));
        }, "finance-reports");
        yield return new("receivables-ageing", "Receivables Ageing", "Finance", async (f, a, ct) =>
        {
            var inv = await _db.Set<SalesInvoice>().AsNoTracking().Include(i => i.Customer).Where(i => i.Status != DocumentStatus.Cancelled && i.Status != DocumentStatus.Draft && i.GrandTotal > i.PaidAmount).ToListAsync(ct);
            return Data(Ageing(inv.Select(i => (i.Customer?.Name ?? "", i.DueDate ?? i.DocumentDate, i.GrandTotal - i.PaidAmount))), AgeingColumns("Customer"));
        }, "finance-reports");
        yield return new("payables-ageing", "Payables Ageing", "Finance", async (f, a, ct) =>
        {
            var inv = await _db.Set<PurchaseInvoice>().AsNoTracking().Include(i => i.Supplier).Where(i => i.Status != DocumentStatus.Cancelled && i.Status != DocumentStatus.Draft && i.GrandTotal > i.PaidAmount).ToListAsync(ct);
            return Data(Ageing(inv.Select(i => (i.Supplier?.Name ?? "", i.DueDate ?? i.DocumentDate, i.GrandTotal - i.PaidAmount))), AgeingColumns("Supplier"));
        }, "finance-reports");

        // ================= CRM =================
        yield return new("crm-pipeline", "Sales Pipeline", "CRM", async (f, a, ct) =>
        {
            var rows = await _db.Set<Opportunity>().AsNoTracking().Include(o => o.Customer).OrderBy(o => o.Stage).Select(o => new { o.Number, o.Name, Customer = o.Customer!.Name, o.Stage, o.Probability, Value = o.ExpectedValue, Weighted = o.ExpectedValue * o.Probability / 100, o.ExpectedCloseDate }).ToListAsync(ct);
            return Data(rows, C("Number", "No"), C("Name", "Opportunity"), C("Customer", "Customer"), C("Stage", "Stage"), N("Probability", "Probability %", false), M("Value", "Value"), M("Weighted", "Weighted"), D("ExpectedCloseDate", "Expected close"));
        }, "crm-opportunities");
        yield return new("lead-source", "Lead Source & Conversion", "CRM", async (f, a, ct) =>
        {
            var q = _db.Set<Lead>().AsNoTracking();
            if (f.DateFrom is { } from) q = q.Where(l => l.CreatedAt >= from);
            if (f.DateTo is { } to) q = q.Where(l => l.CreatedAt < to.AddDays(1));
            var rows = await q.GroupBy(l => l.Source).Select(g => new { Source = g.Key, Leads = g.Count(), Converted = g.Count(l => l.Status == "Converted"), Lost = g.Count(l => l.Status == "Lost"), Value = g.Sum(l => l.ExpectedValue) }).ToListAsync(ct);
            return Data(rows.Select(r => new { r.Source, r.Leads, r.Converted, r.Lost, ConversionPercent = r.Leads == 0 ? 0 : Math.Round(100m * r.Converted / r.Leads, 1), r.Value }),
                C("Source", "Source"), N("Leads", "Leads"), N("Converted", "Converted"), N("Lost", "Lost"), N("ConversionPercent", "Conversion %", false), M("Value", "Expected value"));
        }, "crm-leads");

        // ================= HR & Payroll =================
        yield return new("salary-register", "Salary Register", "HR & Payroll", async (f, a, ct) =>
        {
            var month = f.DateFrom ?? DateTime.UtcNow.AddMonths(-1);
            var rows = await (from p in _db.Set<Payslip>().AsNoTracking() join r in _db.Set<PayrollRun>() on p.PayrollRunId equals r.Id join e in _db.Set<EmployeeProfile>() on p.EmployeeId equals e.Id
                              where r.Year == month.Year && r.Month == month.Month orderby e.FullName
                              select new { e.EmployeeCode, Employee = e.FullName, p.PaidDays, p.LopDays, p.Basic, p.Hra, Allowances = p.SpecialAllowance + p.OtherAllowance, p.Gross, Pf = p.PfEmployee, Esi = p.EsiEmployee, Pt = p.ProfessionalTax, p.Tds, p.TotalDeductions, p.NetPay }).ToListAsync(ct);
            return Data(rows, C("EmployeeCode", "Code"), C("Employee", "Employee"), N("PaidDays", "Paid days", false), N("LopDays", "LOP", false), M("Basic", "Basic"), M("Hra", "HRA"), M("Allowances", "Allowances"), M("Gross", "Gross"),
                M("Pf", "PF"), M("Esi", "ESI"), M("Pt", "PT"), M("Tds", "TDS"), M("TotalDeductions", "Deductions"), M("NetPay", "Net pay"));
        }, "payroll");
        yield return new("pf-esi-statement", "PF / ESI Statement", "HR & Payroll", async (f, a, ct) =>
        {
            var month = f.DateFrom ?? DateTime.UtcNow.AddMonths(-1);
            var rows = await (from p in _db.Set<Payslip>().AsNoTracking() join r in _db.Set<PayrollRun>() on p.PayrollRunId equals r.Id join e in _db.Set<EmployeeProfile>() on p.EmployeeId equals e.Id
                              join s in _db.Set<SalaryStructure>() on p.EmployeeId equals s.EmployeeId into ss from s in ss.DefaultIfEmpty()
                              where r.Year == month.Year && r.Month == month.Month
                              select new { e.EmployeeCode, Employee = e.FullName, Uan = s != null ? s.Uan : null, EsiNo = s != null ? s.EsiNumber : null, PfWage = p.Basic < 15000 ? p.Basic : 15000, p.PfEmployee, p.PfEmployer, p.Gross, p.EsiEmployee, p.EsiEmployer }).ToListAsync(ct);
            return Data(rows.GroupBy(r => r.EmployeeCode).Select(g => g.First()), C("EmployeeCode", "Code"), C("Employee", "Employee"), C("Uan", "UAN"), C("EsiNo", "ESI No"), M("PfWage", "PF wage"), M("PfEmployee", "PF (employee)"), M("PfEmployer", "PF (employer)"),
                M("Gross", "ESI wage"), M("EsiEmployee", "ESI (employee)"), M("EsiEmployer", "ESI (employer)"));
        }, "payroll");
        yield return new("attendance-summary", "Attendance Summary", "HR & Payroll", async (f, a, ct) =>
        {
            var from = f.DateFrom ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var to = f.DateTo ?? from.AddMonths(1).AddDays(-1);
            var rows = await _db.Set<AttendanceRecord>().AsNoTracking().Where(r => r.AttendanceDate >= from && r.AttendanceDate <= to).GroupBy(r => new { r.Employee!.EmployeeCode, r.Employee.FullName })
                .Select(g => new { g.Key.EmployeeCode, Employee = g.Key.FullName, Present = g.Count(x => x.Status == "Present"), HalfDay = g.Count(x => x.Status == "HalfDay"), Leave = g.Count(x => x.Status == "Leave"), Absent = g.Count(x => x.Status == "Absent"), Hours = g.Sum(x => x.WorkHours) }).ToListAsync(ct);
            return Data(rows.OrderBy(r => r.Employee), C("EmployeeCode", "Code"), C("Employee", "Employee"), N("Present", "Present"), N("HalfDay", "Half day"), N("Leave", "Leave"), N("Absent", "Absent"), N("Hours", "Work hours"));
        }, "attendance");
        yield return new("leave-register", "Leave Register", "HR & Payroll", async (f, a, ct) =>
        {
            var q = _db.Set<LeaveApplication>().AsNoTracking().Include(l => l.Employee).Include(l => l.LeaveType).AsQueryable();
            if (f.DateFrom is { } from) q = q.Where(l => l.FromDate >= from);
            if (f.DateTo is { } to) q = q.Where(l => l.FromDate <= to);
            var rows = await q.OrderBy(l => l.FromDate).Select(l => new { l.Number, Employee = l.Employee!.FullName, LeaveType = l.LeaveType!.Name, l.FromDate, l.ToDate, l.Days, l.Status, l.Reason }).ToListAsync(ct);
            return Data(rows, C("Number", "No"), C("Employee", "Employee"), C("LeaveType", "Type"), D("FromDate", "From"), D("ToDate", "To"), N("Days", "Days"), C("Status", "Status"), C("Reason", "Reason"));
        }, "leave-applications");

        // ================= Manufacturing =================
        yield return new("subcontract-register", "Subcontract (Job Work) Orders", "Manufacturing", async (f, a, ct) =>
        {
            var rows = await _db.Set<SubcontractOrder>().AsNoTracking().Include(o => o.Supplier).Include(o => o.Product).OrderByDescending(o => o.OrderDate)
                .Select(o => new { o.Number, o.OrderDate, JobWorker = o.Supplier!.Name, Product = o.Product!.Name, o.Status, o.PlannedQuantity, o.ReceivedQuantity, o.MaterialCost, o.ServiceCost, Total = o.MaterialCost + o.ServiceCost }).ToListAsync(ct);
            return Data(rows, C("Number", "Order"), D("OrderDate", "Date"), C("JobWorker", "Job worker"), C("Product", "Product"), C("Status", "Status"), N("PlannedQuantity", "Planned"), N("ReceivedQuantity", "Received"), M("MaterialCost", "Material"), M("ServiceCost", "Job work"), M("Total", "Total"));
        }, "subcontract-orders");
    }

    private record StatementRow(string Section, string Particulars, decimal Amount);
    private record LedgerRow(DateTime? Date, string Voucher, string Type, string? Narration, decimal Debit, decimal Credit, decimal Balance);

    private class GstRow
    {
        public string Section { get; set; } = ""; public string Description { get; set; } = "";
        public decimal Taxable { get; set; } public decimal Igst { get; set; } public decimal Cgst { get; set; } public decimal Sgst { get; set; } public decimal Cess { get; set; }
    }

    private static ReportColumn[] AgeingColumns(string party) => new[]
    {
        new ReportColumn("Party", party), new ReportColumn("Current", "Not due", "currency", true), new ReportColumn("D30", "1–30 days", "currency", true), new ReportColumn("D60", "31–60 days", "currency", true),
        new ReportColumn("D90", "61–90 days", "currency", true), new ReportColumn("D90Plus", "> 90 days", "currency", true), new ReportColumn("Total", "Total", "currency", true)
    };

    private static IEnumerable<object> Ageing(IEnumerable<(string party, DateTime due, decimal amount)> items)
    {
        var today = DateTime.UtcNow.Date;
        return items.GroupBy(i => i.party).Select(g =>
        {
            decimal Bucket(int min, int max) => g.Where(i => (today - i.due.Date).TotalDays >= min && (today - i.due.Date).TotalDays <= max).Sum(i => i.amount);
            return new { Party = g.Key, Current = Bucket(int.MinValue, 0), D30 = Bucket(1, 30), D60 = Bucket(31, 60), D90 = Bucket(61, 90), D90Plus = Bucket(91, int.MaxValue), Total = g.Sum(i => i.amount) };
        }).OrderByDescending(x => x.Total);
    }

    private async Task<decimal> OpeningStockIntroducedAsync(DateTime? from, DateTime to, CancellationToken ct)
    {
        var q = _db.Set<StockTransaction>().Where(t => t.TransactionType == StockTransactionType.OPENING_STOCK && t.TransactionDate < to.AddDays(1));
        if (from is { } f) q = q.Where(t => t.TransactionDate >= f);
        return await q.SumAsync(t => (decimal?)(t.Quantity > 0 ? t.TotalCost : -t.TotalCost), ct) ?? 0;
    }

    /// <summary>Periodic-inventory P&amp;L: trading account (sales, purchases, stock movement) then indirect income / expenses.</summary>
    private async Task<List<StatementRow>> ProfitLossRows(FinanceService.Balances b, DateTime from, DateTime to, CancellationToken ct)
    {
        decimal Period(Account x) { var (_, dr, cr) = b.ByAccount[x.Id]; return dr - cr; }
        var leaves = b.Accounts.Where(x => !x.IsGroup).ToList();
        decimal Sys(string code) => leaves.Where(x => x.SystemCode == code).Sum(Period);
        var openingStock = await _finance.StockValueAsync(from.AddDays(-1), ct);
        var closingStock = await _finance.StockValueAsync(to, ct);
        var introduced = await OpeningStockIntroducedAsync(from, to, ct);
        var sales = -Sys("SALES") - Sys("SALES_RETURNS");
        var purchases = Sys("PURCHASES") + Sys("PURCHASE_RETURNS") + Sys("JOB_WORK");
        var cogs = openingStock + introduced + purchases - closingStock;
        var gross = sales - cogs;
        var trading = new HashSet<string> { "SALES", "SALES_RETURNS", "PURCHASES", "PURCHASE_RETURNS", "JOB_WORK" };
        var otherIncome = leaves.Where(x => x.AccountType == "Income" && !trading.Contains(x.SystemCode ?? "")).Select(x => (x.Name, v: -Period(x))).Where(x => x.v != 0).ToList();
        var expenses = leaves.Where(x => x.AccountType == "Expense" && !trading.Contains(x.SystemCode ?? "")).Select(x => (x.Name, v: Period(x))).Where(x => x.v != 0).ToList();
        var rows = new List<StatementRow>
        {
            new("Trading", "Net sales (sales − returns)", sales),
            new("Trading", "Opening stock", openingStock + introduced),
            new("Trading", "Purchases & job work (net of returns)", purchases),
            new("Trading", "Closing stock", closingStock),
            new("Trading", "Cost of goods sold", cogs),
            new("Trading", "GROSS PROFIT", gross)
        };
        rows.AddRange(otherIncome.Select(x => new StatementRow("Other income", x.Name, x.v)));
        rows.AddRange(expenses.Select(x => new StatementRow("Expenses", x.Name, x.v)));
        rows.Add(new StatementRow("Result", "NET PROFIT", gross + otherIncome.Sum(x => x.v) - expenses.Sum(x => x.v)));
        return rows;
    }
}
