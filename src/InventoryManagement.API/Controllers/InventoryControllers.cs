using System.Text.Json;
using InventoryManagement.API.Infrastructure;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.API.Controllers;

/// <summary>Generic master data API (categories, brands, units, warehouses, suppliers, customers, branches, departments...).</summary>
[ApiController, Authorize]
[Route("api/v1/masters/{resource}")]
public class MastersController(MasterDataService masters) : ControllerBase
{
    [HttpGet] public Task<PagedResult<object>> List(string resource, CancellationToken ct) => masters.ListAsync(resource, QueryBuilder.FromRequest(Request), ct);
    [HttpGet("{id:guid}")] public Task<object> Get(string resource, Guid id, CancellationToken ct) => masters.GetAsync(resource, id, ct);
    [HttpPost] public Task<object> Create(string resource, JsonElement body, CancellationToken ct) => masters.CreateAsync(resource, body, ct);
    [HttpPut("{id:guid}")] public Task<object> Update(string resource, Guid id, JsonElement body, CancellationToken ct) => masters.UpdateAsync(resource, id, body, ct);
    [HttpDelete("{id:guid}")] public async Task<IActionResult> Delete(string resource, Guid id, CancellationToken ct) { await masters.DeleteAsync(resource, id, ct); return Ok(); }

    [HttpGet("export")]
    public async Task<IActionResult> Export(string resource, [FromQuery] string format = "xlsx", CancellationToken ct = default)
    {
        var (content, type, name) = await masters.ExportAsync(resource, QueryBuilder.FromRequest(Request), format, ct);
        return File(content, type, name);
    }

    [HttpPost("import"), RequestSizeLimit(10_000_000)]
    public async Task<object> Import(string resource, IFormFile file, CancellationToken ct)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".csv" or ".xlsx")) throw AppException.Validation("file", "Upload a .csv or .xlsx file.");
        await using var s = file.OpenReadStream();
        return await masters.ImportAsync(resource, s, file.FileName, ct);
    }
}

[ApiController, Authorize]
[Route("api/v1/products")]
public class ProductsController(IAppDbContext db, PermissionService permissions, ReferenceValidator refs, NumberingService numbering) : ControllerBase
{
    /// <summary>Barcode / QR / SKU / code lookup used by scanners, POS and barcode-based stock operations.</summary>
    [HttpGet("lookup")]
    public async Task<object> Lookup([FromQuery] string code, [FromQuery] Guid? warehouseId, CancellationToken ct)
    {
        await permissions.CurrentAsync(ct);
        var c = (code ?? "").Trim();
        if (c.StartsWith("IMOS:")) c = c[5..]; // QR payload prefix
        var upper = c.ToUpperInvariant();
        var product = await db.Set<Product>().AsNoTracking().Include(p => p.Unit).FirstOrDefaultAsync(p => p.Barcode == c || p.Sku == upper || p.Code == upper, ct);
        decimal pack = 1;
        if (product is null)
        {
            var pb = await db.Set<ProductBarcode>().AsNoTracking().FirstOrDefaultAsync(b => b.Barcode == c, ct);
            if (pb is not null) { product = await db.Set<Product>().AsNoTracking().Include(p => p.Unit).FirstAsync(p => p.Id == pb.ProductId, ct); pack = pb.PackQuantity; }
        }
        if (product is null)
        {
            var sn = await db.Set<ProductSerialNumber>().AsNoTracking().FirstOrDefaultAsync(s => s.SerialNo == c || s.Imei == c, ct);
            if (sn is not null) return new { product = await db.Set<Product>().AsNoTracking().FirstAsync(p => p.Id == sn.ProductId, ct), packQuantity = 1, serial = sn };
            throw AppException.NotFound($"Product with code '{c}'");
        }
        var stock = warehouseId is { } w ? await db.Set<StockBalance>().Where(b => b.ProductId == product.Id && b.WarehouseId == w).Select(b => (decimal?)b.Quantity).FirstOrDefaultAsync(ct) ?? 0
            : await db.Set<StockBalance>().Where(b => b.ProductId == product.Id).SumAsync(b => b.Quantity, ct);
        return new { product, packQuantity = pack, stock };
    }

