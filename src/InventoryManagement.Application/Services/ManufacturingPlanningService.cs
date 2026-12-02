using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

/// <summary>Routing (BOM operations on work centres), shop-floor operation tracking and MRP (material requirement planning).</summary>
public class ManufacturingPlanningService(IAppDbContext db, PermissionService permissions, ProductionService production, DocumentRegistry documents)
{
    public record OperationInput(int Sequence, string Name, Guid? WorkCenterId, decimal SetupMinutes, decimal RunMinutesPerUnit);
    public record OperationProgress(decimal Minutes, decimal CompletedQuantity, string? Operator, bool Complete);

    public async Task<object> BomOperationsAsync(Guid bomId, CancellationToken ct)
    {
        await permissions.DemandAsync("bom", PermissionAction.View, ct);
        return await db.Set<BomOperation>().AsNoTracking().Include(o => o.WorkCenter).Where(o => o.BillOfMaterialId == bomId).OrderBy(o => o.Sequence).ToListAsync(ct);
    }

    public async Task<object> SaveBomOperationsAsync(Guid bomId, List<OperationInput> input, CancellationToken ct)
    {
        await permissions.DemandAsync("bom", PermissionAction.Edit, ct);
        if (!await db.Set<BillOfMaterial>().AnyAsync(b => b.Id == bomId, ct)) throw AppException.NotFound("BOM");
        if (input.Any(i => string.IsNullOrWhiteSpace(i.Name))) throw AppException.Validation("operations", "Each operation needs a name.");
        if (input.Any(i => i.SetupMinutes < 0 || i.RunMinutesPerUnit < 0)) throw AppException.Validation("operations", "Times cannot be negative.");
        var wcIds = input.Where(i => i.WorkCenterId != null).Select(i => i.WorkCenterId!.Value).Distinct().ToList();
        if (await db.Set<WorkCenter>().CountAsync(w => wcIds.Contains(w.Id), ct) != wcIds.Count) throw AppException.Validation("operations", "Selected work centre does not exist.");
        db.Set<BomOperation>().RemoveRange(await db.Set<BomOperation>().Where(o => o.BillOfMaterialId == bomId).ToListAsync(ct));
        var seq = 0;
        foreach (var i in input.OrderBy(i => i.Sequence))
            db.Set<BomOperation>().Add(new BomOperation { BillOfMaterialId = bomId, Sequence = (seq += 10), Name = i.Name.Trim(), WorkCenterId = i.WorkCenterId, SetupMinutes = i.SetupMinutes, RunMinutesPerUnit = i.RunMinutesPerUnit });
        await db.SaveChangesAsync(ct);
        return await BomOperationsAsync(bomId, ct);
    }

    /// <summary>Records time / quantity against a production operation; labour cost = minutes × work-centre hourly rate.</summary>
    public async Task<object> ProgressOperationAsync(Guid operationId, OperationProgress input, CancellationToken ct)
    {
        await permissions.DemandAsync("production-orders", PermissionAction.Edit, ct);
        var op = await db.Set<ProductionOperation>().Include(o => o.WorkCenter).FirstOrDefaultAsync(o => o.Id == operationId, ct) ?? throw AppException.NotFound("Operation");
        var order = await db.Set<ProductionOrder>().FirstAsync(o => o.Id == op.ProductionOrderId, ct);
        if (order.Status is not (ProductionStatus.Released or ProductionStatus.InProgress)) throw AppException.Validation("status", "Release the production order first.");
        if (op.Status == "Completed") throw AppException.Validation("status", "Operation is already completed.");
        if (input.Minutes < 0 || input.CompletedQuantity < 0) throw AppException.Validation("minutes", "Values cannot be negative.");
        var previous = await db.Set<ProductionOperation>().Where(o => o.ProductionOrderId == op.ProductionOrderId && o.Sequence < op.Sequence && o.Status != "Completed").AnyAsync(ct);
        if (previous && input.Complete) throw AppException.Validation("sequence", "Complete the previous operations first.");
        op.StartedAt ??= DateTime.UtcNow;
        op.Status = input.Complete ? "Completed" : "InProgress";
        op.ActualMinutes += input.Minutes;
        op.CompletedQuantity = Math.Max(op.CompletedQuantity, input.CompletedQuantity);
        op.Operator = input.Operator ?? op.Operator;
        op.Cost = Math.Round(op.ActualMinutes / 60m * (op.WorkCenter?.CostPerHour ?? 0), 2);
        if (input.Complete) op.CompletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        // Actual routing cost replaces the estimated labour cost of the order.
        var opsCost = await db.Set<ProductionOperation>().Where(o => o.ProductionOrderId == order.Id).SumAsync(o => o.Cost, ct);
        if (opsCost > 0) order.LabourCost = opsCost;
        await db.SaveChangesAsync(ct);
        return new { op.Id, op.Status, op.ActualMinutes, op.Cost, orderLabourCost = order.LabourCost };
    }

