using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

/// <summary>
/// Third-party work orders (job work / subcontracting): raw materials are sent to a job worker on a challan
/// (stock moves to a virtual "job worker" warehouse), finished goods are received back (materials consumed at the
/// job worker, output valued at material + job-work charge), unused material can be returned, and the job worker's
/// service charges are billed through a purchase invoice. ITC-04 lists material sent and received.
/// </summary>
public class SubcontractService(IAppDbContext db, PermissionService permissions, StockService stock, NumberingService numbering, ReferenceValidator refs,
    DocumentRegistry documents, IExportService exporter)
{
    public const string Module = "subcontract-orders";
    public const string JobWorkProductCode = "SVC-JOBWORK";

    public record MaterialInput(Guid ProductId, decimal QuantityPerUnit);
    public record OrderInput(Guid SupplierId, Guid ProductId, Guid? BillOfMaterialId, decimal PlannedQuantity, decimal ServiceRate, Guid WarehouseId, DateTime? DueDate, string? Notes, List<MaterialInput>? Materials);
    public record MoveLine(Guid ProductId, decimal Quantity);
    public record DispatchInput(List<MoveLine>? Lines, string? VehicleNo, string? Remarks);
    public record ReceiptInput(decimal Quantity, string? BatchNo, string? Remarks);

    public async Task<object> ListAsync(ListQuery q, CancellationToken ct)
    {
        await permissions.DemandAsync(Module, PermissionAction.View, ct);
        return await db.Set<SubcontractOrder>().AsNoTracking().Include(o => o.Supplier).Include(o => o.Product)
            .SearchIn(q.Search, "Number", "Notes").ApplyFilters(q.Filters).OrderByDescending(o => o.CreatedAt).ToPagedAsync(q, ct);
    }

    private async Task<SubcontractOrder> LoadAsync(Guid id, CancellationToken ct) =>
        await db.Set<SubcontractOrder>().Include(o => o.Supplier).Include(o => o.Product).Include(o => o.Materials).ThenInclude(m => m.Product).FirstOrDefaultAsync(o => o.Id == id, ct)
        ?? throw AppException.NotFound("Subcontract order");

    public async Task<object> GetAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync(Module, PermissionAction.View, ct);
        var o = await LoadAsync(id, ct);
        var movements = await db.Set<SubcontractMovement>().AsNoTracking().Where(m => m.SubcontractOrderId == id).OrderBy(m => m.MovementDate).ToListAsync(ct);
        var jw = await db.Set<Warehouse>().AsNoTracking().Where(w => w.Id == o.JobWorkerWarehouseId).Select(w => new { w.Id, w.Name, w.Code }).FirstOrDefaultAsync(ct);
        return new { order = o, movements, jobWorkerWarehouse = jw, pendingQuantity = o.PlannedQuantity - o.ReceivedQuantity };
    }

    /// <summary>Each job worker gets a virtual warehouse that holds our material lying at their premises.</summary>
    private async Task<Guid> JobWorkerWarehouseAsync(Supplier supplier, CancellationToken ct)
    {
        var code = ("JW-" + supplier.Code).ToUpperInvariant();
        var wh = await db.Set<Warehouse>().FirstOrDefaultAsync(w => w.Code == code, ct);
        if (wh is not null) return wh.Id;
        wh = new Warehouse { Code = code, Name = $"Job worker – {supplier.Name}", WarehouseType = "JobWorker", City = supplier.City, Address = supplier.Address };
        db.Set<Warehouse>().Add(wh);
        await db.SaveChangesAsync(ct);
        return wh.Id;
    }

    public async Task<SubcontractOrder> CreateAsync(OrderInput input, CancellationToken ct)
    {
        await permissions.DemandAsync(Module, PermissionAction.Add, ct);
        if (input.PlannedQuantity <= 0) throw AppException.Validation("plannedQuantity", "Planned quantity must be positive.");
        if (input.ServiceRate < 0) throw AppException.Validation("serviceRate", "Job-work rate cannot be negative.");
        var supplier = await db.Set<Supplier>().FirstOrDefaultAsync(s => s.Id == input.SupplierId, ct) ?? throw AppException.Validation("supplierId", "Select the job worker (supplier).");
        var order = new SubcontractOrder
        {
            SupplierId = input.SupplierId, ProductId = input.ProductId, BillOfMaterialId = input.BillOfMaterialId, PlannedQuantity = input.PlannedQuantity,
            ServiceRate = input.ServiceRate, WarehouseId = input.WarehouseId, DueDate = input.DueDate, Notes = input.Notes
        };
        await refs.ValidateAsync(order, ct);
        if (input.BillOfMaterialId is { } bomId)
        {
            var bom = await db.Set<BillOfMaterial>().Include(b => b.Items).FirstOrDefaultAsync(b => b.Id == bomId, ct) ?? throw AppException.Validation("billOfMaterialId", "BOM not found.");
            if (bom.ProductId != input.ProductId) throw AppException.Validation("billOfMaterialId", "BOM does not produce the selected product.");
            order.Materials = bom.Items.Select(i => new SubcontractMaterial { ProductId = i.ProductId, QuantityPerUnit = Math.Round(i.Quantity / bom.OutputQuantity * (1 + i.ScrapPercent / 100m), 6) }).ToList();
        }
        else if (input.Materials is { Count: > 0 })
            order.Materials = input.Materials.Select(m => new SubcontractMaterial { ProductId = m.ProductId, QuantityPerUnit = m.QuantityPerUnit }).ToList();
        else throw AppException.Validation("materials", "Select a BOM or add the materials to be sent.");
        if (order.Materials.Any(m => m.QuantityPerUnit <= 0)) throw AppException.Validation("materials", "Material quantities must be positive.");
        if (order.Materials.Any(m => m.ProductId == order.ProductId)) throw AppException.Validation("materials", "The finished product cannot be its own material.");
        foreach (var m in order.Materials)
        {
            m.RequiredQuantity = Math.Round(m.QuantityPerUnit * order.PlannedQuantity, 4);
            await refs.ValidateAsync(m, ct);
        }
        order.JobWorkerWarehouseId = await JobWorkerWarehouseAsync(supplier, ct);
        order.Number = await numbering.NextAsync(Module, ct: ct);
        db.Set<SubcontractOrder>().Add(order);
        await db.SaveChangesAsync(ct);
        return order;
    }

    private async Task<string> MovementNumberAsync(string type, CancellationToken ct) =>
        await numbering.NextAsync(type == "Receipt" ? "subcontract-receipts" : "job-work-challans", ct: ct);

    /// <summary>Sends materials to the job worker (default: everything still pending) on a job-work challan.</summary>
    public async Task<object> DispatchAsync(Guid id, DispatchInput input, CancellationToken ct)
    {
        await permissions.DemandAsync(Module, PermissionAction.Edit, ct);
        return await stock.RunInTransactionAsync(async () =>
        {
            var o = await LoadAsync(id, ct);
            if (o.Status is "Completed" or "Cancelled") throw AppException.Validation("status", $"Order is {o.Status}.");
            var lines = input.Lines is { Count: > 0 }
                ? input.Lines.Where(l => l.Quantity > 0).ToList()
                : o.Materials.Where(m => m.RequiredQuantity > m.SentQuantity).Select(m => new MoveLine(m.ProductId, m.RequiredQuantity - m.SentQuantity)).ToList();
            if (lines.Count == 0) throw AppException.Validation("lines", "Nothing left to send.");
            foreach (var l in lines)
                if (o.Materials.All(m => m.ProductId != l.ProductId)) throw AppException.Validation("lines", "Only the order's materials can be sent.");
            var mv = new SubcontractMovement { SubcontractOrderId = o.Id, MovementType = "Dispatch", Number = await MovementNumberAsync("Dispatch", ct), VehicleNo = input.VehicleNo, Remarks = input.Remarks };
            var value = await MoveAsync(o, mv, lines, o.WarehouseId, o.JobWorkerWarehouseId, ct);
            foreach (var l in lines) o.Materials.First(m => m.ProductId == l.ProductId).SentQuantity += l.Quantity;
            mv.Value = value; mv.Quantity = lines.Sum(l => l.Quantity);
            db.Set<SubcontractMovement>().Add(mv);
            if (o.Status == "Draft") o.Status = "Issued";
            await db.SaveChangesAsync(ct);
            return (object)new { mv.Id, mv.Number, mv.Value, o.Status };
        }, ct);
    }

    /// <summary>Returns unused material from the job worker back to our warehouse.</summary>
    public async Task<object> ReturnAsync(Guid id, DispatchInput input, CancellationToken ct)
    {
        await permissions.DemandAsync(Module, PermissionAction.Edit, ct);
        return await stock.RunInTransactionAsync(async () =>
        {
            var o = await LoadAsync(id, ct);
            var lines = input.Lines is { Count: > 0 } ? input.Lines.Where(l => l.Quantity > 0).ToList()
                : o.Materials.Where(m => m.SentQuantity - m.ConsumedQuantity - m.ReturnedQuantity > 0).Select(m => new MoveLine(m.ProductId, m.SentQuantity - m.ConsumedQuantity - m.ReturnedQuantity)).ToList();
            if (lines.Count == 0) throw AppException.Validation("lines", "No material is lying with the job worker.");
            foreach (var l in lines)
            {
                var m = o.Materials.FirstOrDefault(x => x.ProductId == l.ProductId) ?? throw AppException.Validation("lines", "Only the order's materials can be returned.");
                if (l.Quantity > m.SentQuantity - m.ConsumedQuantity - m.ReturnedQuantity) throw AppException.Validation("lines", $"{m.Product?.Name}: return exceeds quantity lying with the job worker.");
            }
            var mv = new SubcontractMovement { SubcontractOrderId = o.Id, MovementType = "Return", Number = await MovementNumberAsync("Return", ct), VehicleNo = input.VehicleNo, Remarks = input.Remarks };
            mv.Value = await MoveAsync(o, mv, lines, o.JobWorkerWarehouseId, o.WarehouseId, ct);
            mv.Quantity = lines.Sum(l => l.Quantity);
            foreach (var l in lines) o.Materials.First(m => m.ProductId == l.ProductId).ReturnedQuantity += l.Quantity;
            db.Set<SubcontractMovement>().Add(mv);
            await db.SaveChangesAsync(ct);
            return (object)new { mv.Id, mv.Number, mv.Value };
        }, ct);
    }

    private async Task<decimal> MoveAsync(SubcontractOrder o, SubcontractMovement mv, List<MoveLine> lines, Guid from, Guid to, CancellationToken ct)
    {
        var reference = new StockReference(Module, o.Id, mv.Number, mv.MovementDate, $"{mv.MovementType} {o.Number}");
        var outs = await stock.PostAsync(reference, lines.Select((l, i) => new StockMovement(l.ProductId, from, l.Quantity, -1, StockTransactionType.TRANSFER_OUT, CounterWarehouseId: to, KeySuffix: $"{mv.Number}:O{i}")).ToList(), ct);
        var ins = outs.Select((t, i) => new StockMovement(t.ProductId, to, -t.Quantity, +1, StockTransactionType.TRANSFER_IN, t.UnitCost, CounterWarehouseId: from, KeySuffix: $"{mv.Number}:I{i}")).ToList();
        await stock.PostAsync(reference, ins, ct);
        var detail = outs.Select(t => new { t.ProductId, Quantity = -t.Quantity, t.UnitCost, Value = t.TotalCost }).ToList();
        mv.LinesJson = JsonSerializer.Serialize(detail);
        return detail.Sum(d => d.Value);
    }

    /// <summary>Receives finished goods: consumes materials at the job worker and adds output valued at material + job-work charge.</summary>
    public async Task<object> ReceiveAsync(Guid id, ReceiptInput input, CancellationToken ct)
    {
        await permissions.DemandAsync(Module, PermissionAction.Edit, ct);
        return await stock.RunInTransactionAsync(async () =>
        {
            var o = await LoadAsync(id, ct);
            if (o.Status is not ("Issued" or "PartiallyReceived")) throw AppException.Validation("status", "Send materials to the job worker first.");
            if (input.Quantity <= 0) throw AppException.Validation("quantity", "Received quantity must be positive.");
            if (o.ReceivedQuantity + input.Quantity > o.PlannedQuantity * 1.1m) throw AppException.Validation("quantity", "Received quantity exceeds the order quantity (+10% tolerance).");
            var consume = o.Materials.Select(m => (m, qty: Math.Round(m.QuantityPerUnit * input.Quantity, 4))).Where(x => x.qty > 0).ToList();
            foreach (var (m, qty) in consume)
                if (qty > m.SentQuantity - m.ConsumedQuantity - m.ReturnedQuantity + 0.0001m)
                    throw AppException.Validation("quantity", $"{m.Product?.Name}: insufficient material with the job worker ({m.SentQuantity - m.ConsumedQuantity - m.ReturnedQuantity:0.###} available, {qty:0.###} needed).");
            var mv = new SubcontractMovement { SubcontractOrderId = o.Id, MovementType = "Receipt", Number = await MovementNumberAsync("Receipt", ct), Remarks = input.Remarks, Quantity = input.Quantity };
            var reference = new StockReference(Module, o.Id, mv.Number, mv.MovementDate, $"Receipt {o.Number}");
            var txs = await stock.PostAsync(reference, consume.Select((x, i) => new StockMovement(x.m.ProductId, o.JobWorkerWarehouseId, x.qty, -1, StockTransactionType.PRODUCTION_CONSUMPTION, KeySuffix: $"{mv.Number}:C{i}")).ToList(), ct);
            var materialCost = txs.Sum(t => t.TotalCost);
            var serviceCost = Math.Round(o.ServiceRate * input.Quantity, 2);
            var unitCost = Math.Round((materialCost + serviceCost) / input.Quantity, 4);
            await stock.PostAsync(reference, new[] { new StockMovement(o.ProductId, o.WarehouseId, input.Quantity, +1, StockTransactionType.PRODUCTION_OUTPUT, unitCost, input.BatchNo ?? o.Number, DateTime.UtcNow, KeySuffix: $"{mv.Number}:F") }, ct);
            foreach (var (m, qty) in consume) m.ConsumedQuantity += qty;
            o.ReceivedQuantity += input.Quantity;
            o.MaterialCost += materialCost; o.ServiceCost += serviceCost;
            o.Status = o.ReceivedQuantity >= o.PlannedQuantity ? "Completed" : "PartiallyReceived";
            mv.Value = materialCost + serviceCost;
            mv.LinesJson = JsonSerializer.Serialize(new { output = new { o.ProductId, input.Quantity, unitCost }, consumed = txs.Select(t => new { t.ProductId, Quantity = -t.Quantity, t.TotalCost }) });
            db.Set<SubcontractMovement>().Add(mv);
            await db.SaveChangesAsync(ct);
            return (object)new { mv.Id, mv.Number, o.Status, o.ReceivedQuantity, unitCost, materialCost, serviceCost };
        }, ct);
    }

    public async Task<object> CancelAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync(Module, PermissionAction.Delete, ct);
        var o = await LoadAsync(id, ct);
        if (o.Status != "Draft") throw AppException.Validation("status", "Only orders with no material movement can be cancelled. Return the material first and close the order.");
        o.Status = "Cancelled";
        await db.SaveChangesAsync(ct);
        return new { o.Id, o.Status };
    }

    /// <summary>Creates a draft purchase invoice for the job-work charges of the quantity received but not yet billed.</summary>
    public async Task<object> CreateServiceInvoiceAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync(Module, PermissionAction.Edit, ct);
        await permissions.DemandAsync("purchase-invoices", PermissionAction.Add, ct);
        var o = await LoadAsync(id, ct);
        if (o.ServiceCost <= 0) throw AppException.Validation("status", "Receive finished goods before billing job-work charges.");
        if (o.PurchaseInvoiceId is not null) throw AppException.Validation("purchaseInvoiceId", "A job-work invoice has already been created for this order.");
        var service = await db.Set<Product>().FirstOrDefaultAsync(p => p.Code == JobWorkProductCode, ct);
        if (service is null)
        {
            var unit = await db.Set<Unit>().OrderBy(u => u.Code == "NOS" ? 0 : 1).FirstOrDefaultAsync(ct) ?? throw AppException.Validation("unit", "Create at least one unit of measure.");
            service = new Product { Code = JobWorkProductCode, Sku = JobWorkProductCode, Name = "Job work charges", ProductType = ProductType.Service, UnitId = unit.Id, HsnCode = "998898", GstRate = 18 };
            db.Set<Product>().Add(service);
            await db.SaveChangesAsync(ct);
        }
        var input = new DocumentInput
        {
            SupplierId = o.SupplierId, Reference = o.Number, Remarks = $"Job-work charges for {o.Number} – {o.Product?.Name} × {o.ReceivedQuantity:0.###}",
            SourceDocumentType = Module, SourceDocumentNumber = o.Number,
            Items = { new LineInput { ProductId = service.Id, Description = $"Job work: {o.Product?.Name} ({o.Number})", Quantity = o.ReceivedQuantity, Rate = o.ServiceRate, TaxPercent = service.GstRate } }
        };
        var created = await documents.Get("purchase-invoices").CreateAsync(input, ct);
        var docId = (Guid)created.GetType().GetProperty("Id")!.GetValue(created)!;
        o.PurchaseInvoiceId = docId;
        await db.SaveChangesAsync(ct);
        return new { id = docId };
    }

    public async Task<(byte[] content, string fileName)> ChallanPdfAsync(Guid movementId, CancellationToken ct)
    {
        await permissions.DemandAsync(Module, PermissionAction.Print, ct);
        var mv = await db.Set<SubcontractMovement>().AsNoTracking().FirstOrDefaultAsync(m => m.Id == movementId, ct) ?? throw AppException.NotFound("Challan");
        var o = await LoadAsync(mv.SubcontractOrderId, ct);
        var products = await db.Set<Product>().AsNoTracking().ToDictionaryAsync(p => p.Id, p => (p.Name, p.HsnCode), ct);
        var rows = new List<string[]>();
        if (mv.MovementType == "Receipt")
        {
            using var doc = JsonDocument.Parse(mv.LinesJson);
            var output = doc.RootElement.GetProperty("output");
            rows.Add(new[] { products.GetValueOrDefault(o.ProductId).Name ?? "", products.GetValueOrDefault(o.ProductId).HsnCode ?? "", output.GetProperty("Quantity").GetDecimal().ToString("0.###"), "Finished goods received" });
            foreach (var c in doc.RootElement.GetProperty("consumed").EnumerateArray())
            {
                var pid = c.GetProperty("ProductId").GetGuid();
                rows.Add(new[] { products.GetValueOrDefault(pid).Name ?? "", products.GetValueOrDefault(pid).HsnCode ?? "", c.GetProperty("Quantity").GetDecimal().ToString("0.###"), "Material consumed" });
            }
        }
        else
        {
            foreach (var l in JsonSerializer.Deserialize<List<JsonElement>>(mv.LinesJson) ?? new())
            {
                var pid = l.GetProperty("ProductId").GetGuid();
                rows.Add(new[] { products.GetValueOrDefault(pid).Name ?? "", products.GetValueOrDefault(pid).HsnCode ?? "", l.GetProperty("Quantity").GetDecimal().ToString("0.###"), l.GetProperty("Value").GetDecimal().ToString("0.00") });
            }
        }
        var title = mv.MovementType switch { "Dispatch" => "Job Work Delivery Challan (Rule 55)", "Return" => "Material Return Note", _ => "Job Work Goods Receipt" };
        var meta = new Dictionary<string, string>
        {
            ["Challan No"] = mv.Number, ["Date"] = mv.MovementDate.ToString("dd-MMM-yyyy"), ["Work order"] = o.Number, ["Job worker"] = o.Supplier?.Name ?? "",
            ["Job worker GSTIN"] = o.Supplier?.Gstin ?? "-", ["Vehicle"] = mv.VehicleNo ?? "-", ["Purpose"] = "Job work – not a supply (sec. 143 CGST Act)"
        };
        var pdf = BrandingHelper.SimplePdf(exporter, await BrandingHelper.ForOrganisationAsync(db, o.OrganisationId, ct), title, meta, new[] { "Item", "HSN", "Quantity", mv.MovementType == "Receipt" ? "Remarks" : "Value" }, rows);
        return (pdf, $"{mv.Number.Replace('/', '-')}.pdf");
    }

    /// <summary>ITC-04 style register: goods sent to / received back from job workers in a period.</summary>
    public async Task<List<Dictionary<string, object?>>> Itc04Async(DateTime? from, DateTime? to, CancellationToken ct)
    {
        var q = db.Set<SubcontractMovement>().AsNoTracking().AsQueryable();
        if (from is { } f) q = q.Where(m => m.MovementDate >= f);
        if (to is { } t) q = q.Where(m => m.MovementDate < t.AddDays(1));
        var moves = await q.OrderBy(m => m.MovementDate).ToListAsync(ct);
        var orders = await db.Set<SubcontractOrder>().AsNoTracking().Include(o => o.Supplier).Include(o => o.Product).ToDictionaryAsync(o => o.Id, ct);
        var products = await db.Set<Product>().AsNoTracking().ToDictionaryAsync(p => p.Id, ct);
        var rows = new List<Dictionary<string, object?>>();
        foreach (var m in moves)
        {
            var o = orders[m.SubcontractOrderId];
            void Row(Guid productId, decimal qty, decimal value, string nature) => rows.Add(new()
            {
                ["Date"] = m.MovementDate, ["Challan"] = m.Number, ["Order"] = o.Number, ["Job worker"] = o.Supplier?.Name, ["GSTIN"] = o.Supplier?.Gstin,
                ["Nature"] = nature, ["Item"] = products.GetValueOrDefault(productId)?.Name, ["HSN"] = products.GetValueOrDefault(productId)?.HsnCode, ["Quantity"] = qty, ["Value"] = Math.Round(value, 2)
            });
            if (m.MovementType == "Receipt")
            {
                using var doc = JsonDocument.Parse(m.LinesJson);
                var output = doc.RootElement.GetProperty("output");
                Row(o.ProductId, output.GetProperty("Quantity").GetDecimal(), m.Value, "Received back (processed)");
            }
            else
                foreach (var l in JsonSerializer.Deserialize<List<JsonElement>>(m.LinesJson) ?? new())
                    Row(l.GetProperty("ProductId").GetGuid(), l.GetProperty("Quantity").GetDecimal(), l.GetProperty("Value").GetDecimal(), m.MovementType == "Dispatch" ? "Sent to job worker" : "Returned unprocessed");
        }
        return rows;
    }
}

public static class BrandingHelper
{
    public static async Task<ExportBranding> ForOrganisationAsync(IAppDbContext db, Guid organisationId, CancellationToken ct)
    {
        var org = await db.Set<Organisation>().AsNoTracking().FirstAsync(o => o.Id == organisationId, ct);
        return new ExportBranding(org.Name, org.LogoUrl, org.PrimaryColor, string.Join(", ", new[] { org.Address, org.City, org.State }.Where(x => !string.IsNullOrWhiteSpace(x))), org.Gstin);
    }

    public static byte[] SimplePdf(IExportService exporter, ExportBranding branding, string title, Dictionary<string, string> meta, string[] headers, List<string[]> rows)
    {
        var data = new ReportData { Code = "doc", Title = title, AppliedFilters = meta };
        data.Columns = headers.Select((h, i) => new ReportColumn("c" + i, h)).ToList();
        data.Rows = rows.Select(r => r.Select((v, i) => (key: "c" + i, v)).ToDictionary(x => x.key, x => (object?)x.v)).ToList();
        return exporter.ToPdf(data, branding);
    }
}
