using InventoryManagement.Domain.Common;
using InventoryManagement.Domain.Enums;

namespace InventoryManagement.Domain.Entities;

// ---------- Assets ----------
public class AssetCategory : MasterEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public AssetKind Kind { get; set; } = AssetKind.Hardware;
    public DepreciationMethod DepreciationMethod { get; set; } = DepreciationMethod.StraightLine;
    public decimal UsefulLifeYears { get; set; } = 3;
    public decimal SalvagePercent { get; set; } = 5;
    public decimal DepreciationRatePercent { get; set; }
}

public class Asset : MasterEntity
{
    public string AssetCode { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid CategoryId { get; set; }
    public AssetCategory? Category { get; set; }
    public Guid? ProductId { get; set; }
    public string? Make { get; set; }
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public string? Imei { get; set; }
    public string? Specification { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public decimal PurchaseCost { get; set; }
    public Guid? SupplierId { get; set; }
    public string? InvoiceNumber { get; set; }
    public DateTime? WarrantyExpiry { get; set; }
    public string? AmcVendor { get; set; }
    public DateTime? AmcStart { get; set; }
    public DateTime? AmcExpiry { get; set; }
    public decimal AmcCost { get; set; }
    // Software licences
    public string? LicenceKey { get; set; }
    public int LicenceSeats { get; set; }
    public DateTime? LicenceExpiry { get; set; }
    // Location & assignment
    public Guid? BranchId { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? Location { get; set; }
    public Guid? AssignedEmployeeId { get; set; }
    public EmployeeProfile? AssignedEmployee { get; set; }
    public AssetStatus Status { get; set; } = AssetStatus.Available;
    public decimal CurrentValue { get; set; }
    public decimal AccumulatedDepreciation { get; set; }
    public DateTime? LastDepreciationDate { get; set; }
    public string? Notes { get; set; }
}

public class AssetAssignment : TenantEntity
{
    public Guid AssetId { get; set; }
    public Asset? Asset { get; set; }
    public Guid? EmployeeId { get; set; }
    public EmployeeProfile? Employee { get; set; }
    public Guid? DepartmentId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpectedReturnDate { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public string? ReturnCondition { get; set; }
    public string? Remarks { get; set; }
    public bool IsActive { get; set; } = true;
}

public class AssetTransfer : TenantEntity
{
    public Guid AssetId { get; set; }
    public Asset? Asset { get; set; }
    public Guid? FromBranchId { get; set; }
    public Guid? ToBranchId { get; set; }
    public string? FromLocation { get; set; }
    public string? ToLocation { get; set; }
    public Guid? FromDepartmentId { get; set; }
    public Guid? ToDepartmentId { get; set; }
    public DateTime TransferDate { get; set; } = DateTime.UtcNow;
    public string? Reason { get; set; }
}

public class AssetMaintenance : TenantEntity
{
    public Guid AssetId { get; set; }
    public Asset? Asset { get; set; }
    public MaintenanceType MaintenanceType { get; set; } = MaintenanceType.Preventive;
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Scheduled;
    public string? Vendor { get; set; }
    public DateTime ScheduledDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public decimal Cost { get; set; }
    public string? Description { get; set; }
    public string? Resolution { get; set; }
}

public class AssetDepreciation : TenantEntity
{
    public Guid AssetId { get; set; }
    public Asset? Asset { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public DepreciationMethod Method { get; set; }
    public decimal OpeningValue { get; set; }
    public decimal Amount { get; set; }
    public decimal ClosingValue { get; set; }
}

public class AssetDisposal : TenantEntity
{
    public Guid AssetId { get; set; }
    public Asset? Asset { get; set; }
    public DateTime DisposalDate { get; set; } = DateTime.UtcNow;
    public string Method { get; set; } = "Scrapped";
    public decimal BookValue { get; set; }
    public decimal SaleAmount { get; set; }
    public string? Reason { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;
}

// ---------- Manufacturing ----------
public class BillOfMaterial : MasterEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal OutputQuantity { get; set; } = 1;
    public decimal LabourCost { get; set; }
    public decimal OverheadCost { get; set; }
    public string? Notes { get; set; }
    public List<BillOfMaterialItem> Items { get; set; } = new();
}

public class BillOfMaterialItem : TenantEntity
{
    public Guid BillOfMaterialId { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; }
    public decimal ScrapPercent { get; set; }
}

public class ProductionOrder : TenantEntity
{
    public string Number { get; set; } = "";
    public ProductionJobType JobType { get; set; } = ProductionJobType.Production;
    public Guid? BillOfMaterialId { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public decimal PlannedQuantity { get; set; }
    public decimal ProducedQuantity { get; set; }
    public decimal ScrapQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid OutputWarehouseId { get; set; }
    public ProductionStatus Status { get; set; } = ProductionStatus.Planned;
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public decimal MaterialCost { get; set; }
    public decimal LabourCost { get; set; }
    public decimal OverheadCost { get; set; }
    public decimal TotalCost { get; set; }
    public decimal UnitCost { get; set; }
    public decimal QuotedPrice { get; set; }
    public string? Specifications { get; set; }
    public string? Notes { get; set; }
    public uint RowVersion { get; set; }
    public List<ProductionMaterial> Materials { get; set; } = new();
}

public class ProductionMaterial : TenantEntity
{
    public Guid ProductionOrderId { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal RequiredQuantity { get; set; }
    public decimal IssuedQuantity { get; set; }
    public decimal IssuedCost { get; set; }
}

public class ProductionOutput : TenantEntity
{
    public Guid ProductionOrderId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public string? BatchNo { get; set; }
    public DateTime OutputDate { get; set; } = DateTime.UtcNow;
}

public class QualityInspection : TenantEntity
{
    public Guid? ProductionOrderId { get; set; }
    public Guid? GoodsReceiptId { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal InspectedQuantity { get; set; }
    public decimal PassedQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }
    public InspectionResult Result { get; set; } = InspectionResult.Pending;
    public string? Inspector { get; set; }
    public DateTime InspectionDate { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }
}

public class ProductionScrap : TenantEntity
{
    public Guid ProductionOrderId { get; set; }
    public Guid? ProductId { get; set; }
    public decimal Quantity { get; set; }
    public string? Reason { get; set; }
    public DateTime ScrapDate { get; set; } = DateTime.UtcNow;
}

// ---------- Tasks ----------
public class TaskItem : TenantEntity
{
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public TaskState Status { get; set; } = TaskState.Open;
    public DateTime? DueDate { get; set; }
    public Guid? DepartmentId { get; set; }
    public DateTime? CompletedAt { get; set; }
    /// <summary>JSON array [{text, done}].</summary>
    public string ChecklistJson { get; set; } = "[]";
    public DateTime? ReminderSentAt { get; set; }
    public List<TaskAssignment> Assignments { get; set; } = new();
    public List<TaskComment> Comments { get; set; } = new();
}

public class TaskAssignment : TenantEntity
{
    public Guid TaskItemId { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
}

public class TaskComment : TenantEntity
{
    public Guid TaskItemId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = "";
    public string Comment { get; set; } = "";
}

/// <summary>Generic tenant-scoped file attachment for any entity.</summary>
public class Attachment : TenantEntity
{
    public string EntityType { get; set; } = "";
    public Guid EntityId { get; set; }
    public string FileName { get; set; } = "";
    public string StoragePath { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long SizeBytes { get; set; }
}

// ---------- Notifications & approvals ----------
public class Notification : BaseEntity
{
    public Guid? OrganisationId { get; set; }
    public Guid UserId { get; set; }
    public NotificationType Type { get; set; } = NotificationType.Info;
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public string? Link { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public string? DedupKey { get; set; }
}

public class NotificationTemplate : TenantEntity
{
    public string Code { get; set; } = "";
    public string Channel { get; set; } = "Email";
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
}

public class ApprovalWorkflow : TenantEntity
{
    public string DocumentType { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
    /// <summary>Optional: only documents with grand total above this amount need approval.</summary>
    public decimal MinimumAmount { get; set; }
    public List<ApprovalStep> Steps { get; set; } = new();
}

public class ApprovalStep : TenantEntity
{
    public Guid WorkflowId { get; set; }
    public int Level { get; set; }
    public string Name { get; set; } = "";
    public Guid? RoleId { get; set; }
    public Guid? UserId { get; set; }
}

public class ApprovalRequest : TenantEntity
{
    public string DocumentType { get; set; } = "";
    public Guid DocumentId { get; set; }
    public string? DocumentNumber { get; set; }
    public Guid WorkflowId { get; set; }
    public int CurrentLevel { get; set; } = 1;
    public int TotalLevels { get; set; }
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public Guid RequestedBy { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<ApprovalHistory> History { get; set; } = new();
}

public class ApprovalHistory : TenantEntity
{
    public Guid ApprovalRequestId { get; set; }
    public int Level { get; set; }
    public ApprovalStatus Action { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = "";
    public string? Comment { get; set; }
}

// ---------- Reports & integration ----------
public class ReportTemplate : TenantEntity
{
    public string Name { get; set; } = "";
    public string ReportCode { get; set; } = "";
    /// <summary>JSON: {columns:[], filters:{}, groupBy, sortBy, sortDesc, dateFrom, dateTo}.</summary>
    public string ConfigJson { get; set; } = "{}";
    public bool IsShared { get; set; }
    /// <summary>None | Daily | Weekly | Monthly.</summary>
    public string Schedule { get; set; } = "None";
    public string ScheduleFormat { get; set; } = "xlsx";
    public string? Recipients { get; set; }
    public DateTime? LastRunAt { get; set; }
    public DateTime? NextRunAt { get; set; }
}

public class ReportExportJob : TenantEntity
{
    public string ReportCode { get; set; } = "";
    public string Format { get; set; } = "xlsx";
    public string ParametersJson { get; set; } = "{}";
    public JobStatus Status { get; set; } = JobStatus.Queued;
    public string? FileName { get; set; }
    public string? StoragePath { get; set; }
    public string? Error { get; set; }
    public int RowCount { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class IntegrationSetting : TenantEntity
{
    public string Provider { get; set; } = "Tally";
    public bool IsEnabled { get; set; }
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 9000;
    public string? CompanyName { get; set; }
    public string? DetectedProduct { get; set; }
    public string? DetectedVersion { get; set; }
    public bool AutoSync { get; set; }
    public int SyncIntervalMinutes { get; set; } = 60;
    public string SyncDirection { get; set; } = "Export";
    public DateTime? LastTestedAt { get; set; }
    public bool? LastTestSuccess { get; set; }
    public string? LastTestMessage { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public string? PurchaseLedger { get; set; } = "Purchase Accounts";
    public string? SalesLedger { get; set; } = "Sales Accounts";
    public string? CgstLedger { get; set; } = "CGST";
    public string? SgstLedger { get; set; } = "SGST";
    public string? IgstLedger { get; set; } = "IGST";
}

public class TallyMapping : TenantEntity
{
    /// <summary>Ledger | StockItem | Unit | Godown | Gst | Voucher | Supplier | Customer.</summary>
    public string MappingType { get; set; } = "";
    public Guid? LocalId { get; set; }
    public string LocalName { get; set; } = "";
    public string TallyName { get; set; } = "";
}

public class TallySyncLog : TenantEntity
{
    public string DocumentType { get; set; } = "";
    public Guid? DocumentId { get; set; }
    public string? DocumentNumber { get; set; }
    public string Direction { get; set; } = "Export";
    public bool Success { get; set; }
    public string? ContentHash { get; set; }
    public string? RequestXml { get; set; }
    public string? ResponseText { get; set; }
    public string? Error { get; set; }
    public bool IsManual { get; set; }
}
