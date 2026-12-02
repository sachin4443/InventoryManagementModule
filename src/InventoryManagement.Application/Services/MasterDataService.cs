using System.Collections;
using System.Data.Common;
using System.Reflection;
using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace InventoryManagement.Application.Services;

public record MasterResource(string Name, Type EntityType, string ModuleCode, string[] SearchFields, string DefaultSort, string? CodeProperty = "Code", string? CodePrefix = null, string[]? Includes = null);

/// <summary>Registry of simple master-data resources served by the generic master API.</summary>
public static class MasterRegistry
{
    public static readonly Dictionary<string, MasterResource> Resources = new MasterResource[]
    {
        new("categories", typeof(Category), "categories", new[] { "Name", "Code" }, "Name", "Code", "CAT"),
        new("brands", typeof(Brand), "brands", new[] { "Name", "Code", "Manufacturer" }, "Name", "Code", "BRD"),
        new("units", typeof(Unit), "units", new[] { "Name", "Code" }, "Code", "Code", "UNT"),
        new("unit-conversions", typeof(UnitConversion), "units", Array.Empty<string>(), "CreatedAt", null),
        new("products", typeof(Product), "products", new[] { "Name", "Code", "Sku", "Barcode", "HsnCode" }, "Name", "Code", "PRD", new[] { "Category", "Unit", "Brand" }),
        new("warehouses", typeof(Warehouse), "warehouses", new[] { "Name", "Code", "City" }, "Name", "Code", "WH", new[] { "Branch" }),
        new("warehouse-locations", typeof(WarehouseLocation), "warehouses", new[] { "Name", "Code" }, "Code", null),
        new("suppliers", typeof(Supplier), "suppliers", new[] { "Name", "Code", "Email", "Mobile", "Gstin", "City" }, "Name", "Code", "SUP"),
        new("customers", typeof(Customer), "customers", new[] { "Name", "Code", "Email", "Mobile", "Gstin", "City" }, "Name", "Code", "CUS"),
        new("branches", typeof(Branch), "branches", new[] { "Name", "Code", "City" }, "Name", "Code", "BR"),
        new("departments", typeof(Department), "departments", new[] { "Name", "Code" }, "Name", "Code", "DEP"),
        new("designations", typeof(Designation), "designations", new[] { "Name", "Code" }, "Name", "Code", "DES"),
        new("asset-categories", typeof(AssetCategory), "asset-categories", new[] { "Name", "Code" }, "Name", "Code", "AC"),
        new("assets", typeof(Asset), "assets", new[] { "Name", "AssetCode", "SerialNumber", "Imei", "Model", "Make", "LicenceKey" }, "AssetCode", "AssetCode", "AST", new[] { "Category", "AssignedEmployee" }),
        new("budgets", typeof(Budget), "budgets", new[] { "Name" }, "PeriodStart", null),
        new("quality-inspections", typeof(QualityInspection), "quality-inspections", new[] { "Inspector", "Notes" }, "InspectionDate", null, null, new[] { "Product" }),
        new("asset-maintenance", typeof(AssetMaintenance), "asset-maintenance", new[] { "Vendor", "Description" }, "ScheduledDate", null, null, new[] { "Asset" }),
        new("work-centres", typeof(WorkCenter), "work-centres", new[] { "Name", "Code" }, "Code", "Code", "WC"),
        new("accounts", typeof(Account), "chart-of-accounts", new[] { "Name", "Code", "BankAccountNo" }, "Code", "Code", null),
        new("leads", typeof(Lead), "crm-leads", new[] { "Number", "Name", "CompanyName", "Email", "Mobile", "City" }, "CreatedAt", "Number", "LEAD"),
        new("opportunities", typeof(Opportunity), "crm-opportunities", new[] { "Number", "Name" }, "CreatedAt", "Number", "OPP", new[] { "Customer" }),
        new("crm-activities", typeof(CrmActivity), "crm-activities", new[] { "Subject", "Notes", "Outcome" }, "ActivityDate", null),
        new("holidays", typeof(Holiday), "hr-setup", new[] { "Name" }, "HolidayDate", null),
        new("leave-types", typeof(LeaveType), "hr-setup", new[] { "Name", "Code" }, "Name", "Code", "LT"),
        new("salary-structures", typeof(SalaryStructure), "payroll", new[] { "Pan", "Uan" }, "EffectiveFrom", null, null, new[] { "Employee" }),
    }.ToDictionary(r => r.Name, StringComparer.OrdinalIgnoreCase);
}

