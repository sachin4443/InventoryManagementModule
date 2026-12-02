using InventoryManagement.Domain.Common;

namespace InventoryManagement.Domain.Entities;

// ======================= Licensing (named-user seats) =======================
/// <summary>Assigns a licensed product seat (e.g. FINANCE) to a user of the organisation.</summary>
public class UserLicenceSeat : TenantEntity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public string ProductCode { get; set; } = "";
}

// ======================= GST compliance =======================
public class GstComplianceSetting : TenantEntity
{
    /// <summary>Manual = JSON download / manual entry; Gsp = API through a GST Suvidha Provider.</summary>
    public string Mode { get; set; } = "Manual";
    public string? GspBaseUrl { get; set; }
    public string? ClientId { get; set; }
    public string? ClientSecretEncrypted { get; set; }
    public string? ApiUsername { get; set; }
    public string? ApiPasswordEncrypted { get; set; }
    public bool EInvoiceEnabled { get; set; }
    public bool EwayBillEnabled { get; set; }
    /// <summary>Consignment value above which an e-way bill is required (default ₹50,000).</summary>
    public decimal EwayBillThreshold { get; set; } = 50000;
    public DateTime? LastTestedAt { get; set; }
    public string? LastTestMessage { get; set; }
}

public class EInvoiceRecord : TenantEntity
{
    public string DocumentType { get; set; } = "";
    public Guid DocumentId { get; set; }
    public string DocumentNumber { get; set; } = "";
    /// <summary>Pending | Generated | Cancelled | Failed.</summary>
    public string Status { get; set; } = "Pending";
    public string? Irn { get; set; }
    public string? AckNo { get; set; }
    public DateTime? AckDate { get; set; }
    public string? SignedQrCode { get; set; }
    public string? SignedInvoice { get; set; }
    public string? RequestJson { get; set; }
    public string? ResponseJson { get; set; }
    public string? Error { get; set; }
    public string? CancelReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string Source { get; set; } = "Manual";
}

public class EwayBill : TenantEntity
{
    public string DocumentType { get; set; } = "";
    public Guid DocumentId { get; set; }
    public string DocumentNumber { get; set; } = "";
    /// <summary>Draft | Generated | Cancelled | Failed.</summary>
    public string Status { get; set; } = "Draft";
    public string? EwbNo { get; set; }
    public DateTime? EwbDate { get; set; }
    public DateTime? ValidUpto { get; set; }
    public string SupplyType { get; set; } = "O";
    public string SubSupplyType { get; set; } = "1";
    public int DistanceKm { get; set; }
    /// <summary>1 Road, 2 Rail, 3 Air, 4 Ship.</summary>
    public string TransMode { get; set; } = "1";
    public string? TransporterId { get; set; }
    public string? TransporterName { get; set; }
    public string? TransDocNo { get; set; }
    public DateTime? TransDocDate { get; set; }
    public string? VehicleNo { get; set; }
    public string VehicleType { get; set; } = "R";
    public decimal TotalValue { get; set; }
    public string? RequestJson { get; set; }
    public string? ResponseJson { get; set; }
    public string? Error { get; set; }
    public string? CancelReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string Source { get; set; } = "Manual";
}

// ======================= Subcontracting (third-party work orders) =======================
public class SubcontractOrder : TenantEntity
{
    public string Number { get; set; } = "";
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid? BillOfMaterialId { get; set; }
    public decimal PlannedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal ServiceRate { get; set; }
    /// <summary>Our warehouse materials are sent from and finished goods received into.</summary>
    public Guid WarehouseId { get; set; }
    /// <summary>Virtual warehouse representing stock lying with the job worker.</summary>
    public Guid JobWorkerWarehouseId { get; set; }
    public DateTime? DueDate { get; set; }
    /// <summary>Draft | Issued | PartiallyReceived | Completed | Cancelled.</summary>
    public string Status { get; set; } = "Draft";
    public decimal MaterialCost { get; set; }
    public decimal ServiceCost { get; set; }
    public Guid? PurchaseInvoiceId { get; set; }
    public string? Notes { get; set; }
    public uint RowVersion { get; set; }
    public List<SubcontractMaterial> Materials { get; set; } = new();
}

public class SubcontractMaterial : TenantEntity
{
    public Guid SubcontractOrderId { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    /// <summary>Quantity of this material needed per unit of output.</summary>
    public decimal QuantityPerUnit { get; set; }
    public decimal RequiredQuantity { get; set; }
    public decimal SentQuantity { get; set; }
    public decimal ConsumedQuantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
}

/// <summary>Job-work challan (material dispatch / return) or goods receipt from a job worker.</summary>
public class SubcontractMovement : TenantEntity
{
    public Guid SubcontractOrderId { get; set; }
    public string Number { get; set; } = "";
    /// <summary>Dispatch | Receipt | Return.</summary>
    public string MovementType { get; set; } = "Dispatch";
    public DateTime MovementDate { get; set; } = DateTime.UtcNow;
    public string LinesJson { get; set; } = "[]";
    public decimal Quantity { get; set; }
    public decimal Value { get; set; }
    public string? VehicleNo { get; set; }
    public string? Remarks { get; set; }
}

// ======================= Manufacturing: routing & work centres =======================
public class WorkCenter : MasterEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal CostPerHour { get; set; }
    public decimal CapacityHoursPerDay { get; set; } = 8;
    public string? Description { get; set; }
}