    [HttpGet("{id:guid}/stock")]
    public async Task<object> Stock(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("products", PermissionAction.View, ct);
        return await db.Set<StockBalance>().AsNoTracking().Include(b => b.Warehouse).Where(b => b.ProductId == id)
            .Select(b => new { b.WarehouseId, Warehouse = b.Warehouse!.Name, b.Quantity, b.ReservedQuantity, b.AverageCost, b.TotalValue, b.LastMovementAt }).ToListAsync(ct);
    }

    public record BarcodeInput(string Barcode, string? Symbology, decimal PackQuantity);
    [HttpPost("{id:guid}/barcodes")]
    public async Task<object> AddBarcode(Guid id, BarcodeInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("products", PermissionAction.Edit, ct);
        if (!await db.Set<Product>().AnyAsync(p => p.Id == id, ct)) throw AppException.NotFound("Product");
        if (string.IsNullOrWhiteSpace(input.Barcode)) throw AppException.Validation("barcode", "Barcode is required.");
        if (await db.Set<ProductBarcode>().AnyAsync(b => b.Barcode == input.Barcode, ct) || await db.Set<Product>().AnyAsync(p => p.Barcode == input.Barcode, ct))
            throw AppException.Validation("barcode", "Barcode already in use.");
        var b = new ProductBarcode { ProductId = id, Barcode = input.Barcode.Trim(), Symbology = input.Symbology ?? "CODE128", PackQuantity = input.PackQuantity <= 0 ? 1 : input.PackQuantity };
        db.Set<ProductBarcode>().Add(b);
        await db.SaveChangesAsync(ct);
        return b;
    }

    [HttpDelete("{id:guid}/barcodes/{barcodeId:guid}")]
    public async Task<IActionResult> DeleteBarcode(Guid id, Guid barcodeId, CancellationToken ct)
    {
        await permissions.DemandAsync("products", PermissionAction.Edit, ct);
        var b = await db.Set<ProductBarcode>().FirstOrDefaultAsync(x => x.Id == barcodeId && x.ProductId == id, ct) ?? throw AppException.NotFound("Barcode");
        db.Set<ProductBarcode>().Remove(b);
        await db.SaveChangesAsync(ct);
        return Ok();
    }

    /// <summary>Generates an EAN-13 compatible internal barcode for a product without one.</summary>
    [HttpPost("{id:guid}/generate-barcode")]
    public async Task<object> GenerateBarcode(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("barcodes", PermissionAction.Add, ct);
        var p = await db.Set<Product>().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Product");
        if (!string.IsNullOrWhiteSpace(p.Barcode)) return new { p.Barcode };
        string code;
        do
        {
            var digits = "2" + string.Concat(Enumerable.Range(0, 11).Select(_ => Random.Shared.Next(0, 10)));
            var sum = digits.Select((ch, i) => (ch - '0') * (i % 2 == 0 ? 1 : 3)).Sum();
            code = digits + ((10 - sum % 10) % 10);
        } while (await db.Set<Product>().AnyAsync(x => x.Barcode == code, ct));
        p.Barcode = code;
        await db.SaveChangesAsync(ct);
        return new { p.Barcode };
    }

    public record ComponentInput(Guid ComponentProductId, decimal Quantity);
    [HttpPut("{id:guid}/components")]
    public async Task<object> SetComponents(Guid id, List<ComponentInput> input, CancellationToken ct)
    {
        await permissions.DemandAsync("products", PermissionAction.Edit, ct);
        var p = await db.Set<Product>().Include(x => x.Components).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Product");
        if (input.Any(c => c.ComponentProductId == id)) throw AppException.Validation("components", "A product cannot contain itself.");
        if (input.Any(c => c.Quantity <= 0)) throw AppException.Validation("components", "Component quantities must be positive.");
        db.Set<ProductComponent>().RemoveRange(p.Components);
        foreach (var c in input)
        {
            var comp = new ProductComponent { ProductId = id, ComponentProductId = c.ComponentProductId, Quantity = c.Quantity };
            await refs.ValidateAsync(comp, ct);
            db.Set<ProductComponent>().Add(comp);
        }
        if (input.Count > 0) p.ProductType = ProductType.Composite;
        await db.SaveChangesAsync(ct);
        return new { count = input.Count };
    }

