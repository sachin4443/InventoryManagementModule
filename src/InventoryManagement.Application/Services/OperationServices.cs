using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

// ================= Assets =================
public class AssetService(IAppDbContext db, PermissionService permissions, ApprovalService approvals, NotificationService notifications, ICurrentUser current, FinanceService finance) : IApprovalTarget
{
    public record AssignInput(Guid AssetId, Guid? EmployeeId, Guid? DepartmentId, DateTime? ExpectedReturnDate, string? Remarks);
    public record ReturnInput(string? Condition, string? Remarks);
    public record TransferInput(Guid AssetId, Guid? ToBranchId, Guid? ToDepartmentId, string? ToLocation, string? Reason);
    public record DisposalInput(Guid AssetId, DateTime? DisposalDate, string Method, decimal SaleAmount, string? Reason);

    public async Task<object> AssignmentsAsync(ListQuery q, CancellationToken ct)
    {
        await permissions.DemandAsync("asset-assignments", PermissionAction.View, ct);
        var query = db.Set<AssetAssignment>().AsNoTracking().Include(a => a.Asset).Include(a => a.Employee).ApplyFilters(q.Filters);
        if (!string.IsNullOrWhiteSpace(q.Search)) { var s = q.Search.ToLower(); query = query.Where(a => a.Asset!.Name.ToLower().Contains(s) || a.Asset.AssetCode.ToLower().Contains(s) || a.Employee!.FullName.ToLower().Contains(s)); }
        return await query.OrderByDescending(a => a.AssignedAt).ToPagedAsync(q, ct);
    }

    public async Task<object> AssignAsync(AssignInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("asset-assignments", PermissionAction.Add, ct);
        var asset = await db.Set<Asset>().FirstOrDefaultAsync(a => a.Id == input.AssetId, ct) ?? throw AppException.NotFound("Asset");
        if (asset.Status != AssetStatus.Available) throw AppException.Validation("assetId", $"Asset is {asset.Status} and cannot be assigned.");
        if (input.EmployeeId is null && input.DepartmentId is null) throw AppException.Validation("employeeId", "Select an employee or department.");
        EmployeeProfile? emp = null;
        if (input.EmployeeId is { } eid) emp = await db.Set<EmployeeProfile>().FirstOrDefaultAsync(e => e.Id == eid, ct) ?? throw AppException.Validation("employeeId", "Employee not found.");
        if (input.DepartmentId is { } did && !await db.Set<Department>().AnyAsync(d => d.Id == did, ct)) throw AppException.Validation("departmentId", "Department not found.");
        var assignment = new AssetAssignment
        {
            AssetId = asset.Id, EmployeeId = input.EmployeeId, DepartmentId = input.DepartmentId ?? emp?.DepartmentId,
            ExpectedReturnDate = input.ExpectedReturnDate, Remarks = input.Remarks, IsActive = true
        };
        db.Set<AssetAssignment>().Add(assignment);
        await db.SaveChangesAsync(ct);
        var needsApproval = await approvals.StartAsync("asset-assignments", assignment.Id, asset.AssetCode, asset.PurchaseCost, ct);
        if (needsApproval)
        {
            asset.Status = AssetStatus.Available;
            assignment.IsActive = false;
            assignment.Remarks = (assignment.Remarks + " [Pending approval]").Trim();
        }
        else Complete(asset, assignment);
        await db.SaveChangesAsync(ct);
        if (!needsApproval && emp?.UserId is { } uid)
            await notifications.NotifyAsync(new[] { uid }, NotificationType.Info, "Asset assigned to you", $"{asset.Name} ({asset.AssetCode}) has been assigned to you.", "/app/assets", current.OrganisationId, ct: ct);
        return new { assignment.Id, pendingApproval = needsApproval };
    }

    private static void Complete(Asset asset, AssetAssignment a)
    {
        asset.Status = AssetStatus.Assigned;
        asset.AssignedEmployeeId = a.EmployeeId;
        asset.DepartmentId = a.DepartmentId ?? asset.DepartmentId;
        a.IsActive = true;
        a.AssignedAt = DateTime.UtcNow;
    }

    public async Task ReturnAsync(Guid assignmentId, ReturnInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("asset-assignments", PermissionAction.Edit, ct);
        var a = await db.Set<AssetAssignment>().Include(x => x.Asset).FirstOrDefaultAsync(x => x.Id == assignmentId, ct) ?? throw AppException.NotFound("Assignment");
        if (!a.IsActive || a.ReturnedAt is not null) throw AppException.Validation("assignment", "Asset already returned.");
        a.ReturnedAt = DateTime.UtcNow; a.ReturnCondition = input.Condition; a.Remarks = string.IsNullOrWhiteSpace(input.Remarks) ? a.Remarks : input.Remarks; a.IsActive = false;
        a.Asset!.Status = input.Condition?.Equals("Damaged", StringComparison.OrdinalIgnoreCase) == true ? AssetStatus.InRepair : AssetStatus.Available;
        a.Asset.AssignedEmployeeId = null;
        await db.SaveChangesAsync(ct);
    }