/// <summary>Ensures every referenced id belongs to the caller's organisation (global filter + existence check).</summary>
public class ReferenceValidator(IAppDbContext db)
{
    private static readonly Dictionary<string, Type> Map = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CategoryId"] = typeof(Category), ["SubCategoryId"] = typeof(Category), ["BrandId"] = typeof(Brand), ["UnitId"] = typeof(Unit),
        ["FromUnitId"] = typeof(Unit), ["ToUnitId"] = typeof(Unit), ["ProductId"] = typeof(Product), ["ParentProductId"] = typeof(Product),
        ["ComponentProductId"] = typeof(Product), ["WarehouseId"] = typeof(Warehouse), ["ToWarehouseId"] = typeof(Warehouse), ["OutputWarehouseId"] = typeof(Warehouse),
        ["BranchId"] = typeof(Branch), ["FromBranchId"] = typeof(Branch), ["ToBranchId"] = typeof(Branch), ["DepartmentId"] = typeof(Department),
        ["FromDepartmentId"] = typeof(Department), ["ToDepartmentId"] = typeof(Department), ["DesignationId"] = typeof(Designation),
        ["SupplierId"] = typeof(Supplier), ["CustomerId"] = typeof(Customer), ["AssetId"] = typeof(Asset), ["EmployeeId"] = typeof(EmployeeProfile),
        ["AssignedEmployeeId"] = typeof(EmployeeProfile), ["ManagerEmployeeId"] = typeof(EmployeeProfile), ["ReportingManagerId"] = typeof(EmployeeProfile),
        ["LocationId"] = typeof(WarehouseLocation), ["BillOfMaterialId"] = typeof(BillOfMaterial), ["ProductionOrderId"] = typeof(ProductionOrder),
        ["GoodsReceiptId"] = typeof(GoodsReceipt), ["PurchaseInvoiceId"] = typeof(PurchaseInvoice), ["SalesInvoiceId"] = typeof(SalesInvoice),
    };

    public Task ValidateAsync(object entity, CancellationToken ct = default) => ValidateAsync(entity, null, ct);

    /// <summary>Validates a child row whose parent (<paramref name="parentForeignKey"/>) is being created in the same unit of work.</summary>
    public async Task ValidateAsync(object entity, string? parentForeignKey, CancellationToken ct = default)
    {
        foreach (var prop in entity.GetType().GetProperties().Where(p => (p.PropertyType == typeof(Guid) || p.PropertyType == typeof(Guid?)) && p.Name != parentForeignKey))
        {
            // Prefer the declared navigation type (e.g. Asset.Category → AssetCategory), then the name map.
            var nav = entity.GetType().GetProperty(prop.Name[..^2]);
            var target = nav is not null && typeof(BaseEntity).IsAssignableFrom(nav.PropertyType) ? nav.PropertyType : Map.GetValueOrDefault(prop.Name);
            if (target is null || prop.Name == "ParentId") continue;
            var value = prop.GetValue(entity) as Guid?;
            if (value is null || value == Guid.Empty)
            {
                if (prop.PropertyType == typeof(Guid) && entity is not DocumentLine) throw AppException.Validation(EntityPatcher.Camel(prop.Name), $"{prop.Name[..^2]} is required.");
                continue;
            }
            if (!await ExistsAsync(target, value.Value, ct))
                throw AppException.Validation(EntityPatcher.Camel(prop.Name), $"Selected {SplitWords(prop.Name[..^2]).ToLower()} does not exist.");
        }
        // Self-referencing parent
        var parent = entity.GetType().GetProperty("ParentId");
        if (parent?.GetValue(entity) is Guid pid)
        {
            if (entity is BaseEntity be && be.Id == pid) throw AppException.Validation("parentId", "A record cannot be its own parent.");
            if (!await ExistsAsync(entity.GetType(), pid, ct)) throw AppException.Validation("parentId", "Selected parent does not exist.");
        }
    }

    public async Task<bool> ExistsAsync(Type type, Guid id, CancellationToken ct)
    {
        var method = typeof(ReferenceValidator).GetMethod(nameof(ExistsGeneric), BindingFlags.NonPublic | BindingFlags.Instance)!.MakeGenericMethod(type);
        return await (Task<bool>)method.Invoke(this, new object[] { id, ct })!;
    }

    private Task<bool> ExistsGeneric<T>(Guid id, CancellationToken ct) where T : BaseEntity => db.Set<T>().AnyAsync(e => e.Id == id, ct);

    public static string SplitWords(string s) => System.Text.RegularExpressions.Regex.Replace(s, "(?<!^)([A-Z])", " $1");
}

