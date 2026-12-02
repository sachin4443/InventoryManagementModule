using InventoryManagement.Domain.Enums;

namespace InventoryManagement.Application.Modules;

public record ModuleInfo(string Code, string Name, string Group, string Route, string Icon, int Order,
    PermissionAction Actions = PermissionAction.All, bool Core = false, bool Platform = false, string? Parent = null);

/// <summary>
/// The catalogue of every module the platform knows about. Seeded into ModuleDefinitions on startup.
/// Organisations receive a subset through module templates; root admins can customise it per organisation.
/// </summary>
public static class ModuleCatalog
{
    private const PermissionAction ViewOnly = PermissionAction.View | PermissionAction.Export | PermissionAction.Print;
    private const PermissionAction Crud = PermissionAction.View | PermissionAction.Add | PermissionAction.Edit | PermissionAction.Delete | PermissionAction.Export | PermissionAction.Print | PermissionAction.Import;

    public static readonly IReadOnlyList<ModuleInfo> All = new List<ModuleInfo>
    {
        // Platform (root admin)
        new("root.dashboard", "Platform Dashboard", "Platform", "/root", "LayoutDashboard", 1, ViewOnly, Platform: true),
        new("root.organisations", "Organisations", "Platform", "/root/organisations", "Building2", 2, Platform: true),
        new("root.plans", "Subscription Plans", "Platform", "/root/plans", "BadgeIndianRupee", 3, Platform: true),
        new("root.licences", "Licence Keys", "Platform", "/root/licences", "KeyRound", 4, Platform: true),
        new("root.payments", "Payments", "Platform", "/root/payments", "Wallet", 5, Platform: true),
        new("root.templates", "Module Templates", "Platform", "/root/templates", "LayoutTemplate", 6, Platform: true),
        new("root.modules", "Module Catalogue", "Platform", "/root/modules", "Boxes", 7, Platform: true),
        new("root.business-types", "Business Types", "Platform", "/root/business-types", "Briefcase", 8, Platform: true),
        new("root.users", "Platform Administrators", "Platform", "/root/users", "ShieldCheck", 9, Platform: true),
        new("root.audit", "Audit Logs", "Platform", "/root/audit", "ScrollText", 10, ViewOnly, Platform: true),
        new("root.backups", "Backups", "Platform", "/root/backups", "DatabaseBackup", 11, Platform: true),
        new("root.settings", "Platform Settings", "Platform", "/root/settings", "Settings", 12, Platform: true),

        // Core
        new("dashboard", "Dashboard", "Main", "/app", "LayoutDashboard", 1, ViewOnly, Core: true),

        // Inventory
        new("products", "Products", "Inventory", "/app/products", "Package", 10, Crud),
        new("categories", "Categories", "Inventory", "/app/categories", "FolderTree", 11, Crud),
        new("brands", "Brands", "Inventory", "/app/brands", "Tag", 12, Crud),
        new("units", "Units & Conversions", "Inventory", "/app/units", "Ruler", 13, Crud),
        new("warehouses", "Warehouses & Locations", "Inventory", "/app/warehouses", "Warehouse", 14, Crud),
        new("stock-balances", "Current Stock", "Inventory", "/app/stock", "Layers", 15, ViewOnly),
        new("stock-ledger", "Stock Ledger", "Inventory", "/app/stock-ledger", "BookOpen", 16, ViewOnly),
        new("opening-stock", "Opening Stock", "Inventory", "/app/documents/opening-stock", "PackagePlus", 17),
        new("stock-inward", "Stock Inward", "Inventory", "/app/documents/stock-inward", "ArrowDownToLine", 18),
        new("stock-outward", "Stock Outward", "Inventory", "/app/documents/stock-outward", "ArrowUpFromLine", 19),
        new("stock-adjustments", "Stock Adjustments", "Inventory", "/app/documents/stock-adjustments", "SlidersHorizontal", 20),
        new("stock-transfers", "Stock Transfers", "Inventory", "/app/documents/stock-transfers", "ArrowLeftRight", 21),
        new("stock-reservations", "Stock Reservations", "Inventory", "/app/reservations", "Lock", 22),
        new("stock-audits", "Stock Audit", "Inventory", "/app/documents/stock-audits", "ClipboardCheck", 23),
        new("batches", "Batch / Serial / Expiry", "Inventory", "/app/batches", "ScanBarcode", 24),
        new("barcodes", "Barcode / QR", "Inventory", "/app/barcodes", "QrCode", 25),
        new("reorder", "Reorder Alerts", "Inventory", "/app/reorder", "BellRing", 26, ViewOnly),

        // Purchase
        new("suppliers", "Suppliers", "Purchase", "/app/suppliers", "Truck", 30, Crud),
        new("purchase-requisitions", "Purchase Requisitions", "Purchase", "/app/documents/purchase-requisitions", "ClipboardList", 31),
        new("purchase-quotations", "Supplier Quotations", "Purchase", "/app/documents/purchase-quotations", "FileSpreadsheet", 32),
        new("purchase-orders", "Purchase Orders", "Purchase", "/app/documents/purchase-orders", "ShoppingCart", 33),
        new("goods-receipts", "Goods Receipt (GRN)", "Purchase", "/app/documents/goods-receipts", "PackageCheck", 34),
        new("purchase-invoices", "Purchase Invoices", "Purchase", "/app/documents/purchase-invoices", "Receipt", 35),
        new("purchase-returns", "Purchase Returns", "Purchase", "/app/documents/purchase-returns", "Undo2", 36),
        new("supplier-payments", "Supplier Payments", "Purchase", "/app/supplier-payments", "Banknote", 37, Crud),

        // Sales
        new("customers", "Customers", "Sales", "/app/customers", "Users", 40, Crud),
        new("pos", "POS Billing", "Sales", "/app/pos", "MonitorSmartphone", 41, PermissionAction.View | PermissionAction.Add | PermissionAction.Print),
        new("sales-quotations", "Sales Quotations", "Sales", "/app/documents/sales-quotations", "FileText", 42),
        new("sales-orders", "Sales Orders", "Sales", "/app/documents/sales-orders", "ShoppingBag", 43),
        new("online-orders", "Online Orders & Fulfilment", "Sales", "/app/documents/online-orders", "Globe", 44),
        new("sales-invoices", "Sales Invoices", "Sales", "/app/documents/sales-invoices", "ReceiptText", 45),
        new("delivery-challans", "Delivery Challans", "Sales", "/app/documents/delivery-challans", "Truck", 46),
        new("sales-returns", "Sales Returns / Credit Notes", "Sales", "/app/documents/sales-returns", "Undo", 47),
        new("customer-payments", "Customer Payments", "Sales", "/app/customer-payments", "HandCoins", 48, Crud),

        // Assets
        new("asset-categories", "Asset Categories", "Assets", "/app/asset-categories", "Shapes", 50, Crud),
        new("assets", "Asset Register", "Assets", "/app/assets", "Laptop", 51),
        new("asset-assignments", "Asset Assignments", "Assets", "/app/asset-assignments", "UserCheck", 52),
        new("asset-maintenance", "Maintenance & Repair", "Assets", "/app/asset-maintenance", "Wrench", 53),
        new("asset-depreciation", "Depreciation", "Assets", "/app/asset-depreciation", "TrendingDown", 54),
        new("asset-disposals", "Asset Disposal", "Assets", "/app/asset-disposals", "Trash2", 55),
        new("software-licences", "Software Licences", "Assets", "/app/software-licences", "Disc", 56),

        // Manufacturing
        new("bom", "Bill of Materials", "Manufacturing", "/app/bom", "Network", 60, Crud),
        new("production-orders", "Production Orders", "Manufacturing", "/app/production", "Factory", 61),
        new("job-orders", "Job / Printing Orders", "Manufacturing", "/app/job-orders", "Printer", 62),
        new("quality-inspections", "Quality Control", "Manufacturing", "/app/quality", "BadgeCheck", 63, Crud),

        // Operations
        new("tasks", "Tasks", "Operations", "/app/tasks", "ListTodo", 70),
        new("approvals", "My Approvals", "Operations", "/app/approvals", "Stamp", 71, PermissionAction.View | PermissionAction.Approve | PermissionAction.Reject),
        new("approval-workflows", "Approval Workflows", "Operations", "/app/approval-workflows", "GitBranch", 72, Crud),
        new("budgets", "Budgets", "Finance", "/app/budgets", "PiggyBank", 73, Crud),

        // Reports & integration
        new("reports", "Reports", "Reports", "/app/reports", "BarChart3", 80, ViewOnly),
        new("report-builder", "Custom Report Builder", "Reports", "/app/report-builder", "Blocks", 81, Crud),
        new("tally", "Tally Integration", "Integration", "/app/tally", "Link", 85),

        // Administration
        new("employees", "Employees & Users", "Administration", "/app/employees", "IdCard", 90),
        new("departments", "Departments", "Administration", "/app/departments", "Network", 91, Crud),
        new("designations", "Designations", "Administration", "/app/designations", "Award", 92, Crud),
        new("branches", "Branches", "Administration", "/app/branches", "GitFork", 93, Crud),
        new("roles", "Roles & Rights", "Administration", "/app/roles", "ShieldCheck", 94, Crud),
        new("org-settings", "Organisation Settings", "Administration", "/app/settings", "Settings", 95, PermissionAction.View | PermissionAction.Edit),
        new("branding", "Branding & Theme", "Administration", "/app/branding", "Palette", 96, PermissionAction.View | PermissionAction.Edit),
        new("communication-settings", "Email & SMS Settings", "Administration", "/app/communication", "Mail", 97, PermissionAction.View | PermissionAction.Edit),
        new("subscription", "Subscription & Licence", "Administration", "/app/subscription", "KeyRound", 98, PermissionAction.View | PermissionAction.Edit),
        new("audit-logs", "Audit Logs", "Administration", "/app/audit-logs", "ScrollText", 99, ViewOnly),
        new("backups", "Backup & Export", "Administration", "/app/backups", "DatabaseBackup", 100, PermissionAction.View | PermissionAction.Add | PermissionAction.Export),
        new("licence-seats", "Licence Seats", "Administration", "/app/licence-seats", "KeyRound", 101, PermissionAction.View | PermissionAction.Edit, Core: true),
        new("process-flows", "Process Flows", "Main", "/app/flows", "Workflow", 2, PermissionAction.View, Core: true),

        // CRM
        new("crm-leads", "Leads", "CRM", "/app/crm/leads", "UserPlus", 38),
        new("crm-opportunities", "Opportunities Pipeline", "CRM", "/app/crm/opportunities", "Target", 39),
        new("crm-activities", "Follow-ups & Activities", "CRM", "/app/crm/activities", "PhoneCall", 39),

        // GST compliance
        new("gst-compliance", "E-Invoice & E-Way Bill", "GST Compliance", "/app/gst", "FileCheck", 49),
        new("gst-settings", "GST Portal Settings", "GST Compliance", "/app/gst-settings", "Settings2", 49, PermissionAction.View | PermissionAction.Edit),

        // Manufacturing extensions
        new("subcontract-orders", "Third-party Work Orders", "Manufacturing", "/app/subcontracting", "Handshake", 64),
        new("work-centres", "Work Centres & Routing", "Manufacturing", "/app/work-centres", "Cog", 65, Crud),
        new("mrp", "Material Planning (MRP)", "Manufacturing", "/app/mrp", "Calculator", 66, PermissionAction.View | PermissionAction.Add | PermissionAction.Export),

        // Finance
        new("chart-of-accounts", "Chart of Accounts", "Finance", "/app/finance/accounts", "ListTree", 74, Crud),
        new("vouchers", "Vouchers & Journals", "Finance", "/app/finance/vouchers", "NotebookPen", 75),
        new("finance-reports", "Financial Statements", "Finance", "/app/finance/reports", "Scale", 76, ViewOnly),
        new("bank-reconciliation", "Bank Reconciliation", "Finance", "/app/finance/bank-reconciliation", "Landmark", 77, PermissionAction.View | PermissionAction.Edit | PermissionAction.Import),
        new("finance-settings", "Finance Settings", "Finance", "/app/finance/settings", "Settings", 78, PermissionAction.View | PermissionAction.Edit),

        // HRMS
        new("hr-setup", "Holidays & Leave Types", "HR & Payroll", "/app/hr/setup", "CalendarDays", 86, Crud),
        new("attendance", "Attendance", "HR & Payroll", "/app/hr/attendance", "CalendarCheck", 87),
        new("leave-applications", "Leave Management", "HR & Payroll", "/app/hr/leaves", "Plane", 88),
        new("payroll", "Payroll & Salary", "HR & Payroll", "/app/hr/payroll", "IndianRupee", 89),
        new("hr-self-service", "My HR (Self-service)", "Self Service", "/app/hr/me", "UserRound", 3, PermissionAction.View | PermissionAction.Add | PermissionAction.Edit),
    };