public class BomOperation : TenantEntity
{
    public Guid BillOfMaterialId { get; set; }
    public int Sequence { get; set; }
    public string Name { get; set; } = "";
    public Guid? WorkCenterId { get; set; }
    public WorkCenter? WorkCenter { get; set; }
    public decimal SetupMinutes { get; set; }
    public decimal RunMinutesPerUnit { get; set; }
}

public class ProductionOperation : TenantEntity
{
    public Guid ProductionOrderId { get; set; }
    public int Sequence { get; set; }
    public string Name { get; set; } = "";
    public Guid? WorkCenterId { get; set; }
    public WorkCenter? WorkCenter { get; set; }
    public decimal PlannedMinutes { get; set; }
    public decimal ActualMinutes { get; set; }
    public decimal CompletedQuantity { get; set; }
    /// <summary>Pending | InProgress | Completed.</summary>
    public string Status { get; set; } = "Pending";
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Operator { get; set; }
    public decimal Cost { get; set; }
}

// ======================= Finance =======================
public class Account : MasterEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Asset | Liability | Equity | Income | Expense.</summary>
    public string AccountType { get; set; } = "Asset";
    public Guid? ParentId { get; set; }
    public bool IsGroup { get; set; }
    public bool IsSystem { get; set; }
    public string? SystemCode { get; set; }
    /// <summary>Opening balance: positive = debit, negative = credit.</summary>
    public decimal OpeningBalance { get; set; }
    public bool IsBank { get; set; }
    public bool IsCash { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNo { get; set; }
    public string? Ifsc { get; set; }
    public string? Description { get; set; }
}

public class JournalEntry : TenantEntity
{
    public string Number { get; set; } = "";
    public DateTime EntryDate { get; set; } = DateTime.UtcNow;
    /// <summary>Journal | Payment | Receipt | Contra | Sales | Purchase | DebitNote | CreditNote | Depreciation | Payroll | Expense | Opening | Reversal.</summary>
    public string VoucherType { get; set; } = "Journal";
    public string? Narration { get; set; }
    public string? SourceType { get; set; }
    public Guid? SourceId { get; set; }
    public string? SourceNumber { get; set; }
    /// <summary>Posted | Reversed.</summary>
    public string Status { get; set; } = "Posted";
    public Guid? ReversalOfId { get; set; }
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    /// <summary>Idempotency key for automatic postings.</summary>
    public string? PostingKey { get; set; }
    public bool IsAutomatic { get; set; }
    public List<JournalLine> Lines { get; set; } = new();
}