/// <summary>Gap-free, concurrency-safe document numbering per organisation, type and financial year.</summary>
public class NumberingService(IAppDbContext db, ICurrentUser current)
{
    public static readonly Dictionary<string, string> Prefixes = new()
    {
        ["purchase-requisitions"] = "PR", ["purchase-quotations"] = "PQ", ["purchase-orders"] = "PO", ["goods-receipts"] = "GRN",
        ["purchase-invoices"] = "PI", ["purchase-returns"] = "PRN", ["sales-quotations"] = "SQ", ["sales-orders"] = "SO", ["online-orders"] = "SO",
        ["sales-invoices"] = "INV", ["delivery-challans"] = "DC", ["sales-returns"] = "SR", ["credit-notes"] = "CN", ["stock-inward"] = "SIN",
        ["stock-outward"] = "SOUT", ["opening-stock"] = "OPS", ["stock-adjustments"] = "ADJ", ["stock-transfers"] = "TRF", ["stock-audits"] = "AUD",
        ["supplier-payments"] = "SPAY", ["customer-payments"] = "RCPT", ["production-orders"] = "MO", ["job-orders"] = "JOB", ["pos"] = "POS",
        ["Category"] = "CAT", ["Brand"] = "BRD", ["Product"] = "PRD", ["Supplier"] = "SUP", ["Customer"] = "CUS", ["Warehouse"] = "WH",
        ["Branch"] = "BR", ["Department"] = "DEP", ["Designation"] = "DES", ["AssetCategory"] = "AC", ["Asset"] = "AST", ["EmployeeProfile"] = "EMP",
        ["BillOfMaterial"] = "BOM", ["Unit"] = "UNT",
        ["subcontract-orders"] = "SCO", ["job-work-challans"] = "JWC", ["subcontract-receipts"] = "JWR", ["leave-applications"] = "LV",
        ["Lead"] = "LEAD", ["Opportunity"] = "OPP", ["WorkCenter"] = "WC", ["LeaveType"] = "LT",
        ["voucher-Journal"] = "JV", ["voucher-Payment"] = "PV", ["voucher-Receipt"] = "RV", ["voucher-Contra"] = "CV", ["voucher-Expense"] = "EV",
        ["voucher-Sales"] = "SJ", ["voucher-Purchase"] = "PJ", ["voucher-DebitNote"] = "DN", ["voucher-CreditNote"] = "CNJ", ["voucher-Depreciation"] = "DEPJ",
        ["voucher-Payroll"] = "PAYJ", ["voucher-Opening"] = "OBJ", ["voucher-Reversal"] = "REV"
    };

    public async Task<string> NextAsync(string sequenceKey, bool financialYear = true, CancellationToken ct = default)
    {
        var org = current.OrganisationId ?? throw AppException.Forbidden();
        var settings = await db.Set<Organisation>().Where(o => o.Id == org).Select(o => o.FinancialYearStartMonth).FirstAsync(ct);
        var now = DateTime.UtcNow;
        var fyStart = now.Month >= settings ? now.Year : now.Year - 1;
        var fy = financialYear ? fyStart : 0;
        var prefix = Prefixes.GetValueOrDefault(sequenceKey, sequenceKey.ToUpperInvariant()[..Math.Min(3, sequenceKey.Length)]);

        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        cmd.CommandText = """
            INSERT INTO "DocumentSequences" ("Id","OrganisationId","DocumentType","Prefix","FinancialYear","LastNumber","CreatedAt")
            VALUES (@id,@org,@type,@prefix,@fy,1,now())
            ON CONFLICT ("OrganisationId","DocumentType","FinancialYear") DO UPDATE SET "LastNumber" = "DocumentSequences"."LastNumber" + 1
            RETURNING "LastNumber";
            """;
        Add(cmd, "id", Guid.CreateVersion7()); Add(cmd, "org", org); Add(cmd, "type", sequenceKey); Add(cmd, "prefix", prefix); Add(cmd, "fy", fy);
        var number = (long)(await cmd.ExecuteScalarAsync(ct))!;
        return financialYear
            ? $"{prefix}/{fyStart % 100:00}{(fyStart + 1) % 100:00}/{number:00000}"
            : $"{prefix}-{number:00000}";
    }