    public static readonly Dictionary<string, ModuleInfo> ByCode = All.ToDictionary(m => m.Code);

    public static IEnumerable<ModuleInfo> OrganisationModules => All.Where(m => !m.Platform);
    public static IEnumerable<string> CoreCodes => All.Where(m => m.Core).Select(m => m.Code);

    /// <summary>Licensed products that can be sold with named-user seats.</summary>
    public static readonly Dictionary<string, string> LicenceProducts = new()
    {
        ["INVENTORY"] = "Inventory & Assets", ["PURCHASE"] = "Purchase", ["SALES"] = "Sales & POS", ["CRM"] = "CRM",
        ["MANUFACTURING"] = "Manufacturing & Work Orders", ["FINANCE"] = "Finance & Accounting", ["HRMS"] = "HR & Payroll", ["GST"] = "GST Compliance (E-Invoice / E-Way Bill)"
    };

    private static readonly Dictionary<string, string> GroupProducts = new()
    {
        ["Inventory"] = "INVENTORY", ["Assets"] = "INVENTORY", ["Purchase"] = "PURCHASE", ["Sales"] = "SALES", ["CRM"] = "CRM",
        ["Manufacturing"] = "MANUFACTURING", ["Finance"] = "FINANCE", ["Integration"] = "FINANCE", ["HR & Payroll"] = "HRMS", ["GST Compliance"] = "GST"
    };