    public async Task<object> TransferAsync(TransferInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("assets", PermissionAction.Edit, ct);
        var asset = await db.Set<Asset>().FirstOrDefaultAsync(a => a.Id == input.AssetId, ct) ?? throw AppException.NotFound("Asset");
        if (asset.Status == AssetStatus.Disposed) throw AppException.Validation("assetId", "Disposed assets cannot be transferred.");
        var t = new AssetTransfer
        {
            AssetId = asset.Id, FromBranchId = asset.BranchId, ToBranchId = input.ToBranchId ?? asset.BranchId, FromDepartmentId = asset.DepartmentId,
            ToDepartmentId = input.ToDepartmentId ?? asset.DepartmentId, FromLocation = asset.Location, ToLocation = input.ToLocation ?? asset.Location, Reason = input.Reason
        };
        asset.BranchId = t.ToBranchId; asset.DepartmentId = t.ToDepartmentId; asset.Location = t.ToLocation;
        db.Set<AssetTransfer>().Add(t);
        await db.SaveChangesAsync(ct);
        return t;
    }

    public async Task<object> DisposeAsync(DisposalInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("asset-disposals", PermissionAction.Add, ct);
        var asset = await db.Set<Asset>().FirstOrDefaultAsync(a => a.Id == input.AssetId, ct) ?? throw AppException.NotFound("Asset");
        if (asset.Status is AssetStatus.Assigned) throw AppException.Validation("assetId", "Return the asset before disposal.");
        if (asset.Status is AssetStatus.Disposed) throw AppException.Validation("assetId", "Asset already disposed.");
        if (string.IsNullOrWhiteSpace(input.Method)) throw AppException.Validation("method", "Disposal method is required.");
        var d = new AssetDisposal { AssetId = asset.Id, DisposalDate = input.DisposalDate ?? DateTime.UtcNow, Method = input.Method, SaleAmount = input.SaleAmount, Reason = input.Reason, BookValue = asset.CurrentValue };
        db.Set<AssetDisposal>().Add(d);
        await db.SaveChangesAsync(ct);
        var needsApproval = await approvals.StartAsync("asset-disposals", d.Id, asset.AssetCode, asset.CurrentValue, ct);
        if (needsApproval) d.Status = DocumentStatus.PendingApproval;
        else { d.Status = DocumentStatus.Posted; asset.Status = AssetStatus.Disposed; asset.IsActive = false; }
        await db.SaveChangesAsync(ct);
        return new { d.Id, d.Status };
    }

    public async Task<object> DisposalsAsync(ListQuery q, CancellationToken ct)
    {
        await permissions.DemandAsync("asset-disposals", PermissionAction.View, ct);
        return await db.Set<AssetDisposal>().AsNoTracking().Include(x => x.Asset).OrderByDescending(x => x.DisposalDate).ToPagedAsync(q, ct);
    }

    public bool Handles(string documentType) => documentType is "asset-assignments" or "asset-disposals";

