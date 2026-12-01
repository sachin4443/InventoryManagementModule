using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

/// <summary>One stock movement request. Quantity is always positive; Direction gives in (+1) or out (-1).</summary>
public record StockMovement(
    Guid ProductId, Guid WarehouseId, decimal Quantity, int Direction, StockTransactionType Type,
    decimal? UnitCost = null, string? BatchNo = null, DateTime? ManufacturingDate = null, DateTime? ExpiryDate = null,
    string? SerialNumbers = null, Guid? LocationId = null, Guid? LineId = null, Guid? CounterWarehouseId = null, string? KeySuffix = null);

public record StockReference(string Type, Guid Id, string Number, DateTime Date, string? Reason = null, Guid? BranchId = null);

/// <summary>
/// The inventory accounting engine. Every stock change goes through here and produces immutable StockTransactions,
/// updates StockBalances and cost layers (StockBatches) under row locks inside the caller's database transaction.
/// </summary>
public class StockService(IAppDbContext db, ICurrentUser current)
{
    private Dictionary<Guid, Product> _products = new();

    public static IEnumerable<string> ParseSerials(string? serials) =>
        (serials ?? "").Split(new[] { ',', '\n', ';', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase);

    /// <summary>Must be called inside a database transaction (see <see cref="RunInTransactionAsync{T}"/>).</summary>
    public async Task<List<StockTransaction>> PostAsync(StockReference reference, IEnumerable<StockMovement> movements, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("Stock posting requires an active database transaction.");
        var orgId = current.OrganisationId ?? throw AppException.Forbidden();
        var settings = await db.Set<OrganisationSettings>().AsNoTracking().FirstAsync(ct);
        var list = movements.Where(m => m.Quantity != 0).ToList();
        foreach (var m in list)
            if (m.Quantity < 0) throw AppException.Validation("quantity", "Quantity must be positive.");

        var productIds = list.Select(m => m.ProductId).Distinct().ToList();
        _products = await db.Set<Product>().Include(p => p.Components).Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var componentIds = _products.Values.SelectMany(p => p.Components).Select(c => c.ComponentProductId).Distinct().Except(_products.Keys).ToList();
        if (componentIds.Count > 0)
            foreach (var p in await db.Set<Product>().Where(p => componentIds.Contains(p.Id)).ToListAsync(ct)) _products[p.Id] = p;

        // Expand composite products (kits) on outward movements into their components.
        var expanded = new List<StockMovement>();
        foreach (var m in list)
        {
            var p = _products.GetValueOrDefault(m.ProductId) ?? throw AppException.Validation("productId", "Product not found.");
            if (p.ProductType == ProductType.Composite && p.Components.Count > 0)
            {
                foreach (var c in p.Components)
                    expanded.Add(m with { ProductId = c.ComponentProductId, Quantity = m.Quantity * c.Quantity, SerialNumbers = null, BatchNo = null, UnitCost = null, KeySuffix = $"{m.KeySuffix}C{c.ComponentProductId:N}" });
            }
            else if (p.IsStockItem) expanded.Add(m);
        }

        // Lock balances in a stable order to avoid deadlocks.
        var keys = expanded.Select(m => (m.ProductId, m.WarehouseId)).Distinct().OrderBy(k => k.ProductId).ThenBy(k => k.WarehouseId).ToList();
        var balances = new Dictionary<(Guid, Guid), StockBalance>();
        foreach (var (pid, wid) in keys) balances[(pid, wid)] = await LockBalanceAsync(orgId, pid, wid, ct);

        var result = new List<StockTransaction>();
        var seq = 0;
        foreach (var m in expanded)
        {
            seq++;
            var product = _products[m.ProductId];
            var balance = balances[(m.ProductId, m.WarehouseId)];
            var postingKey = $"{reference.Type}:{reference.Id:N}:{m.LineId?.ToString("N") ?? seq.ToString()}:{m.Type}:{m.WarehouseId:N}{m.KeySuffix}";
            if (await db.Set<StockTransaction>().AnyAsync(t => t.PostingKey == postingKey, ct))
                throw AppException.Conflict($"Stock for {reference.Number} has already been posted (duplicate posting prevented).");

            var tx = new StockTransaction
            {
                OrganisationId = orgId, TransactionDate = reference.Date, TransactionType = m.Type, ProductId = m.ProductId, WarehouseId = m.WarehouseId,
                LocationId = m.LocationId, CounterWarehouseId = m.CounterWarehouseId, ReferenceType = reference.Type, ReferenceId = reference.Id,
                ReferenceNumber = reference.Number, ReferenceLineId = m.LineId, PostingKey = postingKey, Reason = reference.Reason,
                BatchNo = m.BatchNo, SerialNumbers = m.SerialNumbers, BranchId = reference.BranchId, CreatedBy = current.UserId
            };
            if (m.Direction > 0) await ApplyInAsync(product, balance, m, tx, ct);
            else await ApplyOutAsync(product, balance, m, tx, settings, ct);
            balance.LastMovementAt = DateTime.UtcNow;
            tx.BalanceAfter = balance.Quantity;
            tx.ValueAfter = balance.TotalValue;
            db.Set<StockTransaction>().Add(tx);
            await LinkSerialsAsync(product, m, tx, ct);
            result.Add(tx);
        }
        await db.SaveChangesAsync(ct);
        return result;
    }

    private async Task<StockBalance> LockBalanceAsync(Guid orgId, Guid productId, Guid warehouseId, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "StockBalances" ("Id","OrganisationId","ProductId","WarehouseId","Quantity","ReservedQuantity","AverageCost","TotalValue","CreatedAt")
            VALUES ({Guid.CreateVersion7()},{orgId},{productId},{warehouseId},0,0,0,0,now())
            ON CONFLICT ("OrganisationId","ProductId","WarehouseId") DO NOTHING
            """, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            SELECT 1 FROM "StockBalances" WHERE "OrganisationId" = {orgId} AND "ProductId" = {productId} AND "WarehouseId" = {warehouseId} FOR UPDATE
            """, ct);
        var balance = await db.Set<StockBalance>().FirstAsync(b => b.ProductId == productId && b.WarehouseId == warehouseId, ct);
        var entry = db.Entry(balance);
        if (entry.State == EntityState.Unchanged) await entry.ReloadAsync(ct); // pick up the latest committed values after locking
        return balance;
    }