    public record VariantInput(Dictionary<string, List<string>> Attributes);
    /// <summary>Generates variant products (one per attribute combination) under a parent product.</summary>
    [HttpPost("{id:guid}/variants")]
    public async Task<object> GenerateVariants(Guid id, VariantInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("products", PermissionAction.Add, ct);
        var parent = await db.Set<Product>().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Product");
        IEnumerable<Dictionary<string, string>> combos = new[] { new Dictionary<string, string>() };
        foreach (var (attr, values) in input.Attributes.Where(a => a.Value.Count > 0))
            combos = combos.SelectMany(c => values.Select(v => new Dictionary<string, string>(c) { [attr] = v.Trim() }));
        var created = new List<object>();
        foreach (var combo in combos.Where(c => c.Count > 0))
        {
            var suffix = string.Join("-", combo.Values).ToUpperInvariant().Replace(' ', '_');
            var sku = $"{parent.Sku}-{suffix}";
            if (await db.Set<Product>().AnyAsync(p => p.Sku == sku, ct)) continue;
            var v = new Product
            {
                Name = $"{parent.Name} ({string.Join(", ", combo.Select(kv => $"{kv.Key}: {kv.Value}"))})", Code = await numbering.NextAsync("Product", false, ct), Sku = sku,
                ProductType = ProductType.Variant, ParentProductId = parent.Id, VariantAttributesJson = JsonSerializer.Serialize(combo), CategoryId = parent.CategoryId, BrandId = parent.BrandId,
                UnitId = parent.UnitId, HsnCode = parent.HsnCode, GstRate = parent.GstRate, PurchasePrice = parent.PurchasePrice, SellingPrice = parent.SellingPrice, Mrp = parent.Mrp,
                WholesalePrice = parent.WholesalePrice, ReorderLevel = parent.ReorderLevel, MinimumStock = parent.MinimumStock, TrackBatch = parent.TrackBatch, TrackSerial = parent.TrackSerial, TrackExpiry = parent.TrackExpiry
            };
            db.Set<Product>().Add(v);
            created.Add(new { v.Id, v.Name, v.Sku });
        }
        await db.SaveChangesAsync(ct);
        return created;
    }

    [HttpGet("{id:guid}/variants")]
    public async Task<object> Variants(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("products", PermissionAction.View, ct);
        return await db.Set<Product>().AsNoTracking().Where(p => p.ParentProductId == id).ToListAsync(ct);
    }
}

[ApiController, Authorize]
[Route("api/v1/stock")]
public class StockController(IAppDbContext db, PermissionService permissions, StockService stock) : ControllerBase
{
    [HttpGet("balances")]
    public async Task<object> Balances(CancellationToken ct)
    {
        var access = await permissions.DemandAsync("stock-balances", PermissionAction.View, ct);
        var q = QueryBuilder.FromRequest(Request);
        var query = db.Set<StockBalance>().AsNoTracking().Include(b => b.Product).ThenInclude(p => p!.Category).Include(b => b.Warehouse).AsQueryable();
        if (PermissionService.AllowedWarehouses(access) is { } allowed) query = query.Where(b => allowed.Contains(b.WarehouseId));
        if (q.Filters.TryGetValue("warehouseId", out var w) && Guid.TryParse(w, out var wid)) query = query.Where(b => b.WarehouseId == wid);
        if (q.Filters.TryGetValue("categoryId", out var c) && Guid.TryParse(c, out var cid)) query = query.Where(b => b.Product!.CategoryId == cid);
        if (q.Filters.TryGetValue("productId", out var p) && Guid.TryParse(p, out var pid)) query = query.Where(b => b.ProductId == pid);
        if (q.Filters.TryGetValue("nonZero", out var nz) && nz == "true") query = query.Where(b => b.Quantity != 0);
        if (!string.IsNullOrWhiteSpace(q.Search)) { var s = q.Search.ToLower(); query = query.Where(b => b.Product!.Name.ToLower().Contains(s) || b.Product.Code.ToLower().Contains(s) || b.Product.Sku.ToLower().Contains(s)); }
        var page = await query.OrderBy(b => b.Product!.Name).ToPagedAsync(q, ct);
        return new
        {
            page.Total, page.Page, page.PageSize, page.TotalPages,
            Items = page.Items.Select(b => new
            {
                b.Id, b.ProductId, Product = b.Product!.Name, b.Product.Code, b.Product.Sku, Category = b.Product.Category?.Name, b.WarehouseId, Warehouse = b.Warehouse!.Name,
                b.Quantity, b.ReservedQuantity, Available = b.Quantity - b.ReservedQuantity, b.AverageCost, b.TotalValue, b.LastMovementAt, b.Product.ReorderLevel,
                IsLow = b.Quantity <= b.Product.ReorderLevel && b.Product.ReorderLevel > 0
            }),
            totals = new { quantity = await query.SumAsync(b => (decimal?)b.Quantity, ct) ?? 0, value = await query.SumAsync(b => (decimal?)b.TotalValue, ct) ?? 0 }
        };
    }

