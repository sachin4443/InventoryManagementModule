using System.Reflection;
using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryManagement.Application.Services;

public class LineInput
{
    public Guid? Id { get; set; }
    public Guid ProductId { get; set; }
    public string? Description { get; set; }
    public Guid? UnitId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? Rate { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal? TaxPercent { get; set; }
    public string? BatchNo { get; set; }
    public DateTime? ManufacturingDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? SerialNumbers { get; set; }
    public Guid? LocationId { get; set; }
    public Guid? SourceLineId { get; set; }
    public decimal? SystemQuantity { get; set; }
    public int Direction { get; set; } = 1;
    public decimal RejectedQuantity { get; set; }
}

/// <summary>Union of header fields; each document type copies the fields it owns (by name).</summary>
public class DocumentInput
{
    public DateTime? DocumentDate { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? ToWarehouseId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SupplierId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? EmployeeId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? SourceDocumentId { get; set; }
    public string? SourceDocumentType { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public string? Reference { get; set; }
    public string? Remarks { get; set; }
    public decimal? OtherCharges { get; set; }
    public DateTime? ExpectedDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? ValidUntil { get; set; }
    public DateTime? RequiredBy { get; set; }
    public DateTime? DeliveryDate { get; set; }
    public string? PaymentTerms { get; set; }
    public string? ShippingAddress { get; set; }
    public string? BillingAddress { get; set; }
    public string? PlaceOfSupply { get; set; }
    public string? SupplierInvoiceNo { get; set; }
    public string? VehicleNo { get; set; }
    public string? Transporter { get; set; }
    public string? Purpose { get; set; }
    public string? ReturnReason { get; set; }
    public string? Reason { get; set; }
    public string? IssuedTo { get; set; }
    public string? ExternalOrderNo { get; set; }
    public int? DeliveryDays { get; set; }
    public StockEntryType? EntryType { get; set; }
    public AdjustmentType? AdjustmentType { get; set; }
    public SalesChannel? Channel { get; set; }
    public string? PriceList { get; set; }
    public bool? IsCycleCount { get; set; }
    public List<LineInput> Items { get; set; } = new();
}

public record DocumentCapabilities(string Key, string Title, string ModuleCode, string Party, bool HasWarehouse, bool HasToWarehouse, bool AffectsStock,
    string PostLabel, string[] Sources, bool Approvable, bool Pricing);

public interface IDocumentService
{
    DocumentCapabilities Capabilities { get; }
    Task<PagedResult<object>> ListAsync(ListQuery q, CancellationToken ct);
    Task<object> GetAsync(Guid id, CancellationToken ct);
    Task<object> CreateAsync(DocumentInput input, CancellationToken ct);
    Task<object> UpdateAsync(Guid id, DocumentInput input, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
    Task<object> SubmitAsync(Guid id, CancellationToken ct);
    Task<object> PostAsync(Guid id, CancellationToken ct);
    Task<object> CancelAsync(Guid id, string? reason, CancellationToken ct);
    Task<object> ActionAsync(Guid id, string action, JsonElement body, CancellationToken ct);
    Task<(byte[] content, string fileName)> PdfAsync(Guid id, CancellationToken ct);
    /// <summary>Lines with remaining (unprocessed) quantity, used to create follow-up documents.</summary>
    Task<object> PendingLinesAsync(Guid id, CancellationToken ct);
    Task ApplyProcessedAsync(Guid id, IEnumerable<(Guid lineId, decimal qty)> lines, bool strict, CancellationToken ct);
    DocumentBase? LastLoaded { get; }
}

public class DocumentRegistry(IServiceProvider sp)
{
    public IDocumentService Get(string key) =>
        sp.GetServices<IDocumentService>().FirstOrDefault(s => s.Capabilities.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
        ?? throw AppException.NotFound($"Document type '{key}'");
    public IEnumerable<DocumentCapabilities> All() => sp.GetServices<IDocumentService>().Select(s => s.Capabilities);
}

/// <summary>Shared dependencies of document services (keeps constructors small).</summary>
public class DocumentDeps(IAppDbContext db, ICurrentUser current, PermissionService permissions, StockService stock, NumberingService numbering,
    ReferenceValidator references, ApprovalService approvals, NotificationService notifications, IExportService exporter, IServiceProvider sp)
{
    public IAppDbContext Db => db; public ICurrentUser Current => current; public PermissionService Permissions => permissions;
    public StockService Stock => stock; public NumberingService Numbering => numbering; public ReferenceValidator References => references;
    public ApprovalService Approvals => approvals; public NotificationService Notifications => notifications; public IExportService Exporter => exporter;
    public DocumentRegistry Registry => sp.GetRequiredService<DocumentRegistry>();
    public IEnumerable<IDocumentPostingHook> Hooks => sp.GetServices<IDocumentPostingHook>();
}

public abstract class DocumentService<TDoc, TLine>(DocumentDeps deps) : IDocumentService, IApprovalTarget
    where TDoc : DocumentBase<TLine>, new() where TLine : DocumentLine, new()
{
    protected IAppDbContext Db => deps.Db;
    protected DocumentDeps Deps => deps;
    public abstract DocumentCapabilities Capabilities { get; }
    public DocumentBase? LastLoaded { get; private set; }
    protected string Key => Capabilities.Key;
    protected string Module => Capabilities.ModuleCode;

    /// <summary>Restricts the entity set for this document key (e.g. stock entry type, online channel).</summary>
    protected virtual IQueryable<TDoc> Scope(IQueryable<TDoc> q) => q;
    protected virtual void InitialiseNew(TDoc doc) { }
    protected virtual Task ValidateAsync(TDoc doc, CancellationToken ct) => Task.CompletedTask;
    protected virtual Task<List<StockMovement>> BuildMovementsAsync(TDoc doc, CancellationToken ct) => Task.FromResult(new List<StockMovement>());
    protected virtual Task OnPostedAsync(TDoc doc, CancellationToken ct) => Task.CompletedTask;
    protected virtual Task OnCancelPostedAsync(TDoc doc, CancellationToken ct) => Task.CompletedTask;
    protected virtual bool StrictSourceQuantity => false;
    protected virtual decimal DefaultRate(Product p, TDoc doc) => p.PurchasePrice;
    protected virtual DocumentStatus StatusAfterPost => DocumentStatus.Posted;

    protected IQueryable<TDoc> Query(bool tracking = false)
    {
        IQueryable<TDoc> q = Db.Set<TDoc>();
        if (!tracking) q = q.AsNoTracking();
        return Scope(q);
    }

    public async Task<PagedResult<object>> ListAsync(ListQuery q, CancellationToken ct)
    {
        var access = await deps.Permissions.DemandAsync(Module, PermissionAction.View, ct);
        var query = Query();
        if (typeof(TDoc).GetProperty("Supplier") is not null) query = query.Include("Supplier");
        if (typeof(TDoc).GetProperty("Customer") is not null) query = query.Include("Customer");
        query = ApplyDataScope(query, access);
        if (q.DateFrom is { } from) query = query.Where(d => d.DocumentDate >= from);
        if (q.DateTo is { } to) query = query.Where(d => d.DocumentDate < to.AddDays(1));
        query = query.SearchIn(q.Search, "Number", "Reference", "Remarks", "SourceDocumentNumber").ApplyFilters(q.Filters).SortBy(q.Sort, q.Sort is null || q.Desc, "CreatedAt");
        var page = await query.ToPagedAsync(q, ct);
        var warehouseIds = page.Items.SelectMany(d => new[] { d.WarehouseId, (Guid?)typeof(TDoc).GetProperty("ToWarehouseId")?.GetValue(d) }).Where(x => x != null).Select(x => x!.Value).Distinct().ToList();
        var warehouses = await Db.Set<Warehouse>().Where(w => warehouseIds.Contains(w.Id)).ToDictionaryAsync(w => w.Id, w => w.Name, ct);
        return new PagedResult<object>
        {
            Total = page.Total, Page = page.Page, PageSize = page.PageSize,
            Items = page.Items.Select(d => (object)new
            {
                d.Id, d.Number, d.DocumentDate, d.Status, d.Reference, d.GrandTotal, d.TaxTotal, d.SourceDocumentNumber, d.CreatedAt, d.PostedAt,
                Party = (typeof(TDoc).GetProperty("Supplier")?.GetValue(d) as Supplier)?.Name ?? (typeof(TDoc).GetProperty("Customer")?.GetValue(d) as Customer)?.Name,
                Warehouse = d.WarehouseId is { } w ? warehouses.GetValueOrDefault(w) : null,
                ToWarehouse = typeof(TDoc).GetProperty("ToWarehouseId")?.GetValue(d) is Guid tw ? warehouses.GetValueOrDefault(tw) : null,
                Extra = ListExtra(d)
            }).ToList()
        };
    }

    protected virtual object? ListExtra(TDoc d) => null;

    protected IQueryable<TDoc> ApplyDataScope(IQueryable<TDoc> query, AccessContext access)
    {
        var allowed = PermissionService.AllowedWarehouses(access);
        if (allowed is not null) query = query.Where(d => d.WarehouseId == null || allowed.Contains(d.WarehouseId.Value));
        var uid = access.UserId;
        return access.ScopeFor(Module) switch
        {
            DataScope.Own => query.Where(d => d.CreatedBy == uid),
            DataScope.Department => query.Where(d => d.CreatedBy == uid || (access.DepartmentId != null && d.DepartmentId == access.DepartmentId)),
            DataScope.Branch => query.Where(d => d.CreatedBy == uid || (access.BranchId != null && d.BranchId == access.BranchId)),
            _ => query
        };
    }

    protected async Task<TDoc> LoadAsync(Guid id, bool tracking, CancellationToken ct, AccessContext? access = null)
    {
        var query = Query(tracking).Include(d => d.Items.OrderBy(i => i.LineNo)).ThenInclude(i => i.Product).AsQueryable();
        if (access is not null) query = ApplyDataScope(query, access);
        var doc = await query.FirstOrDefaultAsync(d => d.Id == id, ct) ?? throw AppException.NotFound(Capabilities.Title.TrimEnd('s'));
        LastLoaded = doc;
        return doc;
    }

    public async Task<object> GetAsync(Guid id, CancellationToken ct)
    {
        var access = await deps.Permissions.DemandAsync(Module, PermissionAction.View, ct);
        var doc = await LoadAsync(id, false, ct, access);
        var history = await deps.Approvals.HistoryAsync(Key, id, ct);
        var ledger = await Db.Set<StockTransaction>().AsNoTracking().Where(t => t.ReferenceId == id).OrderBy(t => t.CreatedAt)
            .Select(t => new { t.Id, t.TransactionType, t.ProductId, t.WarehouseId, t.Quantity, t.UnitCost, t.TotalCost, t.BatchNo, t.BalanceAfter, t.IsReversed, t.ReversalOfId, t.CreatedAt }).ToListAsync(ct);
        foreach (var l in doc.Items) l.Product = l.Product is null ? null : new Product { Id = l.Product.Id, Name = l.Product.Name, Code = l.Product.Code, Sku = l.Product.Sku, UnitId = l.Product.UnitId, TrackBatch = l.Product.TrackBatch, TrackSerial = l.Product.TrackSerial, TrackExpiry = l.Product.TrackExpiry, GstRate = l.Product.GstRate, HsnCode = l.Product.HsnCode };
        return new { document = doc, approvals = history, stockTransactions = ledger, capabilities = Capabilities };
    }

    public async Task<object> CreateAsync(DocumentInput input, CancellationToken ct)
    {
        var access = await deps.Permissions.DemandAsync(Module, PermissionAction.Add, ct);
        var doc = new TDoc { DocumentDate = input.DocumentDate ?? DateTime.UtcNow, BranchId = access.BranchId };
        InitialiseNew(doc);
        await ApplyInputAsync(doc, input, access, ct);
        doc.Number = await deps.Numbering.NextAsync(Key, ct: ct);
        Db.Set<TDoc>().Add(doc);
        await Db.SaveChangesAsync(ct);
        return new { doc.Id, doc.Number };
    }

    public async Task<object> UpdateAsync(Guid id, DocumentInput input, CancellationToken ct)
    {
        var access = await deps.Permissions.DemandAsync(Module, PermissionAction.Edit, ct);
        var doc = await LoadAsync(id, true, ct, access);
        if (doc.Status is not (DocumentStatus.Draft or DocumentStatus.Rejected))
            throw AppException.Validation("status", $"Only draft or rejected documents can be edited (current: {doc.Status}).");
        await ApplyInputAsync(doc, input, access, ct);
        if (doc.Status == DocumentStatus.Rejected) doc.Status = DocumentStatus.Draft;
        await Db.SaveChangesAsync(ct);
        return new { doc.Id, doc.Number };
    }

    private static readonly NullabilityInfoContext Nullability = new();
    private static readonly PropertyInfo[] InputProps = typeof(DocumentInput).GetProperties().Where(p => p.Name != nameof(DocumentInput.Items)).ToArray();

    protected virtual async Task ApplyInputAsync(TDoc doc, DocumentInput input, AccessContext access, CancellationToken ct)
    {
        foreach (var ip in InputProps)
        {
            var target = typeof(TDoc).GetProperty(ip.Name);
            if (target is null || !target.CanWrite || ip.Name is "DocumentDate") continue;
            var value = ip.GetValue(input);
            var targetType = target.PropertyType;
            if (value is null && targetType.IsValueType && Nullable.GetUnderlyingType(targetType) is null) continue;
            if (value is null && !targetType.IsValueType && Nullability.Create(target).WriteState == NullabilityState.NotNull) continue;
            target.SetValue(doc, value);
        }
        if (input.DocumentDate is { } dd) doc.DocumentDate = dd;
        doc.OtherCharges = input.OtherCharges ?? 0;
        if (doc.WarehouseId is { } wid) PermissionService.EnsureWarehouse(access, wid);

        if (input.Items.Count == 0) throw AppException.Validation("items", "Add at least one item.");
        var productIds = input.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await Db.Set<Product>().Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        // Replace lines (draft documents only)
        foreach (var old in doc.Items.ToList()) Db.Set<TLine>().Remove(old);
        doc.Items.Clear();
        var lineNo = 0;
        foreach (var li in input.Items)
        {
            lineNo++;
            if (!products.TryGetValue(li.ProductId, out var product)) throw AppException.Validation($"items[{lineNo - 1}].productId", $"Line {lineNo}: select a valid product.");
            if (li.Quantity <= 0 && Key != "stock-audits") throw AppException.Validation($"items[{lineNo - 1}].quantity", $"Line {lineNo}: quantity must be greater than zero.");
            if (li.Quantity < 0) throw AppException.Validation($"items[{lineNo - 1}].quantity", $"Line {lineNo}: quantity cannot be negative.");
            if (li.DiscountPercent is < 0 or > 100) throw AppException.Validation($"items[{lineNo - 1}].discountPercent", $"Line {lineNo}: discount must be 0-100%.");
            var line = new TLine
            {
                DocumentId = doc.Id, LineNo = lineNo, ProductId = product.Id, Description = li.Description ?? product.Name, UnitId = li.UnitId ?? product.UnitId,
                Quantity = li.Quantity, Rate = li.Rate ?? DefaultRate(product, doc), DiscountPercent = li.DiscountPercent,
                TaxPercent = Capabilities.Pricing ? li.TaxPercent ?? product.GstRate : 0,
                CessRate = Capabilities.Pricing ? product.CessRate : 0, HsnCode = product.HsnCode,
                BatchNo = string.IsNullOrWhiteSpace(li.BatchNo) ? null : li.BatchNo.Trim(), ManufacturingDate = li.ManufacturingDate, ExpiryDate = li.ExpiryDate,
                SerialNumbers = string.IsNullOrWhiteSpace(li.SerialNumbers) ? null : string.Join(",", StockService.ParseSerials(li.SerialNumbers)),
                LocationId = li.LocationId, SourceLineId = li.SourceLineId, SystemQuantity = li.SystemQuantity, Direction = li.Direction >= 0 ? 1 : -1
            };
            if (line is GoodsReceiptItem gri) gri.RejectedQuantity = li.RejectedQuantity;
            if (line.Rate < 0) throw AppException.Validation($"items[{lineNo - 1}].rate", $"Line {lineNo}: rate cannot be negative.");
            ComputeLine(line);
            doc.Items.Add(line);
            Db.Set<TLine>().Add(line);
        }
        await ResolveGstContextAsync(doc, ct);
        ComputeTotals(doc);
        await deps.References.ValidateAsync(doc, ct);
        await ValidatePartyAsync(doc, ct);
        await ValidateAsync(doc, ct);
    }

    protected virtual Task ValidatePartyAsync(TDoc doc, CancellationToken ct)
    {
        if (Capabilities.Party == "supplier" && typeof(TDoc).GetProperty("SupplierId")?.GetValue(doc) is null) throw AppException.Validation("supplierId", "Select a supplier.");
        if (Capabilities.Party == "customer" && typeof(TDoc).GetProperty("CustomerId")?.GetValue(doc) is null) throw AppException.Validation("customerId", "Select a customer.");
        if (Capabilities.HasWarehouse && Capabilities.AffectsStock && doc.WarehouseId is null) throw AppException.Validation("warehouseId", "Select a warehouse.");
        return Task.CompletedTask;
    }

    public static void ComputeLine(DocumentLine l)
    {
        var gross = l.Quantity * l.Rate;
        l.DiscountAmount = Math.Round(gross * l.DiscountPercent / 100m, 2);
        var taxable = gross - l.DiscountAmount;
        l.TaxableValue = Math.Round(taxable, 2);
        l.TaxAmount = Math.Round(taxable * l.TaxPercent / 100m, 2);
        l.CessAmount = Math.Round(taxable * l.CessRate / 100m, 2);
        l.Amount = Math.Round(taxable + l.TaxAmount + l.CessAmount, 2);
    }

    /// <summary>Determines supplier state, place of supply and inter-/intra-state supply for GST.</summary>
    protected async Task ResolveGstContextAsync(TDoc doc, CancellationToken ct)
    {
        var org = await Db.Set<Organisation>().AsNoTracking().FirstAsync(o => o.Id == deps.Current.OrganisationId, ct);
        string? ourGstin = org.Gstin, ourState = org.State;
        if (doc.BranchId is { } bid && await Db.Set<Branch>().AsNoTracking().FirstOrDefaultAsync(b => b.Id == bid, ct) is { } br && !string.IsNullOrWhiteSpace(br.Gstin))
        { ourGstin = br.Gstin; ourState = br.State ?? ourState; }
        var ourCode = GstCalculator.StateCode(ourGstin, ourState);
        string? partyCode = null; string? partyGstin = null;
        if (typeof(TDoc).GetProperty("SupplierId")?.GetValue(doc) is Guid sid && await Db.Set<Supplier>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == sid, ct) is { } sup)
        { partyGstin = sup.Gstin; partyCode = GstCalculator.StateCode(sup.Gstin, sup.State); doc.SupplierStateCode = partyCode; doc.PlaceOfSupplyCode = ourCode; }
        else if (typeof(TDoc).GetProperty("CustomerId")?.GetValue(doc) is Guid cid && await Db.Set<Customer>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == cid, ct) is { } cus)
        { partyGstin = cus.Gstin; partyCode = GstCalculator.StateCode(cus.Gstin, cus.State); doc.SupplierStateCode = ourCode; doc.PlaceOfSupplyCode = partyCode ?? ourCode; }
        else { doc.SupplierStateCode = ourCode; doc.PlaceOfSupplyCode = ourCode; }
        doc.PartyGstin = partyGstin;
        doc.IsInterState = ourCode is not null && partyCode is not null && ourCode != partyCode;
    }

    public static void ComputeTotals(DocumentBase doc)
    {
        var lines = doc.GetLines().ToList();
        doc.SubTotal = Math.Round(lines.Sum(l => l.Quantity * l.Rate), 2);
        doc.DiscountTotal = lines.Sum(l => l.DiscountAmount);
        GstCalculator.Apply(doc);
        doc.TaxTotal = lines.Sum(l => l.TaxAmount) + doc.CessTotal;
        doc.GrandTotal = Math.Round(lines.Sum(l => l.Amount) + doc.OtherCharges, 2);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var access = await deps.Permissions.DemandAsync(Module, PermissionAction.Delete, ct);
        var doc = await LoadAsync(id, true, ct, access);
        if (doc.Status is not (DocumentStatus.Draft or DocumentStatus.Rejected))
            throw AppException.Validation("status", "Only draft documents can be deleted. Cancel posted documents instead.");
        Db.Set<TDoc>().Remove(doc);
        await Db.SaveChangesAsync(ct);
    }

    public async Task<object> SubmitAsync(Guid id, CancellationToken ct)
    {
        var access = await deps.Permissions.DemandAsync(Module, PermissionAction.Edit, ct);
        var doc = await LoadAsync(id, true, ct, access);
        if (doc.Status is not (DocumentStatus.Draft or DocumentStatus.Rejected)) throw AppException.Validation("status", "Only draft documents can be submitted.");
        var needsApproval = await deps.Approvals.StartAsync(Key, doc.Id, doc.Number, doc.GrandTotal, ct);
        doc.Status = needsApproval ? DocumentStatus.PendingApproval : DocumentStatus.Approved;
        await Db.SaveChangesAsync(ct);
        return new { doc.Id, doc.Status };
    }

    public bool Handles(string documentType) => documentType == Key;

    public async Task OnApprovalCompletedAsync(string documentType, Guid id, bool approved, string? comment, CancellationToken ct)
    {
        var doc = await LoadAsync(id, true, ct);
        if (doc.Status != DocumentStatus.PendingApproval) return;
        doc.Status = approved ? DocumentStatus.Approved : DocumentStatus.Rejected;
        if (!approved) doc.Remarks = string.IsNullOrWhiteSpace(comment) ? doc.Remarks : $"{doc.Remarks}\nRejected: {comment}".Trim();
        await Db.SaveChangesAsync(ct);
    }

    public async Task<object> PostAsync(Guid id, CancellationToken ct)
    {
        var access = await deps.Permissions.DemandAsync(Module, PermissionAction.Add, ct);
        return await deps.Stock.RunInTransactionAsync(async () =>
        {
            var doc = await LoadAsync(id, true, ct, access);
            if (doc.Status == DocumentStatus.Draft)
            {
                if (await deps.Approvals.ActiveWorkflowAsync(Key, doc.GrandTotal, ct) is not null)
                    throw AppException.Validation("status", "This document requires approval. Submit it for approval first.");
            }
            else if (doc.Status != DocumentStatus.Approved)
                throw AppException.Validation("status", doc.Status is DocumentStatus.Posted or DocumentStatus.Completed or DocumentStatus.PartiallyProcessed
                    ? "Document has already been posted (duplicate posting prevented)." : $"Document cannot be posted in status {doc.Status}.");
            PermissionService.EnsureWarehouse(access, doc.WarehouseId);

            await ValidateAsync(doc, ct);
            var movements = await BuildMovementsAsync(doc, ct);
            if (movements.Count > 0)
                await deps.Stock.PostAsync(new StockReference(Key, doc.Id, doc.Number, doc.DocumentDate, doc.Remarks, doc.BranchId), movements, ct);
            await ApplySourceAsync(doc, +1, ct);
            doc.Status = StatusAfterPost;
            doc.PostedAt = DateTime.UtcNow;
            doc.PostedBy = deps.Current.UserId;
            await OnPostedAsync(doc, ct);
            await Db.SaveChangesAsync(ct);
            foreach (var hook in deps.Hooks) await hook.AfterPostAsync(Key, doc, ct);
            return (object)new { doc.Id, doc.Number, doc.Status };
        }, ct);
    }

    protected async Task ApplySourceAsync(TDoc doc, int sign, CancellationToken ct)
    {
        if (doc.SourceDocumentId is null || string.IsNullOrWhiteSpace(doc.SourceDocumentType)) return;
        if (!Capabilities.Sources.Contains(doc.SourceDocumentType)) return;
        var lines = doc.Items.Where(i => i.SourceLineId != null).Select(i => (i.SourceLineId!.Value, sign * i.Quantity)).ToList();
        if (lines.Count == 0) return;
        await deps.Registry.Get(doc.SourceDocumentType).ApplyProcessedAsync(doc.SourceDocumentId.Value, lines, StrictSourceQuantity && sign > 0, ct);
    }

    public async Task ApplyProcessedAsync(Guid id, IEnumerable<(Guid lineId, decimal qty)> lines, bool strict, CancellationToken ct)
    {
        var doc = await Db.Set<TDoc>().Include(d => d.Items).ThenInclude(i => i.Product).FirstOrDefaultAsync(d => d.Id == id, ct) ?? throw AppException.NotFound("Source document");
        if (doc.Status is DocumentStatus.Cancelled or DocumentStatus.Draft or DocumentStatus.PendingApproval or DocumentStatus.Rejected)
            throw AppException.Validation("sourceDocumentId", $"Source document {doc.Number} is {doc.Status} and cannot be used.");
        foreach (var (lineId, qty) in lines)
        {
            var line = doc.Items.FirstOrDefault(i => i.Id == lineId) ?? throw AppException.Validation("sourceLineId", $"Line not found in {doc.Number}.");
            if (strict && line.ProcessedQuantity + qty > line.Quantity)
                throw AppException.Validation("quantity", $"{line.Product?.Name}: quantity exceeds pending quantity {line.Quantity - line.ProcessedQuantity:0.###} of {doc.Number}.");
            line.ProcessedQuantity = Math.Max(0, line.ProcessedQuantity + qty);
        }
        if (doc.Items.All(i => i.ProcessedQuantity >= i.Quantity)) doc.Status = DocumentStatus.Completed;
        else if (doc.Items.Any(i => i.ProcessedQuantity > 0)) doc.Status = DocumentStatus.PartiallyProcessed;
        else if (doc.Status is DocumentStatus.PartiallyProcessed or DocumentStatus.Completed) doc.Status = DocumentStatus.Posted;
        await Db.SaveChangesAsync(ct);
    }

    public async Task<object> PendingLinesAsync(Guid id, CancellationToken ct)
    {
        await deps.Permissions.DemandAsync(Module, PermissionAction.View, ct);
        var doc = await LoadAsync(id, false, ct);
        return new
        {
            doc.Id, doc.Number, doc.WarehouseId, SupplierId = typeof(TDoc).GetProperty("SupplierId")?.GetValue(doc), CustomerId = typeof(TDoc).GetProperty("CustomerId")?.GetValue(doc),
            ToWarehouseId = typeof(TDoc).GetProperty("ToWarehouseId")?.GetValue(doc), doc.Status,
            Items = doc.Items.Where(i => i.Quantity - i.ProcessedQuantity > 0).Select(i => new
            {
                SourceLineId = i.Id, i.ProductId, ProductName = i.Product?.Name, i.Description, i.UnitId, Quantity = i.Quantity - i.ProcessedQuantity, i.Rate,
                i.DiscountPercent, i.TaxPercent, i.BatchNo, i.ExpiryDate, i.ManufacturingDate, i.SerialNumbers,
                TrackBatch = i.Product?.TrackBatch ?? false, TrackSerial = i.Product?.TrackSerial ?? false, TrackExpiry = i.Product?.TrackExpiry ?? false
            })
        };
    }

    public async Task<object> CancelAsync(Guid id, string? reason, CancellationToken ct)
    {
        var access = await deps.Permissions.DemandAsync(Module, PermissionAction.Delete, ct);
        return await deps.Stock.RunInTransactionAsync(async () =>
        {
            var doc = await LoadAsync(id, true, ct, access);
            if (doc.Status == DocumentStatus.Cancelled) throw AppException.Validation("status", "Document is already cancelled.");
            if (string.IsNullOrWhiteSpace(reason)) throw AppException.Validation("reason", "Cancellation reason is required.");
            if (doc.Items.Any(i => i.ProcessedQuantity > 0))
                throw AppException.Validation("status", "Follow-up documents exist for this document. Cancel them first.");
            if (doc.Status is DocumentStatus.Posted or DocumentStatus.Completed or DocumentStatus.PartiallyProcessed)
            {
                await deps.Stock.ReverseAsync(Key, doc.Id, $"Cancelled: {reason}", ct);
                await ApplySourceAsync(doc, -1, ct);
                await OnCancelPostedAsync(doc, ct);
                foreach (var hook in deps.Hooks) await hook.AfterCancelAsync(Key, doc, ct);
            }
            await deps.Approvals.CancelPendingAsync(Key, doc.Id, ct);
            doc.Status = DocumentStatus.Cancelled;
            doc.CancelledAt = DateTime.UtcNow;
            doc.CancellationReason = reason;
            await Db.SaveChangesAsync(ct);
            return (object)new { doc.Id, doc.Status };
        }, ct);
    }

    public virtual Task<object> ActionAsync(Guid id, string action, JsonElement body, CancellationToken ct) =>
        throw AppException.NotFound($"Action '{action}'");

    public async Task<(byte[] content, string fileName)> PdfAsync(Guid id, CancellationToken ct)
    {
        var access = await deps.Permissions.DemandAsync(Module, PermissionAction.Print, ct);
        var doc = await LoadAsync(id, false, ct, access);
        var org = await Db.Set<Organisation>().AsNoTracking().FirstAsync(o => o.Id == deps.Current.OrganisationId, ct);
        string? partyName = null, partyDetails = null;
        if (typeof(TDoc).GetProperty("SupplierId")?.GetValue(doc) is Guid sid && await Db.Set<Supplier>().FirstOrDefaultAsync(s => s.Id == sid, ct) is { } s)
        { partyName = s.Name; partyDetails = string.Join("\n", new[] { s.Address, s.City, s.Gstin is null ? null : "GSTIN: " + s.Gstin, s.Mobile }.Where(x => !string.IsNullOrWhiteSpace(x))); }
        if (typeof(TDoc).GetProperty("CustomerId")?.GetValue(doc) is Guid cid && await Db.Set<Customer>().FirstOrDefaultAsync(c => c.Id == cid, ct) is { } c)
        { partyName = c.Name; partyDetails = string.Join("\n", new[] { c.BillingAddress, c.City, c.Gstin is null ? null : "GSTIN: " + c.Gstin, c.Mobile }.Where(x => !string.IsNullOrWhiteSpace(x))); }
        if (doc.WarehouseId is { } wid && partyName is null)
            partyName = "Warehouse: " + await Db.Set<Warehouse>().Where(w => w.Id == wid).Select(w => w.Name).FirstOrDefaultAsync(ct);
        var names = doc.Items.Where(i => i.Product != null).ToDictionary(i => i.ProductId, i => i.Product!.Name + " (" + i.Product.Code + ")");
        var branding = new ExportBranding(org.Name, org.LogoUrl, org.PrimaryColor, string.Join(", ", new[] { org.Address, org.City, org.State }.Where(x => !string.IsNullOrWhiteSpace(x))), org.Gstin);
        var title = Capabilities.Title.EndsWith("ies") ? Capabilities.Title[..^3] + "y" : Capabilities.Title.TrimEnd('s');
        var einv = await Db.Set<EInvoiceRecord>().AsNoTracking().Where(r => r.DocumentId == doc.Id && r.Status == "Generated").FirstOrDefaultAsync(ct);
        var ewb = await Db.Set<EwayBill>().AsNoTracking().Where(r => r.DocumentId == doc.Id && r.Status == "Generated").FirstOrDefaultAsync(ct);
        var note = string.Join("\n", new[]
        {
            einv is null ? null : $"IRN: {einv.Irn}\nAck No: {einv.AckNo}   Ack Date: {einv.AckDate:dd-MM-yyyy HH:mm}",
            ewb is null ? null : $"E-Way Bill: {ewb.EwbNo}   Valid upto: {ewb.ValidUpto:dd-MM-yyyy}   Vehicle: {ewb.VehicleNo}",
            doc.PlaceOfSupplyCode is null ? null : $"Place of supply: {GstCalculator.StateName(doc.PlaceOfSupplyCode) ?? doc.PlaceOfSupplyCode} ({doc.PlaceOfSupplyCode}){(doc.IsInterState ? " – inter-state (IGST)" : "")}"
        }.Where(x => x != null));
        return (deps.Exporter.DocumentPdf(doc, title, branding, partyName, partyDetails, names, string.IsNullOrEmpty(note) ? null : note, einv?.SignedQrCode ?? einv?.Irn), $"{doc.Number.Replace('/', '-')}.pdf");
    }

    // Helpers for subclasses
    protected static decimal NetRate(DocumentLine l) => l.Quantity == 0 ? 0 : Math.Round((l.Quantity * l.Rate - l.DiscountAmount) / l.Quantity, 4);

    protected List<StockMovement> Movements(TDoc doc, int direction, StockTransactionType type, bool withCost) =>
        doc.Items.Select(i => new StockMovement(i.ProductId, doc.WarehouseId!.Value, i.Quantity, direction, type,
            withCost ? NetRate(i) : null, i.BatchNo, i.ManufacturingDate, i.ExpiryDate, i.SerialNumbers, i.LocationId, i.Id)).ToList();
}

// ======================= Purchase =======================
public class PurchaseRequisitionService(DocumentDeps d) : DocumentService<PurchaseRequisition, PurchaseRequisitionItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("purchase-requisitions", "Purchase Requisitions", "purchase-requisitions", "none", true, false, false, "Finalize", Array.Empty<string>(), true, false);
}

public class PurchaseQuotationService(DocumentDeps d) : DocumentService<PurchaseQuotation, PurchaseQuotationItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("purchase-quotations", "Supplier Quotations", "purchase-quotations", "supplier", false, false, false, "Finalize", new[] { "purchase-requisitions" }, false, true);

