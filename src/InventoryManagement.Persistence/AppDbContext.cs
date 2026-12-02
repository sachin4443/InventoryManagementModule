using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Domain.Common;
using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace InventoryManagement.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    private readonly ITenantContext? _tenant;
    private readonly ICurrentUser? _user;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext? tenant = null, ICurrentUser? user = null) : base(options)
    {
        _tenant = tenant;
        _user = user;
    }

    // Used by the global query filters (re-evaluated per query, per context instance).
    public Guid? CurrentOrganisationId => _tenant?.OrganisationId;
    public bool BypassTenantFilter => _tenant is null || _tenant.BypassFilter;

    /// <summary>Entities excluded from automatic audit logging (they are ledgers / logs themselves).</summary>
    private static readonly HashSet<Type> NotAudited = new()
    {
        typeof(AuditLog), typeof(LoginHistory), typeof(RefreshToken), typeof(Notification), typeof(StockTransaction),
        typeof(StockBalance), typeof(StockBatch), typeof(DocumentSequence), typeof(UserToken), typeof(TallySyncLog),
        typeof(ReportExportJob), typeof(LicenceActivation), typeof(UserPreference), typeof(ProductSerialNumber),
        typeof(BackupRecord), typeof(SystemSetting), typeof(JournalLine), typeof(AttendanceRecord), typeof(Payslip), typeof(BomOperation), typeof(SubcontractMaterial)
    };

    private static readonly string[] SensitiveProperties = { "PasswordHash", "Token", "TokenHash", "SecurityStamp", "SmtpPasswordEncrypted", "SmsApiKeyEncrypted", "LicenceKey" };

    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        b.Properties<decimal>().HavePrecision(18, 4);
        b.Properties<DateTime>().HaveConversion<UtcConverter>();
        b.Properties<DateTime?>().HaveConversion<NullableUtcConverter>();
    }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        var entityTypes = typeof(BaseEntity).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(BaseEntity).IsAssignableFrom(t) && t.Namespace == typeof(User).Namespace)
            .ToList();

        foreach (var type in entityTypes)
        {
            var e = mb.Entity(type);
            e.ToTable(Pluralize(type.Name));
            // Keys are generated client-side (Guid v7). Marking them as never store-generated lets EF treat
            // entities discovered through navigations as Added instead of Modified.
            e.Property(nameof(BaseEntity.Id)).ValueGeneratedNever();
            if (typeof(ITenantEntity).IsAssignableFrom(type))
            {
                e.HasIndex(nameof(ITenantEntity.OrganisationId));
                e.HasOne(typeof(Organisation)).WithMany().HasForeignKey(nameof(ITenantEntity.OrganisationId)).OnDelete(DeleteBehavior.Restrict);
            }
            var rowVersion = type.GetProperty("RowVersion");
            if (rowVersion?.PropertyType == typeof(uint)) e.Property("RowVersion").IsRowVersion();

            GetType().GetMethod(nameof(ApplyFilters), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(type).Invoke(this, new object[] { mb });
        }

        // ---- Platform ----
        mb.Entity<SystemSetting>().HasIndex(x => x.Key).IsUnique();
        mb.Entity<BusinessType>().HasIndex(x => x.Code).IsUnique();
        mb.Entity<InventoryLevel>().HasIndex(x => x.Code).IsUnique();
        mb.Entity<ModuleDefinition>().HasIndex(x => x.Code).IsUnique();
        mb.Entity<ModuleTemplate>().HasMany(x => x.Items).WithOne().HasForeignKey(x => x.ModuleTemplateId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<ModuleTemplate>().HasIndex(x => new { x.BusinessTypeId, x.InventoryLevelId });
        mb.Entity<Organisation>().HasIndex(x => x.Code).IsUnique();
        mb.Entity<Organisation>().HasOne(x => x.Settings).WithOne().HasForeignKey<OrganisationSettings>(x => x.OrganisationId);
        mb.Entity<OrganisationSettings>().HasIndex(x => x.OrganisationId).IsUnique();
        mb.Entity<OrganisationModule>().HasIndex(x => new { x.OrganisationId, x.ModuleCode }).IsUnique();
        mb.Entity<SubscriptionPlan>().HasIndex(x => x.Code).IsUnique();
        mb.Entity<LicenceKey>().HasIndex(x => x.LicenceNumber).IsUnique();
        mb.Entity<LicenceKey>().HasIndex(x => x.TokenHash).IsUnique();
        mb.Entity<LicenceKey>().HasOne(x => x.Organisation).WithMany().HasForeignKey(x => x.OrganisationId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Payment>().HasOne(x => x.Organisation).WithMany().HasForeignKey(x => x.OrganisationId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<AuditLog>().HasIndex(x => new { x.OrganisationId, x.CreatedAt });
        mb.Entity<Notification>().HasIndex(x => new { x.UserId, x.IsRead });
        mb.Entity<Notification>().HasIndex(x => x.DedupKey);

        // ---- Identity ----
        mb.Entity<User>().HasIndex(x => x.NormalizedUsername).IsUnique();
        mb.Entity<User>().HasIndex(x => x.NormalizedEmail).IsUnique();
        mb.Entity<User>().HasIndex(x => x.OrganisationId);
        mb.Entity<User>().HasOne(x => x.Organisation).WithMany().HasForeignKey(x => x.OrganisationId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<UserRole>().HasIndex(x => new { x.UserId, x.RoleId }).IsUnique();
        mb.Entity<UserRole>().HasOne(x => x.User).WithMany(u => u.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<UserRole>().HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<Role>().HasIndex(x => new { x.OrganisationId, x.Code }).IsUnique();
        mb.Entity<Role>().HasMany(x => x.Permissions).WithOne().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<RolePermission>().HasIndex(x => new { x.RoleId, x.ModuleCode }).IsUnique();
        mb.Entity<UserPermission>().HasIndex(x => new { x.UserId, x.ModuleCode }).IsUnique();
        mb.Entity<UserPermission>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<UserWarehouse>().HasIndex(x => new { x.UserId, x.WarehouseId }).IsUnique();
        mb.Entity<UserWarehouse>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<UserWarehouse>().HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<RefreshToken>().HasIndex(x => x.TokenHash).IsUnique();
        mb.Entity<RefreshToken>().HasIndex(x => x.SessionId);
        mb.Entity<RefreshToken>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<UserToken>().HasIndex(x => x.TokenHash).IsUnique();
        mb.Entity<UserPreference>().HasIndex(x => x.UserId).IsUnique();
        mb.Entity<UserPreference>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<LoginHistory>().HasIndex(x => new { x.OrganisationId, x.CreatedAt });
        mb.Entity<EmployeeProfile>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
        mb.Entity<EmployeeProfile>().HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.SetNull);
        mb.Entity<EmployeeProfile>().HasOne(x => x.Designation).WithMany().HasForeignKey(x => x.DesignationId).OnDelete(DeleteBehavior.SetNull);
        mb.Entity<EmployeeProfile>().HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull);
        mb.Entity<EmployeeProfile>().HasOne<EmployeeProfile>().WithMany().HasForeignKey(x => x.ReportingManagerId).OnDelete(DeleteBehavior.SetNull);
        mb.Entity<Department>().HasOne<Department>().WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Department>().HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull);

        // ---- Masters: unique codes among non-deleted rows ----
        UniqueCode<Branch>(mb, x => x.Code); UniqueCode<Department>(mb, x => x.Code); UniqueCode<Designation>(mb, x => x.Code);
        UniqueCode<EmployeeProfile>(mb, x => x.EmployeeCode); UniqueCode<Category>(mb, x => x.Code); UniqueCode<Brand>(mb, x => x.Code);
        UniqueCode<Unit>(mb, x => x.Code); UniqueCode<Warehouse>(mb, x => x.Code); UniqueCode<Supplier>(mb, x => x.Code);
        UniqueCode<Customer>(mb, x => x.Code); UniqueCode<AssetCategory>(mb, x => x.Code); UniqueCode<Asset>(mb, x => x.AssetCode);
        UniqueCode<BillOfMaterial>(mb, x => x.Code); UniqueCode<Product>(mb, x => x.Code); UniqueCode<Product>(mb, x => x.Sku);

        // ---- Inventory ----
        mb.Entity<Category>().HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Product>().HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Product>().HasOne<Category>().WithMany().HasForeignKey(x => x.SubCategoryId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Product>().HasOne(x => x.Brand).WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Product>().HasOne(x => x.Unit).WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Product>().HasOne<Product>().WithMany().HasForeignKey(x => x.ParentProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Product>().HasIndex(x => new { x.OrganisationId, x.Barcode });
        mb.Entity<Product>().Ignore(x => x.IsStockItem);
        mb.Entity<Product>().HasMany(x => x.Images).WithOne().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<Product>().HasMany(x => x.Barcodes).WithOne().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<Product>().HasMany(x => x.Components).WithOne().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<ProductComponent>().HasOne(x => x.ComponentProduct).WithMany().HasForeignKey(x => x.ComponentProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<ProductBarcode>().HasIndex(x => new { x.OrganisationId, x.Barcode }).IsUnique();
        mb.Entity<UnitConversion>().HasOne<Unit>().WithMany().HasForeignKey(x => x.FromUnitId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<UnitConversion>().HasOne<Unit>().WithMany().HasForeignKey(x => x.ToUnitId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Warehouse>().HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull);
        mb.Entity<WarehouseLocation>().HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<WarehouseLocation>().HasIndex(x => new { x.WarehouseId, x.Code });
        mb.Entity<StockBalance>().HasIndex(x => new { x.OrganisationId, x.ProductId, x.WarehouseId }).IsUnique();
        mb.Entity<StockBalance>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<StockBalance>().HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<StockTransaction>().HasIndex(x => new { x.OrganisationId, x.PostingKey }).IsUnique();
        mb.Entity<StockTransaction>().HasIndex(x => new { x.OrganisationId, x.ProductId, x.WarehouseId, x.TransactionDate });
        mb.Entity<StockTransaction>().HasIndex(x => new { x.ReferenceType, x.ReferenceId });
        mb.Entity<StockTransaction>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<StockTransaction>().HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<StockBatch>().HasIndex(x => new { x.OrganisationId, x.ProductId, x.WarehouseId, x.BatchNo });
        mb.Entity<StockBatch>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<StockBatch>().HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<ProductSerialNumber>().HasIndex(x => new { x.OrganisationId, x.ProductId, x.SerialNo }).IsUnique();
        mb.Entity<ProductSerialNumber>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<StockReservation>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<StockReservation>().HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<DocumentSequence>().HasIndex(x => new { x.OrganisationId, x.DocumentType, x.FinancialYear }).IsUnique();

        // ---- Documents ----
        ConfigureDocument<PurchaseRequisition, PurchaseRequisitionItem>(mb);
        ConfigureDocument<PurchaseQuotation, PurchaseQuotationItem>(mb);
        ConfigureDocument<PurchaseOrder, PurchaseOrderItem>(mb);
        ConfigureDocument<GoodsReceipt, GoodsReceiptItem>(mb);
        ConfigureDocument<PurchaseInvoice, PurchaseInvoiceItem>(mb);
        ConfigureDocument<PurchaseReturn, PurchaseReturnItem>(mb);
        ConfigureDocument<SalesQuotation, SalesQuotationItem>(mb);
        ConfigureDocument<SalesOrder, SalesOrderItem>(mb);
        ConfigureDocument<SalesInvoice, SalesInvoiceItem>(mb);
        ConfigureDocument<DeliveryChallan, DeliveryChallanItem>(mb);
        ConfigureDocument<SalesReturn, SalesReturnItem>(mb);
        ConfigureDocument<StockEntry, StockEntryItem>(mb);
        ConfigureDocument<StockAdjustment, StockAdjustmentItem>(mb);
        ConfigureDocument<StockTransfer, StockTransferItem>(mb);
        ConfigureDocument<StockAudit, StockAuditItem>(mb);
        mb.Entity<StockTransfer>().HasOne<Warehouse>().WithMany().HasForeignKey(x => x.ToWarehouseId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<SupplierPayment>().HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<SupplierPayment>().HasOne<PurchaseInvoice>().WithMany().HasForeignKey(x => x.PurchaseInvoiceId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<SupplierPayment>().HasIndex(x => new { x.OrganisationId, x.Number }).IsUnique();
        mb.Entity<CustomerPayment>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<CustomerPayment>().HasOne<SalesInvoice>().WithMany().HasForeignKey(x => x.SalesInvoiceId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<CustomerPayment>().HasIndex(x => new { x.OrganisationId, x.Number }).IsUnique();

        // ---- Assets ----
        mb.Entity<Asset>().HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Asset>().HasOne(x => x.AssignedEmployee).WithMany().HasForeignKey(x => x.AssignedEmployeeId).OnDelete(DeleteBehavior.SetNull);
        mb.Entity<AssetAssignment>().HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<AssetAssignment>().HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<AssetTransfer>().HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<AssetMaintenance>().HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<AssetDepreciation>().HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<AssetDepreciation>().HasIndex(x => new { x.AssetId, x.PeriodEnd }).IsUnique();
        mb.Entity<AssetDisposal>().HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);

        // ---- Manufacturing ----
        mb.Entity<BillOfMaterial>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<BillOfMaterial>().HasMany(x => x.Items).WithOne().HasForeignKey(x => x.BillOfMaterialId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<BillOfMaterialItem>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<ProductionOrder>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<ProductionOrder>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<ProductionOrder>().HasOne<BillOfMaterial>().WithMany().HasForeignKey(x => x.BillOfMaterialId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<ProductionOrder>().HasMany(x => x.Materials).WithOne().HasForeignKey(x => x.ProductionOrderId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<ProductionOrder>().HasIndex(x => new { x.OrganisationId, x.Number }).IsUnique();
        mb.Entity<ProductionMaterial>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<ProductionOutput>().HasOne<ProductionOrder>().WithMany().HasForeignKey(x => x.ProductionOrderId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<ProductionScrap>().HasOne<ProductionOrder>().WithMany().HasForeignKey(x => x.ProductionOrderId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<QualityInspection>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);

        // ---- Tasks, approvals, misc ----
        mb.Entity<TaskItem>().HasMany(x => x.Assignments).WithOne().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<TaskItem>().HasMany(x => x.Comments).WithOne().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<TaskAssignment>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<Attachment>().HasIndex(x => new { x.EntityType, x.EntityId });
        mb.Entity<ApprovalWorkflow>().HasMany(x => x.Steps).WithOne().HasForeignKey(x => x.WorkflowId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<ApprovalRequest>().HasMany(x => x.History).WithOne().HasForeignKey(x => x.ApprovalRequestId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<ApprovalRequest>().HasIndex(x => new { x.DocumentType, x.DocumentId });
        mb.Entity<IntegrationSetting>().HasIndex(x => new { x.OrganisationId, x.Provider }).IsUnique();
        mb.Entity<TallyMapping>().HasIndex(x => new { x.OrganisationId, x.MappingType, x.LocalName }).IsUnique();
        mb.Entity<TallySyncLog>().HasIndex(x => new { x.OrganisationId, x.DocumentType, x.DocumentId });

        // ---- Licensing ----
        mb.Entity<UserLicenceSeat>().HasIndex(x => new { x.UserId, x.ProductCode }).IsUnique();
        mb.Entity<UserLicenceSeat>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

        // ---- GST compliance ----
        mb.Entity<GstComplianceSetting>().HasIndex(x => x.OrganisationId).IsUnique();
        mb.Entity<EInvoiceRecord>().HasIndex(x => new { x.OrganisationId, x.DocumentType, x.DocumentId });
        mb.Entity<EInvoiceRecord>().HasIndex(x => x.Irn);
        mb.Entity<EwayBill>().HasIndex(x => new { x.OrganisationId, x.DocumentType, x.DocumentId });
        mb.Entity<EwayBill>().HasIndex(x => x.EwbNo);

        // ---- Subcontracting ----
        mb.Entity<SubcontractOrder>().HasIndex(x => new { x.OrganisationId, x.Number }).IsUnique();
        mb.Entity<SubcontractOrder>().HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<SubcontractOrder>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<SubcontractOrder>().HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<SubcontractOrder>().HasOne<Warehouse>().WithMany().HasForeignKey(x => x.JobWorkerWarehouseId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<SubcontractOrder>().HasOne<BillOfMaterial>().WithMany().HasForeignKey(x => x.BillOfMaterialId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<SubcontractOrder>().HasMany(x => x.Materials).WithOne().HasForeignKey(x => x.SubcontractOrderId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<SubcontractMaterial>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<SubcontractMovement>().HasOne<SubcontractOrder>().WithMany().HasForeignKey(x => x.SubcontractOrderId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<SubcontractMovement>().HasIndex(x => new { x.OrganisationId, x.Number }).IsUnique();

        // ---- Routing ----
        UniqueCode<WorkCenter>(mb, x => x.Code);
        mb.Entity<BomOperation>().HasOne<BillOfMaterial>().WithMany().HasForeignKey(x => x.BillOfMaterialId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<BomOperation>().HasOne(x => x.WorkCenter).WithMany().HasForeignKey(x => x.WorkCenterId).OnDelete(DeleteBehavior.SetNull);
        mb.Entity<ProductionOperation>().HasOne<ProductionOrder>().WithMany().HasForeignKey(x => x.ProductionOrderId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<ProductionOperation>().HasOne(x => x.WorkCenter).WithMany().HasForeignKey(x => x.WorkCenterId).OnDelete(DeleteBehavior.SetNull);

        // ---- Finance ----
        UniqueCode<Account>(mb, x => x.Code);
        mb.Entity<Account>().HasOne<Account>().WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Account>().HasIndex(x => new { x.OrganisationId, x.SystemCode });
        mb.Entity<JournalEntry>().HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<JournalEntry>().HasIndex(x => new { x.OrganisationId, x.Number }).IsUnique();
        mb.Entity<JournalEntry>().HasIndex(x => new { x.OrganisationId, x.PostingKey }).IsUnique().HasFilter("\"PostingKey\" IS NOT NULL");
        mb.Entity<JournalEntry>().HasIndex(x => new { x.OrganisationId, x.EntryDate });
        mb.Entity<JournalEntry>().HasIndex(x => new { x.SourceType, x.SourceId });
        mb.Entity<JournalLine>().HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<JournalLine>().HasIndex(x => new { x.OrganisationId, x.AccountId });
        mb.Entity<JournalLine>().HasIndex(x => new { x.PartyType, x.PartyId });
        mb.Entity<FinanceSetting>().HasIndex(x => x.OrganisationId).IsUnique();
        mb.Entity<SupplierPayment>().HasOne<Account>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<CustomerPayment>().HasOne<Account>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);

        // ---- CRM ----
        mb.Entity<Lead>().HasIndex(x => new { x.OrganisationId, x.Number }).IsUnique().HasFilter("\"IsDeleted\" = false");
        mb.Entity<Lead>().HasIndex(x => new { x.OrganisationId, x.Status });
        mb.Entity<Opportunity>().HasIndex(x => new { x.OrganisationId, x.Number }).IsUnique().HasFilter("\"IsDeleted\" = false");
        mb.Entity<Opportunity>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<Opportunity>().HasOne<Lead>().WithMany().HasForeignKey(x => x.LeadId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<CrmActivity>().HasIndex(x => new { x.EntityType, x.EntityId });

        // ---- HRMS ----
        mb.Entity<Holiday>().HasIndex(x => new { x.OrganisationId, x.HolidayDate });
        UniqueCode<LeaveType>(mb, x => x.Code);
        mb.Entity<LeaveApplication>().HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<LeaveApplication>().HasOne(x => x.LeaveType).WithMany().HasForeignKey(x => x.LeaveTypeId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<LeaveApplication>().HasIndex(x => new { x.OrganisationId, x.Number }).IsUnique();
        mb.Entity<AttendanceRecord>().HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<AttendanceRecord>().HasIndex(x => new { x.EmployeeId, x.AttendanceDate }).IsUnique();
        mb.Entity<SalaryStructure>().HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<PayrollRun>().HasIndex(x => new { x.OrganisationId, x.Year, x.Month }).IsUnique();
        mb.Entity<PayrollRun>().HasMany(x => x.Payslips).WithOne().HasForeignKey(x => x.PayrollRunId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<Payslip>().HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }

    private static void UniqueCode<T>(ModelBuilder mb, Expression<Func<T, object?>> prop) where T : MasterEntity
    {
        var member = (MemberExpression)(prop.Body is UnaryExpression u ? u.Operand : prop.Body);
        mb.Entity<T>().HasIndex(nameof(ITenantEntity.OrganisationId), member.Member.Name).IsUnique().HasFilter("\"IsDeleted\" = false");
    }

    private static void ConfigureDocument<TDoc, TLine>(ModelBuilder mb) where TDoc : DocumentBase<TLine> where TLine : DocumentLine
    {
        mb.Entity<TDoc>().HasMany(x => x.Items).WithOne().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<TDoc>().HasIndex(x => new { x.OrganisationId, x.Number }).IsUnique();
        mb.Entity<TDoc>().HasIndex(x => new { x.OrganisationId, x.Status, x.DocumentDate });
        mb.Entity<TDoc>().HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<TDoc>().HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<TLine>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        mb.Entity<TLine>().HasOne<Unit>().WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
        if (typeof(TDoc).GetProperty("SupplierId") is not null)
            mb.Entity<TDoc>().HasOne(typeof(Supplier), typeof(TDoc).GetProperty("Supplier") is null ? null : "Supplier").WithMany().HasForeignKey("SupplierId").OnDelete(DeleteBehavior.Restrict);
        if (typeof(TDoc).GetProperty("CustomerId") is not null)
            mb.Entity<TDoc>().HasOne(typeof(Customer), "Customer").WithMany().HasForeignKey("CustomerId").OnDelete(DeleteBehavior.Restrict);
    }

    private void ApplyFilters<T>(ModelBuilder mb) where T : class
    {
        if (typeof(ITenantEntity).IsAssignableFrom(typeof(T)))
        {
            var p = Expression.Parameter(typeof(T), "e");
            // e => BypassTenantFilter || e.OrganisationId == CurrentOrganisationId
            var bypass = Expression.Property(Expression.Constant(this), nameof(BypassTenantFilter));
            var orgProp = Expression.Convert(Expression.Property(p, nameof(ITenantEntity.OrganisationId)), typeof(Guid?));
            var current = Expression.Property(Expression.Constant(this), nameof(CurrentOrganisationId));
            var body = Expression.OrElse(bypass, Expression.Equal(orgProp, current));
            mb.Entity<T>().HasQueryFilter("Tenant", Expression.Lambda<Func<T, bool>>(body, p));
        }
        if (typeof(ISoftDelete).IsAssignableFrom(typeof(T)))
        {
            var p = Expression.Parameter(typeof(T), "e");
            var body = Expression.Not(Expression.Property(p, nameof(ISoftDelete.IsDeleted)));
            mb.Entity<T>().HasQueryFilter("SoftDelete", Expression.Lambda<Func<T, bool>>(body, p));
        }
    }

    public static string Pluralize(string name) =>
        name.EndsWith("s") ? name :
        name.EndsWith("y") && !name.EndsWith("ey") ? name[..^1] + "ies" :
        name.EndsWith("ch") || name.EndsWith("x") ? name + "es" : name + "s";

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditAndTenantRules();
        return await base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        ApplyAuditAndTenantRules();
        return base.SaveChanges();
    }

    private void ApplyAuditAndTenantRules()
    {
        ChangeTracker.DetectChanges();
        var now = DateTime.UtcNow;
        var userId = _user?.UserId;
        var org = _tenant?.OrganisationId;
        var bypass = _tenant?.BypassFilter ?? true;
        var audits = new List<AuditLog>();

        foreach (var entry in ChangeTracker.Entries<BaseEntity>().ToList())
        {
            if (entry.State == EntityState.Unchanged || entry.State == EntityState.Detached) continue;
            var entity = entry.Entity;

            // Immutable stock ledger: only the IsReversed flag may change; rows are never deleted.
            if (entity is StockTransaction)
            {
                if (entry.State == EntityState.Deleted)
                    throw new InvalidOperationException("Stock transactions are immutable and cannot be deleted. Post a reversal instead.");
                if (entry.State == EntityState.Modified && entry.Properties.Any(p => p.IsModified && p.Metadata.Name != nameof(StockTransaction.IsReversed)))
                    throw new InvalidOperationException("Stock transactions are immutable. Post a reversal instead.");
            }

            if (entity is ITenantEntity tenantEntity)
            {
                if (entry.State == EntityState.Added && tenantEntity.OrganisationId == Guid.Empty)
                {
                    if (org is null) throw new InvalidOperationException($"Cannot create {entity.GetType().Name} without an organisation context.");
                    tenantEntity.OrganisationId = org.Value;
                }
                if (!bypass && org is not null && tenantEntity.OrganisationId != org)
                    throw new UnauthorizedAccessException($"Cross-organisation data modification is not allowed ({entity.GetType().Name}).");
                if (entry.State == EntityState.Modified && entry.Property(nameof(ITenantEntity.OrganisationId)).IsModified)
                    throw new UnauthorizedAccessException("Organisation ownership of a record cannot be changed.");
            }

            if (entry.State == EntityState.Added)
            {
                entity.CreatedAt = entity.CreatedAt == default ? now : entity.CreatedAt;
                entity.CreatedBy ??= userId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entity.UpdatedAt = now;
                entity.UpdatedBy = userId;
                entry.Property(nameof(BaseEntity.CreatedAt)).IsModified = false;
                entry.Property(nameof(BaseEntity.CreatedBy)).IsModified = false;
            }

            if (entity is ISoftDelete soft && entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                soft.IsDeleted = true;
                soft.DeletedAt = now;
            }

            if (!NotAudited.Contains(entity.GetType()) && entity is not DocumentLine)
                audits.Add(BuildAudit(entry, userId, org ?? (entity as ITenantEntity)?.OrganisationId));
        }
        if (audits.Count > 0) Set<AuditLog>().AddRange(audits);
    }

    private AuditLog BuildAudit(EntityEntry<BaseEntity> entry, Guid? userId, Guid? org)
    {
        var changes = new Dictionary<string, object?>();
        foreach (var p in entry.Properties)
        {
            var name = p.Metadata.Name;
            if (name is "RowVersion" or "UpdatedAt" or "UpdatedBy" or "CreatedAt" or "CreatedBy") continue;
            var sensitive = SensitiveProperties.Contains(name) || name.EndsWith("Encrypted");
            if (entry.State == EntityState.Added && p.CurrentValue is not null)
                changes[name] = sensitive ? "***" : p.CurrentValue;
            else if (entry.State == EntityState.Modified && p.IsModified && !Equals(p.OriginalValue, p.CurrentValue))
                changes[name] = sensitive ? "***" : new { from = p.OriginalValue, to = p.CurrentValue };
        }
        var action = entry.State switch
        {
            EntityState.Added => "Create",
            EntityState.Deleted => "Delete",
            _ when entry.Entity is ISoftDelete { IsDeleted: true } => "Delete",
            _ => "Update"
        };
        return new AuditLog
        {
            OrganisationId = org == Guid.Empty ? null : org,
            UserId = userId,
            UserName = _user?.UserName,
            Action = action,
            EntityType = entry.Entity.GetType().Name,
            EntityId = entry.Entity.Id.ToString(),
            Changes = JsonSerializer.Serialize(changes),
            IpAddress = _user?.IpAddress,
            IsPrivilegedAccess = (_user?.IsPlatformAdmin ?? false) && entry.Entity is ITenantEntity,
            CreatedBy = userId
        };
    }

    private class UtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Utc ? v : v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : DateTime.SpecifyKind(v, DateTimeKind.Utc),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private class NullableUtcConverter() : ValueConverter<DateTime?, DateTime?>(
        v => v == null ? v : v.Value.Kind == DateTimeKind.Utc ? v : v.Value.Kind == DateTimeKind.Local ? v.Value.ToUniversalTime() : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc),
        v => v == null ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc));
}