    [HttpGet("ledger")]
    public async Task<object> Ledger(CancellationToken ct)
    {
        var access = await permissions.DemandAsync("stock-ledger", PermissionAction.View, ct);
        var q = QueryBuilder.FromRequest(Request);
        var query = db.Set<StockTransaction>().AsNoTracking().Include(t => t.Product).Include(t => t.Warehouse).AsQueryable();
        if (PermissionService.AllowedWarehouses(access) is { } allowed) query = query.Where(t => allowed.Contains(t.WarehouseId));
        if (q.DateFrom is { } f) query = query.Where(t => t.TransactionDate >= f);
        if (q.DateTo is { } to) query = query.Where(t => t.TransactionDate < to.AddDays(1));
        query = query.ApplyFilters(q.Filters).SearchIn(q.Search, "ReferenceNumber", "BatchNo", "SerialNumbers", "Reason");
        var page = await query.OrderByDescending(t => t.TransactionDate).ThenByDescending(t => t.CreatedAt).ToPagedAsync(q, ct);
        return new
        {
            page.Total, page.Page, page.PageSize, page.TotalPages,
            Items = page.Items.Select(t => new
            {
                t.Id, t.TransactionDate, t.TransactionType, t.ProductId, Product = t.Product!.Name, t.Product.Code, t.WarehouseId, Warehouse = t.Warehouse!.Name, t.Quantity, t.UnitCost, t.TotalCost,
                t.BalanceAfter, t.ValueAfter, t.BatchNo, t.SerialNumbers, t.ReferenceType, t.ReferenceId, t.ReferenceNumber, t.Reason, t.IsReversed, t.ReversalOfId, t.CreatedBy, t.CreatedAt
            })
        };
    }

    [HttpGet("batches")]
    public async Task<object> Batches(CancellationToken ct)
    {
        await permissions.DemandAsync("batches", PermissionAction.View, ct);
        var q = QueryBuilder.FromRequest(Request);
        var query = db.Set<StockBatch>().AsNoTracking().Include(b => b.Product).Include(b => b.Warehouse).AsQueryable();
        if (!(q.Filters.TryGetValue("all", out var all) && all == "true")) query = query.Where(b => b.QuantityAvailable > 0);
        q.Filters.Remove("all");
        if (q.Filters.TryGetValue("expiringDays", out var ed) && int.TryParse(ed, out var days)) { var until = DateTime.UtcNow.AddDays(days); query = query.Where(b => b.ExpiryDate != null && b.ExpiryDate <= until); q.Filters.Remove("expiringDays"); }
        query = query.ApplyFilters(q.Filters).SearchIn(q.Search, "BatchNo");
        return await query.OrderBy(b => b.ExpiryDate == null).ThenBy(b => b.ExpiryDate).ThenBy(b => b.ReceivedAt).ToPagedAsync(q, ct);
    }