    /// <summary>Work-centre load: planned vs actual minutes of open operations and capacity utilisation.</summary>
    public async Task<object> WorkCentreLoadAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("work-centres", PermissionAction.View, ct);
        var centres = await db.Set<WorkCenter>().AsNoTracking().Where(w => w.IsActive).ToListAsync(ct);
        var open = await db.Set<ProductionOperation>().AsNoTracking().Where(o => o.Status != "Completed" && o.WorkCenterId != null).GroupBy(o => o.WorkCenterId)
            .Select(g => new { g.Key, planned = g.Sum(x => x.PlannedMinutes), actual = g.Sum(x => x.ActualMinutes), count = g.Count() }).ToListAsync(ct);
        return centres.Select(w =>
        {
            var l = open.FirstOrDefault(x => x.Key == w.Id);
            var remainingHours = Math.Max(0, ((l?.planned ?? 0) - (l?.actual ?? 0)) / 60m);
            return new { w.Id, w.Code, w.Name, w.CostPerHour, w.CapacityHoursPerDay, openOperations = l?.count ?? 0, remainingHours = Math.Round(remainingHours, 2),
                daysOfWork = w.CapacityHoursPerDay > 0 ? Math.Round(remainingHours / w.CapacityHoursPerDay, 1) : 0 };
        });
    }

    public record MrpLine(Guid ProductId, string Code, string Name, string Action, decimal Demand, decimal Reorder, decimal Available, decimal Incoming, decimal NetRequirement, decimal SuggestedQuantity, Guid? BillOfMaterialId, string Source);

    /// <summary>
    /// MRP: demand = open sales-order quantities + dependent demand of planned production; supply = free stock + open POs + planned production.
    /// Items with an active BOM are suggested for production (and their components exploded), others for purchase.
    /// </summary>
    public async Task<List<MrpLine>> RunMrpAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("mrp", PermissionAction.View, ct);
        var products = await db.Set<Product>().AsNoTracking().Where(p => p.IsActive && p.ProductType != ProductType.Service && p.ProductType != ProductType.NonStock).ToDictionaryAsync(p => p.Id, ct);
        var openStatuses = new[] { DocumentStatus.Posted, DocumentStatus.PartiallyProcessed, DocumentStatus.Approved };
        var soDemand = await db.Set<SalesOrderItem>().Where(i => db.Set<SalesOrder>().Any(o => o.Id == i.DocumentId && openStatuses.Contains(o.Status)))
            .GroupBy(i => i.ProductId).Select(g => new { g.Key, qty = g.Sum(x => x.Quantity - x.ProcessedQuantity) }).ToDictionaryAsync(x => x.Key, x => x.qty, ct);
        var stock = await db.Set<StockBalance>().Where(b => !db.Set<Warehouse>().Any(w => w.Id == b.WarehouseId && w.WarehouseType == "JobWorker"))
            .GroupBy(b => b.ProductId).Select(g => new { g.Key, qty = g.Sum(x => x.Quantity - x.ReservedQuantity) }).ToDictionaryAsync(x => x.Key, x => x.qty, ct);
        var poIncoming = await db.Set<PurchaseOrderItem>().Where(i => db.Set<PurchaseOrder>().Any(o => o.Id == i.DocumentId && openStatuses.Contains(o.Status)))
            .GroupBy(i => i.ProductId).Select(g => new { g.Key, qty = g.Sum(x => x.Quantity - x.ProcessedQuantity) }).ToDictionaryAsync(x => x.Key, x => x.qty, ct);
        var openOrders = await db.Set<ProductionOrder>().AsNoTracking().Include(o => o.Materials)
            .Where(o => o.Status == ProductionStatus.Planned || o.Status == ProductionStatus.Released || o.Status == ProductionStatus.InProgress).ToListAsync(ct);
        var prodIncoming = openOrders.GroupBy(o => o.ProductId).ToDictionary(g => g.Key, g => g.Sum(o => o.PlannedQuantity - o.ProducedQuantity));
        var dependent = openOrders.SelectMany(o => o.Materials).GroupBy(m => m.ProductId).ToDictionary(g => g.Key, g => g.Sum(m => m.RequiredQuantity - m.IssuedQuantity));
        var subcontractIncoming = await db.Set<SubcontractOrder>().Where(o => o.Status != "Completed" && o.Status != "Cancelled").GroupBy(o => o.ProductId)
            .Select(g => new { g.Key, qty = g.Sum(x => x.PlannedQuantity - x.ReceivedQuantity) }).ToDictionaryAsync(x => x.Key, x => x.qty, ct);
        var boms = await db.Set<BillOfMaterial>().AsNoTracking().Include(b => b.Items).Where(b => b.IsActive).ToListAsync(ct);
        var bomByProduct = boms.GroupBy(b => b.ProductId).ToDictionary(g => g.Key, g => g.First());

        var extraDemand = new Dictionary<Guid, decimal>();
        var result = new Dictionary<Guid, MrpLine>();
        // Parents (items with a BOM) are planned first so their components receive exploded demand; leaf items are planned last.
        for (var pass = 0; pass < 3; pass++)
        {
            foreach (var p in products.Values)
            {
                if (result.ContainsKey(p.Id)) continue;
                var isParent = bomByProduct.ContainsKey(p.Id);
                if (pass == 0 && !isParent) continue;
                var demand = soDemand.GetValueOrDefault(p.Id) + dependent.GetValueOrDefault(p.Id) + extraDemand.GetValueOrDefault(p.Id);
                var available = stock.GetValueOrDefault(p.Id);
                var incoming = poIncoming.GetValueOrDefault(p.Id) + prodIncoming.GetValueOrDefault(p.Id) + subcontractIncoming.GetValueOrDefault(p.Id);
                var reorder = p.ReorderLevel;
                var net = demand + reorder - available - incoming;
                if (net <= 0 || (pass < 2 && !isParent)) continue;
                var suggested = Math.Max(net, p.ReorderQuantity);
                var bom = bomByProduct.GetValueOrDefault(p.Id);
                var source = string.Join(", ", new[] { soDemand.ContainsKey(p.Id) ? "sales orders" : null, dependent.ContainsKey(p.Id) || extraDemand.ContainsKey(p.Id) ? "production" : null, reorder > 0 && available + incoming < reorder ? "reorder level" : null }.Where(x => x != null));
                result[p.Id] = new MrpLine(p.Id, p.Code, p.Name, bom is null ? "Purchase" : "Produce", demand, reorder, available, incoming, net, Math.Round(suggested, 4), bom?.Id, source);
                if (bom is not null)
                    foreach (var i in bom.Items)
                        extraDemand[i.ProductId] = extraDemand.GetValueOrDefault(i.ProductId) + Math.Round(i.Quantity * suggested / bom.OutputQuantity * (1 + i.ScrapPercent / 100m), 4);
            }
        }
        return result.Values.OrderBy(r => r.Action).ThenBy(r => r.Name).ToList();
    }

    public record MrpApplyInput(List<MrpApplyLine> Lines, Guid WarehouseId);
    public record MrpApplyLine(Guid ProductId, string Action, decimal Quantity, Guid? BillOfMaterialId);

    /// <summary>Turns MRP suggestions into a draft purchase requisition and planned production orders.</summary>
    public async Task<object> ApplyMrpAsync(MrpApplyInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("mrp", PermissionAction.Add, ct);
        if (input.Lines.Count == 0) throw AppException.Validation("lines", "Select at least one suggestion.");
        var buy = input.Lines.Where(l => l.Action == "Purchase" && l.Quantity > 0).ToList();
        var make = input.Lines.Where(l => l.Action == "Produce" && l.Quantity > 0).ToList();
        object? requisition = null;
        if (buy.Count > 0)
        {
            var doc = new DocumentInput { WarehouseId = input.WarehouseId, Purpose = "MRP suggestion", Remarks = "Generated by MRP run", RequiredBy = DateTime.UtcNow.AddDays(7) };
            doc.Items.AddRange(buy.Select(b => new LineInput { ProductId = b.ProductId, Quantity = b.Quantity }));
            requisition = await documents.Get("purchase-requisitions").CreateAsync(doc, ct);
        }
        var orders = new List<object>();
        foreach (var m in make)
        {
            var o = await production.CreateOrderAsync(new ProductionService.OrderInput(ProductionJobType.Production, m.BillOfMaterialId, m.ProductId, null, m.Quantity, input.WarehouseId, input.WarehouseId,
                DateTime.UtcNow, DateTime.UtcNow.AddDays(7), 0, 0, 0, null, "Generated by MRP run", null), ct);
            orders.Add(new { o.Id, o.Number });
        }
        return new { requisition, productionOrders = orders };
    }
}
