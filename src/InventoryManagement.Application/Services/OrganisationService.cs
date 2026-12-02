using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Modules;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryManagement.Application.Services;

public class CreateOrganisationRequest
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public Guid BusinessTypeId { get; set; }
    public Guid InventoryLevelId { get; set; }
    public Guid? ModuleTemplateId { get; set; }
    public string? CustomBusinessCategory { get; set; }
    public string? Gstin { get; set; }
    public string? Pan { get; set; }
    public string? Cin { get; set; }
    public string? Email { get; set; }
    public string? Mobile { get; set; }
    public string? ContactPerson { get; set; }
    public string? Website { get; set; }
    public string? Address { get; set; }
    public string? Country { get; set; } = "India";
    public string? State { get; set; }
    public string? City { get; set; }
    public string? PinCode { get; set; }
    public string Currency { get; set; } = "INR";
    public string TimeZone { get; set; } = "Asia/Kolkata";
    public int FinancialYearStartMonth { get; set; } = 4;
    public string? PrimaryColor { get; set; }
    public string? SecondaryColor { get; set; }
    public string DefaultTheme { get; set; } = "light";
    public Guid PlanId { get; set; }
    public DateTime? SubscriptionStart { get; set; }
    public DateTime? SubscriptionEnd { get; set; }
    public bool CreateDefaultBranch { get; set; } = true;
    public bool CreateDefaultWarehouse { get; set; } = true;
    /// <summary>Optional override of the template modules.</summary>
    public List<string>? ModuleCodes { get; set; }
    public OrganisationAdminRequest Admin { get; set; } = new();
    public bool SendWelcomeEmail { get; set; } = true;
}

public class OrganisationAdminRequest
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Mobile { get; set; }
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string ConfirmPassword { get; set; } = "";
}

public record OrganisationModuleInput(string ModuleCode, bool IsEnabled, string? CustomLabel, int SortOrder, PermissionAction AllowedActions);