    public record RecallInput(string Reason);
    /// <summary>Batch recall: blocks the batch from sales issue across all warehouses and notifies stock users.</summary>
    [HttpPost("batches/recall")]
    public async Task<object> Recall([FromQuery] Guid productId, [FromQuery] string batchNo, RecallInput input, [FromServices] NotificationService notifications, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("batches", PermissionAction.Edit, ct);
        var batches = await db.Set<StockBatch>().Include(b => b.Product).Where(b => b.ProductId == productId && b.BatchNo == batchNo).ToListAsync(ct);
        if (batches.Count == 0) throw AppException.NotFound("Batch");
        foreach (var b in batches) { b.IsRecalled = true; b.RecallReason = input.Reason; }
        await db.SaveChangesAsync(ct);
        var users = await notifications.UsersWithModuleAsync(access.OrganisationId!.Value, "batches", PermissionAction.View, ct);
        await notifications.NotifyAsync(users, NotificationType.Warning, "Batch recalled", $"{batches[0].Product!.Name} batch {batchNo} recalled: {input.Reason}", "/app/batches", access.OrganisationId, ct: ct);
        var sold = await db.Set<StockTransaction>().Where(t => t.ProductId == productId && t.BatchNo != null && t.BatchNo.Contains(batchNo) && t.TransactionType == StockTransactionType.SALES)
            .Select(t => new { t.ReferenceNumber, t.TransactionDate, t.Quantity }).ToListAsync(ct);
        return new { recalled = batches.Count, availableQuantity = batches.Sum(b => b.QuantityAvailable), soldTransactions = sold };
    }

    [HttpGet("serials")]
    public async Task<object> Serials(CancellationToken ct)
    {
        await permissions.DemandAsync("batches", PermissionAction.View, ct);
        var q = QueryBuilder.FromRequest(Request);
        return await db.Set<ProductSerialNumber>().AsNoTracking().Include(s => s.Product).ApplyFilters(q.Filters).SearchIn(q.Search, "SerialNo", "Imei").OrderBy(s => s.SerialNo).ToPagedAsync(q, ct);
    }

    [HttpGet("reorder")]
    public async Task<object> Reorder(CancellationToken ct)
    {
        await permissions.DemandAsync("reorder", PermissionAction.View, ct);
        var stockQ = db.Set<StockBalance>().GroupBy(b => b.ProductId).Select(g => new { g.Key, Qty = g.Sum(x => x.Quantity), Reserved = g.Sum(x => x.ReservedQuantity) });
        var rows = await db.Set<Product>().AsNoTracking().Where(p => p.IsActive && p.ReorderLevel > 0 && p.ProductType != ProductType.Service && p.ProductType != ProductType.NonStock)
            .Select(p => new { p.Id, p.Name, p.Code, p.ReorderLevel, p.ReorderQuantity, p.MinimumStock, p.MaximumStock, p.PurchasePrice, Stock = stockQ.Where(s => s.Key == p.Id).Select(s => s.Qty).FirstOrDefault(), Reserved = stockQ.Where(s => s.Key == p.Id).Select(s => s.Reserved).FirstOrDefault() })
            .ToListAsync(ct);
        var pendingPo = await db.Set<PurchaseOrderItem>().Where(i => db.Set<PurchaseOrder>().Any(o => o.Id == i.DocumentId && (o.Status == DocumentStatus.Posted || o.Status == DocumentStatus.PartiallyProcessed || o.Status == DocumentStatus.Approved)))
            .GroupBy(i => i.ProductId).Select(g => new { g.Key, Qty = g.Sum(i => i.Quantity - i.ProcessedQuantity) }).ToDictionaryAsync(x => x.Key, x => x.Qty, ct);
        return rows.Where(r => r.Stock - r.Reserved <= r.ReorderLevel).Select(r =>
        {
            var onOrder = pendingPo.GetValueOrDefault(r.Id);
            var target = r.MaximumStock > 0 ? r.MaximumStock : r.ReorderLevel + Math.Max(r.ReorderQuantity, r.ReorderLevel);
            var suggested = Math.Max(0, target - (r.Stock - r.Reserved) - onOrder);
            return new { r.Id, r.Name, r.Code, r.Stock, r.Reserved, Available = r.Stock - r.Reserved, r.ReorderLevel, r.MinimumStock, OnOrder = onOrder, Suggested = suggested, EstimatedCost = suggested * r.PurchasePrice, Severity = r.Stock <= 0 ? "out" : r.Stock <= r.MinimumStock ? "critical" : "low" };
        }).OrderBy(r => r.Available);
    }

    [HttpGet("reservations")]
    public async Task<object> Reservations(CancellationToken ct)
    {
        await permissions.DemandAsync("stock-reservations", PermissionAction.View, ct);
        var q = QueryBuilder.FromRequest(Request);
        return await db.Set<StockReservation>().AsNoTracking().Include(r => r.Product).ApplyFilters(q.Filters).SearchIn(q.Search, "ReferenceNumber", "Notes").OrderByDescending(r => r.CreatedAt).ToPagedAsync(q, ct);
    }