    /// <summary>Licence product a module belongs to (null for core / administration / self-service modules).</summary>
    public static string? ProductOf(string moduleCode) =>
        ByCode.TryGetValue(moduleCode, out var m) && !m.Platform && !m.Core ? GroupProducts.GetValueOrDefault(m.Group) : null;
}

public record BusinessTypeInfo(string Code, string Name, string Description, int Order, string[] ExtraModules);
public record InventoryLevelInfo(string Code, string Name, string Description, int Rank, string[] Modules);

/// <summary>Default module templates: inventory level base set ∪ business-type specific modules.</summary>
public static class TemplateCatalog
{
    public static readonly InventoryLevelInfo[] Levels =
    {
        new("BASIC", "Basic Inventory", "Product master, categories, units, opening stock, inward/outward, adjustments, basic warehouse, suppliers and basic reports.", 1, new[]
        {
            "dashboard","products","categories","brands","units","warehouses","stock-balances","stock-ledger","opening-stock",
            "stock-inward","stock-outward","stock-adjustments","suppliers","customers","reports","tasks",
            "employees","departments","designations","roles","org-settings","branding","communication-settings","subscription","hr-self-service"
        }),
        new("COMPLETE", "Complete Inventory Management", "Everything in Basic plus purchase orders, GRN, multi-warehouse transfers, reservations, barcode/QR, physical audit, batch/serial tracking, reorder alerts, returns, asset tracking, advanced reports and approval workflow.", 2, new[]
        {
            "purchase-orders","goods-receipts","purchase-invoices","purchase-returns","supplier-payments","stock-transfers","stock-reservations",
            "barcodes","stock-audits","batches","reorder","sales-orders","sales-invoices","sales-returns","customer-payments",
            "asset-categories","assets","asset-assignments","approvals","approval-workflows","branches","audit-logs","backups",
            "crm-leads","crm-opportunities","crm-activities","gst-compliance","gst-settings","hr-setup","attendance","leave-applications"
        }),
        new("ADVANCED", "Advanced ERP Level Inventory", "Everything in Complete plus multi-branch, advanced purchase workflow (requisitions & quotation comparison), advanced asset management, FIFO/weighted costing, batch expiry, budgets, advanced audit logs, custom report builder, advanced approvals and Tally / API integrations.", 3, new[]
        {
            "purchase-requisitions","purchase-quotations","sales-quotations","delivery-challans","asset-maintenance","asset-depreciation",
            "asset-disposals","budgets","report-builder","tally",
            "chart-of-accounts","vouchers","finance-reports","bank-reconciliation","finance-settings","payroll","subcontract-orders","work-centres","mrp"
        }),
    };