public class JournalLine : TenantEntity
{
    public Guid JournalEntryId { get; set; }
    public Guid AccountId { get; set; }
    public Account? Account { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    /// <summary>Customer | Supplier | Employee (sub-ledger).</summary>
    public string? PartyType { get; set; }
    public Guid? PartyId { get; set; }
    public string? Narration { get; set; }
    public DateTime? ClearedDate { get; set; }
    public string? BankReference { get; set; }
}

public class FinanceSetting : TenantEntity
{
    /// <summary>No postings are allowed on or before this date (period lock).</summary>
    public DateTime? LockDate { get; set; }
    public bool AutoPostDocuments { get; set; } = true;
    public Guid? DefaultBankAccountId { get; set; }
    public Guid? DefaultCashAccountId { get; set; }
}

// ======================= CRM =======================
public class Lead : MasterEntity
{
    public string Number { get; set; } = "";
    public string Name { get; set; } = "";
    public string? CompanyName { get; set; }
    public string? Email { get; set; }
    public string? Mobile { get; set; }
    public string Source { get; set; } = "Website";
    /// <summary>New | Contacted | Qualified | Lost | Converted.</summary>
    public string Status { get; set; } = "New";
    public Guid? OwnerUserId { get; set; }
    public decimal ExpectedValue { get; set; }
    public string? Requirement { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public DateTime? NextFollowUpAt { get; set; }
    public string? LostReason { get; set; }
    public Guid? ConvertedCustomerId { get; set; }
    public Guid? ConvertedOpportunityId { get; set; }
}

public class Opportunity : MasterEntity
{
    public string Number { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public Guid? LeadId { get; set; }
    /// <summary>Prospecting | Qualification | Proposal | Negotiation | Won | Lost.</summary>
    public string Stage { get; set; } = "Prospecting";
    public decimal Probability { get; set; } = 10;
    public decimal ExpectedValue { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    public Guid? OwnerUserId { get; set; }
    public Guid? SalesQuotationId { get; set; }
    public Guid? SalesOrderId { get; set; }
    public string? LostReason { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string? Notes { get; set; }
}

public class CrmActivity : MasterEntity
{
    /// <summary>Lead | Opportunity | Customer.</summary>
    public string EntityType { get; set; } = "Lead";
    public Guid EntityId { get; set; }
    /// <summary>Call | Meeting | Email | Visit | Note | Demo.</summary>
    public string ActivityType { get; set; } = "Call";
    public string Subject { get; set; } = "";
    public string? Notes { get; set; }
    public DateTime ActivityDate { get; set; } = DateTime.UtcNow;
    public string? Outcome { get; set; }
    public DateTime? NextFollowUpAt { get; set; }
    public Guid? OwnerUserId { get; set; }
    public bool IsDone { get; set; } = true;
}

// ======================= HRMS =======================
public class Holiday : MasterEntity
{
    public DateTime HolidayDate { get; set; }
    public string Name { get; set; } = "";
    public bool IsOptional { get; set; }
    public Guid? BranchId { get; set; }
}

public class LeaveType : MasterEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal AnnualQuota { get; set; }
    public bool IsPaid { get; set; } = true;
    public bool CarryForward { get; set; }
    public decimal MaxCarryForward { get; set; }
}

public class LeaveApplication : TenantEntity
{
    public string Number { get; set; } = "";
    public Guid EmployeeId { get; set; }
    public EmployeeProfile? Employee { get; set; }
    public Guid LeaveTypeId { get; set; }
    public LeaveType? LeaveType { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public bool HalfDay { get; set; }
    public decimal Days { get; set; }
    public string? Reason { get; set; }
    /// <summary>Pending | Approved | Rejected | Cancelled.</summary>
    public string Status { get; set; } = "Pending";
    public Guid? DecidedBy { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? DecisionComment { get; set; }
}

public class AttendanceRecord : TenantEntity
{
    public Guid EmployeeId { get; set; }
    public EmployeeProfile? Employee { get; set; }
    public DateTime AttendanceDate { get; set; }
    /// <summary>Present | Absent | HalfDay | Leave | Holiday | WeekOff.</summary>
    public string Status { get; set; } = "Present";
    public DateTime? CheckIn { get; set; }
    public DateTime? CheckOut { get; set; }
    public decimal WorkHours { get; set; }
    public bool IsPaidLeave { get; set; } = true;
    public string? Remarks { get; set; }
}

public class SalaryStructure : MasterEntity
{
    public Guid EmployeeId { get; set; }
    public EmployeeProfile? Employee { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
    public decimal Basic { get; set; }
    public decimal Hra { get; set; }
    public decimal SpecialAllowance { get; set; }
    public decimal OtherAllowance { get; set; }
    public bool PfApplicable { get; set; } = true;
    public bool EsiApplicable { get; set; } = true;
    public decimal ProfessionalTax { get; set; } = 200;
    public decimal TdsMonthly { get; set; }
    public decimal OtherDeduction { get; set; }
    public string? BankAccountNo { get; set; }
    public string? Ifsc { get; set; }
    public string? Pan { get; set; }
    public string? Uan { get; set; }
    public string? EsiNumber { get; set; }
}

public class PayrollRun : TenantEntity
{
    public int Year { get; set; }
    public int Month { get; set; }
    /// <summary>Processed | Posted | Paid.</summary>
    public string Status { get; set; } = "Processed";
    public decimal TotalGross { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalNet { get; set; }
    public decimal TotalEmployerContribution { get; set; }
    public Guid? JournalEntryId { get; set; }
    public Guid? PaymentJournalId { get; set; }
    public List<Payslip> Payslips { get; set; } = new();
}

public class Payslip : TenantEntity
{
    public Guid PayrollRunId { get; set; }
    public Guid EmployeeId { get; set; }
    public EmployeeProfile? Employee { get; set; }
    public decimal MonthDays { get; set; }
    public decimal PaidDays { get; set; }
    public decimal LopDays { get; set; }
    public decimal Basic { get; set; }
    public decimal Hra { get; set; }
    public decimal SpecialAllowance { get; set; }
    public decimal OtherAllowance { get; set; }
    public decimal Gross { get; set; }
    public decimal PfEmployee { get; set; }
    public decimal PfEmployer { get; set; }
    public decimal EsiEmployee { get; set; }
    public decimal EsiEmployer { get; set; }
    public decimal ProfessionalTax { get; set; }
    public decimal Tds { get; set; }
    public decimal OtherDeduction { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }
}