public class OrganisationService(
    IAppDbContext db, ITenantContext tenant, ICurrentUser current, AuthService auth, PermissionService permissions,
    IEmailSender email, SystemSettingsService settings, ILogger<OrganisationService> logger)
{
    private static readonly string[] DefaultUnits = { "PCS", "KG", "GM", "LTR", "ML", "BOX", "PACK", "DOZEN", "METER", "FEET", "SQFT", "CARTON" };
    private static readonly Dictionary<string, string> UnitNames = new()
    {
        ["PCS"] = "Pieces", ["KG"] = "Kilogram", ["GM"] = "Gram", ["LTR"] = "Litre", ["ML"] = "Millilitre", ["BOX"] = "Box", ["PACK"] = "Pack",
        ["DOZEN"] = "Dozen", ["METER"] = "Metre", ["FEET"] = "Feet", ["SQFT"] = "Square Feet", ["CARTON"] = "Carton"
    };

    /// <summary>Creates and fully provisions an organisation in a single database transaction.</summary>
    public async Task<Organisation> CreateAsync(CreateOrganisationRequest req, CancellationToken ct = default)
    {
        Validate(req);
        using var _ = tenant.BeginPlatformScope();
        var code = req.Code.Trim().ToUpperInvariant();
        if (await db.Set<Organisation>().AnyAsync(o => o.Code == code, ct)) throw AppException.Validation("code", "Organisation code already exists.");
        var bt = await db.Set<BusinessType>().FirstOrDefaultAsync(b => b.Id == req.BusinessTypeId, ct) ?? throw AppException.Validation("businessTypeId", "Invalid business type.");
        var level = await db.Set<InventoryLevel>().FirstOrDefaultAsync(l => l.Id == req.InventoryLevelId, ct) ?? throw AppException.Validation("inventoryLevelId", "Invalid inventory level.");
        var plan = await db.Set<SubscriptionPlan>().FirstOrDefaultAsync(p => p.Id == req.PlanId && p.IsActive, ct) ?? throw AppException.Validation("planId", "Select an active subscription plan.");
        await auth.EnsureUniqueIdentityAsync(req.Admin.Username, req.Admin.Email, null, ct);

        var template = req.ModuleTemplateId is { } tid
            ? await db.Set<ModuleTemplate>().Include(t => t.Items).FirstOrDefaultAsync(t => t.Id == tid, ct)
            : await db.Set<ModuleTemplate>().Include(t => t.Items).Where(t => t.BusinessTypeId == bt.Id && t.InventoryLevelId == level.Id && t.IsActive)
                .OrderByDescending(t => t.IsDefault).FirstOrDefaultAsync(ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // 1. Organisation
        var org = new Organisation
        {
            Name = req.Name.Trim(), Code = code, BusinessTypeId = bt.Id, InventoryLevelId = level.Id, ModuleTemplateId = template?.Id,
            CustomBusinessCategory = req.CustomBusinessCategory, Gstin = req.Gstin?.ToUpperInvariant(), Pan = req.Pan?.ToUpperInvariant(), Cin = req.Cin,
            Email = req.Email, Mobile = req.Mobile, ContactPerson = req.ContactPerson, Website = req.Website, Address = req.Address,
            Country = req.Country, State = req.State, City = req.City, PinCode = req.PinCode, Currency = req.Currency, TimeZone = req.TimeZone,
            FinancialYearStartMonth = req.FinancialYearStartMonth is >= 1 and <= 12 ? req.FinancialYearStartMonth : 4,
            PrimaryColor = string.IsNullOrWhiteSpace(req.PrimaryColor) ? "#2563eb" : req.PrimaryColor,
            SecondaryColor = string.IsNullOrWhiteSpace(req.SecondaryColor) ? "#64748b" : req.SecondaryColor, DefaultTheme = req.DefaultTheme
        };
        db.Set<Organisation>().Add(org);
        db.Set<OrganisationSettings>().Add(new OrganisationSettings { OrganisationId = org.Id, ValuationMethod = level.Rank >= 3 ? ValuationMethod.FIFO : ValuationMethod.WeightedAverage });
        await db.SaveChangesAsync(ct);

        using var orgScope = tenant.BeginOrganisationScope(org.Id);

        // 2. Modules (template + optional override), menus derive from these
        var moduleCodes = req.ModuleCodes is { Count: > 0 }
            ? req.ModuleCodes.Where(ModuleCatalog.ByCode.ContainsKey).Where(c => !ModuleCatalog.ByCode[c].Platform).Concat(ModuleCatalog.CoreCodes).Distinct().ToList()
            : template?.Items.Select(i => i.ModuleCode).ToList() ?? TemplateCatalog.ModulesFor(bt.Code, level.Rank);
        var order = 0;
        foreach (var codeItem in moduleCodes.OrderBy(c => ModuleCatalog.ByCode.GetValueOrDefault(c)?.Order ?? 999))
        {
            var ti = template?.Items.FirstOrDefault(i => i.ModuleCode == codeItem);
            db.Set<OrganisationModule>().Add(new OrganisationModule
            {
                OrganisationId = org.Id, ModuleCode = codeItem, IsEnabled = true, SortOrder = order++, CustomLabel = ti?.CustomLabel,
                ParentCode = ti?.ParentCode, AllowedActions = ti?.AllowedActions ?? ModuleCatalog.ByCode[codeItem].Actions
            });
        }

        // 3. Roles & default permissions
        var roles = new Dictionary<string, Role>();
        var definitions = ParseTemplateRoles(template?.DefaultRolesJson) ?? DefaultRoleCatalog.Roles.ToList();
        foreach (var def in definitions)
        {
            var role = new Role { OrganisationId = org.Id, Name = def.Name, Code = def.Code, IsSystem = true, HierarchyLevel = def.Level, Description = $"Default {def.Name} role" };
            foreach (var (module, actions) in DefaultRoleCatalog.Expand(def, moduleCodes))
                role.Permissions.Add(new RolePermission { OrganisationId = org.Id, ModuleCode = module, Actions = actions, DataScope = def.Scope });
            db.Set<Role>().Add(role);
            roles[def.Code] = role;
        }

        // 4. Defaults: branch, warehouse, units, category
        Branch? branch = null;
        if (req.CreateDefaultBranch)
        {
            branch = new Branch { OrganisationId = org.Id, Name = "Head Office", Code = "HO", IsHeadOffice = true, Address = req.Address, City = req.City, State = req.State, Gstin = org.Gstin };
            db.Set<Branch>().Add(branch);
        }
        if (req.CreateDefaultWarehouse)
            db.Set<Warehouse>().Add(new Warehouse { OrganisationId = org.Id, Name = "Main Warehouse", Code = "WH-MAIN", BranchId = branch?.Id, IsDefault = true, City = req.City });
        foreach (var u in DefaultUnits)
            db.Set<Unit>().Add(new Unit { OrganisationId = org.Id, Code = u, Name = UnitNames[u], DecimalPlaces = u is "KG" or "LTR" or "METER" or "FEET" or "SQFT" ? 3 : 0 });
        db.Set<Category>().Add(new Category { OrganisationId = org.Id, Name = "General", Code = "GEN", Description = "Default category" });
        db.Set<Department>().Add(new Department { OrganisationId = org.Id, Name = "Administration", Code = "ADMIN", BranchId = branch?.Id });

        // 5. Admin user
        var admin = new User
        {
            OrganisationId = org.Id, UserType = UserType.OrganisationUser, Username = req.Admin.Username, Email = req.Admin.Email,
            FullName = req.Admin.FullName.Trim(), Mobile = req.Admin.Mobile, IsActive = true, IsOrganisationOwner = true, BranchId = branch?.Id,
            MustChangePassword = false
        };
        AuthService.NormalizeIdentity(admin);
        admin.PasswordHash = auth.HashPassword(admin, req.Admin.Password);
        db.Set<User>().Add(admin);
        db.Set<UserRole>().Add(new UserRole { OrganisationId = org.Id, UserId = admin.Id, RoleId = roles.GetValueOrDefault(DefaultRoleCatalog.AdminCode)?.Id ?? roles.Values.First().Id });
        foreach (var product in (JsonSerializer.Deserialize<Dictionary<string, int>>(plan.ProductSeatsJson) ?? new()).Where(p => p.Value > 0))
            db.Set<UserLicenceSeat>().Add(new UserLicenceSeat { OrganisationId = org.Id, UserId = admin.Id, ProductCode = product.Key });
        db.Set<EmployeeProfile>().Add(new EmployeeProfile
        {
            OrganisationId = org.Id, UserId = admin.Id, EmployeeCode = "EMP-0001", FullName = admin.FullName, Email = admin.Email, Mobile = admin.Mobile,
            BranchId = branch?.Id, JoiningDate = DateTime.UtcNow
        });

        // 6. Subscription
        var start = req.SubscriptionStart ?? DateTime.UtcNow;
        db.Set<OrganisationSubscription>().Add(BuildSubscription(org.Id, plan, start, req.SubscriptionEnd));

        // 7. Snapshot + audit
        await db.SaveChangesAsync(ct);
        db.Set<OrganisationConfigurationSnapshot>().Add(new OrganisationConfigurationSnapshot
        {
            OrganisationId = org.Id, Reason = "Initial provisioning",
            SnapshotJson = JsonSerializer.Serialize(new
            {
                businessType = bt.Code, inventoryLevel = level.Code, template = template?.Name, plan = plan.Code, modules = moduleCodes,
                roles = roles.Values.Select(r => new { r.Code, r.Name, permissions = r.Permissions.Select(p => new { p.ModuleCode, actions = p.Actions.ToString(), p.DataScope }) })
            })
        });
        db.Set<AuditLog>().Add(new AuditLog
        {
            OrganisationId = org.Id, UserId = current.UserId, UserName = current.UserName, Action = "ProvisionOrganisation", EntityType = nameof(Organisation),
            EntityId = org.Id.ToString(), IpAddress = current.IpAddress,
            Changes = JsonSerializer.Serialize(new { org.Name, org.Code, businessType = bt.Name, level = level.Name, plan = plan.Name, admin = admin.Username, modules = moduleCodes.Count })
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        if (req.SendWelcomeEmail) await SendWelcomeAsync(org, admin, ct);
        return org;
    }

    public static OrganisationSubscription BuildSubscription(Guid orgId, SubscriptionPlan plan, DateTime start, DateTime? explicitEnd) => new()
    {
        OrganisationId = orgId, PlanId = plan.Id, StartDate = start,
        EndDate = plan.IsFree || plan.IsLifetime ? null : explicitEnd ?? ComputeEnd(plan, start),
        GraceDays = plan.GraceDays, Status = plan.TrialDays > 0 && !plan.IsFree ? SubscriptionStatus.Trial : SubscriptionStatus.Active, IsCurrent = true,
        MaxUsers = plan.MaxUsers, MaxBranches = plan.MaxBranches, MaxWarehouses = plan.MaxWarehouses, MaxProducts = plan.MaxProducts,
        ProductSeatsJson = plan.ProductSeatsJson
    };

    public static DateTime? ComputeEnd(SubscriptionPlan plan, DateTime start)
    {
        if (plan.IsFree || plan.IsLifetime) return null;
        if (plan.TrialDays > 0) return start.AddDays(plan.TrialDays);
        return plan.BillingType switch
        {
            BillingType.Monthly => start.AddMonths(1),
            BillingType.Quarterly => start.AddMonths(3),
            BillingType.HalfYearly => start.AddMonths(6),
            BillingType.Yearly => start.AddYears(1),
            BillingType.Custom => start.AddDays(plan.DurationDays ?? 30),
            _ => null
        };
    }

    private static List<DefaultRoleInfo>? ParseTemplateRoles(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var items = JsonSerializer.Deserialize<List<TemplateRoleJson>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (items is null || items.Count == 0) return null;
            var list = items.Select(i => new DefaultRoleInfo(i.Code, i.Name, i.Level, i.Groups.ToDictionary(k => k.Key, k => Enum.Parse<PermissionAction>(k.Value, true)), i.Scope)).ToList();
            if (list.All(r => r.Code != DefaultRoleCatalog.AdminCode)) list.Insert(0, DefaultRoleCatalog.Roles[0]);
            return list;
        }
        catch { return null; }
    }

    private record TemplateRoleJson(string Code, string Name, int Level, Dictionary<string, string> Groups, DataScope Scope);

    private async Task SendWelcomeAsync(Organisation org, User admin, CancellationToken ct)
    {
        try
        {
            var appUrl = await settings.GetAsync(SettingKeys.AppUrl, ct) ?? "http://localhost:5173";
            var appName = await settings.GetAsync(SettingKeys.AppName, ct) ?? "Inventory Management – One Solution";
            var link = await auth.CreateUserTokenLinkAsync(admin, "PasswordReset", TimeSpan.FromDays(3), appUrl, "/reset-password", ct);
            var sent = await email.SendAsync(null, new EmailMessage(admin.Email, $"Welcome to {appName}",
                $"<h3>Welcome, {System.Net.WebUtility.HtmlEncode(admin.FullName)}!</h3><p>Your organisation <b>{System.Net.WebUtility.HtmlEncode(org.Name)}</b> ({org.Code}) is ready.</p>" +
                $"<p>Login URL: <a href=\"{appUrl}/login\">{appUrl}/login</a><br/>Username: <b>{System.Net.WebUtility.HtmlEncode(admin.Username)}</b></p>" +
                $"<p>Use the password provided by your administrator, or set a new password securely here (valid 3 days): <a href=\"{link}\">Set password</a></p>"), ct);
            if (!sent) logger.LogInformation("Welcome email skipped (platform SMTP not configured) for {Org}", org.Code);
        }
        catch (Exception ex) { logger.LogError(ex, "Failed to send welcome email for {Org}", org.Code); }
    }

    private static void Validate(CreateOrganisationRequest r)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(r.Name)) errors["name"] = new[] { "Organisation name is required." };
        if (string.IsNullOrWhiteSpace(r.Code) || !System.Text.RegularExpressions.Regex.IsMatch(r.Code.Trim(), "^[A-Za-z0-9_-]{2,20}$"))
            errors["code"] = new[] { "Code must be 2-20 letters, digits, '-' or '_'." };
        if (r.BusinessTypeId == Guid.Empty) errors["businessTypeId"] = new[] { "Select a business type." };
        if (r.InventoryLevelId == Guid.Empty) errors["inventoryLevelId"] = new[] { "Select an inventory level." };
        if (r.PlanId == Guid.Empty) errors["planId"] = new[] { "Select a subscription plan." };
        if (!string.IsNullOrWhiteSpace(r.Gstin) && !System.Text.RegularExpressions.Regex.IsMatch(r.Gstin.Trim().ToUpperInvariant(), "^[0-9]{2}[A-Z0-9]{13}$"))
            errors["gstin"] = new[] { "GSTIN must be 15 characters (e.g. 27ABCDE1234F1Z5)." };
        if (!string.IsNullOrWhiteSpace(r.Pan) && !System.Text.RegularExpressions.Regex.IsMatch(r.Pan.Trim().ToUpperInvariant(), "^[A-Z]{5}[0-9]{4}[A-Z]$"))
            errors["pan"] = new[] { "PAN must be in the format ABCDE1234F." };
        if (string.IsNullOrWhiteSpace(r.Admin.FullName)) errors["admin.fullName"] = new[] { "Administrator name is required." };
        if (r.Admin.Password != r.Admin.ConfirmPassword) errors["admin.confirmPassword"] = new[] { "Passwords do not match." };
        if (errors.Count > 0) throw AppException.Validation(errors);
        PasswordPolicy.Validate(r.Admin.Password, "admin.password");
    }

    // ----------------- Management -----------------

    public async Task<PagedResult<object>> ListAsync(ListQuery q, CancellationToken ct = default)
    {
        var query = db.Set<Organisation>().Where(o => !o.IsDeleted).Include(o => o.BusinessType).Include(o => o.InventoryLevel)
            .SearchIn(q.Search, "Name", "Code", "Email", "City").ApplyFilters(q.Filters).SortBy(q.Sort, q.Desc, "CreatedAt");
        var page = await query.ToPagedAsync(q, ct);
        var ids = page.Items.Select(o => o.Id).ToList();
        var subs = await db.Set<OrganisationSubscription>().IgnoreQueryFilters().Include(s => s.Plan).Where(s => ids.Contains(s.OrganisationId) && s.IsCurrent).ToListAsync(ct);
        var userCounts = await db.Set<User>().Where(u => u.OrganisationId != null && ids.Contains(u.OrganisationId.Value) && !u.IsDeleted)
            .GroupBy(u => u.OrganisationId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        return new PagedResult<object>
        {
            Total = page.Total, Page = page.Page, PageSize = page.PageSize,
            Items = page.Items.Select(o =>
            {
                var s = subs.FirstOrDefault(x => x.OrganisationId == o.Id);
                var state = s?.Plan is null ? null : SubscriptionService.Evaluate(s, s.Plan, true, DateTime.UtcNow);
                return (object)new
                {
                    o.Id, o.Name, o.Code, o.Email, o.Mobile, o.City, o.Status, o.CreatedAt, o.LogoUrl,
                    BusinessType = o.BusinessType?.Name, InventoryLevel = o.InventoryLevel?.Name,
                    Plan = s?.Plan?.Name, SubscriptionStatus = state?.Status, SubscriptionEnd = s?.EndDate,
                    Users = userCounts.FirstOrDefault(u => u.Key == o.Id)?.Count ?? 0
                };
            }).ToList()
        };
    }

    public async Task<object> GetDetailsAsync(Guid id, CancellationToken ct = default)
    {
        var org = await db.Set<Organisation>().Include(o => o.BusinessType).Include(o => o.InventoryLevel).Include(o => o.Settings)
            .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted, ct) ?? throw AppException.NotFound("Organisation");
        var sub = await db.Set<OrganisationSubscription>().IgnoreQueryFilters().Include(s => s.Plan).Where(s => s.OrganisationId == id)
            .OrderByDescending(s => s.StartDate).ToListAsync(ct);
        var modules = await db.Set<OrganisationModule>().IgnoreQueryFilters().Where(m => m.OrganisationId == id).OrderBy(m => m.SortOrder).ToListAsync(ct);
        var admins = await db.Set<User>().Where(u => u.OrganisationId == id && u.IsOrganisationOwner && !u.IsDeleted)
            .Select(u => new { u.Id, u.Username, u.Email, u.FullName, u.LastLoginAt, u.IsActive }).ToListAsync(ct);
        var usage = await UsageAsync(id, ct);
        var current = sub.FirstOrDefault(s => s.IsCurrent);
        return new
        {
            Organisation = new
            {
                org.Id, org.Name, org.Code, org.BusinessTypeId, BusinessType = org.BusinessType?.Name, org.InventoryLevelId, InventoryLevel = org.InventoryLevel?.Name,
                org.ModuleTemplateId, org.CustomBusinessCategory, org.Gstin, org.Pan, org.Cin, org.Email, org.Mobile, org.ContactPerson, org.Website, org.Address,
                org.Country, org.State, org.City, org.PinCode, org.Currency, org.TimeZone, org.FinancialYearStartMonth, org.Status, org.SuspensionReason,
                org.LogoUrl, org.FaviconUrl, org.PrimaryColor, org.SecondaryColor, org.SidebarColor, org.HeaderColor, org.ButtonColor, org.DefaultTheme,
                org.AllowCustomBranding, org.LoginBannerText, org.CreatedAt
            },
            Subscription = current?.Plan is null ? null : SubscriptionService.Evaluate(current, current.Plan, org.Settings?.ReadOnlyOnExpiry ?? true, DateTime.UtcNow),
            SubscriptionHistory = sub.Select(s => new { s.Id, Plan = s.Plan?.Name, s.StartDate, s.EndDate, s.Status, s.IsCurrent, s.LicenceKeyId, s.Notes }),
            Modules = modules.Select(m => new { m.ModuleCode, m.IsEnabled, m.CustomLabel, m.SortOrder, m.AllowedActions, Name = ModuleCatalog.ByCode.GetValueOrDefault(m.ModuleCode)?.Name, Group = ModuleCatalog.ByCode.GetValueOrDefault(m.ModuleCode)?.Group }),
            Admins = admins,
            Usage = usage
        };
    }

    public async Task<object> UsageAsync(Guid orgId, CancellationToken ct = default)
    {
        using var _ = tenant.BeginOrganisationScope(orgId);
        var users = await db.Set<User>().CountAsync(u => u.OrganisationId == orgId && !u.IsDeleted, ct);
        var products = await db.Set<Product>().CountAsync(ct);
        var warehouses = await db.Set<Warehouse>().CountAsync(ct);
        var branches = await db.Set<Branch>().CountAsync(ct);
        var storage = await db.Set<Attachment>().SumAsync(a => (long?)a.SizeBytes, ct) ?? 0;
        var transactions = await db.Set<StockTransaction>().CountAsync(ct);
        return new { users, products, warehouses, branches, storageMb = Math.Round(storage / 1024d / 1024d, 2), transactions };
    }

    public async Task UpdateAsync(Guid id, JsonElement body, CancellationToken ct = default)
    {
        var org = await db.Set<Organisation>().FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted, ct) ?? throw AppException.NotFound("Organisation");
        EntityPatcher.Apply(org, body, new[] { "Code", "Status", "IsDeleted", "DeletedAt", "SuspensionReason", "Settings", "BusinessType", "InventoryLevel" });
        if (string.IsNullOrWhiteSpace(org.Name)) throw AppException.Validation("name", "Name is required.");
        await db.SaveChangesAsync(ct);
        permissions.InvalidateOrganisation(id);
    }

    public async Task SetStatusAsync(Guid id, OrganisationStatus status, string? reason, CancellationToken ct = default)
    {
        var org = await db.Set<Organisation>().FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted, ct) ?? throw AppException.NotFound("Organisation");
        org.Status = status;
        org.SuspensionReason = status == OrganisationStatus.Suspended ? reason : null;
        if (status != OrganisationStatus.Active)
            foreach (var t in await db.Set<RefreshToken>().Where(t => t.RevokedAt == null && db.Set<User>().Any(u => u.Id == t.UserId && u.OrganisationId == id)).ToListAsync(ct))
                t.RevokedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        permissions.InvalidateOrganisation(id);
    }

    /// <summary>Safeguarded delete: organisation must be deactivated first and the code must be confirmed. Data is retained (soft delete).</summary>
    public async Task DeleteAsync(Guid id, string confirmCode, CancellationToken ct = default)
    {
        var org = await db.Set<Organisation>().FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted, ct) ?? throw AppException.NotFound("Organisation");
        if (org.Status == OrganisationStatus.Active) throw AppException.Validation("status", "Deactivate or suspend the organisation before deleting it.");
        if (!string.Equals(confirmCode?.Trim(), org.Code, StringComparison.OrdinalIgnoreCase)) throw AppException.Validation("confirmCode", "Type the organisation code to confirm deletion.");
        org.IsDeleted = true;
        org.DeletedAt = DateTime.UtcNow;
        foreach (var u in await db.Set<User>().Where(u => u.OrganisationId == id).ToListAsync(ct)) u.IsActive = false;
        await db.SaveChangesAsync(ct);
        permissions.InvalidateOrganisation(id);
    }

    public async Task<string> ResetAdminPasswordAsync(Guid orgId, string? newPassword, CancellationToken ct = default)
    {
        var admin = await db.Set<User>().Where(u => u.OrganisationId == orgId && u.IsOrganisationOwner && !u.IsDeleted).OrderBy(u => u.CreatedAt).FirstOrDefaultAsync(ct)
            ?? throw AppException.NotFound("Organisation administrator");
        var password = string.IsNullOrWhiteSpace(newPassword) ? GenerateTemporaryPassword() : newPassword;
        PasswordPolicy.Validate(password);
        using (tenant.BeginPlatformScope()) await auth.SetPasswordAsync(admin, password, revokeSessions: true, ct);
        admin.MustChangePassword = true;
        await db.SaveChangesAsync(ct);
        return password;
    }

    public static string GenerateTemporaryPassword()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
        var bytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(10);
        return new string(bytes.Select(b => chars[b % chars.Length]).ToArray()) + "@9a";
    }

    public async Task ChangePlanAsync(Guid orgId, Guid planId, DateTime? start, DateTime? end, string? notes, CancellationToken ct = default)
    {
        var plan = await db.Set<SubscriptionPlan>().FirstOrDefaultAsync(p => p.Id == planId, ct) ?? throw AppException.NotFound("Plan");
        using var _ = tenant.BeginOrganisationScope(orgId);
        foreach (var s in await db.Set<OrganisationSubscription>().Where(s => s.IsCurrent).ToListAsync(ct)) s.IsCurrent = false;
        var sub = BuildSubscription(orgId, plan, start ?? DateTime.UtcNow, end);
        sub.Notes = notes;
        db.Set<OrganisationSubscription>().Add(sub);
        await db.SaveChangesAsync(ct);
        await LicenceSeatService.TrimAsync(db, orgId, JsonSerializer.Deserialize<Dictionary<string, int>>(plan.ProductSeatsJson) ?? new(), ct);
        permissions.InvalidateOrganisation(orgId);
    }

    public async Task ExtendAsync(Guid orgId, int days, CancellationToken ct = default)
    {
        if (days is < 1 or > 3650) throw AppException.Validation("days", "Days must be between 1 and 3650.");
        using var _ = tenant.BeginOrganisationScope(orgId);
        var sub = await db.Set<OrganisationSubscription>().FirstOrDefaultAsync(s => s.IsCurrent, ct) ?? throw AppException.NotFound("Current subscription");
        if (sub.EndDate is null) throw AppException.Validation("days", "This subscription never expires.");
        var baseDate = sub.EndDate.Value < DateTime.UtcNow ? DateTime.UtcNow : sub.EndDate.Value;
        sub.EndDate = baseDate.AddDays(days);
        sub.Status = SubscriptionStatus.Active;
        await db.SaveChangesAsync(ct);
        permissions.InvalidateOrganisation(orgId);
    }

    public async Task ConfigureModulesAsync(Guid orgId, List<OrganisationModuleInput> modules, CancellationToken ct = default)
    {
        using var _ = tenant.BeginOrganisationScope(orgId);
        var existing = await db.Set<OrganisationModule>().ToListAsync(ct);
        foreach (var m in modules)
        {
            if (!ModuleCatalog.ByCode.TryGetValue(m.ModuleCode, out var info) || info.Platform) continue;
            var row = existing.FirstOrDefault(e => e.ModuleCode == m.ModuleCode);
            if (row is null) { row = new OrganisationModule { OrganisationId = orgId, ModuleCode = m.ModuleCode }; db.Set<OrganisationModule>().Add(row); }
            row.IsEnabled = m.IsEnabled || info.Core;
            row.CustomLabel = string.IsNullOrWhiteSpace(m.CustomLabel) ? null : m.CustomLabel;
            row.SortOrder = m.SortOrder;
            row.AllowedActions = m.AllowedActions == PermissionAction.None ? info.Actions : m.AllowedActions & info.Actions;
        }
        db.Set<OrganisationConfigurationSnapshot>().Add(new OrganisationConfigurationSnapshot
        {
            OrganisationId = orgId, Reason = "Module configuration changed",
            SnapshotJson = JsonSerializer.Serialize(modules)
        });
        await db.SaveChangesAsync(ct);
        // Make sure admin role has rights for newly enabled modules
        var adminRole = await db.Set<Role>().Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Code == DefaultRoleCatalog.AdminCode, ct);
        if (adminRole is not null)
        {
            foreach (var m in modules.Where(m => m.IsEnabled && ModuleCatalog.ByCode.ContainsKey(m.ModuleCode)))
                if (adminRole.Permissions.All(p => p.ModuleCode != m.ModuleCode))
                    adminRole.Permissions.Add(new RolePermission { OrganisationId = orgId, RoleId = adminRole.Id, ModuleCode = m.ModuleCode, Actions = ModuleCatalog.ByCode[m.ModuleCode].Actions });
            await db.SaveChangesAsync(ct);
        }
        permissions.InvalidateOrganisation(orgId);
    }

    /// <summary>Changes business type / inventory level and optionally re-applies the matching template (adds modules, never deletes data).</summary>
    public async Task ChangeConfigurationAsync(Guid orgId, Guid businessTypeId, Guid inventoryLevelId, bool applyTemplate, CancellationToken ct = default)
    {
        var org = await db.Set<Organisation>().FirstOrDefaultAsync(o => o.Id == orgId, ct) ?? throw AppException.NotFound("Organisation");
        var bt = await db.Set<BusinessType>().FirstOrDefaultAsync(b => b.Id == businessTypeId, ct) ?? throw AppException.Validation("businessTypeId", "Invalid business type");
        var lv = await db.Set<InventoryLevel>().FirstOrDefaultAsync(l => l.Id == inventoryLevelId, ct) ?? throw AppException.Validation("inventoryLevelId", "Invalid level");
        org.BusinessTypeId = bt.Id; org.InventoryLevelId = lv.Id;
        await db.SaveChangesAsync(ct);
        if (!applyTemplate) { permissions.InvalidateOrganisation(orgId); return; }
        var template = await db.Set<ModuleTemplate>().Include(t => t.Items).Where(t => t.BusinessTypeId == bt.Id && t.InventoryLevelId == lv.Id && t.IsActive)
            .OrderByDescending(t => t.IsDefault).FirstOrDefaultAsync(ct);
        var codes = template?.Items.Select(i => i.ModuleCode).ToList() ?? TemplateCatalog.ModulesFor(bt.Code, lv.Rank);
        org.ModuleTemplateId = template?.Id;
        await db.SaveChangesAsync(ct);
        await ConfigureModulesAsync(orgId, codes.Select((c, i) => new OrganisationModuleInput(c, true, null, i, ModuleCatalog.ByCode[c].Actions)).ToList(), ct);
    }

    public async Task<object> UsersAsync(Guid orgId, CancellationToken ct = default) =>
        await db.Set<User>().Where(u => u.OrganisationId == orgId && !u.IsDeleted).OrderBy(u => u.FullName)
            .Select(u => new { u.Id, u.Username, u.Email, u.FullName, u.Mobile, u.IsActive, u.IsOrganisationOwner, u.LastLoginAt, u.CreatedAt }).ToListAsync(ct);

    public async Task<object> LoginHistoryAsync(Guid orgId, int take, CancellationToken ct = default) =>
        await db.Set<LoginHistory>().Where(l => l.OrganisationId == orgId).OrderByDescending(l => l.CreatedAt).Take(Math.Clamp(take, 1, 500)).ToListAsync(ct);

    public async Task<object> ActivityAsync(Guid orgId, int take, CancellationToken ct = default) =>
        await db.Set<AuditLog>().Where(l => l.OrganisationId == orgId).OrderByDescending(l => l.CreatedAt).Take(Math.Clamp(take, 1, 500)).ToListAsync(ct);
}