    public static readonly BusinessTypeInfo[] BusinessTypes =
    {
        new("GENERAL", "General Business / ERP", "General purpose ERP & inventory", 1, new[] { "asset-categories","assets","asset-assignments","stock-transfers" }),
        new("RETAIL", "Retail / Wholesale Shop", "POS billing, retail & wholesale pricing, multi-store", 2, new[] { "pos","barcodes","sales-orders","sales-invoices","sales-returns","customer-payments","purchase-orders","goods-receipts","stock-audits","branches" }),
        new("MANUFACTURING", "Manufacturing Company", "BOM, production, WIP, QC and costing", 3, new[] { "bom","production-orders","quality-inspections","subcontract-orders","work-centres","batches","purchase-orders","goods-receipts","sales-orders","sales-invoices" }),
        new("IT_HARDWARE", "IT Company / Hardware Inventory", "IT asset lifecycle, serial / IMEI tracking, warranty & AMC", 4, new[] { "asset-categories","assets","asset-assignments","asset-maintenance","asset-depreciation","software-licences","batches","purchase-orders","goods-receipts" }),
        new("ECOMMERCE", "E-Commerce / Online Store", "Online orders, fulfilment, reservations, multi-warehouse", 5, new[] { "online-orders","sales-orders","sales-invoices","sales-returns","stock-reservations","stock-transfers","barcodes","customer-payments" }),
        new("PRINTING", "Printing / Stationery Business", "Job orders, job costing, material consumption, delivery", 6, new[] { "job-orders","subcontract-orders","bom","production-orders","sales-orders","sales-invoices","delivery-challans","quality-inspections" }),
        new("OTHER", "Other", "Custom business category", 7, Array.Empty<string>()),
    };