    public override async Task<object> ActionAsync(Guid id, string action, JsonElement body, CancellationToken ct)
    {
        if (action != "select") return await base.ActionAsync(id, action, body, ct);
        await Deps.Permissions.DemandAsync(Module, PermissionAction.Approve, ct);
        var q = await LoadAsync(id, true, ct);
        if (q.SourceDocumentId is { } req)
            foreach (var other in await Db.Set<PurchaseQuotation>().Where(x => x.SourceDocumentId == req && x.Id != id).ToListAsync(ct)) other.IsSelected = false;
        q.IsSelected = true;
        await Db.SaveChangesAsync(ct);
        return new { q.Id, q.IsSelected };
    }

    /// <summary>Side-by-side comparison of quotations raised against the same requisition.</summary>
    public async Task<object> CompareAsync(Guid requisitionId, CancellationToken ct)
    {
        await Deps.Permissions.DemandAsync(Module, PermissionAction.View, ct);
        var quotes = await Db.Set<PurchaseQuotation>().AsNoTracking().Include(q => q.Supplier).Include(q => q.Items).ThenInclude(i => i.Product)
            .Where(q => q.SourceDocumentId == requisitionId && q.Status != DocumentStatus.Cancelled).ToListAsync(ct);
        var products = quotes.SelectMany(q => q.Items).GroupBy(i => i.ProductId).Select(g => new
        {
            productId = g.Key, product = g.First().Product?.Name,
            offers = quotes.Select(q => q.Items.FirstOrDefault(i => i.ProductId == g.Key) is { } line
                ? new { quotationId = q.Id, supplier = q.Supplier?.Name, rate = line.Rate, line.DiscountPercent, line.TaxPercent, netRate = line.Quantity == 0 ? 0 : line.Amount / line.Quantity, q.DeliveryDays }
                : null).Where(o => o != null).OrderBy(o => o!.netRate).ToList()
        });
        return new
        {
            quotations = quotes.Select(q => new { q.Id, q.Number, supplier = q.Supplier?.Name, q.GrandTotal, q.DeliveryDays, q.ValidUntil, q.IsSelected, q.Status }).OrderBy(q => q.GrandTotal),
            products
        };
    }
}

public class PurchaseOrderService(DocumentDeps d) : DocumentService<PurchaseOrder, PurchaseOrderItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("purchase-orders", "Purchase Orders", "purchase-orders", "supplier", true, false, false, "Issue PO", new[] { "purchase-requisitions", "purchase-quotations" }, true, true);
    protected override async Task OnPostedAsync(PurchaseOrder doc, CancellationToken ct)
    {
        var users = await Deps.Notifications.UsersWithModuleAsync(doc.OrganisationId, "goods-receipts", PermissionAction.Add, ct);
        await Deps.Notifications.NotifyAsync(users, NotificationType.Info, "Purchase order issued", $"{doc.Number} issued – goods receipt expected.", "/app/documents/purchase-orders/" + doc.Id, doc.OrganisationId, ct: ct);
    }
}