    private async Task ApplyInAsync(Product product, StockBalance balance, StockMovement m, StockTransaction tx, CancellationToken ct)
    {
        if (product.TrackBatch && string.IsNullOrWhiteSpace(m.BatchNo) && m.Type is not (StockTransactionType.TRANSFER_IN or StockTransactionType.REVERSAL))
            throw AppException.Validation("batchNo", $"Batch number is required for {product.Name}.");
        if (product.TrackExpiry && m.ExpiryDate is null && m.Type is not (StockTransactionType.TRANSFER_IN or StockTransactionType.REVERSAL))
            throw AppException.Validation("expiryDate", $"Expiry date is required for {product.Name}.");
        var cost = m.UnitCost ?? (balance.AverageCost > 0 ? balance.AverageCost : product.PurchasePrice);
        if (cost < 0) throw AppException.Validation("rate", "Cost cannot be negative.");
        var qty = m.Quantity;

        // Negative stock catch-up: an inward first settles any negative balance.
        var oldQty = balance.Quantity;
        balance.Quantity += qty;
        balance.TotalValue = oldQty < 0 ? balance.Quantity * cost : balance.TotalValue + qty * cost;
        balance.AverageCost = balance.Quantity > 0 ? Math.Round(balance.TotalValue / balance.Quantity, 4) : cost;
        if (balance.Quantity <= 0) balance.TotalValue = 0;

        tx.Quantity = qty;
        tx.UnitCost = cost;
        tx.TotalCost = Math.Round(qty * cost, 4);

        var batch = new StockBatch
        {
            OrganisationId = balance.OrganisationId, ProductId = product.Id, WarehouseId = balance.WarehouseId,
            BatchNo = string.IsNullOrWhiteSpace(m.BatchNo) ? $"AUTO-{tx.TransactionDate:yyyyMMdd}" : m.BatchNo.Trim(),
            ManufacturingDate = m.ManufacturingDate, ExpiryDate = m.ExpiryDate, UnitCost = cost, QuantityReceived = qty,
            QuantityAvailable = oldQty < 0 ? Math.Max(0, balance.Quantity) : qty, ReceivedAt = DateTime.UtcNow, SourceTransactionId = tx.Id
        };
        db.Set<StockBatch>().Add(batch);
        tx.BatchId = batch.Id;
        tx.BatchNo = batch.BatchNo;
        await Task.CompletedTask;
    }

