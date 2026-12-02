using InventoryManagement.Domain.Common;
using InventoryManagement.Domain.Enums;

namespace InventoryManagement.Domain.Entities;

/// <summary>
/// Common header for all business documents. Every concrete document has its own table
/// (the abstract base is not mapped as an entity) so relationships stay explicit.
/// </summary>
public abstract class DocumentBase : TenantEntity
{
    public string Number { get; set; } = "";
    public DateTime DocumentDate { get; set; } = DateTime.UtcNow;
    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;
    public Guid? BranchId { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SourceDocumentId { get; set; }
    public string? SourceDocumentType { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public string? Reference { get; set; }
    public string? Remarks { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal OtherCharges { get; set; }
    public decimal GrandTotal { get; set; }
    public DateTime? PostedAt { get; set; }
    public Guid? PostedBy { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    /// <summary>GST context resolved when the document is saved.</summary>
    public bool IsInterState { get; set; }
    public string? SupplierStateCode { get; set; }
    public string? PlaceOfSupplyCode { get; set; }
    public string? PartyGstin { get; set; }
    public decimal CgstTotal { get; set; }
    public decimal SgstTotal { get; set; }
    public decimal IgstTotal { get; set; }
    public decimal CessTotal { get; set; }
    public uint RowVersion { get; set; }

    public abstract IEnumerable<DocumentLine> GetLines();
}

public abstract class DocumentBase<TLine> : DocumentBase where TLine : DocumentLine
{
    public List<TLine> Items { get; set; } = new();
    public override IEnumerable<DocumentLine> GetLines() => Items;
}

public abstract class DocumentLine : TenantEntity
{
    public Guid DocumentId { get; set; }
    public int LineNo { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public string? Description { get; set; }
    public Guid? UnitId { get; set; }
    public decimal Quantity { get; set; }
    public decimal Rate { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercent { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Amount { get; set; }
    /// <summary>Quantity already processed by follow-up documents (received, invoiced, returned...).</summary>
    public decimal ProcessedQuantity { get; set; }
    public string? BatchNo { get; set; }
    public DateTime? ManufacturingDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? SerialNumbers { get; set; }
    public Guid? LocationId { get; set; }
    public Guid? SourceLineId { get; set; }
    /// <summary>Stock audit: quantity per system when counted.</summary>
    public decimal? SystemQuantity { get; set; }
    /// <summary>Stock adjustment line direction (+1 increase, -1 decrease).</summary>
    public int Direction { get; set; } = 1;
    public decimal UnitCost { get; set; }
    public string? HsnCode { get; set; }
    public decimal TaxableValue { get; set; }
    public decimal CgstRate { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstRate { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstRate { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal CessRate { get; set; }
    public decimal CessAmount { get; set; }
}

// ---------- Purchase ----------
public abstract class PurchaseDocument<TLine> : DocumentBase<TLine> where TLine : DocumentLine
{
    public Guid? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
}

public class PurchaseRequisition : PurchaseDocument<PurchaseRequisitionItem>
{
    public DateTime? RequiredBy { get; set; }
    public string? Purpose { get; set; }
}
public class PurchaseRequisitionItem : DocumentLine { }

public class PurchaseQuotation : PurchaseDocument<PurchaseQuotationItem>
{
    public DateTime? ValidUntil { get; set; }
    public int DeliveryDays { get; set; }
    public bool IsSelected { get; set; }
}
public class PurchaseQuotationItem : DocumentLine { }

public class PurchaseOrder : PurchaseDocument<PurchaseOrderItem>
{
    public DateTime? ExpectedDate { get; set; }
    public string? PaymentTerms { get; set; }
    public string? ShippingAddress { get; set; }
}
public class PurchaseOrderItem : DocumentLine { }

public class GoodsReceipt : PurchaseDocument<GoodsReceiptItem>
{
    public string? SupplierInvoiceNo { get; set; }
    public string? VehicleNo { get; set; }
    public decimal InvoicedQuantity { get; set; }
}
public class GoodsReceiptItem : DocumentLine
{
    public decimal RejectedQuantity { get; set; }
}

public class PurchaseInvoice : PurchaseDocument<PurchaseInvoiceItem>
{
    public string? SupplierInvoiceNo { get; set; }
    public DateTime? DueDate { get; set; }
    public decimal PaidAmount { get; set; }
}
public class PurchaseInvoiceItem : DocumentLine { }

public class PurchaseReturn : PurchaseDocument<PurchaseReturnItem>
{
    public string? ReturnReason { get; set; }
}
public class PurchaseReturnItem : DocumentLine { }

// ---------- Sales ----------
public abstract class SalesDocument<TLine> : DocumentBase<TLine> where TLine : DocumentLine
{
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public SalesChannel Channel { get; set; } = SalesChannel.Direct;
    public string PriceList { get; set; } = "Retail";
}

public class SalesQuotation : SalesDocument<SalesQuotationItem>
{
    public DateTime? ValidUntil { get; set; }
}
public class SalesQuotationItem : DocumentLine { }

public class SalesOrder : SalesDocument<SalesOrderItem>
{
    public DateTime? DeliveryDate { get; set; }
    public string? ShippingAddress { get; set; }
    public string? ExternalOrderNo { get; set; }
    public FulfilmentStatus FulfilmentStatus { get; set; } = FulfilmentStatus.NotApplicable;
    public string? Carrier { get; set; }
    public string? TrackingNumber { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public int PackageCount { get; set; }
}
public class SalesOrderItem : DocumentLine { }

public class SalesInvoice : SalesDocument<SalesInvoiceItem>
{
    public DateTime? DueDate { get; set; }
    public decimal PaidAmount { get; set; }
    public string? BillingAddress { get; set; }
    public string? ShippingAddress { get; set; }
    public string? PlaceOfSupply { get; set; }
}
public class SalesInvoiceItem : DocumentLine { }

public class DeliveryChallan : SalesDocument<DeliveryChallanItem>
{
    public string? VehicleNo { get; set; }
    public string? Transporter { get; set; }
    public string? ShippingAddress { get; set; }
}
public class DeliveryChallanItem : DocumentLine { }

public class SalesReturn : SalesDocument<SalesReturnItem>
{
    public string? ReturnReason { get; set; }
    /// <summary>Credit note number generated when the return is posted.</summary>
    public string? CreditNoteNumber { get; set; }
    public decimal RefundedAmount { get; set; }
}
public class SalesReturnItem : DocumentLine { }

// ---------- Stock ----------
public class StockEntry : DocumentBase<StockEntryItem>
{
    public StockEntryType EntryType { get; set; } = StockEntryType.Inward;
    public Guid? SupplierId { get; set; }
    public Guid? EmployeeId { get; set; }
    public string? IssuedTo { get; set; }
}
public class StockEntryItem : DocumentLine { }

public class StockAdjustment : DocumentBase<StockAdjustmentItem>
{
    public AdjustmentType AdjustmentType { get; set; } = AdjustmentType.Increase;
    public string? Reason { get; set; }
}
public class StockAdjustmentItem : DocumentLine { }

public class StockTransfer : DocumentBase<StockTransferItem>
{
    public Guid? ToWarehouseId { get; set; }
    public DateTime? DispatchedAt { get; set; }
    public DateTime? ReceivedAt { get; set; }
}
public class StockTransferItem : DocumentLine { }

public class StockAudit : DocumentBase<StockAuditItem>
{
    public bool IsCycleCount { get; set; }
    public Guid? CategoryId { get; set; }
    public decimal VarianceValue { get; set; }
}
public class StockAuditItem : DocumentLine { }

// ---------- Parties & payments ----------
public class Supplier : MasterEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? ContactPerson { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Mobile { get; set; }
    public string? Gstin { get; set; }
    public string? Pan { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }
    public string? Country { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNo { get; set; }
    public string? Ifsc { get; set; }
    public int PaymentTermsDays { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal Rating { get; set; }
    public string? Notes { get; set; }
}

public class Customer : MasterEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string CustomerType { get; set; } = "Retail";
    public string? ContactPerson { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Mobile { get; set; }
    public string? Gstin { get; set; }
    public string? Pan { get; set; }
    public string? BillingAddress { get; set; }
    public string? ShippingAddress { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }
    public decimal CreditLimit { get; set; }
    public int CreditDays { get; set; }
    public decimal OpeningBalance { get; set; }
    public string? Notes { get; set; }
}

public class SupplierPayment : TenantEntity
{
    public string Number { get; set; } = "";
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public Guid? PurchaseInvoiceId { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public decimal Amount { get; set; }
    public string Mode { get; set; } = "BankTransfer";
    /// <summary>Cash / bank ledger account used for the payment (finance).</summary>
    public Guid? AccountId { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public bool IsCancelled { get; set; }
}

public class CustomerPayment : TenantEntity
{
    public string Number { get; set; } = "";
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public Guid? SalesInvoiceId { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public decimal Amount { get; set; }
    public string Mode { get; set; } = "Cash";
    public Guid? AccountId { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public bool IsCancelled { get; set; }
}

/// <summary>Per-organisation running counters for document numbering.</summary>
public class DocumentSequence : TenantEntity
{
    public string DocumentType { get; set; } = "";
    public string Prefix { get; set; } = "";
    public int FinancialYear { get; set; }
    public long LastNumber { get; set; }
    public uint RowVersion { get; set; }
}