public class GoodsReceiptService(DocumentDeps d) : DocumentService<GoodsReceipt, GoodsReceiptItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("goods-receipts", "Goods Receipts", "goods-receipts", "supplier", true, false, true, "Post GRN", new[] { "purchase-orders" }, false, true);
    protected override bool StrictSourceQuantity => true;
    protected override async Task ValidateAsync(GoodsReceipt doc, CancellationToken ct)
    {
        if (doc.SourceDocumentId is { } po && doc.SourceDocumentType == "purchase-orders")
        {
            var order = await Db.Set<PurchaseOrder>().AsNoTracking().FirstOrDefaultAsync(o => o.Id == po, ct) ?? throw AppException.Validation("sourceDocumentId", "Purchase order not found.");
            if (order.Status is not (DocumentStatus.Posted or DocumentStatus.PartiallyProcessed))
                throw AppException.Validation("sourceDocumentId", $"Purchase order {order.Number} must be issued (and not completed/cancelled) before receiving goods.");
            if (order.SupplierId != doc.SupplierId) throw AppException.Validation("supplierId", "Supplier must match the purchase order.");
            doc.SourceDocumentNumber = order.Number;
        }
    }
    protected override Task<List<StockMovement>> BuildMovementsAsync(GoodsReceipt doc, CancellationToken ct) =>
        Task.FromResult(Movements(doc, +1, StockTransactionType.PURCHASE, withCost: true));
}

