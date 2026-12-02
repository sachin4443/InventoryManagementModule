using InventoryManagement.Domain.Common;
using InventoryManagement.Domain.Enums;

namespace InventoryManagement.Domain.Entities;

public class Category : MasterEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public Guid? ParentId { get; set; }
    public Category? Parent { get; set; }
    public string? ImageUrl { get; set; }
    public string? Description { get; set; }
}

public class Brand : MasterEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string? Manufacturer { get; set; }
}

public class Unit : MasterEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public int DecimalPlaces { get; set; }
}

public class UnitConversion : MasterEntity
{
    public Guid FromUnitId { get; set; }
    public Guid ToUnitId { get; set; }
    /// <summary>1 FromUnit = Factor ToUnit.</summary>
    public decimal Factor { get; set; }
    public Guid? ProductId { get; set; }
}

public class Product : MasterEntity
{
    public string Code { get; set; } = "";
    public string Sku { get; set; } = "";
    public string? Barcode { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public ProductType ProductType { get; set; } = ProductType.Simple;
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
    public Guid? SubCategoryId { get; set; }
    public Guid? BrandId { get; set; }
    public Brand? Brand { get; set; }
    public string? Manufacturer { get; set; }
    public Guid UnitId { get; set; }
    public Unit? Unit { get; set; }
    public string? HsnCode { get; set; }
    public decimal GstRate { get; set; }
    public decimal CessRate { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal WholesalePrice { get; set; }
    public decimal Mrp { get; set; }
    public decimal MinimumStock { get; set; }
    public decimal MaximumStock { get; set; }
    public decimal ReorderLevel { get; set; }
    public decimal ReorderQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public bool TrackBatch { get; set; }
    public bool TrackSerial { get; set; }
    public bool TrackExpiry { get; set; }
    public int WarrantyMonths { get; set; }
    public int ShelfLifeDays { get; set; }
    /// <summary>Variant products reference their parent template product.</summary>
    public Guid? ParentProductId { get; set; }
    public string? VariantAttributesJson { get; set; }
    public bool IsStockItem => ProductType is not (ProductType.Service or ProductType.NonStock);
    public List<ProductImage> Images { get; set; } = new();
    public List<ProductBarcode> Barcodes { get; set; } = new();
    public List<ProductComponent> Components { get; set; } = new();
}

public class ProductImage : TenantEntity
{
    public Guid ProductId { get; set; }
    public string Url { get; set; } = "";
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }
}

public class ProductBarcode : TenantEntity
{
    public Guid ProductId { get; set; }
    public string Barcode { get; set; } = "";
    public string Symbology { get; set; } = "CODE128";
    public decimal PackQuantity { get; set; } = 1;
}

/// <summary>Kit / composite product components; selling a composite issues its components.</summary>
public class ProductComponent : TenantEntity
{
    public Guid ProductId { get; set; }
    public Guid ComponentProductId { get; set; }
    public Product? ComponentProduct { get; set; }
    public decimal Quantity { get; set; }
}

public class Warehouse : MasterEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public string WarehouseType { get; set; } = "Warehouse";
    public string? Address { get; set; }
    public string? City { get; set; }
    public Guid? ManagerEmployeeId { get; set; }
    public bool IsDefault { get; set; }
}

public class WarehouseLocation : MasterEntity
{
    public Guid WarehouseId { get; set; }
    public Guid? ParentId { get; set; }
    public LocationType LocationType { get; set; } = LocationType.Rack;
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

/// <summary>Materialised current stock per product per warehouse. Only modified by the stock ledger service.</summary>
public class StockBalance : TenantEntity
{
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public decimal Quantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal AverageCost { get; set; }
    public decimal TotalValue { get; set; }
    public DateTime? LastMovementAt { get; set; }
    public uint RowVersion { get; set; }
}

/// <summary>Immutable stock ledger. Never updated except IsReversed flag; corrections via reversal rows.</summary>
public class StockTransaction : TenantEntity
{
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    public StockTransactionType TransactionType { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public Guid? LocationId { get; set; }
    public Guid? CounterWarehouseId { get; set; }
    /// <summary>Signed quantity: positive = in, negative = out.</summary>
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public decimal BalanceAfter { get; set; }
    public decimal ValueAfter { get; set; }
    public Guid? BatchId { get; set; }
    public string? BatchNo { get; set; }
    public string? SerialNumbers { get; set; }
    public string ReferenceType { get; set; } = "";
    public Guid? ReferenceId { get; set; }
    public string? ReferenceNumber { get; set; }
    public Guid? ReferenceLineId { get; set; }
    /// <summary>Unique idempotency key preventing duplicate posting.</summary>
    public string PostingKey { get; set; } = "";
    public string? Reason { get; set; }
    public Guid? ReversalOfId { get; set; }
    public bool IsReversed { get; set; }
    public Guid? BranchId { get; set; }
}

/// <summary>Cost layer / batch. Every receipt creates a batch row used for FIFO/LIFO/FEFO and expiry tracking.</summary>
public class StockBatch : TenantEntity
{
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public string BatchNo { get; set; } = "";
    public DateTime? ManufacturingDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public decimal UnitCost { get; set; }
    public decimal QuantityReceived { get; set; }
    public decimal QuantityAvailable { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public Guid? SourceTransactionId { get; set; }
    public bool IsRecalled { get; set; }
    public string? RecallReason { get; set; }
    public uint RowVersion { get; set; }
}

public class ProductSerialNumber : TenantEntity
{
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid? WarehouseId { get; set; }
    public string SerialNo { get; set; } = "";
    public string? Imei { get; set; }
    public SerialStatus Status { get; set; } = SerialStatus.InStock;
    public string? BatchNo { get; set; }
    public DateTime? WarrantyExpiry { get; set; }
    public Guid? InwardTransactionId { get; set; }
    public Guid? OutwardTransactionId { get; set; }
    public Guid? CustomerId { get; set; }
    public string? Notes { get; set; }
}

public class StockReservation : TenantEntity
{
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid WarehouseId { get; set; }
    public decimal Quantity { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Active;
    public string ReferenceType { get; set; } = "Manual";
    public Guid? ReferenceId { get; set; }
    public string? ReferenceNumber { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? Notes { get; set; }
    public DateTime? ReleasedAt { get; set; }
}

public class Budget : MasterEntity
{
    public string Name { get; set; } = "";
    public Guid? DepartmentId { get; set; }
    public Guid? CategoryId { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
}