    private async Task ApplyOutAsync(Product product, StockBalance balance, StockMovement m, StockTransaction tx, OrganisationSettings settings, CancellationToken ct)
    {
        var qty = m.Quantity;
        if (balance.Quantity - qty < 0 && !settings.AllowNegativeStock)
        {
            var wh = await db.Set<Warehouse>().Where(w => w.Id == balance.WarehouseId).Select(w => w.Name).FirstOrDefaultAsync(ct);
            throw AppException.Validation("quantity", $"Insufficient stock for {product.Name} in {wh}: available {balance.Quantity:0.###}, required {qty:0.###}.");
        }

        // Consume cost layers according to the organisation valuation method.
        var layersQuery = db.Set<StockBatch>().Where(b => b.ProductId == product.Id && b.WarehouseId == balance.WarehouseId && b.QuantityAvailable > 0);
        if (!string.IsNullOrWhiteSpace(m.BatchNo)) layersQuery = layersQuery.Where(b => b.BatchNo == m.BatchNo);
        layersQuery = settings.ValuationMethod switch
        {
            ValuationMethod.LIFO => layersQuery.OrderByDescending(b => b.ReceivedAt),
            ValuationMethod.FEFO => layersQuery.OrderBy(b => b.ExpiryDate == null).ThenBy(b => b.ExpiryDate).ThenBy(b => b.ReceivedAt),
            _ => product.TrackExpiry ? layersQuery.OrderBy(b => b.ExpiryDate == null).ThenBy(b => b.ExpiryDate).ThenBy(b => b.ReceivedAt) : layersQuery.OrderBy(b => b.ReceivedAt)
        };
        var layers = await layersQuery.ToListAsync(ct);
        if (!string.IsNullOrWhiteSpace(m.BatchNo) && layers.Sum(l => l.QuantityAvailable) < qty && !settings.AllowNegativeStock)
            throw AppException.Validation("batchNo", $"Batch {m.BatchNo} of {product.Name} has only {layers.Sum(l => l.QuantityAvailable):0.###} available.");
        if (m.Type == StockTransactionType.SALES && layers.Any(l => l.IsRecalled))
            layers = layers.Where(l => !l.IsRecalled).ToList();

        var remaining = qty;
        decimal layerCost = 0;
        var consumed = new List<(StockBatch layer, decimal qty)>();
        foreach (var layer in layers)
        {
            if (remaining <= 0) break;
            var take = Math.Min(layer.QuantityAvailable, remaining);
            layer.QuantityAvailable -= take;
            remaining -= take;
            layerCost += take * layer.UnitCost;
            consumed.Add((layer, take));
        }
        if (remaining > 0) layerCost += remaining * balance.AverageCost; // negative stock allowed: cost at average

        var totalCost = settings.ValuationMethod == ValuationMethod.WeightedAverage ? qty * balance.AverageCost : layerCost;
        totalCost = Math.Round(totalCost, 4);
        balance.Quantity -= qty;
        balance.TotalValue = balance.Quantity <= 0 ? 0 : Math.Max(0, balance.TotalValue - totalCost);
        if (balance.Quantity > 0) balance.AverageCost = Math.Round(balance.TotalValue / balance.Quantity, 4);

        tx.Quantity = -qty;
        tx.TotalCost = totalCost;
        tx.UnitCost = qty == 0 ? 0 : Math.Round(totalCost / qty, 4);
        if (consumed.Count == 1) { tx.BatchId = consumed[0].layer.Id; tx.BatchNo = consumed[0].layer.BatchNo; }
        else if (consumed.Count > 1) tx.BatchNo = string.Join(",", consumed.Select(c => c.layer.BatchNo).Distinct());
        _lastConsumption[tx.Id] = consumed;
    }

    private readonly Dictionary<Guid, List<(StockBatch layer, decimal qty)>> _lastConsumption = new();

    /// <summary>Layers consumed by an outward transaction posted in this unit of work (used to carry batches on transfers).</summary>
    public IReadOnlyList<(StockBatch layer, decimal qty)> ConsumedLayers(Guid transactionId) =>
        _lastConsumption.TryGetValue(transactionId, out var l) ? l : Array.Empty<(StockBatch, decimal)>();