public class PurchaseInvoiceService(DocumentDeps d) : DocumentService<PurchaseInvoice, PurchaseInvoiceItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("purchase-invoices", "Purchase Invoices", "purchase-invoices", "supplier", false, false, false, "Post Invoice", new[] { "goods-receipts" }, false, true);
    protected override bool StrictSourceQuantity => true;
    protected override object? ListExtra(PurchaseInvoice d) => new { d.PaidAmount, Balance = d.GrandTotal - d.PaidAmount, d.DueDate, d.SupplierInvoiceNo };
    protected override Task ValidateAsync(PurchaseInvoice doc, CancellationToken ct)
    {
        if (doc.DueDate is null && doc.SupplierId is { } sid)
        {
            var days = Db.Set<Supplier>().Where(s => s.Id == sid).Select(s => s.PaymentTermsDays).FirstOrDefault();
            doc.DueDate = doc.DocumentDate.AddDays(days);
        }
        return Task.CompletedTask;
    }
}

public class PurchaseReturnService(DocumentDeps d) : DocumentService<PurchaseReturn, PurchaseReturnItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("purchase-returns", "Purchase Returns", "purchase-returns", "supplier", true, false, true, "Post Return", new[] { "goods-receipts" }, true, true);
    protected override Task<List<StockMovement>> BuildMovementsAsync(PurchaseReturn doc, CancellationToken ct) =>
        Task.FromResult(Movements(doc, -1, StockTransactionType.PURCHASE_RETURN, withCost: false));
}

