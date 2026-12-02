using System.Globalization;
using System.Reflection;
using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

public class ReportFilter
{
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? SupplierId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? EmployeeId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? Status { get; set; }
    public int? Days { get; set; }
    public int? Top { get; set; }
    public Guid? AccountId { get; set; }
}

public class CustomReportConfig
{
    public List<string>? Columns { get; set; }
    public List<CustomFilter>? Filters { get; set; }
    public string? GroupBy { get; set; }
    public string? SortBy { get; set; }
    public bool SortDesc { get; set; }
    public ReportFilter? Parameters { get; set; }
}
public record CustomFilter(string Column, string Op, string? Value);

public record ReportDefinition(string Code, string Title, string Category, Func<ReportFilter, AccessContext, CancellationToken, Task<ReportData>> Run, string? Module = null);

public partial class ReportService
{
    private readonly IAppDbContext _db;
    private readonly PermissionService _permissions;
    private readonly FinanceService _finance;
    private readonly SubcontractService _subcontract;
    private readonly Dictionary<string, ReportDefinition> _reports;

    public ReportService(IAppDbContext db, PermissionService permissions, FinanceService finance, SubcontractService subcontract)
    {
        _db = db;
        _permissions = permissions;
        _finance = finance;
        _subcontract = subcontract;
        _reports = BuildRegistry().Where(r => !ErpOverrides.Contains(r.Code)).Concat(ErpReports()).ToDictionary(r => r.Code, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Reports visible to the caller: every report whose owning module (if any) the user can view.</summary>
    public async Task<IEnumerable<object>> CatalogueAsync(CancellationToken ct)
    {
        var access = await _permissions.DemandAsync("reports", PermissionAction.View, ct);
        return _reports.Values.Where(r => r.Module is null || access.Has(r.Module, PermissionAction.View)).Select(r => new { r.Code, r.Title, r.Category });
    }

    public async Task<ReportData> RunAsync(string code, ReportFilter filter, CancellationToken ct = default)
    {
        var access = await _permissions.DemandAsync("reports", PermissionAction.View, ct);
        if (!_reports.TryGetValue(code, out var def)) throw AppException.NotFound($"Report '{code}'");
        if (def.Module is not null && !access.Has(def.Module, PermissionAction.View)) throw AppException.Forbidden();
        if (access.ScopeFor("reports") == DataScope.Branch && access.BranchId is not null) filter.BranchId = access.BranchId;
        var data = await def.Run(filter, access, ct);
        data.Code = def.Code;
        data.Title = def.Title;
        data.AppliedFilters = await DescribeFiltersAsync(filter, ct);
        foreach (var c in data.Columns.Where(c => c.Total))
            data.Totals[c.Key] = data.Rows.Sum(r => Convert.ToDecimal(r.GetValueOrDefault(c.Key) ?? 0m, CultureInfo.InvariantCulture));
        return data;
    }

    /// <summary>Runs a base report and applies the custom builder configuration (columns, filters, grouping, sorting).</summary>
    public async Task<ReportData> RunCustomAsync(string code, CustomReportConfig config, CancellationToken ct = default)
    {
        await _permissions.DemandAsync("report-builder", PermissionAction.View, ct);
        var data = await RunAsync(code, config.Parameters ?? new ReportFilter(), ct);
        IEnumerable<Dictionary<string, object?>> rows = data.Rows;
        foreach (var f in config.Filters ?? new())
        {
            if (data.Columns.All(c => c.Key != f.Column)) continue;
            rows = rows.Where(r => Matches(r.GetValueOrDefault(f.Column), f.Op, f.Value)).ToList();
        }
        var columns = data.Columns;
        if (!string.IsNullOrWhiteSpace(config.GroupBy) && columns.Any(c => c.Key == config.GroupBy))
        {
            var numeric = columns.Where(c => c.Type is "number" or "currency" && c.Key != config.GroupBy).ToList();
            rows = rows.GroupBy(r => Convert.ToString(r.GetValueOrDefault(config.GroupBy!), CultureInfo.InvariantCulture) ?? "")
                .Select(g =>
                {
                    var d = new Dictionary<string, object?> { [config.GroupBy!] = g.Key, ["count"] = g.Count() };
                    foreach (var n in numeric) d[n.Key] = g.Sum(r => Convert.ToDecimal(r.GetValueOrDefault(n.Key) ?? 0m, CultureInfo.InvariantCulture));
                    return d;
                }).ToList();
            columns = new List<ReportColumn> { columns.First(c => c.Key == config.GroupBy), new("count", "Count", "number", true) }
                .Concat(numeric.Select(n => n with { Total = true })).ToList();
        }
        if (config.Columns is { Count: > 0 })
        {
            var keep = config.Columns.Where(c => columns.Any(x => x.Key == c) || c == "count").ToList();
            if (!string.IsNullOrWhiteSpace(config.GroupBy) && !keep.Contains(config.GroupBy)) keep.Insert(0, config.GroupBy);
            columns = keep.Select(k => columns.FirstOrDefault(c => c.Key == k) ?? new ReportColumn(k, k, "number", true)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(config.SortBy))
            rows = config.SortDesc ? rows.OrderByDescending(r => r.GetValueOrDefault(config.SortBy!) as IComparable) : rows.OrderBy(r => r.GetValueOrDefault(config.SortBy!) as IComparable);
        data.Columns = columns;
        data.Rows = rows.Select(r => columns.ToDictionary(c => c.Key, c => r.GetValueOrDefault(c.Key))).ToList();
        data.Totals = columns.Where(c => c.Total).ToDictionary(c => c.Key, c => (object?)data.Rows.Sum(r => Convert.ToDecimal(r.GetValueOrDefault(c.Key) ?? 0m, CultureInfo.InvariantCulture)));
        return data;
    }

    private static bool Matches(object? value, string op, string? expected)
    {
        var s = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var n);
        decimal.TryParse(expected, NumberStyles.Any, CultureInfo.InvariantCulture, out var e);
        return op switch
        {
            "eq" => s.Equals(expected ?? "", StringComparison.OrdinalIgnoreCase),
            "neq" => !s.Equals(expected ?? "", StringComparison.OrdinalIgnoreCase),
            "contains" => s.Contains(expected ?? "", StringComparison.OrdinalIgnoreCase),
            "gt" => n > e, "gte" => n >= e, "lt" => n < e, "lte" => n <= e,
            "empty" => string.IsNullOrEmpty(s), "notempty" => !string.IsNullOrEmpty(s),
            _ => true
        };
    }

    private async Task<Dictionary<string, string>> DescribeFiltersAsync(ReportFilter f, CancellationToken ct)
    {
        var d = new Dictionary<string, string>();
        if (f.DateFrom is { } a) d["From"] = a.ToString("dd-MMM-yyyy");
        if (f.DateTo is { } b) d["To"] = b.ToString("dd-MMM-yyyy");
        if (f.WarehouseId is { } w) d["Warehouse"] = await _db.Set<Warehouse>().Where(x => x.Id == w).Select(x => x.Name).FirstOrDefaultAsync(ct) ?? "";
        if (f.CategoryId is { } c) d["Category"] = await _db.Set<Category>().Where(x => x.Id == c).Select(x => x.Name).FirstOrDefaultAsync(ct) ?? "";
        if (f.ProductId is { } p) d["Product"] = await _db.Set<Product>().Where(x => x.Id == p).Select(x => x.Name).FirstOrDefaultAsync(ct) ?? "";
        if (f.SupplierId is { } s) d["Supplier"] = await _db.Set<Supplier>().Where(x => x.Id == s).Select(x => x.Name).FirstOrDefaultAsync(ct) ?? "";
        if (f.CustomerId is { } cu) d["Customer"] = await _db.Set<Customer>().Where(x => x.Id == cu).Select(x => x.Name).FirstOrDefaultAsync(ct) ?? "";
        if (f.BranchId is { } br) d["Branch"] = await _db.Set<Branch>().Where(x => x.Id == br).Select(x => x.Name).FirstOrDefaultAsync(ct) ?? "";
        if (!string.IsNullOrEmpty(f.Status)) d["Status"] = f.Status;
        return d;
    }

    // ---------------- helpers ----------------
    private static List<Dictionary<string, object?>> ToRows<T>(IEnumerable<T> items)
    {
        var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        return items.Select(i => props.ToDictionary(p => p.Name, p => p.GetValue(i))).ToList();
    }

    private static ReportData Data<T>(IEnumerable<T> items, params ReportColumn[] cols) => new() { Columns = cols.ToList(), Rows = ToRows(items) };
    private static ReportColumn C(string key, string label, string type = "string", bool total = false) => new(key, label, type, total);
    private static ReportColumn N(string key, string label, bool total = true) => new(key, label, "number", total);
    private static ReportColumn M(string key, string label, bool total = true) => new(key, label, "currency", total);
    private static ReportColumn D(string key, string label) => new(key, label, "date");

    private IQueryable<StockBalance> Balances(ReportFilter f, AccessContext a)
    {
        var q = _db.Set<StockBalance>().AsNoTracking().Include(b => b.Product).ThenInclude(p => p!.Category).Include(b => b.Warehouse).AsQueryable();
        if (f.WarehouseId is { } w) q = q.Where(b => b.WarehouseId == w);
        if (f.ProductId is { } p) q = q.Where(b => b.ProductId == p);
        if (f.CategoryId is { } c) q = q.Where(b => b.Product!.CategoryId == c);
        if (f.BranchId is { } br) q = q.Where(b => b.Warehouse!.BranchId == br);
        if (PermissionService.AllowedWarehouses(a) is { } allowed) q = q.Where(b => allowed.Contains(b.WarehouseId));
        return q;
    }

    private IQueryable<StockTransaction> Txns(ReportFilter f, AccessContext a)
    {
        var q = _db.Set<StockTransaction>().AsNoTracking().Include(t => t.Product).Include(t => t.Warehouse).AsQueryable();
        if (f.DateFrom is { } from) q = q.Where(t => t.TransactionDate >= from);
        if (f.DateTo is { } to) q = q.Where(t => t.TransactionDate < to.AddDays(1));
        if (f.WarehouseId is { } w) q = q.Where(t => t.WarehouseId == w);
        if (f.ProductId is { } p) q = q.Where(t => t.ProductId == p);
        if (f.CategoryId is { } c) q = q.Where(t => t.Product!.CategoryId == c);
        if (f.BranchId is { } br) q = q.Where(t => t.Warehouse!.BranchId == br);
        if (PermissionService.AllowedWarehouses(a) is { } allowed) q = q.Where(t => allowed.Contains(t.WarehouseId));
        return q;
    }

    private IQueryable<T> Docs<T>(ReportFilter f) where T : DocumentBase
    {
        var q = _db.Set<T>().AsNoTracking().Where(d => d.Status != DocumentStatus.Cancelled && d.Status != DocumentStatus.Draft);
        if (f.DateFrom is { } from) q = q.Where(d => d.DocumentDate >= from);
        if (f.DateTo is { } to) q = q.Where(d => d.DocumentDate < to.AddDays(1));
        if (f.WarehouseId is { } w) q = q.Where(d => d.WarehouseId == w);
        if (f.BranchId is { } br) q = q.Where(d => d.BranchId == br);
        if (!string.IsNullOrEmpty(f.Status) && Enum.TryParse<DocumentStatus>(f.Status, true, out var st)) q = q.Where(d => d.Status == st);
        return q;
    }

    private async Task<ReportData> TxnReport(ReportFilter f, AccessContext a, CancellationToken ct, params StockTransactionType[] types)
    {
        var q = Txns(f, a);
        if (types.Length > 0) q = q.Where(t => types.Contains(t.TransactionType));
        var rows = await q.OrderBy(t => t.TransactionDate).Take(20000).ToListAsync(ct);
        return Data(rows.Select(t => new
        {
            Date = t.TransactionDate, Type = t.TransactionType.ToString(), Reference = t.ReferenceNumber, Product = t.Product!.Name, Code = t.Product.Code,
            Warehouse = t.Warehouse!.Name, t.BatchNo, In = t.Quantity > 0 ? t.Quantity : 0, Out = t.Quantity < 0 ? -t.Quantity : 0, t.UnitCost, Value = t.TotalCost, Balance = t.BalanceAfter, t.Reason
        }), D("Date", "Date"), C("Type", "Type"), C("Reference", "Reference"), C("Product", "Product"), C("Code", "Code"), C("Warehouse", "Warehouse"), C("BatchNo", "Batch"),
            N("In", "In Qty"), N("Out", "Out Qty"), M("UnitCost", "Unit Cost", false), M("Value", "Value"), N("Balance", "Balance", false), C("Reason", "Reason"));
    }

    private async Task<ReportData> DocLineReport<TDoc, TLine>(ReportFilter f, Func<TDoc, string?> party, CancellationToken ct, Func<IQueryable<TDoc>, IQueryable<TDoc>>? extra = null)
        where TDoc : DocumentBase<TLine> where TLine : DocumentLine
    {
        var q = Docs<TDoc>(f).Include(d => d.Items).ThenInclude(i => i.Product).AsQueryable();
        if (typeof(TDoc).GetProperty("Supplier") is not null) q = q.Include("Supplier");
        if (typeof(TDoc).GetProperty("Customer") is not null) q = q.Include("Customer");
        if (f.SupplierId is { } s && typeof(TDoc).GetProperty("SupplierId") is not null) q = q.Where(d => EF.Property<Guid?>(d, "SupplierId") == s);
        if (f.CustomerId is { } c && typeof(TDoc).GetProperty("CustomerId") is not null) q = q.Where(d => EF.Property<Guid?>(d, "CustomerId") == c);
        if (extra is not null) q = extra(q);
        var docs = await q.OrderBy(d => d.DocumentDate).Take(10000).ToListAsync(ct);
        var rows = docs.SelectMany(d => d.Items.Where(i => f.ProductId == null || i.ProductId == f.ProductId).Select(i => new
        {
            Date = d.DocumentDate, d.Number, Party = party(d), Product = i.Product?.Name, Hsn = i.Product?.HsnCode, i.Quantity, i.Rate, Discount = i.DiscountAmount,
            Taxable = i.Quantity * i.Rate - i.DiscountAmount, TaxPercent = i.TaxPercent, Tax = i.TaxAmount, Amount = i.Amount, Status = d.Status.ToString()
        }));
        return Data(rows, D("Date", "Date"), C("Number", "Doc No"), C("Party", "Party"), C("Product", "Product"), C("Hsn", "HSN"), N("Quantity", "Qty"), M("Rate", "Rate", false),
            M("Discount", "Discount"), M("Taxable", "Taxable"), N("TaxPercent", "GST %", false), M("Tax", "Tax"), M("Amount", "Amount"), C("Status", "Status"));
    }

    private static string? SupplierName(object d) => (d.GetType().GetProperty("Supplier")?.GetValue(d) as Supplier)?.Name;
    private static string? CustomerName(object d) => (d.GetType().GetProperty("Customer")?.GetValue(d) as Customer)?.Name;

    private async Task<ReportData> MovementSummary(ReportFilter f, AccessContext a, CancellationToken ct, int top, bool fast)
    {
        var from = f.DateFrom ?? DateTime.UtcNow.AddDays(-(f.Days ?? 90));
        var q = Txns(new ReportFilter { DateFrom = from, DateTo = f.DateTo, WarehouseId = f.WarehouseId, CategoryId = f.CategoryId, BranchId = f.BranchId }, a)
            .Where(t => t.Quantity < 0 && (t.TransactionType == StockTransactionType.SALES || t.TransactionType == StockTransactionType.OUT || t.TransactionType == StockTransactionType.PRODUCTION_CONSUMPTION));
        var grouped = await q.GroupBy(t => new { t.ProductId, t.Product!.Name, t.Product.Code }).Select(g => new { g.Key.Name, g.Key.Code, Quantity = -g.Sum(x => x.Quantity), Value = g.Sum(x => x.TotalCost), Movements = g.Count() }).ToListAsync(ct);
        var ordered = fast ? grouped.OrderByDescending(x => x.Quantity) : grouped.OrderBy(x => x.Quantity);
        return Data(ordered.Take(top), C("Name", "Product"), C("Code", "Code"), N("Quantity", "Qty Moved"), M("Value", "Cost Value"), N("Movements", "Transactions"));
    }

    private IEnumerable<ReportDefinition> BuildRegistry()
    {
        // ================= Inventory =================
        yield return new("current-stock", "Current Stock", "Inventory", async (f, a, ct) =>
        {
            var rows = await Balances(f, a).GroupBy(b => new { b.ProductId, b.Product!.Name, b.Product.Code, Category = b.Product.Category!.Name, b.Product.ReorderLevel })
                .Select(g => new { Product = g.Key.Name, g.Key.Code, g.Key.Category, Quantity = g.Sum(x => x.Quantity), Reserved = g.Sum(x => x.ReservedQuantity), Available = g.Sum(x => x.Quantity - x.ReservedQuantity), Value = g.Sum(x => x.TotalValue), g.Key.ReorderLevel })
                .OrderBy(x => x.Product).ToListAsync(ct);
            return Data(rows, C("Product", "Product"), C("Code", "Code"), C("Category", "Category"), N("Quantity", "On Hand"), N("Reserved", "Reserved"), N("Available", "Available"), M("Value", "Stock Value"), N("ReorderLevel", "Reorder Level", false));
        });
        yield return new("warehouse-stock", "Warehouse-wise Stock", "Inventory", async (f, a, ct) =>
        {
            var rows = await Balances(f, a).OrderBy(b => b.Warehouse!.Name).ThenBy(b => b.Product!.Name)
                .Select(b => new { Warehouse = b.Warehouse!.Name, Product = b.Product!.Name, b.Product.Code, b.Quantity, Reserved = b.ReservedQuantity, AvgCost = b.AverageCost, Value = b.TotalValue, LastMovement = b.LastMovementAt }).ToListAsync(ct);
            return Data(rows, C("Warehouse", "Warehouse"), C("Product", "Product"), C("Code", "Code"), N("Quantity", "Qty"), N("Reserved", "Reserved"), M("AvgCost", "Avg Cost", false), M("Value", "Value"), D("LastMovement", "Last Movement"));
        });
        yield return new("stock-valuation", "Stock Valuation", "Inventory", async (f, a, ct) =>
        {
            var method = await _db.Set<OrganisationSettings>().Select(s => s.ValuationMethod).FirstAsync(ct);
            var rows = await Balances(f, a).Where(b => b.Quantity != 0).GroupBy(b => new { Category = b.Product!.Category!.Name, b.Product.Name, b.Product.Code, b.Product.SellingPrice })
                .Select(g => new { g.Key.Category, Product = g.Key.Name, g.Key.Code, Quantity = g.Sum(x => x.Quantity), CostValue = g.Sum(x => x.TotalValue), SalesValue = g.Sum(x => x.Quantity) * g.Key.SellingPrice }).OrderBy(x => x.Category).ToListAsync(ct);
            var data = Data(rows.Select(r => new { r.Category, r.Product, r.Code, r.Quantity, AvgCost = r.Quantity == 0 ? 0 : Math.Round(r.CostValue / r.Quantity, 2), r.CostValue, r.SalesValue, Margin = r.SalesValue - r.CostValue }),
                C("Category", "Category"), C("Product", "Product"), C("Code", "Code"), N("Quantity", "Qty"), M("AvgCost", "Unit Cost", false), M("CostValue", $"Cost Value ({method})"), M("SalesValue", "Sales Value"), M("Margin", "Potential Margin"));
            return data;
        });
        yield return new("stock-movement", "Stock Movement Summary", "Inventory", async (f, a, ct) =>
        {
            var from = f.DateFrom ?? DateTime.UtcNow.Date.AddDays(-30);
            var to = (f.DateTo ?? DateTime.UtcNow.Date).AddDays(1);
            var all = await Txns(new ReportFilter { WarehouseId = f.WarehouseId, ProductId = f.ProductId, CategoryId = f.CategoryId, BranchId = f.BranchId, DateTo = to.AddDays(-1) }, a)
                .GroupBy(t => new { t.ProductId, t.Product!.Name, t.Product.Code })
                .Select(g => new
                {
                    Product = g.Key.Name, g.Key.Code,
                    Opening = g.Where(t => t.TransactionDate < from).Sum(t => t.Quantity),
                    In = g.Where(t => t.TransactionDate >= from && t.Quantity > 0).Sum(t => t.Quantity),
                    Out = -g.Where(t => t.TransactionDate >= from && t.Quantity < 0).Sum(t => t.Quantity),
                    Closing = g.Sum(t => t.Quantity)
                }).OrderBy(x => x.Product).ToListAsync(ct);
            return Data(all, C("Product", "Product"), C("Code", "Code"), N("Opening", "Opening"), N("In", "Inward"), N("Out", "Outward"), N("Closing", "Closing"));
        });
        yield return new("stock-ledger", "Stock Ledger", "Inventory", (f, a, ct) => TxnReport(f, a, ct));
        yield return new("stock-inward", "Stock Inward Register", "Inventory", (f, a, ct) => TxnReport(f, a, ct, StockTransactionType.IN, StockTransactionType.PURCHASE, StockTransactionType.OPENING_STOCK, StockTransactionType.SALES_RETURN, StockTransactionType.PRODUCTION_OUTPUT));
        yield return new("stock-outward", "Stock Outward Register", "Inventory", (f, a, ct) => TxnReport(f, a, ct, StockTransactionType.OUT, StockTransactionType.SALES, StockTransactionType.PURCHASE_RETURN, StockTransactionType.PRODUCTION_CONSUMPTION));
        yield return new("stock-adjustment", "Stock Adjustment Register", "Inventory", (f, a, ct) => TxnReport(f, a, ct, StockTransactionType.ADJUSTMENT, StockTransactionType.DAMAGE, StockTransactionType.EXPIRY, StockTransactionType.LOST));
        yield return new("stock-transfer", "Stock Transfer Register", "Inventory", (f, a, ct) => TxnReport(f, a, ct, StockTransactionType.TRANSFER_IN, StockTransactionType.TRANSFER_OUT));
        yield return new("low-stock", "Low Stock", "Inventory", async (f, a, ct) =>
        {
            var rows = await Balances(f, a).GroupBy(b => new { b.ProductId, b.Product!.Name, b.Product.Code, b.Product.ReorderLevel, b.Product.MinimumStock, b.Product.ReorderQuantity })
                .Select(g => new { Product = g.Key.Name, g.Key.Code, Quantity = g.Sum(x => x.Quantity), g.Key.MinimumStock, g.Key.ReorderLevel, g.Key.ReorderQuantity })
                .Where(x => x.Quantity > 0 && (x.Quantity <= x.ReorderLevel || x.Quantity <= x.MinimumStock)).ToListAsync(ct);
            return Data(rows.Select(r => new { r.Product, r.Code, r.Quantity, r.MinimumStock, r.ReorderLevel, Suggested = Math.Max(r.ReorderQuantity, r.ReorderLevel - r.Quantity) }),
                C("Product", "Product"), C("Code", "Code"), N("Quantity", "On Hand"), N("MinimumStock", "Minimum", false), N("ReorderLevel", "Reorder Level", false), N("Suggested", "Suggested Order"));
        });
        yield return new("out-of-stock", "Out of Stock", "Inventory", async (f, a, ct) =>
        {
            var stocked = Balances(f, a).GroupBy(b => b.ProductId).Select(g => new { g.Key, Qty = g.Sum(x => x.Quantity) });
            var products = _db.Set<Product>().AsNoTracking().Where(p => p.ProductType != ProductType.Service && p.ProductType != ProductType.NonStock && p.IsActive);
            if (f.CategoryId is { } c) products = products.Where(p => p.CategoryId == c);
            var rows = await products.Select(p => new { Product = p.Name, p.Code, Category = p.Category!.Name, Quantity = stocked.Where(s => s.Key == p.Id).Select(s => s.Qty).FirstOrDefault(), p.ReorderLevel })
                .Where(x => x.Quantity <= 0).OrderBy(x => x.Product).ToListAsync(ct);
            return Data(rows, C("Product", "Product"), C("Code", "Code"), C("Category", "Category"), N("Quantity", "On Hand", false), N("ReorderLevel", "Reorder Level", false));
        });
        yield return new("dead-stock", "Dead Stock (no movement)", "Inventory", async (f, a, ct) =>
        {
            var cutoff = DateTime.UtcNow.AddDays(-(f.Days ?? 90));
            var rows = await Balances(f, a).Where(b => b.Quantity > 0 && (b.LastMovementAt == null || b.LastMovementAt < cutoff))
                .Select(b => new { Product = b.Product!.Name, b.Product.Code, Warehouse = b.Warehouse!.Name, b.Quantity, Value = b.TotalValue, LastMovement = b.LastMovementAt }).OrderBy(x => x.LastMovement).ToListAsync(ct);
            return Data(rows, C("Product", "Product"), C("Code", "Code"), C("Warehouse", "Warehouse"), N("Quantity", "Qty"), M("Value", "Value"), D("LastMovement", "Last Movement"));
        });
        yield return new("fast-moving", "Fast Moving Products", "Inventory", (f, a, ct) => MovementSummary(f, a, ct, f.Top ?? 20, true));
        yield return new("slow-moving", "Slow Moving Products", "Inventory", (f, a, ct) => MovementSummary(f, a, ct, f.Top ?? 20, false));
        yield return new("batch", "Batch Report", "Inventory", async (f, a, ct) =>
        {
            var q = _db.Set<StockBatch>().AsNoTracking().Include(b => b.Product).Include(b => b.Warehouse).Where(b => b.QuantityAvailable > 0);
            if (f.WarehouseId is { } w) q = q.Where(b => b.WarehouseId == w);
            if (f.ProductId is { } p) q = q.Where(b => b.ProductId == p);
            var rows = await q.OrderBy(b => b.Product!.Name).ThenBy(b => b.ReceivedAt).Select(b => new { Product = b.Product!.Name, b.BatchNo, Warehouse = b.Warehouse!.Name, Mfg = b.ManufacturingDate, Expiry = b.ExpiryDate, Received = b.QuantityReceived, Available = b.QuantityAvailable, b.UnitCost, Recalled = b.IsRecalled }).ToListAsync(ct);
            return Data(rows, C("Product", "Product"), C("BatchNo", "Batch"), C("Warehouse", "Warehouse"), D("Mfg", "Mfg Date"), D("Expiry", "Expiry"), N("Received", "Received"), N("Available", "Available"), M("UnitCost", "Unit Cost", false), C("Recalled", "Recalled"));
        });
        yield return new("expiry", "Expiry Report", "Inventory", async (f, a, ct) =>
        {
            var until = DateTime.UtcNow.AddDays(f.Days ?? 60);
            var q = _db.Set<StockBatch>().AsNoTracking().Include(b => b.Product).Include(b => b.Warehouse).Where(b => b.QuantityAvailable > 0 && b.ExpiryDate != null && b.ExpiryDate <= until);
            if (f.WarehouseId is { } w) q = q.Where(b => b.WarehouseId == w);
            var rows = await q.OrderBy(b => b.ExpiryDate).ToListAsync(ct);
            return Data(rows.Select(b => new { Product = b.Product!.Name, b.BatchNo, Warehouse = b.Warehouse!.Name, Expiry = b.ExpiryDate, DaysLeft = (int)(b.ExpiryDate!.Value - DateTime.UtcNow).TotalDays, Quantity = b.QuantityAvailable, Value = b.QuantityAvailable * b.UnitCost }),
                C("Product", "Product"), C("BatchNo", "Batch"), C("Warehouse", "Warehouse"), D("Expiry", "Expiry"), N("DaysLeft", "Days Left", false), N("Quantity", "Qty"), M("Value", "Value"));
        });
        yield return new("serial-numbers", "Serial Number Report", "Inventory", async (f, a, ct) =>
        {
            var q = _db.Set<ProductSerialNumber>().AsNoTracking().Include(s => s.Product).AsQueryable();
            if (f.ProductId is { } p) q = q.Where(s => s.ProductId == p);
            if (f.WarehouseId is { } w) q = q.Where(s => s.WarehouseId == w);
            if (!string.IsNullOrEmpty(f.Status) && Enum.TryParse<SerialStatus>(f.Status, true, out var st)) q = q.Where(s => s.Status == st);
            var rows = await q.OrderBy(s => s.Product!.Name).ThenBy(s => s.SerialNo).Select(s => new { Product = s.Product!.Name, s.SerialNo, s.Imei, Status = s.Status.ToString(), s.BatchNo, Warranty = s.WarrantyExpiry }).ToListAsync(ct);
            return Data(rows, C("Product", "Product"), C("SerialNo", "Serial No"), C("Imei", "IMEI"), C("Status", "Status"), C("BatchNo", "Batch"), D("Warranty", "Warranty Until"));
        });
        yield return new("audit-variance", "Stock Audit Variance", "Inventory", async (f, a, ct) =>
        {
            var docs = await Docs<StockAudit>(f).Include(d => d.Items).ThenInclude(i => i.Product).ToListAsync(ct);
            return Data(docs.SelectMany(d => d.Items.Select(i => new { Date = d.DocumentDate, d.Number, Product = i.Product!.Name, System = i.SystemQuantity ?? 0, Counted = i.Quantity, Variance = i.Quantity - (i.SystemQuantity ?? 0), VarianceValue = (i.Quantity - (i.SystemQuantity ?? 0)) * i.UnitCost, Status = d.Status.ToString() })),
                D("Date", "Date"), C("Number", "Audit No"), C("Product", "Product"), N("System", "System Qty", false), N("Counted", "Counted", false), N("Variance", "Variance"), M("VarianceValue", "Variance Value"), C("Status", "Status"));
        });

        // ================= Purchase =================
        yield return new("purchase-summary", "Purchase Summary", "Purchase", async (f, a, ct) =>
        {
            var q = Docs<PurchaseInvoice>(f).Include(d => d.Supplier).AsQueryable();
            if (f.SupplierId is { } s) q = q.Where(d => d.SupplierId == s);
            var rows = await q.OrderBy(d => d.DocumentDate).Select(d => new { Date = d.DocumentDate, d.Number, Supplier = d.Supplier!.Name, d.SupplierInvoiceNo, Taxable = d.SubTotal - d.DiscountTotal, Tax = d.TaxTotal, Total = d.GrandTotal, Paid = d.PaidAmount, Balance = d.GrandTotal - d.PaidAmount }).ToListAsync(ct);
            return Data(rows, D("Date", "Date"), C("Number", "Invoice"), C("Supplier", "Supplier"), C("SupplierInvoiceNo", "Supplier Inv"), M("Taxable", "Taxable"), M("Tax", "Tax"), M("Total", "Total"), M("Paid", "Paid"), M("Balance", "Balance"));
        });
        yield return new("purchase-details", "Purchase Details", "Purchase", (f, a, ct) => DocLineReport<PurchaseInvoice, PurchaseInvoiceItem>(f, d => d.Supplier?.Name, ct));
        yield return new("supplier-wise-purchase", "Supplier-wise Purchase", "Purchase", async (f, a, ct) =>
        {
            var rows = await Docs<PurchaseInvoice>(f).GroupBy(d => d.Supplier!.Name).Select(g => new { Supplier = g.Key, Invoices = g.Count(), Taxable = g.Sum(x => x.SubTotal - x.DiscountTotal), Tax = g.Sum(x => x.TaxTotal), Total = g.Sum(x => x.GrandTotal) }).OrderByDescending(x => x.Total).ToListAsync(ct);
            return Data(rows, C("Supplier", "Supplier"), N("Invoices", "Invoices"), M("Taxable", "Taxable"), M("Tax", "Tax"), M("Total", "Total"));
        });
        yield return new("product-wise-purchase", "Product-wise Purchase", "Purchase", async (f, a, ct) =>
        {
            var docs = await Docs<GoodsReceipt>(f).Include(d => d.Items).ThenInclude(i => i.Product).ToListAsync(ct);
            return Data(docs.SelectMany(d => d.Items).GroupBy(i => i.Product!.Name).Select(g => new { Product = g.Key, Quantity = g.Sum(i => i.Quantity), Value = g.Sum(i => i.Quantity * i.Rate - i.DiscountAmount), AvgRate = g.Sum(i => i.Quantity) == 0 ? 0 : Math.Round(g.Sum(i => i.Quantity * i.Rate) / g.Sum(i => i.Quantity), 2) }).OrderByDescending(x => x.Value),
                C("Product", "Product"), N("Quantity", "Qty Received"), M("Value", "Value"), M("AvgRate", "Avg Rate", false));
        });
        yield return new("pending-purchase-orders", "Pending Purchase Orders", "Purchase", async (f, a, ct) =>
        {
            var docs = await _db.Set<PurchaseOrder>().AsNoTracking().Include(d => d.Supplier).Include(d => d.Items).ThenInclude(i => i.Product)
                .Where(d => d.Status == DocumentStatus.Posted || d.Status == DocumentStatus.PartiallyProcessed || d.Status == DocumentStatus.Approved || d.Status == DocumentStatus.PendingApproval).ToListAsync(ct);
            return Data(docs.SelectMany(d => d.Items.Where(i => i.Quantity > i.ProcessedQuantity).Select(i => new { Date = d.DocumentDate, d.Number, Supplier = d.Supplier?.Name, Status = d.Status.ToString(), Expected = d.ExpectedDate, Product = i.Product!.Name, Ordered = i.Quantity, Received = i.ProcessedQuantity, Pending = i.Quantity - i.ProcessedQuantity, PendingValue = (i.Quantity - i.ProcessedQuantity) * i.Rate })),
                D("Date", "Date"), C("Number", "PO"), C("Supplier", "Supplier"), C("Status", "Status"), D("Expected", "Expected"), C("Product", "Product"), N("Ordered", "Ordered"), N("Received", "Received"), N("Pending", "Pending"), M("PendingValue", "Pending Value"));
        });
        yield return new("grn", "GRN Register", "Purchase", (f, a, ct) => DocLineReport<GoodsReceipt, GoodsReceiptItem>(f, d => d.Supplier?.Name, ct));
        yield return new("purchase-returns", "Purchase Returns", "Purchase", (f, a, ct) => DocLineReport<PurchaseReturn, PurchaseReturnItem>(f, d => d.Supplier?.Name, ct));
        yield return new("purchase-tax", "Purchase Tax (GST) Report", "Purchase", async (f, a, ct) =>
        {
            var docs = await Docs<PurchaseInvoice>(f).Include(d => d.Items).Include(d => d.Supplier).ToListAsync(ct);
            return Data(docs.SelectMany(d => d.Items.Select(i => new { d, i })).GroupBy(x => x.i.TaxPercent).Select(g => new { Rate = g.Key, Taxable = g.Sum(x => x.i.Quantity * x.i.Rate - x.i.DiscountAmount), Cgst = g.Sum(x => x.i.TaxAmount) / 2, Sgst = g.Sum(x => x.i.TaxAmount) / 2, TotalTax = g.Sum(x => x.i.TaxAmount) }).OrderBy(x => x.Rate),
                N("Rate", "GST %", false), M("Taxable", "Taxable Value"), M("Cgst", "CGST"), M("Sgst", "SGST"), M("TotalTax", "Total Tax"));
        });
        yield return new("supplier-outstanding", "Supplier Outstanding", "Purchase", async (f, a, ct) =>
        {
            var rows = await _db.Set<Supplier>().AsNoTracking().Select(s => new
            {
                Supplier = s.Name, s.Code, Opening = s.OpeningBalance,
                Invoiced = _db.Set<PurchaseInvoice>().Where(i => i.SupplierId == s.Id && i.Status != DocumentStatus.Cancelled && i.Status != DocumentStatus.Draft).Sum(i => (decimal?)i.GrandTotal) ?? 0,
                Returns = _db.Set<PurchaseReturn>().Where(i => i.SupplierId == s.Id && i.Status == DocumentStatus.Posted).Sum(i => (decimal?)i.GrandTotal) ?? 0,
                Paid = _db.Set<SupplierPayment>().Where(p => p.SupplierId == s.Id && !p.IsCancelled).Sum(p => (decimal?)p.Amount) ?? 0
            }).ToListAsync(ct);
            return Data(rows.Select(r => new { r.Supplier, r.Code, r.Opening, r.Invoiced, r.Returns, r.Paid, Outstanding = r.Opening + r.Invoiced - r.Returns - r.Paid }).Where(r => r.Outstanding != 0 || r.Invoiced != 0).OrderByDescending(r => r.Outstanding),
                C("Supplier", "Supplier"), C("Code", "Code"), M("Opening", "Opening"), M("Invoiced", "Invoiced"), M("Returns", "Returns"), M("Paid", "Paid"), M("Outstanding", "Outstanding"));
        });

        // ================= Sales =================
        yield return new("sales-summary", "Sales Summary", "Sales", async (f, a, ct) =>
        {
            var q = Docs<SalesInvoice>(f).Include(d => d.Customer).AsQueryable();
            if (f.CustomerId is { } c) q = q.Where(d => d.CustomerId == c);
            var rows = await q.OrderBy(d => d.DocumentDate).Select(d => new { Date = d.DocumentDate, d.Number, Customer = d.Customer!.Name, Channel = d.Channel.ToString(), Taxable = d.SubTotal - d.DiscountTotal, Tax = d.TaxTotal, Total = d.GrandTotal, Received = d.PaidAmount, Balance = d.GrandTotal - d.PaidAmount }).ToListAsync(ct);
            return Data(rows, D("Date", "Date"), C("Number", "Invoice"), C("Customer", "Customer"), C("Channel", "Channel"), M("Taxable", "Taxable"), M("Tax", "Tax"), M("Total", "Total"), M("Received", "Received"), M("Balance", "Balance"));
        });
        yield return new("sales-details", "Sales Details", "Sales", (f, a, ct) => DocLineReport<SalesInvoice, SalesInvoiceItem>(f, d => d.Customer?.Name, ct));
        yield return new("product-wise-sales", "Product-wise Sales", "Sales", async (f, a, ct) =>
        {
            var docs = await Docs<SalesInvoice>(f).Include(d => d.Items).ThenInclude(i => i.Product).ToListAsync(ct);
            var costs = await Txns(f, a).Where(t => t.TransactionType == StockTransactionType.SALES && t.ReferenceType == "sales-invoices").GroupBy(t => t.ProductId).Select(g => new { g.Key, Cost = g.Sum(x => x.TotalCost) - g.Where(x => x.IsReversed).Sum(x => x.TotalCost) }).ToDictionaryAsync(x => x.Key, x => x.Cost, ct);
            return Data(docs.SelectMany(d => d.Items).GroupBy(i => new { i.ProductId, i.Product!.Name }).Select(g =>
            {
                var revenue = g.Sum(i => i.Quantity * i.Rate - i.DiscountAmount);
                var cost = costs.GetValueOrDefault(g.Key.ProductId);
                return new { Product = g.Key.Name, Quantity = g.Sum(i => i.Quantity), Revenue = revenue, Cost = cost, Profit = revenue - cost, MarginPercent = revenue == 0 ? 0 : Math.Round((revenue - cost) / revenue * 100, 2) };
            }).OrderByDescending(x => x.Revenue), C("Product", "Product"), N("Quantity", "Qty Sold"), M("Revenue", "Revenue"), M("Cost", "COGS"), M("Profit", "Gross Profit"), N("MarginPercent", "Margin %", false));
        });
        yield return new("customer-wise-sales", "Customer-wise Sales", "Sales", async (f, a, ct) =>
        {
            var rows = await Docs<SalesInvoice>(f).GroupBy(d => d.Customer!.Name).Select(g => new { Customer = g.Key, Invoices = g.Count(), Taxable = g.Sum(x => x.SubTotal - x.DiscountTotal), Tax = g.Sum(x => x.TaxTotal), Total = g.Sum(x => x.GrandTotal) }).OrderByDescending(x => x.Total).ToListAsync(ct);
            return Data(rows, C("Customer", "Customer"), N("Invoices", "Invoices"), M("Taxable", "Taxable"), M("Tax", "Tax"), M("Total", "Total"));
        });
        yield return new("sales-returns", "Sales Returns / Credit Notes", "Sales", (f, a, ct) => DocLineReport<SalesReturn, SalesReturnItem>(f, d => d.Customer?.Name, ct));
        yield return new("sales-tax", "Sales Tax (GST) Report", "Sales", async (f, a, ct) =>
        {
            var docs = await Docs<SalesInvoice>(f).Include(d => d.Items).ToListAsync(ct);
            return Data(docs.SelectMany(d => d.Items).GroupBy(i => i.TaxPercent).Select(g => new { Rate = g.Key, Taxable = g.Sum(i => i.Quantity * i.Rate - i.DiscountAmount), Cgst = g.Sum(i => i.TaxAmount) / 2, Sgst = g.Sum(i => i.TaxAmount) / 2, TotalTax = g.Sum(i => i.TaxAmount) }).OrderBy(x => x.Rate),
                N("Rate", "GST %", false), M("Taxable", "Taxable Value"), M("Cgst", "CGST"), M("Sgst", "SGST"), M("TotalTax", "Total Tax"));
        });
        yield return new("daily-sales", "Daily Sales", "Sales", async (f, a, ct) =>
        {
            var docs = await Docs<SalesInvoice>(f).Select(d => new { d.DocumentDate, d.GrandTotal, d.TaxTotal }).ToListAsync(ct);
            return Data(docs.GroupBy(d => d.DocumentDate.Date).OrderBy(g => g.Key).Select(g => new { Date = g.Key, Invoices = g.Count(), Tax = g.Sum(x => x.TaxTotal), Total = g.Sum(x => x.GrandTotal) }), D("Date", "Date"), N("Invoices", "Invoices"), M("Tax", "Tax"), M("Total", "Sales"));
        });
        yield return new("monthly-sales", "Monthly Sales", "Sales", async (f, a, ct) =>
        {
            var docs = await Docs<SalesInvoice>(f).Select(d => new { d.DocumentDate, d.GrandTotal, d.TaxTotal }).ToListAsync(ct);
            return Data(docs.GroupBy(d => d.DocumentDate.ToString("yyyy-MM")).OrderBy(g => g.Key).Select(g => new { Month = g.Key, Invoices = g.Count(), Tax = g.Sum(x => x.TaxTotal), Total = g.Sum(x => x.GrandTotal) }), C("Month", "Month"), N("Invoices", "Invoices"), M("Tax", "Tax"), M("Total", "Sales"));
        });
        yield return new("customer-outstanding", "Outstanding Customer Payments", "Sales", async (f, a, ct) =>
        {
            var rows = await _db.Set<SalesInvoice>().AsNoTracking().Include(d => d.Customer).Where(d => (d.Status == DocumentStatus.Posted || d.Status == DocumentStatus.Completed) && d.GrandTotal > d.PaidAmount)
                .OrderBy(d => d.DueDate).Select(d => new { Customer = d.Customer!.Name, d.Number, Date = d.DocumentDate, Due = d.DueDate, Total = d.GrandTotal, Received = d.PaidAmount, Balance = d.GrandTotal - d.PaidAmount }).ToListAsync(ct);
            return Data(rows.Select(r => new { r.Customer, r.Number, r.Date, r.Due, OverdueDays = r.Due is null ? 0 : Math.Max(0, (int)(DateTime.UtcNow - r.Due.Value).TotalDays), r.Total, r.Received, r.Balance }),
                C("Customer", "Customer"), C("Number", "Invoice"), D("Date", "Date"), D("Due", "Due"), N("OverdueDays", "Overdue Days", false), M("Total", "Total"), M("Received", "Received"), M("Balance", "Balance"));
        });

        // ================= Assets =================
        yield return new("asset-register", "Asset Register", "Assets", async (f, a, ct) =>
        {
            var q = _db.Set<Asset>().AsNoTracking().Include(x => x.Category).Include(x => x.AssignedEmployee).AsQueryable();
            if (f.BranchId is { } br) q = q.Where(x => x.BranchId == br);
            if (f.DepartmentId is { } dep) q = q.Where(x => x.DepartmentId == dep);
            if (!string.IsNullOrEmpty(f.Status) && Enum.TryParse<AssetStatus>(f.Status, true, out var st)) q = q.Where(x => x.Status == st);
            var rows = await q.OrderBy(x => x.AssetCode).Select(x => new { x.AssetCode, x.Name, Category = x.Category!.Name, x.SerialNumber, x.Make, x.Model, Purchased = x.PurchaseDate, Cost = x.PurchaseCost, BookValue = x.CurrentValue, Status = x.Status.ToString(), AssignedTo = x.AssignedEmployee!.FullName, x.Location }).ToListAsync(ct);
            return Data(rows, C("AssetCode", "Code"), C("Name", "Asset"), C("Category", "Category"), C("SerialNumber", "Serial"), C("Make", "Make"), C("Model", "Model"), D("Purchased", "Purchased"), M("Cost", "Cost"), M("BookValue", "Book Value"), C("Status", "Status"), C("AssignedTo", "Assigned To"), C("Location", "Location"));
        });
        yield return new("employee-assets", "Employee-wise Assets", "Assets", async (f, a, ct) =>
        {
            var q = _db.Set<Asset>().AsNoTracking().Include(x => x.AssignedEmployee).Include(x => x.Category).Where(x => x.AssignedEmployeeId != null);
            if (f.EmployeeId is { } e) q = q.Where(x => x.AssignedEmployeeId == e);
            var rows = await q.OrderBy(x => x.AssignedEmployee!.FullName).Select(x => new { Employee = x.AssignedEmployee!.FullName, x.AssignedEmployee.EmployeeCode, x.AssetCode, Asset = x.Name, Category = x.Category!.Name, x.SerialNumber, Value = x.CurrentValue }).ToListAsync(ct);
            return Data(rows, C("Employee", "Employee"), C("EmployeeCode", "Emp Code"), C("AssetCode", "Asset Code"), C("Asset", "Asset"), C("Category", "Category"), C("SerialNumber", "Serial"), M("Value", "Book Value"));
        });
        yield return new("department-assets", "Department-wise Assets", "Assets", async (f, a, ct) =>
        {
            var deps = await _db.Set<Department>().AsNoTracking().ToDictionaryAsync(d => d.Id, d => d.Name, ct);
            var assets = await _db.Set<Asset>().AsNoTracking().Where(x => x.Status != AssetStatus.Disposed).ToListAsync(ct);
            return Data(assets.GroupBy(x => x.DepartmentId is { } d ? deps.GetValueOrDefault(d, "—") : "Unallocated").Select(g => new { Department = g.Key, Assets = g.Count(), Assigned = g.Count(x => x.Status == AssetStatus.Assigned), Cost = g.Sum(x => x.PurchaseCost), BookValue = g.Sum(x => x.CurrentValue) }),
                C("Department", "Department"), N("Assets", "Assets"), N("Assigned", "Assigned"), M("Cost", "Cost"), M("BookValue", "Book Value"));
        });
        yield return new("asset-assignments", "Asset Assignment Report", "Assets", async (f, a, ct) =>
        {
            var q = _db.Set<AssetAssignment>().AsNoTracking().Include(x => x.Asset).Include(x => x.Employee).AsQueryable();
            if (f.DateFrom is { } from) q = q.Where(x => x.AssignedAt >= from);
            if (f.DateTo is { } to) q = q.Where(x => x.AssignedAt < to.AddDays(1));
            var rows = await q.OrderByDescending(x => x.AssignedAt).Select(x => new { x.Asset!.AssetCode, Asset = x.Asset.Name, Employee = x.Employee!.FullName, Assigned = x.AssignedAt, ExpectedReturn = x.ExpectedReturnDate, Returned = x.ReturnedAt, x.ReturnCondition, Active = x.IsActive }).ToListAsync(ct);
            return Data(rows, C("AssetCode", "Code"), C("Asset", "Asset"), C("Employee", "Employee"), D("Assigned", "Assigned"), D("ExpectedReturn", "Expected Return"), D("Returned", "Returned"), C("ReturnCondition", "Condition"), C("Active", "Active"));
        });
        yield return new("asset-returns", "Asset Returns", "Assets", async (f, a, ct) =>
        {
            var rows = await _db.Set<AssetAssignment>().AsNoTracking().Include(x => x.Asset).Include(x => x.Employee).Where(x => x.ReturnedAt != null)
                .OrderByDescending(x => x.ReturnedAt).Select(x => new { x.Asset!.AssetCode, Asset = x.Asset.Name, Employee = x.Employee!.FullName, Assigned = x.AssignedAt, Returned = x.ReturnedAt, x.ReturnCondition, x.Remarks }).ToListAsync(ct);
            return Data(rows, C("AssetCode", "Code"), C("Asset", "Asset"), C("Employee", "Employee"), D("Assigned", "Assigned"), D("Returned", "Returned"), C("ReturnCondition", "Condition"), C("Remarks", "Remarks"));
        });
        yield return new("warranty-expiry", "Warranty Expiry", "Assets", async (f, a, ct) =>
        {
            var until = DateTime.UtcNow.AddDays(f.Days ?? 90);
            var rows = await _db.Set<Asset>().AsNoTracking().Where(x => x.WarrantyExpiry != null && x.WarrantyExpiry <= until && x.Status != AssetStatus.Disposed)
                .OrderBy(x => x.WarrantyExpiry).Select(x => new { x.AssetCode, x.Name, x.SerialNumber, Warranty = x.WarrantyExpiry, Status = x.Status.ToString() }).ToListAsync(ct);
            return Data(rows, C("AssetCode", "Code"), C("Name", "Asset"), C("SerialNumber", "Serial"), D("Warranty", "Warranty Expiry"), C("Status", "Status"));
        });
        yield return new("amc-expiry", "AMC Expiry", "Assets", async (f, a, ct) =>
        {
            var until = DateTime.UtcNow.AddDays(f.Days ?? 90);
            var rows = await _db.Set<Asset>().AsNoTracking().Where(x => x.AmcExpiry != null && x.AmcExpiry <= until && x.Status != AssetStatus.Disposed)
                .OrderBy(x => x.AmcExpiry).Select(x => new { x.AssetCode, x.Name, x.AmcVendor, AmcExpiry = x.AmcExpiry, x.AmcCost }).ToListAsync(ct);
            return Data(rows, C("AssetCode", "Code"), C("Name", "Asset"), C("AmcVendor", "AMC Vendor"), D("AmcExpiry", "AMC Expiry"), M("AmcCost", "AMC Cost"));
        });
        yield return new("asset-maintenance", "Asset Maintenance", "Assets", async (f, a, ct) =>
        {
            var q = _db.Set<AssetMaintenance>().AsNoTracking().Include(x => x.Asset).AsQueryable();
            if (f.DateFrom is { } from) q = q.Where(x => x.ScheduledDate >= from);
            if (f.DateTo is { } to) q = q.Where(x => x.ScheduledDate < to.AddDays(1));
            var rows = await q.OrderByDescending(x => x.ScheduledDate).Select(x => new { x.Asset!.AssetCode, Asset = x.Asset.Name, Type = x.MaintenanceType.ToString(), Status = x.Status.ToString(), x.Vendor, Scheduled = x.ScheduledDate, Completed = x.CompletedDate, x.Cost }).ToListAsync(ct);
            return Data(rows, C("AssetCode", "Code"), C("Asset", "Asset"), C("Type", "Type"), C("Status", "Status"), C("Vendor", "Vendor"), D("Scheduled", "Scheduled"), D("Completed", "Completed"), M("Cost", "Cost"));
        });
        yield return new("depreciation", "Depreciation", "Assets", async (f, a, ct) =>
        {
            var rows = await _db.Set<AssetDepreciation>().AsNoTracking().Include(x => x.Asset).OrderByDescending(x => x.PeriodEnd)
                .Select(x => new { x.Asset!.AssetCode, Asset = x.Asset.Name, From = x.PeriodStart, To = x.PeriodEnd, Method = x.Method.ToString(), Opening = x.OpeningValue, x.Amount, Closing = x.ClosingValue }).ToListAsync(ct);
            return Data(rows, C("AssetCode", "Code"), C("Asset", "Asset"), D("From", "From"), D("To", "To"), C("Method", "Method"), M("Opening", "Opening", false), M("Amount", "Depreciation"), M("Closing", "Closing", false));
        });
        yield return new("asset-disposals", "Asset Disposal", "Assets", async (f, a, ct) =>
        {
            var rows = await _db.Set<AssetDisposal>().AsNoTracking().Include(x => x.Asset).OrderByDescending(x => x.DisposalDate)
                .Select(x => new { x.Asset!.AssetCode, Asset = x.Asset.Name, Date = x.DisposalDate, x.Method, x.BookValue, x.SaleAmount, GainLoss = x.SaleAmount - x.BookValue, Status = x.Status.ToString(), x.Reason }).ToListAsync(ct);
            return Data(rows, C("AssetCode", "Code"), C("Asset", "Asset"), D("Date", "Date"), C("Method", "Method"), M("BookValue", "Book Value"), M("SaleAmount", "Sale Amount"), M("GainLoss", "Gain/Loss"), C("Status", "Status"), C("Reason", "Reason"));
        });

        // ================= Employees & tasks =================
        yield return new("employees", "Employee List", "Employees & Tasks", async (f, a, ct) =>
        {
            var q = _db.Set<EmployeeProfile>().AsNoTracking().Include(e => e.Department).Include(e => e.Designation).Include(e => e.Branch).Include(e => e.User).AsQueryable();
            if (f.DepartmentId is { } d) q = q.Where(e => e.DepartmentId == d);
            if (f.BranchId is { } b) q = q.Where(e => e.BranchId == b);
            var rows = await q.OrderBy(e => e.FullName).Select(e => new { e.EmployeeCode, e.FullName, e.Email, e.Mobile, Department = e.Department!.Name, Designation = e.Designation!.Name, Branch = e.Branch!.Name, Joined = e.JoiningDate, Login = e.User!.Username, Active = e.IsActive }).ToListAsync(ct);
            return Data(rows, C("EmployeeCode", "Code"), C("FullName", "Name"), C("Email", "Email"), C("Mobile", "Mobile"), C("Department", "Department"), C("Designation", "Designation"), C("Branch", "Branch"), D("Joined", "Joined"), C("Login", "Login"), C("Active", "Active"));
        });
        yield return new("login-history", "User Login History", "Employees & Tasks", async (f, a, ct) =>
        {
            var q = _db.Set<LoginHistory>().AsNoTracking().Where(l => l.OrganisationId == a.OrganisationId);
            if (f.DateFrom is { } from) q = q.Where(l => l.CreatedAt >= from);
            if (f.DateTo is { } to) q = q.Where(l => l.CreatedAt < to.AddDays(1));
            var rows = await q.OrderByDescending(l => l.CreatedAt).Take(5000).Select(l => new { Time = l.CreatedAt, l.Username, l.Success, l.FailureReason, l.IpAddress, l.UserAgent }).ToListAsync(ct);
            return Data(rows, D("Time", "Time"), C("Username", "User"), C("Success", "Success"), C("FailureReason", "Failure"), C("IpAddress", "IP"), C("UserAgent", "Device"));
        });
        yield return new("role-rights", "Role Rights", "Employees & Tasks", async (f, a, ct) =>
        {
            var roles = await _db.Set<Role>().AsNoTracking().Include(r => r.Permissions).ToListAsync(ct);
            return Data(roles.SelectMany(r => r.Permissions.Select(p => new { Role = r.Name, Module = Modules.ModuleCatalog.ByCode.GetValueOrDefault(p.ModuleCode)?.Name ?? p.ModuleCode, Actions = p.Actions.ToString(), Scope = p.DataScope.ToString() })).OrderBy(x => x.Role).ThenBy(x => x.Module),
                C("Role", "Role"), C("Module", "Module"), C("Actions", "Actions"), C("Scope", "Data Scope"));
        });
        yield return new("task-assignments", "Task Assignment", "Employees & Tasks", async (f, a, ct) =>
        {
            var tasks = await _db.Set<TaskItem>().AsNoTracking().Include(t => t.Assignments).ThenInclude(x => x.User).ToListAsync(ct);
            return Data(tasks.SelectMany(t => t.Assignments.Select(x => new { Assignee = x.User!.FullName, t.Title, Priority = t.Priority.ToString(), Status = t.Status.ToString(), Due = t.DueDate, Completed = t.CompletedAt })).OrderBy(x => x.Assignee),
                C("Assignee", "Assignee"), C("Title", "Task"), C("Priority", "Priority"), C("Status", "Status"), D("Due", "Due"), D("Completed", "Completed"));
        });
        yield return new("task-completion", "Task Completion", "Employees & Tasks", async (f, a, ct) =>
        {
            var tasks = await _db.Set<TaskItem>().AsNoTracking().Include(t => t.Assignments).ThenInclude(x => x.User).ToListAsync(ct);
            return Data(tasks.SelectMany(t => t.Assignments.Select(x => new { x.User!.FullName, t })).GroupBy(x => x.FullName).Select(g => new
            {
                Assignee = g.Key, Total = g.Count(), Completed = g.Count(x => x.t.Status == TaskState.Completed), Open = g.Count(x => x.t.Status is TaskState.Open or TaskState.InProgress or TaskState.OnHold),
                Overdue = g.Count(x => x.t.DueDate < DateTime.UtcNow && x.t.Status is not (TaskState.Completed or TaskState.Cancelled)),
                OnTimePercent = g.Count(x => x.t.Status == TaskState.Completed) == 0 ? 0 : Math.Round(g.Count(x => x.t.Status == TaskState.Completed && (x.t.DueDate == null || x.t.CompletedAt <= x.t.DueDate.Value.AddDays(1))) * 100m / g.Count(x => x.t.Status == TaskState.Completed), 1)
            }), C("Assignee", "Assignee"), N("Total", "Total"), N("Completed", "Completed"), N("Open", "Open"), N("Overdue", "Overdue"), N("OnTimePercent", "On-time %", false));
        });
        yield return new("overdue-tasks", "Overdue Tasks", "Employees & Tasks", async (f, a, ct) =>
        {
            var tasks = await _db.Set<TaskItem>().AsNoTracking().Include(t => t.Assignments).ThenInclude(x => x.User)
                .Where(t => t.DueDate < DateTime.UtcNow && t.Status != TaskState.Completed && t.Status != TaskState.Cancelled).OrderBy(t => t.DueDate).ToListAsync(ct);
            return Data(tasks.Select(t => new { t.Title, Assignees = string.Join(", ", t.Assignments.Select(x => x.User!.FullName)), Priority = t.Priority.ToString(), Status = t.Status.ToString(), Due = t.DueDate, DaysOverdue = (int)(DateTime.UtcNow - t.DueDate!.Value).TotalDays }),
                C("Title", "Task"), C("Assignees", "Assignees"), C("Priority", "Priority"), C("Status", "Status"), D("Due", "Due"), N("DaysOverdue", "Days Overdue", false));
        });

        // ================= Manufacturing =================
        yield return new("production", "Production Report", "Manufacturing", async (f, a, ct) =>
        {
            var q = _db.Set<ProductionOrder>().AsNoTracking().Include(o => o.Product).Include(o => o.Customer).AsQueryable();
            if (f.DateFrom is { } from) q = q.Where(o => o.CreatedAt >= from);
            if (f.DateTo is { } to) q = q.Where(o => o.CreatedAt < to.AddDays(1));
            var rows = await q.OrderByDescending(o => o.CreatedAt).Select(o => new { o.Number, Type = o.JobType.ToString(), Product = o.Product!.Name, Customer = o.Customer!.Name, Status = o.Status.ToString(), Planned = o.PlannedQuantity, Produced = o.ProducedQuantity, Scrap = o.ScrapQuantity, o.MaterialCost, Total = o.TotalCost, o.UnitCost, o.QuotedPrice }).ToListAsync(ct);
            return Data(rows, C("Number", "Order"), C("Type", "Type"), C("Product", "Product"), C("Customer", "Customer"), C("Status", "Status"), N("Planned", "Planned"), N("Produced", "Produced"), N("Scrap", "Scrap"), M("MaterialCost", "Material"), M("Total", "Total Cost"), M("UnitCost", "Unit Cost", false), M("QuotedPrice", "Quoted"));
        });
    }
}

public class DashboardService(IAppDbContext db, PermissionService permissions)
{
    public async Task<object> GetAsync(CancellationToken ct = default)
    {
        var access = await permissions.DemandAsync("dashboard", PermissionAction.View, ct);
        var today = DateTime.UtcNow.Date;
        var allowed = PermissionService.AllowedWarehouses(access);
        var balances = db.Set<StockBalance>().AsNoTracking();
        if (allowed is not null) balances = balances.Where(b => allowed.Contains(b.WarehouseId));
        var txns = db.Set<StockTransaction>().AsNoTracking();
        if (allowed is not null) txns = txns.Where(t => allowed.Contains(t.WarehouseId));

        var productStock = await balances.GroupBy(b => b.ProductId).Select(g => new { g.Key, Qty = g.Sum(x => x.Quantity) }).ToListAsync(ct);
        var products = await db.Set<Product>().AsNoTracking().Where(p => p.IsActive).Select(p => new { p.Id, p.Name, p.ReorderLevel, p.MinimumStock, p.ProductType }).ToListAsync(ct);
        var stockMap = productStock.ToDictionary(x => x.Key, x => x.Qty);
        var stockable = products.Where(p => p.ProductType is not (ProductType.Service or ProductType.NonStock)).ToList();
        var low = stockable.Where(p => stockMap.GetValueOrDefault(p.Id) > 0 && (stockMap[p.Id] <= p.ReorderLevel || stockMap[p.Id] <= p.MinimumStock)).ToList();
        var outOfStock = stockable.Count(p => stockMap.GetValueOrDefault(p.Id) <= 0);

        var from = today.AddDays(-29);
        var movement = await txns.Where(t => t.TransactionDate >= from).GroupBy(t => t.TransactionDate.Date)
            .Select(g => new { Date = g.Key, In = g.Where(x => x.Quantity > 0).Sum(x => x.Quantity), Out = -g.Where(x => x.Quantity < 0).Sum(x => x.Quantity) }).ToListAsync(ct);
        var purchaseFrom = today.AddMonths(-5).AddDays(1 - today.Day);
        var purchases = await db.Set<GoodsReceipt>().AsNoTracking().Where(g => g.Status != DocumentStatus.Cancelled && g.Status != DocumentStatus.Draft && g.DocumentDate >= purchaseFrom)
            .GroupBy(g => new { g.DocumentDate.Year, g.DocumentDate.Month }).Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.GrandTotal) }).ToListAsync(ct);
        var sales = await db.Set<SalesInvoice>().AsNoTracking().Where(g => g.Status != DocumentStatus.Cancelled && g.Status != DocumentStatus.Draft && g.DocumentDate >= purchaseFrom)
            .GroupBy(g => new { g.DocumentDate.Year, g.DocumentDate.Month }).Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.GrandTotal) }).ToListAsync(ct);
        // Month-end inventory value reconstructed from the ledger.
        var monthly = new List<object>();
        for (var i = 5; i >= 0; i--)
        {
            var end = today.AddDays(1 - today.Day).AddMonths(1 - i);
            var value = await txns.Where(t => t.TransactionDate < end).SumAsync(t => (decimal?)(t.Quantity > 0 ? t.TotalCost : -t.TotalCost), ct) ?? 0;
            monthly.Add(new { month = end.AddDays(-1).ToString("MMM yyyy"), value = Math.Round(value, 2) });
        }
        var top = await txns.Where(t => t.Quantity < 0 && t.TransactionDate >= today.AddDays(-30) && (t.TransactionType == StockTransactionType.SALES || t.TransactionType == StockTransactionType.OUT))
            .GroupBy(t => t.Product!.Name).Select(g => new { product = g.Key, quantity = -g.Sum(x => x.Quantity) }).OrderByDescending(x => x.quantity).Take(5).ToListAsync(ct);
        var deadCutoff = today.AddDays(-90);
        var dead = await balances.Where(b => b.Quantity > 0 && (b.LastMovementAt == null || b.LastMovementAt < deadCutoff)).Select(b => new { product = b.Product!.Name, warehouse = b.Warehouse!.Name, b.Quantity, value = b.TotalValue }).Take(5).ToListAsync(ct);
        var expiring = await db.Set<StockBatch>().AsNoTracking().Where(b => b.QuantityAvailable > 0 && b.ExpiryDate != null && b.ExpiryDate <= today.AddDays(30))
            .OrderBy(b => b.ExpiryDate).Select(b => new { product = b.Product!.Name, b.BatchNo, b.ExpiryDate, b.QuantityAvailable }).Take(5).ToListAsync(ct);
        var recent = await txns.OrderByDescending(t => t.CreatedAt).Take(8).Select(t => new { t.TransactionDate, type = t.TransactionType.ToString(), t.ReferenceNumber, product = t.Product!.Name, warehouse = t.Warehouse!.Name, t.Quantity }).ToListAsync(ct);
        var pendingApprovals = await db.Set<ApprovalRequest>().CountAsync(r => r.Status == ApprovalStatus.Pending, ct);

        var widgets = new Dictionary<string, object?>
        {
            ["totalProducts"] = products.Count,
            ["totalCategories"] = await db.Set<Category>().CountAsync(ct),
            ["totalStockQuantity"] = productStock.Sum(x => x.Qty),
            ["totalStockValue"] = Math.Round(await balances.SumAsync(b => (decimal?)b.TotalValue, ct) ?? 0, 2),
            ["lowStockItems"] = low.Count,
            ["outOfStockItems"] = outOfStock,
            ["totalWarehouses"] = await db.Set<Warehouse>().CountAsync(ct),
            ["totalSuppliers"] = await db.Set<Supplier>().CountAsync(ct),
            ["totalCustomers"] = await db.Set<Customer>().CountAsync(ct),
            ["pendingPurchaseOrders"] = await db.Set<PurchaseOrder>().CountAsync(p => p.Status == DocumentStatus.Posted || p.Status == DocumentStatus.PartiallyProcessed || p.Status == DocumentStatus.Approved || p.Status == DocumentStatus.PendingApproval, ct),
            ["pendingGrns"] = await db.Set<GoodsReceipt>().CountAsync(g => g.Status == DocumentStatus.Draft || g.Status == DocumentStatus.Approved, ct),
            ["stockInwardToday"] = await txns.Where(t => t.TransactionDate >= today && t.Quantity > 0).SumAsync(t => (decimal?)t.Quantity, ct) ?? 0,
            ["stockOutwardToday"] = -(await txns.Where(t => t.TransactionDate >= today && t.Quantity < 0).SumAsync(t => (decimal?)t.Quantity, ct) ?? 0),
            ["totalAssets"] = await db.Set<Asset>().CountAsync(a => a.Status != AssetStatus.Disposed, ct),
            ["assignedAssets"] = await db.Set<Asset>().CountAsync(a => a.Status == AssetStatus.Assigned, ct),
            ["pendingApprovals"] = pendingApprovals,
            ["openTasks"] = await db.Set<TaskItem>().CountAsync(t => t.Status == TaskState.Open || t.Status == TaskState.InProgress, ct),
        };
        return new
        {
            widgets,
            lowStock = low.Take(8).Select(p => new { p.Name, quantity = stockMap.GetValueOrDefault(p.Id), p.ReorderLevel }),
            stockMovement = Enumerable.Range(0, 30).Select(i => from.AddDays(i)).Select(d => new { date = d.ToString("dd MMM"), @in = movement.FirstOrDefault(m => m.Date == d)?.In ?? 0, @out = movement.FirstOrDefault(m => m.Date == d)?.Out ?? 0 }),
            purchaseChart = Enumerable.Range(0, 6).Select(i => purchaseFrom.AddMonths(i)).Select(m => new { month = m.ToString("MMM"), purchase = purchases.FirstOrDefault(p => p.Year == m.Year && p.Month == m.Month)?.Total ?? 0, sales = sales.FirstOrDefault(p => p.Year == m.Year && p.Month == m.Month)?.Total ?? 0 }),
            monthlyInventoryValue = monthly,
            topMovingProducts = top,
            deadStock = dead,
            expiringProducts = expiring,
            recentTransactions = recent,
            subscription = access.Subscription,
            permissions = access.Permissions.Keys
        };
    }
}