    private async Task LinkSerialsAsync(Product product, StockMovement m, StockTransaction tx, CancellationToken ct)
    {
        var serials = ParseSerials(m.SerialNumbers).ToList();
        if (!product.TrackSerial)
        {
            if (serials.Count > 0) throw AppException.Validation("serialNumbers", $"{product.Name} is not serial-tracked.");
            return;
        }
        if (m.Type is StockTransactionType.REVERSAL or StockTransactionType.TRANSFER_IN) return;
        if (serials.Count != (int)m.Quantity || m.Quantity != Math.Floor(m.Quantity))
            throw AppException.Validation("serialNumbers", $"{product.Name} requires exactly {m.Quantity:0} serial number(s); {serials.Count} given.");
        var existing = await db.Set<ProductSerialNumber>().Where(s => s.ProductId == product.Id && serials.Contains(s.SerialNo)).ToListAsync(ct);
        if (m.Direction > 0)
        {
            foreach (var sn in serials)
            {
                var row = existing.FirstOrDefault(e => e.SerialNo.Equals(sn, StringComparison.OrdinalIgnoreCase));
                if (row is not null && row.Status is SerialStatus.InStock or SerialStatus.Reserved)
                    throw AppException.Validation("serialNumbers", $"Serial {sn} of {product.Name} is already in stock.");
                if (row is null)
                {
                    row = new ProductSerialNumber { OrganisationId = tx.OrganisationId, ProductId = product.Id, SerialNo = sn };
                    db.Set<ProductSerialNumber>().Add(row);
                }
                row.WarehouseId = m.WarehouseId; row.Status = SerialStatus.InStock; row.InwardTransactionId = tx.Id; row.BatchNo = tx.BatchNo;
                row.WarrantyExpiry = product.WarrantyMonths > 0 ? DateTime.UtcNow.AddMonths(product.WarrantyMonths) : row.WarrantyExpiry;
            }
        }
        else
        {
            foreach (var sn in serials)
            {
                var row = existing.FirstOrDefault(e => e.SerialNo.Equals(sn, StringComparison.OrdinalIgnoreCase) && e.WarehouseId == m.WarehouseId && e.Status == SerialStatus.InStock)
                    ?? throw AppException.Validation("serialNumbers", $"Serial {sn} of {product.Name} is not in stock in the selected warehouse.");
                row.Status = m.Type switch
                {
                    StockTransactionType.SALES => SerialStatus.Sold,
                    StockTransactionType.DAMAGE => SerialStatus.Damaged,
                    StockTransactionType.TRANSFER_OUT => SerialStatus.InStock,
                    _ => SerialStatus.Issued
                };
                if (m.Type == StockTransactionType.TRANSFER_OUT && m.CounterWarehouseId is { } dest) row.WarehouseId = dest;
                row.OutwardTransactionId = tx.Id;
            }
        }
    }

    /// <summary>Posts exact reversal entries for every unreversed transaction of a document. Original rows stay intact.</summary>
    public async Task<List<StockTransaction>> ReverseAsync(string referenceType, Guid referenceId, string reason, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("Stock reversal requires an active database transaction.");
        var orgId = current.OrganisationId ?? throw AppException.Forbidden();
        var settings = await db.Set<OrganisationSettings>().AsNoTracking().FirstAsync(ct);
        var originals = await db.Set<StockTransaction>()
            .Where(t => t.ReferenceType == referenceType && t.ReferenceId == referenceId && !t.IsReversed && t.ReversalOfId == null)
            .OrderBy(t => t.ProductId).ThenBy(t => t.WarehouseId).ToListAsync(ct);
        var result = new List<StockTransaction>();
        foreach (var key in originals.Select(o => (o.ProductId, o.WarehouseId)).Distinct()) await LockBalanceAsync(orgId, key.ProductId, key.WarehouseId, ct);

        // Reverse inwards first check: an inward can only be reversed if its batch is still available.
        foreach (var o in originals)
        {
            var balance = await db.Set<StockBalance>().FirstAsync(b => b.ProductId == o.ProductId && b.WarehouseId == o.WarehouseId, ct);
            var rev = new StockTransaction
            {
                OrganisationId = orgId, TransactionDate = DateTime.UtcNow, TransactionType = StockTransactionType.REVERSAL, ProductId = o.ProductId,
                WarehouseId = o.WarehouseId, CounterWarehouseId = o.CounterWarehouseId, Quantity = -o.Quantity, UnitCost = o.UnitCost, TotalCost = o.TotalCost,
                ReferenceType = o.ReferenceType, ReferenceId = o.ReferenceId, ReferenceNumber = o.ReferenceNumber, ReferenceLineId = o.ReferenceLineId,
                PostingKey = "REV:" + o.PostingKey, Reason = reason, ReversalOfId = o.Id, BatchNo = o.BatchNo, BatchId = o.BatchId, SerialNumbers = o.SerialNumbers,
                BranchId = o.BranchId, CreatedBy = current.UserId
            };
            if (o.Quantity > 0)
            {
                // Remove the layer created by the inward
                var layer = await db.Set<StockBatch>().FirstOrDefaultAsync(b => b.SourceTransactionId == o.Id, ct);
                var qty = o.Quantity;
                if (balance.Quantity - qty < 0 && !settings.AllowNegativeStock)
                    throw AppException.Validation("stock", $"Cannot reverse {o.ReferenceNumber}: stock received has already been consumed.");
                if (layer is not null) layer.QuantityAvailable = Math.Max(0, layer.QuantityAvailable - qty);
                balance.Quantity -= qty;
                balance.TotalValue = balance.Quantity <= 0 ? 0 : Math.Max(0, balance.TotalValue - o.TotalCost);
                if (balance.Quantity > 0) balance.AverageCost = Math.Round(balance.TotalValue / balance.Quantity, 4);
                foreach (var sn in await db.Set<ProductSerialNumber>().Where(s => s.InwardTransactionId == o.Id && s.Status == SerialStatus.InStock).ToListAsync(ct))
                    sn.Status = SerialStatus.Returned;
            }
            else
            {
                var qty = -o.Quantity;
                balance.Quantity += qty;
                balance.TotalValue += o.TotalCost;
                balance.AverageCost = balance.Quantity > 0 ? Math.Round(balance.TotalValue / balance.Quantity, 4) : balance.AverageCost;
                db.Set<StockBatch>().Add(new StockBatch
                {
                    OrganisationId = orgId, ProductId = o.ProductId, WarehouseId = o.WarehouseId, BatchNo = (o.BatchNo ?? "REV").Split(',')[0],
                    UnitCost = o.UnitCost, QuantityReceived = qty, QuantityAvailable = qty, ReceivedAt = DateTime.UtcNow, SourceTransactionId = rev.Id
                });
                foreach (var sn in await db.Set<ProductSerialNumber>().Where(s => s.OutwardTransactionId == o.Id).ToListAsync(ct))
                { sn.Status = SerialStatus.InStock; sn.WarehouseId = o.WarehouseId; }
            }
            rev.BalanceAfter = balance.Quantity;
            rev.ValueAfter = balance.TotalValue;
            balance.LastMovementAt = DateTime.UtcNow;
            o.IsReversed = true;
            db.Set<StockTransaction>().Add(rev);
            result.Add(rev);
        }
        await db.SaveChangesAsync(ct);
        return result;
    }