    private static void Add(DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter(); p.ParameterName = name; p.Value = value; cmd.Parameters.Add(p);
    }
}

public class MasterDataService(IAppDbContext db, PermissionService permissions, ReferenceValidator references, NumberingService numbering, IExportService exporter, ICurrentUser current)
{
    public static MasterResource Resolve(string resource) =>
        MasterRegistry.Resources.TryGetValue(resource, out var r) ? r : throw AppException.NotFound($"Resource '{resource}'");

    public Task<PagedResult<object>> ListAsync(string resource, ListQuery q, CancellationToken ct = default) =>
        Invoke<Task<PagedResult<object>>>(nameof(ListGeneric), Resolve(resource), q, ct);

    public Task<object> GetAsync(string resource, Guid id, CancellationToken ct = default) =>
        Invoke<Task<object>>(nameof(GetGeneric), Resolve(resource), id, ct);

    public Task<object> CreateAsync(string resource, JsonElement body, CancellationToken ct = default) =>
        Invoke<Task<object>>(nameof(SaveGeneric), Resolve(resource), (Guid?)null, body, ct);

    public Task<object> UpdateAsync(string resource, Guid id, JsonElement body, CancellationToken ct = default) =>
        Invoke<Task<object>>(nameof(SaveGeneric), Resolve(resource), (Guid?)id, body, ct);

    public Task DeleteAsync(string resource, Guid id, CancellationToken ct = default) =>
        Invoke<Task>(nameof(DeleteGeneric), Resolve(resource), id, ct);

    private T Invoke<T>(string method, MasterResource r, params object?[] args)
    {
        var m = typeof(MasterDataService).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!.MakeGenericMethod(r.EntityType);
        return (T)m.Invoke(this, new object?[] { r }.Concat(args).ToArray())!;
    }

    private IQueryable<T> BaseQuery<T>(MasterResource r) where T : BaseEntity
    {
        IQueryable<T> q = db.Set<T>().AsNoTracking();
        foreach (var inc in r.Includes ?? Array.Empty<string>()) q = q.Include(inc);
        return q;
    }

    private async Task<PagedResult<object>> ListGeneric<T>(MasterResource r, ListQuery q, CancellationToken ct) where T : BaseEntity
    {
        await permissions.DemandAsync(r.ModuleCode, PermissionAction.View, ct);
        var query = BaseQuery<T>(r).SearchIn(q.Search, r.SearchFields).ApplyFilters(q.Filters);
        if (typeof(T) == typeof(Asset) && q.Filters.TryGetValue("kind", out var kind) && Enum.TryParse<AssetKind>(kind, true, out var k))
            query = query.Where(e => ((Asset)(object)e).Category!.Kind == k);
        query = query.SortBy(q.Sort, q.Desc, r.DefaultSort);
        var page = await query.ToPagedAsync(q, ct);
        return new PagedResult<object> { Items = page.Items.Cast<object>().ToList(), Total = page.Total, Page = page.Page, PageSize = page.PageSize };
    }

    private async Task<object> GetGeneric<T>(MasterResource r, Guid id, CancellationToken ct) where T : BaseEntity
    {
        await permissions.DemandAsync(r.ModuleCode, PermissionAction.View, ct);
        IQueryable<T> q = BaseQuery<T>(r);
        if (typeof(T) == typeof(Product)) q = q.Include("Images").Include("Barcodes").Include("Components.ComponentProduct");
        return await q.FirstOrDefaultAsync(e => e.Id == id, ct) ?? throw AppException.NotFound(ReferenceValidator.SplitWords(typeof(T).Name));
    }