    public record ReservationInput(Guid ProductId, Guid WarehouseId, decimal Quantity, DateTime? ExpiresAt, string? Reference, string? Notes);
    [HttpPost("reservations")]
    public async Task<object> Reserve(ReservationInput input, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("stock-reservations", PermissionAction.Add, ct);
        PermissionService.EnsureWarehouse(access, input.WarehouseId);
        return await stock.RunInTransactionAsync(async () => (object)await stock.ReserveAsync(input.ProductId, input.WarehouseId, input.Quantity, "Manual", null, input.Reference, input.ExpiresAt, input.Notes, ct), ct);
    }

    [HttpPost("reservations/{id:guid}/release")]
    public async Task<IActionResult> Release(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("stock-reservations", PermissionAction.Edit, ct);
        await stock.RunInTransactionAsync(async () => { await stock.ReleaseReservationsAsync(q => q.Where(r => r.Id == id), ReservationStatus.Released, ct); return true; }, ct);
        return Ok();
    }
}

[ApiController, Authorize]
[Route("api/v1/documents")]
public class DocumentsController(DocumentRegistry registry, ApprovalService approvals, IServiceProvider sp) : ControllerBase
{
    [HttpGet("types")]
    public IEnumerable<DocumentCapabilities> Types() => registry.All();

    [HttpGet("{type}")] public Task<PagedResult<object>> List(string type, CancellationToken ct) => registry.Get(type).ListAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpGet("{type}/{id:guid}")] public Task<object> Get(string type, Guid id, CancellationToken ct) => registry.Get(type).GetAsync(id, ct);
    [HttpPost("{type}")] public Task<object> Create(string type, DocumentInput input, CancellationToken ct) => registry.Get(type).CreateAsync(input, ct);
    [HttpPut("{type}/{id:guid}")] public Task<object> Update(string type, Guid id, DocumentInput input, CancellationToken ct) => registry.Get(type).UpdateAsync(id, input, ct);
    [HttpDelete("{type}/{id:guid}")] public async Task<IActionResult> Delete(string type, Guid id, CancellationToken ct) { await registry.Get(type).DeleteAsync(id, ct); return Ok(); }
    [HttpPost("{type}/{id:guid}/submit")] public Task<object> Submit(string type, Guid id, CancellationToken ct) => registry.Get(type).SubmitAsync(id, ct);
    [HttpPost("{type}/{id:guid}/post")] public Task<object> Post(string type, Guid id, CancellationToken ct) => registry.Get(type).PostAsync(id, ct);

    public record CancelInput(string? Reason);
    [HttpPost("{type}/{id:guid}/cancel")] public Task<object> Cancel(string type, Guid id, CancelInput input, CancellationToken ct) => registry.Get(type).CancelAsync(id, input.Reason, ct);
    [HttpPost("{type}/{id:guid}/actions/{action}")] public Task<object> Action(string type, Guid id, string action, JsonElement body, CancellationToken ct) => registry.Get(type).ActionAsync(id, action, body, ct);
    [HttpGet("{type}/{id:guid}/pending-lines")] public Task<object> PendingLines(string type, Guid id, CancellationToken ct) => registry.Get(type).PendingLinesAsync(id, ct);

    [HttpGet("{type}/{id:guid}/pdf")]
    public async Task<IActionResult> Pdf(string type, Guid id, CancellationToken ct)
    {
        var (content, name) = await registry.Get(type).PdfAsync(id, ct);
        return File(content, "application/pdf", name);
    }

    [HttpGet("purchase-quotations/compare/{requisitionId:guid}")]
    public Task<object> Compare(Guid requisitionId, CancellationToken ct) => sp.GetRequiredService<PurchaseQuotationService>().CompareAsync(requisitionId, ct);

    [HttpGet("stock-audits/count-sheet")]
    public Task<object> CountSheet([FromQuery] Guid warehouseId, [FromQuery] Guid? categoryId, CancellationToken ct) => sp.GetRequiredService<StockAuditService>().CountSheetAsync(warehouseId, categoryId, ct);

    [HttpGet("{type}/{id:guid}/approvals")] public Task<object> ApprovalHistory(string type, Guid id, CancellationToken ct) => approvals.HistoryAsync(type, id, ct);
}