    public async Task OnApprovalCompletedAsync(string documentType, Guid id, bool approved, string? comment, CancellationToken ct)
    {
        if (documentType == "asset-assignments")
        {
            var a = await db.Set<AssetAssignment>().Include(x => x.Asset).FirstAsync(x => x.Id == id, ct);
            if (approved && a.Asset!.Status == AssetStatus.Available) Complete(a.Asset, a);
            else { a.ReturnedAt = DateTime.UtcNow; a.IsActive = false; a.Remarks = $"{a.Remarks} Rejected: {comment}"; }
        }
        else
        {
            var d = await db.Set<AssetDisposal>().Include(x => x.Asset).FirstAsync(x => x.Id == id, ct);
            d.Status = approved ? DocumentStatus.Posted : DocumentStatus.Rejected;
            if (approved) { d.Asset!.Status = AssetStatus.Disposed; d.Asset.IsActive = false; }
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Runs depreciation for all eligible assets up to the given period end (idempotent per asset & period).</summary>
    public async Task<object> RunDepreciationAsync(DateTime periodEnd, CancellationToken ct)
    {
        await permissions.DemandAsync("asset-depreciation", PermissionAction.Add, ct);
        periodEnd = DateTime.SpecifyKind(periodEnd.Date, DateTimeKind.Utc);
        var assets = await db.Set<Asset>().Include(a => a.Category).Where(a => a.Status != AssetStatus.Disposed && a.PurchaseDate != null && a.PurchaseCost > 0).ToListAsync(ct);
        var created = 0; decimal total = 0;
        foreach (var a in assets)
        {
            var cat = a.Category!;
            if (cat.DepreciationMethod == DepreciationMethod.None) continue;
            var start = a.LastDepreciationDate ?? a.PurchaseDate!.Value.Date;
            if (start >= periodEnd) continue;
            if (await db.Set<AssetDepreciation>().AnyAsync(x => x.AssetId == a.Id && x.PeriodEnd == periodEnd, ct)) continue;
            var days = (decimal)(periodEnd - start).TotalDays;
            var salvage = a.PurchaseCost * cat.SalvagePercent / 100m;
            decimal amount;
            if (cat.DepreciationMethod == DepreciationMethod.StraightLine)
                amount = cat.UsefulLifeYears <= 0 ? 0 : (a.PurchaseCost - salvage) / cat.UsefulLifeYears * days / 365m;
            else
            {
                var rate = cat.DepreciationRatePercent > 0 ? cat.DepreciationRatePercent : (cat.UsefulLifeYears > 0 ? 100m / cat.UsefulLifeYears * 1.5m : 0);
                amount = a.CurrentValue * rate / 100m * days / 365m;
            }
            amount = Math.Round(Math.Min(amount, Math.Max(0, a.CurrentValue - salvage)), 2);
            if (amount <= 0) continue;
            db.Set<AssetDepreciation>().Add(new AssetDepreciation { AssetId = a.Id, PeriodStart = start, PeriodEnd = periodEnd, Method = cat.DepreciationMethod, OpeningValue = a.CurrentValue, Amount = amount, ClosingValue = a.CurrentValue - amount });
            a.CurrentValue -= amount; a.AccumulatedDepreciation += amount; a.LastDepreciationDate = periodEnd;
            created++; total += amount;
        }
        await db.SaveChangesAsync(ct);
        await finance.PostDepreciationAsync(periodEnd, total, ct);
        return new { assetsProcessed = created, totalDepreciation = total, periodEnd };
    }

    public async Task<object> DepreciationsAsync(ListQuery q, CancellationToken ct)
    {
        await permissions.DemandAsync("asset-depreciation", PermissionAction.View, ct);
        return await db.Set<AssetDepreciation>().AsNoTracking().Include(d => d.Asset).ApplyFilters(q.Filters).OrderByDescending(d => d.PeriodEnd).ToPagedAsync(q, ct);
    }

    public async Task<object> HistoryAsync(Guid assetId, CancellationToken ct)
    {
        await permissions.DemandAsync("assets", PermissionAction.View, ct);
        var asset = await db.Set<Asset>().AsNoTracking().Include(a => a.Category).Include(a => a.AssignedEmployee).FirstOrDefaultAsync(a => a.Id == assetId, ct) ?? throw AppException.NotFound("Asset");
        return new
        {
            asset,
            assignments = await db.Set<AssetAssignment>().AsNoTracking().Include(a => a.Employee).Where(a => a.AssetId == assetId).OrderByDescending(a => a.AssignedAt).ToListAsync(ct),
            transfers = await db.Set<AssetTransfer>().AsNoTracking().Where(a => a.AssetId == assetId).OrderByDescending(a => a.TransferDate).ToListAsync(ct),
            maintenance = await db.Set<AssetMaintenance>().AsNoTracking().Where(a => a.AssetId == assetId).OrderByDescending(a => a.ScheduledDate).ToListAsync(ct),
            depreciation = await db.Set<AssetDepreciation>().AsNoTracking().Where(a => a.AssetId == assetId).OrderByDescending(a => a.PeriodEnd).ToListAsync(ct),
            disposals = await db.Set<AssetDisposal>().AsNoTracking().Where(a => a.AssetId == assetId).ToListAsync(ct),
            audit = await db.Set<AuditLog>().AsNoTracking().Where(l => l.EntityType == "Asset" && l.EntityId == assetId.ToString()).OrderByDescending(l => l.CreatedAt).Take(50).ToListAsync(ct)
        };
    }
}

// ================= Manufacturing =================
public class ProductionService(IAppDbContext db, PermissionService permissions, StockService stock, NumberingService numbering, ReferenceValidator refs)
{
    public record BomInput(string? Code, string Name, Guid ProductId, decimal OutputQuantity, decimal LabourCost, decimal OverheadCost, string? Notes, bool IsActive, List<BomItemInput> Items);
    public record BomItemInput(Guid ProductId, decimal Quantity, decimal ScrapPercent);
    public record OrderInput(ProductionJobType JobType, Guid? BillOfMaterialId, Guid ProductId, Guid? CustomerId, decimal PlannedQuantity, Guid WarehouseId, Guid OutputWarehouseId,
        DateTime? StartDate, DateTime? DueDate, decimal LabourCost, decimal OverheadCost, decimal QuotedPrice, string? Specifications, string? Notes, List<BomItemInput>? Materials);
    public record CompleteInput(decimal Quantity, decimal ScrapQuantity, decimal RejectedQuantity, string? BatchNo, string? ScrapReason, string? Inspector, string? QcNotes, bool Partial = false);

    private static string ModuleFor(ProductionJobType t) => t == ProductionJobType.Production ? "production-orders" : "job-orders";

    public async Task<object> BomsAsync(ListQuery q, CancellationToken ct)
    {
        await permissions.DemandAsync("bom", PermissionAction.View, ct);
        return await db.Set<BillOfMaterial>().AsNoTracking().Include(b => b.Product).Include(b => b.Items).ThenInclude(i => i.Product)
            .SearchIn(q.Search, "Name", "Code").OrderBy(b => b.Name).ToPagedAsync(q, ct);
    }

    public async Task<BillOfMaterial> SaveBomAsync(Guid? id, BomInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("bom", id is null ? PermissionAction.Add : PermissionAction.Edit, ct);
        if (string.IsNullOrWhiteSpace(input.Name)) throw AppException.Validation("name", "Name is required.");
        if (input.OutputQuantity <= 0) throw AppException.Validation("outputQuantity", "Output quantity must be positive.");
        if (input.Items.Count == 0) throw AppException.Validation("items", "Add at least one raw material.");
        if (input.Items.Any(i => i.ProductId == input.ProductId)) throw AppException.Validation("items", "A product cannot consume itself.");
        if (input.Items.Any(i => i.Quantity <= 0)) throw AppException.Validation("items", "Material quantities must be positive.");
        var bom = id is null ? new BillOfMaterial() : await db.Set<BillOfMaterial>().Include(b => b.Items).FirstOrDefaultAsync(b => b.Id == id, ct) ?? throw AppException.NotFound("BOM");
        bom.Code = string.IsNullOrWhiteSpace(input.Code) ? (bom.Code is { Length: > 0 } ? bom.Code : await numbering.NextAsync("BillOfMaterial", false, ct)) : input.Code.Trim().ToUpperInvariant();
        bom.Name = input.Name; bom.ProductId = input.ProductId; bom.OutputQuantity = input.OutputQuantity; bom.LabourCost = input.LabourCost; bom.OverheadCost = input.OverheadCost; bom.Notes = input.Notes; bom.IsActive = input.IsActive;
        db.Set<BillOfMaterialItem>().RemoveRange(bom.Items);
        bom.Items = input.Items.Select(i => new BillOfMaterialItem { BillOfMaterialId = bom.Id, ProductId = i.ProductId, Quantity = i.Quantity, ScrapPercent = i.ScrapPercent }).ToList();
        await refs.ValidateAsync(bom, ct);
        // Items reference the (possibly unsaved) BOM itself, so only their products are validated here.
        var itemProducts = bom.Items.Select(i => i.ProductId).Distinct().ToList();
        if (await db.Set<Product>().CountAsync(p => itemProducts.Contains(p.Id), ct) != itemProducts.Count) throw AppException.Validation("items", "Selected raw material does not exist.");
        if (id is null) db.Set<BillOfMaterial>().Add(bom);
        await db.SaveChangesAsync(ct);
        return bom;
    }

    public async Task<object> CostEstimateAsync(Guid bomId, decimal quantity, CancellationToken ct)
    {
        await permissions.DemandAsync("bom", PermissionAction.View, ct);
        var bom = await db.Set<BillOfMaterial>().AsNoTracking().Include(b => b.Items).ThenInclude(i => i.Product).FirstOrDefaultAsync(b => b.Id == bomId, ct) ?? throw AppException.NotFound("BOM");
        var factor = quantity / bom.OutputQuantity;
        var ids = bom.Items.Select(i => i.ProductId).ToList();
        var costs = await db.Set<StockBalance>().Where(b => ids.Contains(b.ProductId) && b.Quantity > 0).GroupBy(b => b.ProductId)
            .Select(g => new { g.Key, cost = g.Sum(x => x.TotalValue) / g.Sum(x => x.Quantity), qty = g.Sum(x => x.Quantity) }).ToListAsync(ct);
        var lines = bom.Items.Select(i =>
        {
            var req = Math.Round(i.Quantity * factor * (1 + i.ScrapPercent / 100m), 4);
            var c = costs.FirstOrDefault(x => x.Key == i.ProductId);
            var unit = c?.cost ?? i.Product!.PurchasePrice;
            return new { i.ProductId, product = i.Product!.Name, required = req, available = c?.qty ?? 0, unitCost = Math.Round(unit, 2), cost = Math.Round(req * unit, 2), shortage = Math.Max(0, req - (c?.qty ?? 0)) };
        }).ToList();
        var material = lines.Sum(l => l.cost);
        var labour = bom.LabourCost * factor; var overhead = bom.OverheadCost * factor;
        return new { quantity, lines, materialCost = material, labourCost = labour, overheadCost = overhead, totalCost = material + labour + overhead, unitCost = quantity == 0 ? 0 : Math.Round((material + labour + overhead) / quantity, 2) };
    }

    public async Task<object> OrdersAsync(ListQuery q, bool jobOrders, CancellationToken ct)
    {
        await permissions.DemandAsync(jobOrders ? "job-orders" : "production-orders", PermissionAction.View, ct);
        var query = db.Set<ProductionOrder>().AsNoTracking().Include(o => o.Product).Include(o => o.Customer).Include(o => o.Materials).ThenInclude(m => m.Product)
            .Where(o => jobOrders ? o.JobType != ProductionJobType.Production : o.JobType == ProductionJobType.Production)
            .SearchIn(q.Search, "Number", "Notes", "Specifications").ApplyFilters(q.Filters);
        return await query.OrderByDescending(o => o.CreatedAt).ToPagedAsync(q, ct);
    }

    public async Task<ProductionOrder> GetOrderAsync(Guid id, CancellationToken ct) =>
        await db.Set<ProductionOrder>().Include(o => o.Product).Include(o => o.Customer).Include(o => o.Materials).ThenInclude(m => m.Product).FirstOrDefaultAsync(o => o.Id == id, ct)
        ?? throw AppException.NotFound("Production order");

    public async Task<object> GetOrderDetailsAsync(Guid id, CancellationToken ct)
    {
        var o = await GetOrderAsync(id, ct);
        await permissions.DemandAsync(ModuleFor(o.JobType), PermissionAction.View, ct);
        return new
        {
            order = o,
            outputs = await db.Set<ProductionOutput>().Where(x => x.ProductionOrderId == id).ToListAsync(ct),
            scrap = await db.Set<ProductionScrap>().Where(x => x.ProductionOrderId == id).ToListAsync(ct),
            inspections = await db.Set<QualityInspection>().Where(x => x.ProductionOrderId == id).ToListAsync(ct),
            transactions = await db.Set<StockTransaction>().Where(t => t.ReferenceId == id).OrderBy(t => t.CreatedAt).ToListAsync(ct),
            operations = await db.Set<ProductionOperation>().Include(x => x.WorkCenter).Where(x => x.ProductionOrderId == id).OrderBy(x => x.Sequence).ToListAsync(ct)
        };
    }

    public async Task<ProductionOrder> CreateOrderAsync(OrderInput input, CancellationToken ct)
    {
        await permissions.DemandAsync(ModuleFor(input.JobType), PermissionAction.Add, ct);
        if (input.PlannedQuantity <= 0) throw AppException.Validation("plannedQuantity", "Planned quantity must be positive.");
        var order = new ProductionOrder
        {
            JobType = input.JobType, BillOfMaterialId = input.BillOfMaterialId, ProductId = input.ProductId, CustomerId = input.CustomerId, PlannedQuantity = input.PlannedQuantity,
            WarehouseId = input.WarehouseId, OutputWarehouseId = input.OutputWarehouseId, StartDate = input.StartDate, DueDate = input.DueDate,
            LabourCost = input.LabourCost, OverheadCost = input.OverheadCost, QuotedPrice = input.QuotedPrice, Specifications = input.Specifications, Notes = input.Notes
        };
        if (input.JobType != ProductionJobType.Production && input.CustomerId is null) throw AppException.Validation("customerId", "Select the customer for this job order.");
        await refs.ValidateAsync(order, ct);
        if (input.BillOfMaterialId is { } bomId)
        {
            var bom = await db.Set<BillOfMaterial>().Include(b => b.Items).FirstAsync(b => b.Id == bomId, ct);
            if (bom.ProductId != input.ProductId) throw AppException.Validation("billOfMaterialId", "BOM does not produce the selected product.");
            var factor = input.PlannedQuantity / bom.OutputQuantity;
            order.Materials = bom.Items.Select(i => new ProductionMaterial { ProductId = i.ProductId, RequiredQuantity = Math.Round(i.Quantity * factor * (1 + i.ScrapPercent / 100m), 4) }).ToList();
            if (order.LabourCost == 0) order.LabourCost = bom.LabourCost * factor;
            if (order.OverheadCost == 0) order.OverheadCost = bom.OverheadCost * factor;
            var ops = await db.Set<BomOperation>().Where(x => x.BillOfMaterialId == bomId).OrderBy(x => x.Sequence).ToListAsync(ct);
            foreach (var op in ops)
                db.Set<ProductionOperation>().Add(new ProductionOperation
                {
                    ProductionOrderId = order.Id, Sequence = op.Sequence, Name = op.Name, WorkCenterId = op.WorkCenterId,
                    PlannedMinutes = Math.Round(op.SetupMinutes + op.RunMinutesPerUnit * input.PlannedQuantity, 2)
                });
        }
        else if (input.Materials is { Count: > 0 })
            order.Materials = input.Materials.Select(m => new ProductionMaterial { ProductId = m.ProductId, RequiredQuantity = m.Quantity }).ToList();
        else throw AppException.Validation("materials", "Select a BOM or add materials.");
        foreach (var m in order.Materials) await refs.ValidateAsync(m, nameof(ProductionMaterial.ProductionOrderId), ct);
        order.Number = await numbering.NextAsync(order.JobType == ProductionJobType.Production ? "production-orders" : "job-orders", ct: ct);
        order.Status = ProductionStatus.Planned;
        db.Set<ProductionOrder>().Add(order);
        await db.SaveChangesAsync(ct);
        return order;
    }

    public async Task<object> ReleaseAsync(Guid id, CancellationToken ct)
    {
        var o = await GetOrderAsync(id, ct);
        await permissions.DemandAsync(ModuleFor(o.JobType), PermissionAction.Edit, ct);
        if (o.Status != ProductionStatus.Planned) throw AppException.Validation("status", "Only planned orders can be released.");
        o.Status = ProductionStatus.Released;
        o.StartDate ??= DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return new { o.Id, o.Status };
    }

    /// <summary>Issues outstanding materials to production (PRODUCTION_CONSUMPTION) – moves the order to work-in-progress.</summary>
    public async Task<object> IssueMaterialsAsync(Guid id, CancellationToken ct)
    {
        var o0 = await GetOrderAsync(id, ct);
        await permissions.DemandAsync(ModuleFor(o0.JobType), PermissionAction.Edit, ct);
        return await stock.RunInTransactionAsync(async () =>
        {
            var o = await GetOrderAsync(id, ct);
            if (o.Status is not (ProductionStatus.Released or ProductionStatus.InProgress)) throw AppException.Validation("status", "Release the order before issuing materials.");
            var pending = o.Materials.Where(m => m.RequiredQuantity > m.IssuedQuantity).ToList();
            if (pending.Count == 0) throw AppException.Validation("materials", "All materials have already been issued.");
            var issueNo = await db.Set<StockTransaction>().CountAsync(t => t.ReferenceId == o.Id && t.TransactionType == StockTransactionType.PRODUCTION_CONSUMPTION, ct);
            var txs = await stock.PostAsync(new StockReference("production-orders", o.Id, o.Number, DateTime.UtcNow, "Material issue"),
                pending.Select(m => new StockMovement(m.ProductId, o.WarehouseId, m.RequiredQuantity - m.IssuedQuantity, -1, StockTransactionType.PRODUCTION_CONSUMPTION, LineId: m.Id, KeySuffix: $"I{issueNo}")).ToList(), ct);
            foreach (var m in pending)
            {
                var t = txs.Where(x => x.ReferenceLineId == m.Id).ToList();
                m.IssuedQuantity = m.RequiredQuantity;
                m.IssuedCost += t.Sum(x => x.TotalCost);
            }
            o.MaterialCost = o.Materials.Sum(m => m.IssuedCost);
            o.Status = ProductionStatus.InProgress;
            await db.SaveChangesAsync(ct);
            return (object)new { o.Id, o.Status, o.MaterialCost };
        }, ct);
    }

    /// <summary>Receives finished goods (PRODUCTION_OUTPUT) at full production cost, records scrap and QC.</summary>
    public async Task<object> CompleteAsync(Guid id, CompleteInput input, CancellationToken ct)
    {
        var o0 = await GetOrderAsync(id, ct);
        await permissions.DemandAsync(ModuleFor(o0.JobType), PermissionAction.Edit, ct);
        return await stock.RunInTransactionAsync(async () =>
        {
            var o = await GetOrderAsync(id, ct);
            if (o.Status != ProductionStatus.InProgress) throw AppException.Validation("status", "Issue materials before recording output.");
            if (input.Quantity <= 0) throw AppException.Validation("quantity", "Output quantity must be positive.");
            if (input.ScrapQuantity < 0 || input.RejectedQuantity < 0) throw AppException.Validation("scrapQuantity", "Quantities cannot be negative.");
            o.TotalCost = o.MaterialCost + o.LabourCost + o.OverheadCost;
            var goodQty = input.Quantity;
            var capitalised = await db.Set<ProductionOutput>().Where(x => x.ProductionOrderId == o.Id).SumAsync(x => (decimal?)(x.Quantity * x.UnitCost), ct) ?? 0;
            var closing = !input.Partial || o.ProducedQuantity + goodQty >= o.PlannedQuantity;
            // Partial output is valued at the planned unit cost; the final output absorbs the remaining cost.
            o.UnitCost = closing ? Math.Round(Math.Max(0, o.TotalCost - capitalised) / goodQty, 4) : Math.Round(o.TotalCost / o.PlannedQuantity, 4);
            var seq = await db.Set<ProductionOutput>().CountAsync(x => x.ProductionOrderId == o.Id, ct);
            await stock.PostAsync(new StockReference("production-orders", o.Id, o.Number, DateTime.UtcNow, "Finished goods receipt"),
                new[] { new StockMovement(o.ProductId, o.OutputWarehouseId, goodQty, +1, StockTransactionType.PRODUCTION_OUTPUT, o.UnitCost, input.BatchNo ?? o.Number, DateTime.UtcNow, KeySuffix: $"O{seq}") }, ct);
            db.Set<ProductionOutput>().Add(new ProductionOutput { ProductionOrderId = o.Id, Quantity = goodQty, UnitCost = o.UnitCost, BatchNo = input.BatchNo ?? o.Number });
            if (input.ScrapQuantity > 0) db.Set<ProductionScrap>().Add(new ProductionScrap { ProductionOrderId = o.Id, ProductId = o.ProductId, Quantity = input.ScrapQuantity, Reason = input.ScrapReason });
            var inspected = goodQty + input.RejectedQuantity;
            db.Set<QualityInspection>().Add(new QualityInspection
            {
                ProductionOrderId = o.Id, ProductId = o.ProductId, InspectedQuantity = inspected, PassedQuantity = goodQty, RejectedQuantity = input.RejectedQuantity,
                Result = input.RejectedQuantity == 0 ? InspectionResult.Passed : InspectionResult.PartiallyPassed, Inspector = input.Inspector, Notes = input.QcNotes
            });
            o.ProducedQuantity += goodQty; o.ScrapQuantity += input.ScrapQuantity; o.RejectedQuantity += input.RejectedQuantity;
            if (closing) { o.Status = ProductionStatus.Completed; o.CompletedAt = DateTime.UtcNow; }
            await db.SaveChangesAsync(ct);
            return (object)new { o.Id, o.Status, o.TotalCost, o.UnitCost, o.ProducedQuantity };
        }, ct);
    }

    public async Task<object> CancelAsync(Guid id, CancellationToken ct)
    {
        var o0 = await GetOrderAsync(id, ct);
        await permissions.DemandAsync(ModuleFor(o0.JobType), PermissionAction.Delete, ct);
        return await stock.RunInTransactionAsync(async () =>
        {
            var o = await GetOrderAsync(id, ct);
            if (o.Status is ProductionStatus.Completed or ProductionStatus.Cancelled) throw AppException.Validation("status", $"Order is {o.Status}.");
            if (o.Materials.Any(m => m.IssuedQuantity > 0)) await stock.ReverseAsync("production-orders", o.Id, "Production order cancelled", ct);
            foreach (var m in o.Materials) { m.IssuedQuantity = 0; m.IssuedCost = 0; }
            o.MaterialCost = 0;
            o.Status = ProductionStatus.Cancelled;
            await db.SaveChangesAsync(ct);
            return (object)new { o.Id, o.Status };
        }, ct);
    }
}

// ================= Payments =================
public class PaymentService(IAppDbContext db, PermissionService permissions, NumberingService numbering, FinanceService finance)
{
    public record PaymentInput(Guid PartyId, Guid? InvoiceId, DateTime? PaymentDate, decimal Amount, string Mode, string? Reference, string? Notes, Guid? AccountId = null);

    public async Task<object> ListSupplierAsync(ListQuery q, CancellationToken ct)
    {
        await permissions.DemandAsync("supplier-payments", PermissionAction.View, ct);
        return await db.Set<SupplierPayment>().AsNoTracking().Include(p => p.Supplier).ApplyFilters(q.Filters).SearchIn(q.Search, "Number", "Reference").OrderByDescending(p => p.PaymentDate).ToPagedAsync(q, ct);
    }

    public async Task<object> ListCustomerAsync(ListQuery q, CancellationToken ct)
    {
        await permissions.DemandAsync("customer-payments", PermissionAction.View, ct);
        return await db.Set<CustomerPayment>().AsNoTracking().Include(p => p.Customer).ApplyFilters(q.Filters).SearchIn(q.Search, "Number", "Reference").OrderByDescending(p => p.PaymentDate).ToPagedAsync(q, ct);
    }

    public async Task<object> CreateSupplierAsync(PaymentInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("supplier-payments", PermissionAction.Add, ct);
        if (input.Amount <= 0) throw AppException.Validation("amount", "Amount must be positive.");
        if (!await db.Set<Supplier>().AnyAsync(s => s.Id == input.PartyId, ct)) throw AppException.Validation("partyId", "Select a supplier.");
        if (input.InvoiceId is { } iid)
        {
            var inv = await db.Set<PurchaseInvoice>().FirstOrDefaultAsync(i => i.Id == iid && i.SupplierId == input.PartyId, ct) ?? throw AppException.Validation("invoiceId", "Invoice not found for this supplier.");
            if (inv.Status is not (DocumentStatus.Posted or DocumentStatus.Completed or DocumentStatus.PartiallyProcessed)) throw AppException.Validation("invoiceId", "Invoice must be posted.");
            if (inv.PaidAmount + input.Amount > inv.GrandTotal) throw AppException.Validation("amount", $"Amount exceeds invoice balance {inv.GrandTotal - inv.PaidAmount:0.00}.");
            inv.PaidAmount += input.Amount;
        }
        var p = new SupplierPayment { Number = await numbering.NextAsync("supplier-payments", ct: ct), SupplierId = input.PartyId, PurchaseInvoiceId = input.InvoiceId, PaymentDate = input.PaymentDate ?? DateTime.UtcNow, Amount = input.Amount, Mode = input.Mode, Reference = input.Reference, Notes = input.Notes, AccountId = input.AccountId };
        if (input.AccountId is not null) await finance.PaymentAccountAsync(input.AccountId, input.Mode, ct);
        db.Set<SupplierPayment>().Add(p);
        await db.SaveChangesAsync(ct);
        await finance.PostSupplierPaymentAsync(p, ct);
        return p;
    }

    public async Task<object> CreateCustomerAsync(PaymentInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("customer-payments", PermissionAction.Add, ct);
        if (input.Amount <= 0) throw AppException.Validation("amount", "Amount must be positive.");
        if (!await db.Set<Customer>().AnyAsync(s => s.Id == input.PartyId, ct)) throw AppException.Validation("partyId", "Select a customer.");
        if (input.InvoiceId is { } iid)
        {
            var inv = await db.Set<SalesInvoice>().FirstOrDefaultAsync(i => i.Id == iid && i.CustomerId == input.PartyId, ct) ?? throw AppException.Validation("invoiceId", "Invoice not found for this customer.");
            if (inv.Status is not (DocumentStatus.Posted or DocumentStatus.Completed or DocumentStatus.PartiallyProcessed)) throw AppException.Validation("invoiceId", "Invoice must be posted.");
            if (inv.PaidAmount + input.Amount > inv.GrandTotal) throw AppException.Validation("amount", $"Amount exceeds invoice balance {inv.GrandTotal - inv.PaidAmount:0.00}.");
            inv.PaidAmount += input.Amount;
        }
        var p = new CustomerPayment { Number = await numbering.NextAsync("customer-payments", ct: ct), CustomerId = input.PartyId, SalesInvoiceId = input.InvoiceId, PaymentDate = input.PaymentDate ?? DateTime.UtcNow, Amount = input.Amount, Mode = input.Mode, Reference = input.Reference, Notes = input.Notes, AccountId = input.AccountId };
        if (input.AccountId is not null) await finance.PaymentAccountAsync(input.AccountId, input.Mode, ct);
        db.Set<CustomerPayment>().Add(p);
        await db.SaveChangesAsync(ct);
        await finance.PostCustomerPaymentAsync(p, ct);
        return p;
    }

    public async Task CancelSupplierAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("supplier-payments", PermissionAction.Delete, ct);
        var p = await db.Set<SupplierPayment>().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Payment");
        if (p.IsCancelled) return;
        p.IsCancelled = true;
        if (p.PurchaseInvoiceId is { } iid) { var inv = await db.Set<PurchaseInvoice>().FirstAsync(i => i.Id == iid, ct); inv.PaidAmount -= p.Amount; }
        await db.SaveChangesAsync(ct);
        await finance.ReverseSourceAsync("supplier-payments", p.Id, "Payment cancelled", ct);
    }

    public async Task CancelCustomerAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("customer-payments", PermissionAction.Delete, ct);
        var p = await db.Set<CustomerPayment>().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Payment");
        if (p.IsCancelled) return;
        p.IsCancelled = true;
        if (p.SalesInvoiceId is { } iid) { var inv = await db.Set<SalesInvoice>().FirstAsync(i => i.Id == iid, ct); inv.PaidAmount -= p.Amount; }
        await db.SaveChangesAsync(ct);
        await finance.ReverseSourceAsync("customer-payments", p.Id, "Payment cancelled", ct);
    }