    // -------- Reservations --------
    public async Task<StockReservation> ReserveAsync(Guid productId, Guid warehouseId, decimal qty, string refType, Guid? refId, string? refNumber, DateTime? expiresAt, string? notes, CancellationToken ct = default)
    {
        if (qty <= 0) throw AppException.Validation("quantity", "Quantity must be positive.");
        var orgId = current.OrganisationId ?? throw AppException.Forbidden();
        var balance = await LockBalanceAsync(orgId, productId, warehouseId, ct);
        var settings = await db.Set<OrganisationSettings>().AsNoTracking().FirstAsync(ct);
        var available = balance.Quantity - balance.ReservedQuantity;
        if (available < qty && !settings.AllowNegativeStock)
        {
            var name = await db.Set<Product>().Where(p => p.Id == productId).Select(p => p.Name).FirstAsync(ct);
            throw AppException.Validation("quantity", $"Only {available:0.###} of {name} available to reserve.");
        }
        balance.ReservedQuantity += qty;
        var r = new StockReservation
        {
            OrganisationId = orgId, ProductId = productId, WarehouseId = warehouseId, Quantity = qty, ReferenceType = refType, ReferenceId = refId,
            ReferenceNumber = refNumber, ExpiresAt = expiresAt, Notes = notes
        };
        db.Set<StockReservation>().Add(r);
        await db.SaveChangesAsync(ct);
        return r;
    }

    public async Task ReleaseReservationsAsync(Func<IQueryable<StockReservation>, IQueryable<StockReservation>> filter, ReservationStatus newStatus, CancellationToken ct = default)
    {
        var orgId = current.OrganisationId ?? throw AppException.Forbidden();
        var rows = await filter(db.Set<StockReservation>().Where(r => r.Status == ReservationStatus.Active)).ToListAsync(ct);
        foreach (var r in rows)
        {
            var balance = await LockBalanceAsync(orgId, r.ProductId, r.WarehouseId, ct);
            balance.ReservedQuantity = Math.Max(0, balance.ReservedQuantity - r.Quantity);
            r.Status = newStatus;
            r.ReleasedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<T> RunInTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is not null) return await work();
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
            try
            {
                var result = await work();
                await tx.CommitAsync(ct);
                return result;
            }
            catch
            {
                await tx.RollbackAsync(ct);
                foreach (var e in db.ChangeTracker.Entries().ToList()) e.State = EntityState.Detached;
                throw;
            }
        });
    }
}