// ======================= Sales =======================
public abstract class SalesDocService<TDoc, TLine>(DocumentDeps d) : DocumentService<TDoc, TLine>(d)
    where TDoc : SalesDocument<TLine>, new() where TLine : DocumentLine, new()
{
    protected override decimal DefaultRate(Product p, TDoc doc) => doc.PriceList == "Wholesale" && p.WholesalePrice > 0 ? p.WholesalePrice : p.SellingPrice;
    protected override async Task ValidateAsync(TDoc doc, CancellationToken ct)
    {
        if (doc.CustomerId is { } cid && doc is SalesInvoice or SalesOrder)
        {
            var c = await Db.Set<Customer>().AsNoTracking().FirstAsync(x => x.Id == cid, ct);
            if (c.CreditLimit > 0)
            {
                var outstanding = await Db.Set<SalesInvoice>().Where(i => i.CustomerId == cid && i.Status == DocumentStatus.Posted && i.Id != doc.Id).SumAsync(i => i.GrandTotal - i.PaidAmount, ct);
                if (outstanding + c.OpeningBalance + doc.GrandTotal > c.CreditLimit)
                    throw AppException.Validation("customerId", $"Credit limit exceeded for {c.Name}: limit {c.CreditLimit:0.00}, outstanding {outstanding + c.OpeningBalance:0.00}.");
            }
        }
    }
}

