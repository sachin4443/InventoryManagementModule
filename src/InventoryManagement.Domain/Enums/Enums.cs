namespace InventoryManagement.Domain.Enums;

public enum UserType { RootAdmin = 1, SuperAdmin = 2, OrganisationUser = 3 }
public enum OrganisationStatus { Active = 1, Inactive = 2, Suspended = 3 }
public enum SubscriptionStatus { Trial = 1, Active = 2, Grace = 3, Expired = 4, Cancelled = 5 }
public enum BillingType { Free = 0, Monthly = 1, Quarterly = 3, HalfYearly = 6, Yearly = 12, Custom = 99, Lifetime = 100 }
public enum LicenceStatus { Generated = 1, Activated = 2, Revoked = 3, Expired = 4, Superseded = 5 }
public enum PaymentStatus { Pending = 1, Completed = 2, Failed = 3, Refunded = 4 }

public enum DocumentStatus
{
    Draft = 1, PendingApproval = 2, Approved = 3, Rejected = 4,
    Posted = 5, PartiallyProcessed = 6, Completed = 7, Cancelled = 8
}

public enum StockTransactionType
{
    IN = 1, OUT = 2, TRANSFER_OUT = 3, TRANSFER_IN = 4, ADJUSTMENT = 5, PURCHASE = 6, PURCHASE_RETURN = 7,
    SALES = 8, SALES_RETURN = 9, OPENING_STOCK = 10, PRODUCTION_CONSUMPTION = 11, PRODUCTION_OUTPUT = 12,
    DAMAGE = 13, EXPIRY = 14, LOST = 15, REVERSAL = 16
}

public enum ValuationMethod { WeightedAverage = 1, FIFO = 2, LIFO = 3, FEFO = 4 }

public enum ProductType { Simple = 1, Variant = 2, Composite = 3, Service = 4, Consumable = 5, RawMaterial = 6, FinishedGood = 7, NonStock = 8 }

public enum StockEntryType { Inward = 1, Outward = 2, Opening = 3 }
public enum AdjustmentType { Increase = 1, Decrease = 2, Damage = 3, Expiry = 4, Lost = 5, Reconciliation = 6 }
public enum ReservationStatus { Active = 1, Released = 2, Consumed = 3 }
public enum SerialStatus { InStock = 1, Issued = 2, Sold = 3, Returned = 4, Damaged = 5, Reserved = 6 }
public enum LocationType { Zone = 1, Rack = 2, Shelf = 3, Bin = 4 }

public enum DataScope { Own = 1, Department = 2, Branch = 3, All = 4 }

[Flags]
public enum PermissionAction
{
    None = 0, View = 1, Add = 2, Edit = 4, Delete = 8, Approve = 16, Reject = 32,
    Export = 64, Print = 128, Import = 256,
    All = View | Add | Edit | Delete | Approve | Reject | Export | Print | Import
}

public enum AssetStatus { Available = 1, Assigned = 2, InRepair = 3, Disposed = 4, Lost = 5, Retired = 6 }
public enum AssetKind { Hardware = 1, Software = 2, Furniture = 3, Vehicle = 4, Equipment = 5, Other = 99 }
public enum DepreciationMethod { None = 0, StraightLine = 1, WrittenDownValue = 2 }
public enum MaintenanceType { Preventive = 1, Repair = 2, AmcVisit = 3, Inspection = 4 }
public enum MaintenanceStatus { Scheduled = 1, InProgress = 2, Completed = 3, Cancelled = 4 }

public enum ProductionStatus { Planned = 1, Released = 2, InProgress = 3, Completed = 4, Cancelled = 5 }
public enum ProductionJobType { Production = 1, JobWork = 2, Printing = 3, CustomOrder = 4 }
public enum InspectionResult { Pending = 1, Passed = 2, Failed = 3, PartiallyPassed = 4 }

public enum TaskPriority { Low = 1, Medium = 2, High = 3, Critical = 4 }
public enum TaskState { Open = 1, InProgress = 2, OnHold = 3, Completed = 4, Cancelled = 5 }

public enum ApprovalStatus { Pending = 1, Approved = 2, Rejected = 3, Cancelled = 4, Resubmitted = 5 }
public enum NotificationType { Info = 1, Success = 2, Warning = 3, Error = 4, LowStock = 10, Expiry = 11, Approval = 12, Task = 13, Subscription = 14, Transfer = 15, AssetReturn = 16 }

public enum FulfilmentStatus { NotApplicable = 0, Pending = 1, Picking = 2, Packed = 3, Shipped = 4, Delivered = 5, Returned = 6 }
public enum SalesChannel { Direct = 1, Pos = 2, Online = 3, Marketplace = 4, Wholesale = 5 }
public enum BackupType { PlatformDatabase = 1, OrganisationExport = 2 }
public enum JobStatus { Queued = 1, Running = 2, Completed = 3, Failed = 4 }