    public static List<string> ModulesFor(string businessTypeCode, int levelRank)
    {
        var set = new List<string>();
        foreach (var level in Levels.Where(l => l.Rank <= levelRank).OrderBy(l => l.Rank)) set.AddRange(level.Modules);
        var bt = BusinessTypes.FirstOrDefault(b => b.Code == businessTypeCode);
        if (bt is not null) set.AddRange(bt.ExtraModules);
        // Advanced ERP: production modules where relevant
        if (levelRank >= 3 && businessTypeCode is "MANUFACTURING" or "PRINTING" or "GENERAL") set.AddRange(new[] { "bom", "production-orders", "quality-inspections" });
        set.AddRange(ModuleCatalog.CoreCodes);
        return set.Distinct().Where(ModuleCatalog.ByCode.ContainsKey).ToList();
    }
}

public record DefaultRoleInfo(string Code, string Name, int Level, Dictionary<string, PermissionAction> Groups, DataScope Scope);

/// <summary>Default organisation roles generated on provisioning, filtered by the organisation's enabled modules.</summary>
public static class DefaultRoleCatalog
{
    private const PermissionAction ViewOnly = PermissionAction.View | PermissionAction.Export | PermissionAction.Print;
    private const PermissionAction Operate = PermissionAction.View | PermissionAction.Add | PermissionAction.Edit | PermissionAction.Export | PermissionAction.Print;
    private const PermissionAction Manage = PermissionAction.All;

    public const string AdminCode = "ORG_ADMIN";