public class SalesQuotationService(DocumentDeps d) : SalesDocService<SalesQuotation, SalesQuotationItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("sales-quotations", "Sales Quotations", "sales-quotations", "customer", false, false, false, "Finalize", Array.Empty<string>(), false, true);
}

public class SalesOrderService(DocumentDeps d) : SalesDocService<SalesOrder, SalesOrderItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("sales-orders", "Sales Orders", "sales-orders", "customer", true, false, false, "Confirm & Reserve", new[] { "sales-quotations" }, true, true);
    protected override IQueryable<SalesOrder> Scope(IQueryable<SalesOrder> q) => q.Where(o => o.Channel != SalesChannel.Online && o.Channel != SalesChannel.Marketplace);
    protected override object? ListExtra(SalesOrder d) => new { d.Channel, d.FulfilmentStatus, d.ExternalOrderNo, d.TrackingNumber };

    protected override async Task ValidatePartyAsync(SalesOrder doc, CancellationToken ct)
    {
        await base.ValidatePartyAsync(doc, ct);
        if (doc.WarehouseId is null) throw AppException.Validation("warehouseId", "Select the warehouse to reserve/dispatch from.");
    }

    protected override async Task OnPostedAsync(SalesOrder doc, CancellationToken ct)
    {
        foreach (var line in doc.Items)
        {
            var product = line.Product ?? await Db.Set<Product>().FirstAsync(p => p.Id == line.ProductId, ct);
            if (!product.IsStockItem) continue;
            await Deps.Stock.ReserveAsync(line.ProductId, doc.WarehouseId!.Value, line.Quantity, Key, doc.Id, doc.Number, doc.DeliveryDate, $"Line {line.LineNo}", ct);
        }
        if (doc.Channel is SalesChannel.Online or SalesChannel.Marketplace) doc.FulfilmentStatus = FulfilmentStatus.Pending;
    }

    protected override Task OnCancelPostedAsync(SalesOrder doc, CancellationToken ct) =>
        Deps.Stock.ReleaseReservationsAsync(q => q.Where(r => r.ReferenceId == doc.Id), ReservationStatus.Released, ct);

    public override async Task<object> ActionAsync(Guid id, string action, JsonElement body, CancellationToken ct)
    {
        if (action != "fulfilment") return await base.ActionAsync(id, action, body, ct);
        await Deps.Permissions.DemandAsync(Module, PermissionAction.Edit, ct);
        var order = await LoadAsync(id, true, ct);
        if (order.Status is DocumentStatus.Draft or DocumentStatus.Cancelled or DocumentStatus.PendingApproval)
            throw AppException.Validation("status", "Confirm the order before updating fulfilment.");
        var status = body.TryGetProperty("fulfilmentStatus", out var fs) ? Enum.Parse<FulfilmentStatus>(fs.ToString(), true) : order.FulfilmentStatus;
        if (status < order.FulfilmentStatus && status != FulfilmentStatus.Returned) throw AppException.Validation("fulfilmentStatus", "Fulfilment status cannot move backwards.");
        order.FulfilmentStatus = status;
        if (body.TryGetProperty("carrier", out var c)) order.Carrier = c.GetString();
        if (body.TryGetProperty("trackingNumber", out var t)) order.TrackingNumber = t.GetString();
        if (body.TryGetProperty("packageCount", out var p) && p.TryGetInt32(out var pc)) order.PackageCount = pc;
        if (status == FulfilmentStatus.Shipped) order.ShippedAt ??= DateTime.UtcNow;
        if (status == FulfilmentStatus.Delivered) order.DeliveredAt ??= DateTime.UtcNow;
        await Db.SaveChangesAsync(ct);
        return new { order.Id, order.FulfilmentStatus, order.Carrier, order.TrackingNumber };
    }
}

/// <summary>Online / marketplace orders share the SalesOrders table, filtered by channel.</summary>
public class OnlineOrderService(DocumentDeps d) : SalesDocService<SalesOrder, SalesOrderItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("online-orders", "Online Orders", "online-orders", "customer", true, false, false, "Confirm & Reserve", Array.Empty<string>(), true, true);
    protected override IQueryable<SalesOrder> Scope(IQueryable<SalesOrder> q) => q.Where(o => o.Channel == SalesChannel.Online || o.Channel == SalesChannel.Marketplace);
    protected override void InitialiseNew(SalesOrder doc) { doc.Channel = SalesChannel.Online; doc.FulfilmentStatus = FulfilmentStatus.Pending; }
    protected override object? ListExtra(SalesOrder d) => new { d.Channel, d.FulfilmentStatus, d.ExternalOrderNo, d.TrackingNumber, d.Carrier };
    protected override async Task ValidateAsync(SalesOrder doc, CancellationToken ct)
    {
        if (doc.Channel is not (SalesChannel.Online or SalesChannel.Marketplace)) doc.Channel = SalesChannel.Online;
        if (doc.WarehouseId is null) throw AppException.Validation("warehouseId", "Select the fulfilment warehouse.");
        await base.ValidateAsync(doc, ct);
    }
    protected override async Task OnPostedAsync(SalesOrder doc, CancellationToken ct)
    {
        foreach (var line in doc.Items)
            if (line.Product?.IsStockItem ?? true)
                await Deps.Stock.ReserveAsync(line.ProductId, doc.WarehouseId!.Value, line.Quantity, "sales-orders", doc.Id, doc.Number, doc.DeliveryDate, $"Line {line.LineNo}", ct);
        doc.FulfilmentStatus = FulfilmentStatus.Pending;
    }
    protected override Task OnCancelPostedAsync(SalesOrder doc, CancellationToken ct) =>
        Deps.Stock.ReleaseReservationsAsync(q => q.Where(r => r.ReferenceId == doc.Id), ReservationStatus.Released, ct);
    public override async Task<object> ActionAsync(Guid id, string action, JsonElement body, CancellationToken ct)
    {
        await Deps.Permissions.DemandAsync(Module, PermissionAction.Edit, ct);
        var order = await LoadAsync(id, true, ct);
        if (action != "fulfilment") return await base.ActionAsync(id, action, body, ct);
        if (order.Status is DocumentStatus.Draft or DocumentStatus.Cancelled or DocumentStatus.PendingApproval)
            throw AppException.Validation("status", "Confirm the order before updating fulfilment.");
        var status = body.TryGetProperty("fulfilmentStatus", out var fs) ? Enum.Parse<FulfilmentStatus>(fs.ToString(), true) : order.FulfilmentStatus;
        if (status < order.FulfilmentStatus && status != FulfilmentStatus.Returned) throw AppException.Validation("fulfilmentStatus", "Fulfilment status cannot move backwards.");
        order.FulfilmentStatus = status;
        if (body.TryGetProperty("carrier", out var c)) order.Carrier = c.GetString();
        if (body.TryGetProperty("trackingNumber", out var t)) order.TrackingNumber = t.GetString();
        if (body.TryGetProperty("packageCount", out var p) && p.TryGetInt32(out var pc)) order.PackageCount = pc;
        if (status == FulfilmentStatus.Shipped) order.ShippedAt ??= DateTime.UtcNow;
        if (status == FulfilmentStatus.Delivered) order.DeliveredAt ??= DateTime.UtcNow;
        await Db.SaveChangesAsync(ct);
        return new { order.Id, order.FulfilmentStatus, order.Carrier, order.TrackingNumber };
    }
}