    /// <summary>Party ledger: opening balance, invoices, returns and payments with running balance.</summary>
    public async Task<object> LedgerAsync(string partyType, Guid partyId, CancellationToken ct)
    {
        var rows = new List<(DateTime date, string type, string number, decimal debit, decimal credit)>();
        decimal opening;
        string name;
        if (partyType == "supplier")
        {
            await permissions.DemandAsync("suppliers", PermissionAction.View, ct);
            var s = await db.Set<Supplier>().FirstOrDefaultAsync(x => x.Id == partyId, ct) ?? throw AppException.NotFound("Supplier");
            opening = s.OpeningBalance; name = s.Name;
            rows.AddRange((await db.Set<PurchaseInvoice>().Where(i => i.SupplierId == partyId && i.Status != DocumentStatus.Cancelled && i.Status != DocumentStatus.Draft).ToListAsync(ct)).Select(i => (i.DocumentDate, "Purchase Invoice", i.Number, 0m, i.GrandTotal)));
            rows.AddRange((await db.Set<PurchaseReturn>().Where(i => i.SupplierId == partyId && i.Status == DocumentStatus.Posted).ToListAsync(ct)).Select(i => (i.DocumentDate, "Purchase Return", i.Number, i.GrandTotal, 0m)));
            rows.AddRange((await db.Set<SupplierPayment>().Where(i => i.SupplierId == partyId && !i.IsCancelled).ToListAsync(ct)).Select(i => (i.PaymentDate, "Payment", i.Number, i.Amount, 0m)));
        }
        else
        {
            await permissions.DemandAsync("customers", PermissionAction.View, ct);
            var c = await db.Set<Customer>().FirstOrDefaultAsync(x => x.Id == partyId, ct) ?? throw AppException.NotFound("Customer");
            opening = c.OpeningBalance; name = c.Name;
            rows.AddRange((await db.Set<SalesInvoice>().Where(i => i.CustomerId == partyId && i.Status != DocumentStatus.Cancelled && i.Status != DocumentStatus.Draft).ToListAsync(ct)).Select(i => (i.DocumentDate, "Sales Invoice", i.Number, i.GrandTotal, 0m)));
            rows.AddRange((await db.Set<SalesReturn>().Where(i => i.CustomerId == partyId && i.Status == DocumentStatus.Posted).ToListAsync(ct)).Select(i => (i.DocumentDate, "Credit Note", i.CreditNoteNumber ?? i.Number, 0m, i.GrandTotal)));
            rows.AddRange((await db.Set<CustomerPayment>().Where(i => i.CustomerId == partyId && !i.IsCancelled).ToListAsync(ct)).Select(i => (i.PaymentDate, "Receipt", i.Number, 0m, i.Amount)));
        }
        var running = opening;
        var entries = rows.OrderBy(r => r.date).Select(r =>
        {
            running += partyType == "supplier" ? r.credit - r.debit : r.debit - r.credit;
            return new { r.date, r.type, r.number, r.debit, r.credit, balance = running };
        }).ToList();
        return new { party = name, opening, closing = running, entries };
    }
}