    private async Task<object> SaveGeneric<T>(MasterResource r, Guid? id, JsonElement body, CancellationToken ct) where T : BaseEntity, new()
    {
        var access = await permissions.DemandAsync(r.ModuleCode, id is null ? PermissionAction.Add : PermissionAction.Edit, ct);
        T entity;
        if (id is null) { entity = new T(); db.Set<T>().Add(entity); }
        else entity = await db.Set<T>().FirstOrDefaultAsync(e => e.Id == id, ct) ?? throw AppException.NotFound(ReferenceValidator.SplitWords(typeof(T).Name));

        EntityPatcher.Apply(entity, body, ServerManaged.GetValueOrDefault(typeof(T)));
        await ValidateEntityAsync(entity, r, id is null, access, ct);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("duplicate key") == true)
        {
            throw AppException.Validation(EntityPatcher.Camel(r.CodeProperty ?? "code"), "A record with the same code already exists.");
        }
        return entity;
    }

    /// <summary>Fields that only workflow services may change (never the generic master API).</summary>
    private static readonly Dictionary<Type, string[]> ServerManaged = new()
    {
        [typeof(Account)] = new[] { "IsSystem", "SystemCode" },
        [typeof(Lead)] = new[] { "Status", "ConvertedCustomerId", "ConvertedOpportunityId" },
        [typeof(Opportunity)] = new[] { "Stage", "Probability", "SalesQuotationId", "SalesOrderId", "ClosedAt", "LeadId" },
    };

    private async Task ValidateEntityAsync<T>(T entity, MasterResource r, bool isNew, AccessContext access, CancellationToken ct) where T : BaseEntity
    {
        // Required name
        var nameProp = typeof(T).GetProperty("Name");
        if (nameProp?.PropertyType == typeof(string) && string.IsNullOrWhiteSpace((string?)nameProp.GetValue(entity)))
            throw AppException.Validation("name", "Name is required.");
        // Auto code
        if (r.CodeProperty is not null)
        {
            var codeProp = typeof(T).GetProperty(r.CodeProperty)!;
            var code = (string?)codeProp.GetValue(entity);
            if (string.IsNullOrWhiteSpace(code)) codeProp.SetValue(entity, await numbering.NextAsync(typeof(T).Name, financialYear: false, ct));
            else codeProp.SetValue(entity, code.Trim().ToUpperInvariant());
        }
        await references.ValidateAsync(entity, ct);

        switch (entity)
        {
            case Product p:
                if (string.IsNullOrWhiteSpace(p.Sku)) p.Sku = p.Code;
                if (p.UnitId == Guid.Empty) throw AppException.Validation("unitId", "Unit is required.");
                if (p.SellingPrice < 0 || p.PurchasePrice < 0 || p.Mrp < 0) throw AppException.Validation("sellingPrice", "Prices cannot be negative.");
                if (p.Mrp > 0 && p.SellingPrice > p.Mrp) throw AppException.Validation("sellingPrice", "Selling price cannot exceed MRP.");
                if (p.GstRate is < 0 or > 100) throw AppException.Validation("gstRate", "GST rate must be between 0 and 100.");
                if (p.MaximumStock > 0 && p.MinimumStock > p.MaximumStock) throw AppException.Validation("minimumStock", "Minimum stock cannot exceed maximum stock.");
                if (!string.IsNullOrWhiteSpace(p.Barcode) && await db.Set<Product>().AnyAsync(x => x.Barcode == p.Barcode && x.Id != p.Id, ct))
                    throw AppException.Validation("barcode", "Barcode already used by another product.");
                if (isNew) await EnsureLimitAsync<Product>(access, access.Subscription?.MaxProducts, "products", ct);
                break;
            case Warehouse when isNew:
                await EnsureLimitAsync<Warehouse>(access, access.Subscription?.MaxWarehouses, "warehouses", ct);
                break;
            case Branch when isNew:
                await EnsureLimitAsync<Branch>(access, access.Subscription?.MaxBranches, "branches", ct);
                break;
            case UnitConversion uc:
                if (uc.Factor <= 0) throw AppException.Validation("factor", "Conversion factor must be greater than zero.");
                if (uc.FromUnitId == uc.ToUnitId) throw AppException.Validation("toUnitId", "Units must be different.");
                break;
            case Asset a:
                if (isNew) { a.CurrentValue = a.CurrentValue == 0 ? a.PurchaseCost : a.CurrentValue; a.Status = a.Status == 0 ? AssetStatus.Available : a.Status; }
                if (a.PurchaseCost < 0) throw AppException.Validation("purchaseCost", "Cost cannot be negative.");
                break;
            case Budget b:
                if (b.PeriodEnd <= b.PeriodStart) throw AppException.Validation("periodEnd", "Period end must be after start.");
                if (b.Amount <= 0) throw AppException.Validation("amount", "Amount must be positive.");
                break;
            case QualityInspection qi:
                if (qi.PassedQuantity + qi.RejectedQuantity > qi.InspectedQuantity) throw AppException.Validation("passedQuantity", "Passed + rejected cannot exceed inspected quantity.");
                qi.Result = qi.InspectedQuantity == 0 ? InspectionResult.Pending : qi.RejectedQuantity == 0 ? InspectionResult.Passed : qi.PassedQuantity == 0 ? InspectionResult.Failed : InspectionResult.PartiallyPassed;
                break;
            case Supplier s when !string.IsNullOrWhiteSpace(s.Gstin):
                s.Gstin = s.Gstin.ToUpperInvariant();
                if (s.Gstin.Length != 15) throw AppException.Validation("gstin", "GSTIN must be 15 characters.");
                break;
            case Customer c when !string.IsNullOrWhiteSpace(c.Gstin):
                c.Gstin = c.Gstin.ToUpperInvariant();
                if (c.Gstin.Length != 15) throw AppException.Validation("gstin", "GSTIN must be 15 characters.");
                break;
            case Account acc:
                if (!new[] { "Asset", "Liability", "Equity", "Income", "Expense" }.Contains(acc.AccountType)) throw AppException.Validation("accountType", "Invalid account type.");
                if (acc.ParentId is { } pid)
                {
                    var parent = await db.Set<Account>().FirstAsync(x => x.Id == pid, ct);
                    if (!parent.IsGroup) throw AppException.Validation("parentId", "Parent must be an account group.");
                    if (parent.AccountType != acc.AccountType) throw AppException.Validation("parentId", $"Parent group is of type {parent.AccountType}.");
                }
                else if (!acc.IsSystem) throw AppException.Validation("parentId", "Select the parent group.");
                if ((acc.IsBank || acc.IsCash) && (acc.AccountType != "Asset" || acc.IsGroup)) throw AppException.Validation("isBank", "Bank / cash accounts must be asset ledgers.");
                if (acc.IsGroup && !isNew && await db.Set<JournalLine>().AnyAsync(l => l.AccountId == acc.Id, ct)) throw AppException.Validation("isGroup", "Ledger has postings and cannot become a group.");
                break;
            case Lead lead:
                if (string.IsNullOrWhiteSpace(lead.Mobile) && string.IsNullOrWhiteSpace(lead.Email)) throw AppException.Validation("mobile", "Enter a mobile number or email.");
                if (lead.ExpectedValue < 0) throw AppException.Validation("expectedValue", "Value cannot be negative.");
                lead.OwnerUserId ??= current.UserId;
                break;
            case Opportunity opp:
                if (opp.ExpectedValue < 0) throw AppException.Validation("expectedValue", "Value cannot be negative.");
                if (isNew) { opp.Stage = "Prospecting"; opp.Probability = 10; }
                opp.OwnerUserId ??= current.UserId;
                break;
            case CrmActivity act:
                if (string.IsNullOrWhiteSpace(act.Subject)) throw AppException.Validation("subject", "Subject is required.");
                var exists = act.EntityType switch
                {
                    "Lead" => await db.Set<Lead>().AnyAsync(x => x.Id == act.EntityId, ct),
                    "Opportunity" => await db.Set<Opportunity>().AnyAsync(x => x.Id == act.EntityId, ct),
                    "Customer" => await db.Set<Customer>().AnyAsync(x => x.Id == act.EntityId, ct),
                    _ => false
                };
                if (!exists) throw AppException.Validation("entityId", "Select the lead, opportunity or customer.");
                act.OwnerUserId ??= current.UserId;
                if (act.EntityType == "Lead" && await db.Set<Lead>().FirstOrDefaultAsync(x => x.Id == act.EntityId, ct) is { } l)
                {
                    if (act.NextFollowUpAt is not null) l.NextFollowUpAt = act.NextFollowUpAt;
                    if (l.Status == "New") l.Status = "Contacted";
                }
                break;
            case Holiday h:
                h.HolidayDate = DateTime.SpecifyKind(h.HolidayDate.Date, DateTimeKind.Utc);
                if (h.HolidayDate.Year < 2000) throw AppException.Validation("holidayDate", "Holiday date is required.");
                break;
            case LeaveType lt:
                if (lt.AnnualQuota < 0 || lt.MaxCarryForward < 0) throw AppException.Validation("annualQuota", "Quota cannot be negative.");
                break;
            case SalaryStructure ss:
                if (new[] { ss.Basic, ss.Hra, ss.SpecialAllowance, ss.OtherAllowance, ss.ProfessionalTax, ss.TdsMonthly, ss.OtherDeduction }.Any(v => v < 0))
                    throw AppException.Validation("basic", "Amounts cannot be negative.");
                if (ss.Basic <= 0) throw AppException.Validation("basic", "Basic salary is required.");
                ss.EffectiveFrom = DateTime.SpecifyKind(ss.EffectiveFrom.Date, DateTimeKind.Utc);
                break;
            case WorkCenter wc:
                if (wc.CostPerHour < 0 || wc.CapacityHoursPerDay is < 0 or > 24) throw AppException.Validation("costPerHour", "Enter a valid rate and capacity (0–24 h).");
                break;
            case AssetMaintenance m:
                if (m.Status == MaintenanceStatus.Completed && m.CompletedDate is null) m.CompletedDate = DateTime.UtcNow;
                if (m.Status == MaintenanceStatus.InProgress && m.MaintenanceType == MaintenanceType.Repair)
                {
                    var asset = await db.Set<Asset>().FirstAsync(x => x.Id == m.AssetId, ct);
                    if (asset.Status is AssetStatus.Available or AssetStatus.Assigned) asset.Status = AssetStatus.InRepair;
                }
                if (m.Status == MaintenanceStatus.Completed)
                {
                    var asset = await db.Set<Asset>().FirstAsync(x => x.Id == m.AssetId, ct);
                    if (asset.Status == AssetStatus.InRepair) asset.Status = asset.AssignedEmployeeId is null ? AssetStatus.Available : AssetStatus.Assigned;
                }
                break;
        }
    }

    private async Task EnsureLimitAsync<T>(AccessContext access, int? max, string what, CancellationToken ct) where T : BaseEntity
    {
        if (max is null or <= 0) return;
        var count = await db.Set<T>().CountAsync(ct);
        if (count >= max) throw new AppException($"Your subscription allows a maximum of {max} {what}. Upgrade your plan to add more.", 402, "PLAN_LIMIT_REACHED");
    }

    private async Task DeleteGeneric<T>(MasterResource r, Guid id, CancellationToken ct) where T : BaseEntity
    {
        await permissions.DemandAsync(r.ModuleCode, PermissionAction.Delete, ct);
        var entity = await db.Set<T>().FirstOrDefaultAsync(e => e.Id == id, ct) ?? throw AppException.NotFound(ReferenceValidator.SplitWords(typeof(T).Name));
        if (entity is Product && await db.Set<StockBalance>().AnyAsync(b => b.ProductId == id && b.Quantity != 0, ct))
            throw AppException.Validation("product", "Product has stock on hand. Adjust stock to zero before deleting.");
        if (entity is Warehouse && await db.Set<StockBalance>().AnyAsync(b => b.WarehouseId == id && b.Quantity != 0, ct))
            throw AppException.Validation("warehouse", "Warehouse still holds stock. Transfer it before deleting.");
        if (entity is Asset { Status: AssetStatus.Assigned }) throw AppException.Validation("asset", "Return the asset before deleting it.");
        if (entity is Account acc && (acc.IsSystem || await db.Set<JournalLine>().AnyAsync(l => l.AccountId == id, ct) || await db.Set<Account>().AnyAsync(a => a.ParentId == id, ct)))
            throw AppException.Validation("account", "System accounts and accounts with postings or sub-accounts cannot be deleted.");
        if (entity is Lead { Status: "Converted" }) throw AppException.Validation("lead", "Converted leads cannot be deleted.");
        if (entity is ISoftDelete) db.Set<T>().Remove(entity); // converted to soft delete by the context
        else
        {
            try { db.Set<T>().Remove(entity); await db.SaveChangesAsync(ct); return; }
            catch (DbUpdateException) { throw AppException.Conflict("This record is in use and cannot be deleted."); }
        }
        await db.SaveChangesAsync(ct);
    }

    // -------- Import / export --------
    public async Task<(byte[] content, string contentType, string fileName)> ExportAsync(string resource, ListQuery q, string format, CancellationToken ct = default)
    {
        var r = Resolve(resource);
        await permissions.DemandAsync(r.ModuleCode, PermissionAction.Export, ct);
        q.Page = 1; q.PageSize = 5000;
        var list = await ListAsync(resource, q, ct);
        var props = EntityPatcher.WritableScalars(r.EntityType).Where(p => !p.Name.EndsWith("Json")).ToList();
        var data = new ReportData
        {
            Code = resource, Title = ReferenceValidator.SplitWords(r.EntityType.Name) + " List",
            Columns = props.Select(p => new ReportColumn(p.Name, ReferenceValidator.SplitWords(p.Name), EntityPatcher.IsScalar(p.PropertyType) && (Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType) == typeof(decimal) ? "number" : "string")).ToList(),
            Rows = list.Items.Select(i => props.ToDictionary(p => p.Name, p => p.GetValue(i))).ToList()
        };
        return format == "csv" ? (exporter.ToCsv(data), "text/csv", $"{resource}.csv")
            : (exporter.ToXlsx(data), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{resource}.xlsx");
    }

    public async Task<object> ImportAsync(string resource, Stream stream, string fileName, CancellationToken ct = default)
    {
        var r = Resolve(resource);
        await permissions.DemandAsync(r.ModuleCode, PermissionAction.Import, ct);
        var rows = exporter.ReadTable(stream, fileName);
        if (rows.Count > 5000) throw AppException.Validation("file", "Maximum 5000 rows per import.");
        int created = 0, updated = 0;
        var errors = new List<object>();
        var rowNo = 1;
        foreach (var row in rows)
        {
            rowNo++;
            try
            {
                var json = JsonSerializer.SerializeToElement(row.Where(kv => !string.IsNullOrWhiteSpace(kv.Value)).ToDictionary(kv => kv.Key, kv => kv.Value));
                Guid? existingId = null;
                if (r.CodeProperty is not null && row.TryGetValue(r.CodeProperty, out var code) && !string.IsNullOrWhiteSpace(code))
                    existingId = await FindByCodeAsync(r, code.Trim().ToUpperInvariant(), ct);
                if (existingId is null) { await CreateAsync(resource, json, ct); created++; }
                else { await UpdateAsync(resource, existingId.Value, json, ct); updated++; }
            }
            catch (AppException ex)
            {
                errors.Add(new { row = rowNo, error = ex.Errors is null ? ex.Message : string.Join("; ", ex.Errors.SelectMany(e => e.Value)) });
                foreach (var e in db.ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified).ToList()) e.State = EntityState.Detached;
            }
        }
        return new { created, updated, failed = errors.Count, errors };
    }

    private async Task<Guid?> FindByCodeAsync(MasterResource r, string code, CancellationToken ct)
    {
        var m = typeof(MasterDataService).GetMethod(nameof(FindByCodeGeneric), BindingFlags.NonPublic | BindingFlags.Instance)!.MakeGenericMethod(r.EntityType);
        return await (Task<Guid?>)m.Invoke(this, new object[] { r.CodeProperty!, code, ct })!;
    }

    private async Task<Guid?> FindByCodeGeneric<T>(string prop, string code, CancellationToken ct) where T : BaseEntity =>
        await db.Set<T>().Where(e => EF.Property<string>(e, prop) == code).Select(e => (Guid?)e.Id).FirstOrDefaultAsync(ct);
}