public class SalesInvoiceService(DocumentDeps d) : SalesDocService<SalesInvoice, SalesInvoiceItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("sales-invoices", "Sales Invoices", "sales-invoices", "customer", true, false, true, "Post Invoice", new[] { "sales-orders", "delivery-challans", "online-orders" }, false, true);
    protected override bool StrictSourceQuantity => true;
    protected override object? ListExtra(SalesInvoice d) => new { d.PaidAmount, Balance = d.GrandTotal - d.PaidAmount, d.DueDate, d.Channel };

    protected override async Task ValidateAsync(SalesInvoice doc, CancellationToken ct)
    {
        if (doc.SourceDocumentType == "online-orders") doc.SourceDocumentType = "sales-orders";
        await base.ValidateAsync(doc, ct);
        if (doc.DueDate is null && doc.CustomerId is { } cid)
            doc.DueDate = doc.DocumentDate.AddDays(await Db.Set<Customer>().Where(c => c.Id == cid).Select(c => c.CreditDays).FirstAsync(ct));
    }

    protected override async Task<List<StockMovement>> BuildMovementsAsync(SalesInvoice doc, CancellationToken ct)
    {
        if (doc.SourceDocumentType == "delivery-challans") return new(); // stock already issued by the challan
        if (doc.WarehouseId is null) throw AppException.Validation("warehouseId", "Select a warehouse.");
        if (doc.SourceDocumentType == "sales-orders" && doc.SourceDocumentId is { } so)
        {
            // Consume the order's reservations for invoiced quantities.
            foreach (var line in doc.Items)
            {
                var remaining = line.Quantity;
                var reservations = await Db.Set<StockReservation>().Where(r => r.ReferenceId == so && r.ProductId == line.ProductId && r.Status == ReservationStatus.Active).ToListAsync(ct);
                foreach (var r in reservations)
                {
                    if (remaining <= 0) break;
                    var take = Math.Min(r.Quantity, remaining);
                    var bal = await Db.Set<StockBalance>().FirstOrDefaultAsync(b => b.ProductId == r.ProductId && b.WarehouseId == r.WarehouseId, ct);
                    if (bal is not null) bal.ReservedQuantity = Math.Max(0, bal.ReservedQuantity - take);
                    r.Quantity -= take;
                    remaining -= take;
                    if (r.Quantity <= 0) { r.Status = ReservationStatus.Consumed; r.ReleasedAt = DateTime.UtcNow; }
                }
            }
        }
        return Movements(doc, -1, StockTransactionType.SALES, withCost: false);
    }
}

public class DeliveryChallanService(DocumentDeps d) : SalesDocService<DeliveryChallan, DeliveryChallanItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("delivery-challans", "Delivery Challans", "delivery-challans", "customer", true, false, true, "Dispatch", new[] { "sales-orders" }, false, true);
    protected override bool StrictSourceQuantity => true;
    protected override Task<List<StockMovement>> BuildMovementsAsync(DeliveryChallan doc, CancellationToken ct) =>
        Task.FromResult(Movements(doc, -1, StockTransactionType.SALES, withCost: false));
}

public class SalesReturnService(DocumentDeps d) : SalesDocService<SalesReturn, SalesReturnItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("sales-returns", "Sales Returns", "sales-returns", "customer", true, false, true, "Post Return & Credit Note", new[] { "sales-invoices" }, true, true);
    protected override bool StrictSourceQuantity => true;
    protected override object? ListExtra(SalesReturn d) => new { d.CreditNoteNumber, d.RefundedAmount };
    protected override Task<List<StockMovement>> BuildMovementsAsync(SalesReturn doc, CancellationToken ct) =>
        Task.FromResult(doc.Items.Select(i => new StockMovement(i.ProductId, doc.WarehouseId!.Value, i.Quantity, +1, StockTransactionType.SALES_RETURN,
            null, i.BatchNo, i.ManufacturingDate, i.ExpiryDate, i.SerialNumbers, i.LocationId, i.Id)).ToList());
    protected override async Task OnPostedAsync(SalesReturn doc, CancellationToken ct) => doc.CreditNoteNumber = await Deps.Numbering.NextAsync("credit-notes", ct: ct);
}

// ======================= Stock =======================
public abstract class StockEntryServiceBase(DocumentDeps d, StockEntryType type) : DocumentService<StockEntry, StockEntryItem>(d)
{
    protected override IQueryable<StockEntry> Scope(IQueryable<StockEntry> q) => q.Where(e => e.EntryType == type);
    protected override void InitialiseNew(StockEntry doc) => doc.EntryType = type;
    protected override Task ValidateAsync(StockEntry doc, CancellationToken ct) { doc.EntryType = type; return Task.CompletedTask; }
    protected override Task<List<StockMovement>> BuildMovementsAsync(StockEntry doc, CancellationToken ct) => Task.FromResult(type switch
    {
        StockEntryType.Inward => Movements(doc, +1, StockTransactionType.IN, true),
        StockEntryType.Opening => Movements(doc, +1, StockTransactionType.OPENING_STOCK, true),
        _ => Movements(doc, -1, StockTransactionType.OUT, false)
    });
}

public class StockInwardService(DocumentDeps d) : StockEntryServiceBase(d, StockEntryType.Inward)
{
    public override DocumentCapabilities Capabilities { get; } = new("stock-inward", "Stock Inward", "stock-inward", "none", true, false, true, "Post Inward", Array.Empty<string>(), false, true);
}
public class StockOutwardService(DocumentDeps d) : StockEntryServiceBase(d, StockEntryType.Outward)
{
    public override DocumentCapabilities Capabilities { get; } = new("stock-outward", "Stock Outward", "stock-outward", "none", true, false, true, "Post Outward", Array.Empty<string>(), true, false);
}
public class OpeningStockService(DocumentDeps d) : StockEntryServiceBase(d, StockEntryType.Opening)
{
    public override DocumentCapabilities Capabilities { get; } = new("opening-stock", "Opening Stock", "opening-stock", "none", true, false, true, "Post Opening Stock", Array.Empty<string>(), false, true);
}