    public static readonly DefaultRoleInfo[] Roles =
    {
        new(AdminCode, "Organisation Admin", 10, new() { ["*"] = Manage }, DataScope.All),
        new("BRANCH_MANAGER", "Branch Manager", 20, new() { ["Inventory"] = Manage, ["Purchase"] = Manage, ["Sales"] = Manage, ["Assets"] = Manage, ["Operations"] = Manage, ["Reports"] = ViewOnly, ["Main"] = ViewOnly }, DataScope.Branch),
        new("DEPARTMENT_MANAGER", "Department Manager", 25, new() { ["Inventory"] = ViewOnly, ["Assets"] = Operate, ["Operations"] = Manage, ["Reports"] = ViewOnly, ["Main"] = ViewOnly }, DataScope.Department),
        new("WAREHOUSE_MANAGER", "Warehouse Manager", 30, new() { ["Inventory"] = Manage, ["Purchase"] = ViewOnly, ["Operations"] = Operate | PermissionAction.Approve | PermissionAction.Reject, ["Reports"] = ViewOnly, ["Main"] = ViewOnly }, DataScope.All),
        new("INVENTORY_MANAGER", "Inventory Manager", 30, new() { ["Inventory"] = Manage, ["Manufacturing"] = Operate, ["Operations"] = Operate | PermissionAction.Approve | PermissionAction.Reject, ["Reports"] = ViewOnly, ["Main"] = ViewOnly }, DataScope.All),
        new("PURCHASE_MANAGER", "Purchase Manager", 30, new() { ["Purchase"] = Manage, ["Inventory"] = ViewOnly, ["Operations"] = Operate | PermissionAction.Approve | PermissionAction.Reject, ["Reports"] = ViewOnly, ["Main"] = ViewOnly }, DataScope.All),
        new("SALES_MANAGER", "Sales Manager", 30, new() { ["Sales"] = Manage, ["CRM"] = Manage, ["GST Compliance"] = Operate, ["Inventory"] = ViewOnly, ["Operations"] = Operate | PermissionAction.Approve | PermissionAction.Reject, ["Reports"] = ViewOnly, ["Main"] = ViewOnly }, DataScope.All),
        new("ACCOUNTANT", "Accountant", 40, new() { ["Purchase"] = ViewOnly, ["Sales"] = ViewOnly, ["Reports"] = ViewOnly, ["Integration"] = Manage, ["Finance"] = Manage, ["GST Compliance"] = Manage, ["HR & Payroll"] = ViewOnly, ["Main"] = ViewOnly, ["Operations"] = Operate }, DataScope.All),
        new("PRODUCTION_MANAGER", "Production Manager", 30, new() { ["Manufacturing"] = Manage, ["Inventory"] = Operate, ["Main"] = ViewOnly, ["Operations"] = Operate | PermissionAction.Approve | PermissionAction.Reject, ["Reports"] = ViewOnly }, DataScope.All),
        new("HR_MANAGER", "HR Manager", 30, new() { ["HR & Payroll"] = Manage, ["Main"] = ViewOnly, ["Operations"] = Operate, ["Reports"] = ViewOnly }, DataScope.All),
        new("SALES_EXECUTIVE", "Sales Executive", 50, new() { ["CRM"] = Operate, ["Sales"] = Operate, ["Main"] = ViewOnly, ["Operations"] = Operate }, DataScope.Own),
        new("STOREKEEPER", "Storekeeper", 50, new() { ["Inventory"] = Operate, ["Operations"] = Operate, ["Main"] = ViewOnly }, DataScope.Own),
        new("EMPLOYEE", "Employee", 60, new() { ["Main"] = ViewOnly, ["Operations"] = PermissionAction.View | PermissionAction.Add | PermissionAction.Edit }, DataScope.Own),
    };

    /// <summary>Expands a role definition into module permissions for the given enabled modules.</summary>
    public static Dictionary<string, PermissionAction> Expand(DefaultRoleInfo role, IEnumerable<string> enabledModules)
    {
        var result = new Dictionary<string, PermissionAction>();
        foreach (var code in enabledModules)
        {
            if (!ModuleCatalog.ByCode.TryGetValue(code, out var m) || m.Platform) continue;
            PermissionAction actions;
            if (m.Group == "Self Service") actions = PermissionAction.View | PermissionAction.Add | PermissionAction.Edit;
            else if (role.Groups.TryGetValue("*", out var all)) actions = all;
            else if (!role.Groups.TryGetValue(m.Group, out actions)) continue;
            // Administration modules only for admins; approvals inbox for approvers
            if (m.Group == "Administration" && role.Code != AdminCode) continue;
            if (m.Group == "HR & Payroll" && role.Code is not (AdminCode or "HR_MANAGER" or "ACCOUNTANT")) continue;
            if (m.Code == "approval-workflows" && role.Code != AdminCode) continue;
            actions &= m.Actions;
            if (actions != PermissionAction.None) result[code] = actions;
        }
        return result;
    }
}