public class StockAdjustmentService(DocumentDeps d) : DocumentService<StockAdjustment, StockAdjustmentItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("stock-adjustments", "Stock Adjustments", "stock-adjustments", "none", true, false, true, "Post Adjustment", Array.Empty<string>(), true, false);
    protected override Task ValidateAsync(StockAdjustment doc, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(doc.Reason)) throw AppException.Validation("reason", "A reason is required for stock adjustments.");
        return Task.CompletedTask;
    }
    protected override Task<List<StockMovement>> BuildMovementsAsync(StockAdjustment doc, CancellationToken ct)
    {
        var (dir, type) = doc.AdjustmentType switch
        {
            AdjustmentType.Increase => (1, StockTransactionType.ADJUSTMENT),
            AdjustmentType.Decrease => (-1, StockTransactionType.ADJUSTMENT),
            AdjustmentType.Damage => (-1, StockTransactionType.DAMAGE),
            AdjustmentType.Expiry => (-1, StockTransactionType.EXPIRY),
            AdjustmentType.Lost => (-1, StockTransactionType.LOST),
            _ => (0, StockTransactionType.ADJUSTMENT)
        };
        return Task.FromResult(doc.Items.Select(i => new StockMovement(i.ProductId, doc.WarehouseId!.Value, i.Quantity, dir == 0 ? i.Direction : dir, type,
            (dir == 0 ? i.Direction : dir) > 0 && i.Rate > 0 ? i.Rate : null, i.BatchNo, i.ManufacturingDate, i.ExpiryDate, i.SerialNumbers, i.LocationId, i.Id)).ToList());
    }
}

public class StockTransferService(DocumentDeps d) : DocumentService<StockTransfer, StockTransferItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("stock-transfers", "Stock Transfers", "stock-transfers", "none", true, true, true, "Dispatch & Receive", Array.Empty<string>(), true, false);

    protected override Task ValidateAsync(StockTransfer doc, CancellationToken ct)
    {
        if (doc.ToWarehouseId is null) throw AppException.Validation("toWarehouseId", "Select the destination warehouse.");
        if (doc.ToWarehouseId == doc.WarehouseId) throw AppException.Validation("toWarehouseId", "Source and destination warehouses must be different.");
        return Task.CompletedTask;
    }

    protected override async Task OnPostedAsync(StockTransfer doc, CancellationToken ct)
    {
        // Transfers create matching source (OUT) and destination (IN) movements at the same cost and batch.
        var outs = await Db.Set<StockTransaction>().Where(t => t.ReferenceId == doc.Id && t.TransactionType == StockTransactionType.TRANSFER_OUT && !t.IsReversed).ToListAsync(ct);
        var ins = new List<StockMovement>();
        var seq = 0;
        foreach (var o in outs)
        {
            var line = doc.Items.First(i => i.Id == o.ReferenceLineId);
            var layers = Deps.Stock.ConsumedLayers(o.Id);
            if (layers.Count == 0)
                ins.Add(new StockMovement(o.ProductId, doc.ToWarehouseId!.Value, -o.Quantity, +1, StockTransactionType.TRANSFER_IN, o.UnitCost, line.BatchNo, null, null, line.SerialNumbers, null, line.Id, doc.WarehouseId, $"S{seq++}"));
            else
            {
                var first = true;
                foreach (var (layer, qty) in layers)
                {
                    ins.Add(new StockMovement(o.ProductId, doc.ToWarehouseId!.Value, qty, +1, StockTransactionType.TRANSFER_IN, layer.UnitCost, layer.BatchNo, layer.ManufacturingDate, layer.ExpiryDate,
                        first ? line.SerialNumbers : null, null, line.Id, doc.WarehouseId, $"L{seq++}"));
                    first = false;
                }
                var remainder = -o.Quantity - layers.Sum(l => l.qty);
                if (remainder > 0) ins.Add(new StockMovement(o.ProductId, doc.ToWarehouseId!.Value, remainder, +1, StockTransactionType.TRANSFER_IN, o.UnitCost, null, null, null, null, null, line.Id, doc.WarehouseId, $"R{seq++}"));
            }
        }
        // Serial numbers were moved to the destination by the outward movement; avoid re-registering them inward.
        ins = ins.Select(m => m with { SerialNumbers = null }).ToList();
        if (ins.Count > 0) await Deps.Stock.PostAsync(new StockReference(Key, doc.Id, doc.Number, doc.DocumentDate, doc.Remarks, doc.BranchId), ins, ct);
        doc.DispatchedAt = DateTime.UtcNow;
        doc.ReceivedAt = DateTime.UtcNow;
        var users = await Deps.Notifications.UsersWithModuleAsync(doc.OrganisationId, "stock-transfers", PermissionAction.View, ct);
        await Deps.Notifications.NotifyAsync(users, NotificationType.Transfer, "Stock transfer completed", $"{doc.Number} moved {doc.Items.Count} item(s).", "/app/documents/stock-transfers/" + doc.Id, doc.OrganisationId, ct: ct);
    }

    protected override Task<List<StockMovement>> BuildMovementsAsync(StockTransfer doc, CancellationToken ct) =>
        Task.FromResult(doc.Items.Select(i => new StockMovement(i.ProductId, doc.WarehouseId!.Value, i.Quantity, -1, StockTransactionType.TRANSFER_OUT,
            null, i.BatchNo, null, null, i.SerialNumbers, i.LocationId, i.Id, doc.ToWarehouseId)).ToList());

}

public class StockAuditService(DocumentDeps d) : DocumentService<StockAudit, StockAuditItem>(d)
{
    public override DocumentCapabilities Capabilities { get; } = new("stock-audits", "Stock Audits", "stock-audits", "none", true, false, true, "Approve Variance & Adjust", Array.Empty<string>(), true, false);
    protected override object? ListExtra(StockAudit d) => new { d.VarianceValue, d.IsCycleCount };

    protected override async Task ValidateAsync(StockAudit doc, CancellationToken ct)
    {
        // Capture system quantities and variance for counting sheets.
        var ids = doc.Items.Select(i => i.ProductId).ToList();
        var balances = await Db.Set<StockBalance>().AsNoTracking().Where(b => b.WarehouseId == doc.WarehouseId && ids.Contains(b.ProductId)).ToDictionaryAsync(b => b.ProductId, ct);
        decimal variance = 0;
        foreach (var line in doc.Items)
        {
            var bal = balances.GetValueOrDefault(line.ProductId);
            line.SystemQuantity = bal?.Quantity ?? 0;
            line.UnitCost = bal?.AverageCost ?? 0;
            variance += (line.Quantity - line.SystemQuantity.Value) * line.UnitCost;
        }
        doc.VarianceValue = Math.Round(variance, 2);
    }

    protected override Task<List<StockMovement>> BuildMovementsAsync(StockAudit doc, CancellationToken ct) =>
        Task.FromResult(doc.Items.Where(i => i.Quantity != i.SystemQuantity).Select(i =>
        {
            var diff = i.Quantity - (i.SystemQuantity ?? 0);
            return new StockMovement(i.ProductId, doc.WarehouseId!.Value, Math.Abs(diff), diff > 0 ? 1 : -1, StockTransactionType.ADJUSTMENT,
                diff > 0 ? (i.UnitCost > 0 ? i.UnitCost : null) : null, i.BatchNo, null, null, null, i.LocationId, i.Id);
        }).ToList());

    /// <summary>Generates a counting sheet with every product currently stocked in the warehouse (optionally by category).</summary>
    public async Task<object> CountSheetAsync(Guid warehouseId, Guid? categoryId, CancellationToken ct)
    {
        await Deps.Permissions.DemandAsync(Module, PermissionAction.View, ct);
        var q = Db.Set<StockBalance>().AsNoTracking().Include(b => b.Product).Where(b => b.WarehouseId == warehouseId);
        if (categoryId is { } cat) q = q.Where(b => b.Product!.CategoryId == cat);
        return await q.OrderBy(b => b.Product!.Name).Select(b => new { b.ProductId, ProductName = b.Product!.Name, b.Product.Code, SystemQuantity = b.Quantity, b.AverageCost }).ToListAsync(ct);
    }
}
