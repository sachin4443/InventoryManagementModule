using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Modules;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

public record MenuItemDto(string Code, string Label, string Group, string Route, string Icon, int Order, PermissionAction Actions);

public class MenuService(IAppDbContext db, PermissionService permissions)
{
    /// <summary>Dynamic navigation: organisation modules ∩ plan ∩ user's View permission, using custom labels and order.</summary>
    public async Task<object> GetAsync(CancellationToken ct = default)
    {
        var access = await permissions.CurrentAsync(ct);
        if (access.UserType != UserType.OrganisationUser)
            return new
            {
                items = ModuleCatalog.All.Where(m => m.Platform && access.Has(m.Code, PermissionAction.View))
                    .Select(m => new MenuItemDto(m.Code, m.Name, m.Group, m.Route, m.Icon, m.Order, access.Permissions[m.Code].Actions)),
                permissions = access.Permissions.ToDictionary(p => p.Key, p => p.Value.Actions),
                subscription = (object?)null
            };
        var orgModules = await db.Set<OrganisationModule>().AsNoTracking().ToDictionaryAsync(m => m.ModuleCode, ct);
        var items = ModuleCatalog.OrganisationModules
            .Where(m => access.Has(m.Code, PermissionAction.View) || (m.Code == "pos" && access.Has("pos", PermissionAction.Add)))
            .Select(m =>
            {
                var om = orgModules.GetValueOrDefault(m.Code);
                return new MenuItemDto(m.Code, om?.CustomLabel ?? m.Name, m.Group, m.Route, m.Icon, om is null ? m.Order : m.Order * 1000 + om.SortOrder, access.Permissions[m.Code].Actions);
            }).OrderBy(m => ModuleCatalog.ByCode[m.Code].Order).ToList();
        return new
        {
            items,
            permissions = access.Permissions.ToDictionary(p => p.Key, p => p.Value.Actions),
            subscription = access.Subscription,
            isAdmin = access.IsOrganisationAdmin
        };
    }
}

public class EmployeeService(IAppDbContext db, PermissionService permissions, AuthService auth, NumberingService numbering, ICurrentUser current, ReferenceValidator refs)
{
    public class EmployeeInput
    {
        public string? EmployeeCode { get; set; }
        public string FullName { get; set; } = "";
        public string? Email { get; set; }
        public string? Mobile { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? DesignationId { get; set; }
        public Guid? BranchId { get; set; }
        public Guid? ReportingManagerId { get; set; }
        public DateTime? JoiningDate { get; set; }
        public string? Address { get; set; }
        public string? PhotoUrl { get; set; }
        public bool IsActive { get; set; } = true;
        public bool CreateLogin { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public List<Guid> RoleIds { get; set; } = new();
        public List<Guid> WarehouseIds { get; set; } = new();
    }

    public async Task<object> ListAsync(ListQuery q, CancellationToken ct)
    {
        await permissions.DemandAsync("employees", PermissionAction.View, ct);
        var query = db.Set<EmployeeProfile>().AsNoTracking().Include(e => e.Department).Include(e => e.Designation).Include(e => e.Branch).Include(e => e.User)
            .SearchIn(q.Search, "FullName", "EmployeeCode", "Email", "Mobile").ApplyFilters(q.Filters).SortBy(q.Sort, q.Desc, "FullName");
        var page = await query.ToPagedAsync(q, ct);
        var userIds = page.Items.Where(e => e.UserId != null).Select(e => e.UserId!.Value).ToList();
        var roles = await db.Set<UserRole>().Include(r => r.Role).Where(r => userIds.Contains(r.UserId)).ToListAsync(ct);
        return new PagedResult<object>
        {
            Total = page.Total, Page = page.Page, PageSize = page.PageSize,
            Items = page.Items.Select(e => (object)new
            {
                e.Id, e.EmployeeCode, e.FullName, e.Email, e.Mobile, e.DepartmentId, Department = e.Department?.Name, e.DesignationId, Designation = e.Designation?.Name,
                e.BranchId, Branch = e.Branch?.Name, e.ReportingManagerId, e.JoiningDate, e.PhotoUrl, e.IsActive, e.UserId, Username = e.User?.Username,
                HasLogin = e.UserId != null, LoginActive = e.User?.IsActive, LastLoginAt = e.User?.LastLoginAt, IsOwner = e.User?.IsOrganisationOwner ?? false,
                Roles = roles.Where(r => r.UserId == e.UserId).Select(r => new { r.RoleId, r.Role!.Name })
            }).ToList()
        };
    }

    public async Task<object> GetAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("employees", PermissionAction.View, ct);
        var e = await db.Set<EmployeeProfile>().AsNoTracking().Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Employee");
        var roleIds = e.UserId is null ? new List<Guid>() : await db.Set<UserRole>().Where(r => r.UserId == e.UserId).Select(r => r.RoleId).ToListAsync(ct);
        var whIds = e.UserId is null ? new List<Guid>() : await db.Set<UserWarehouse>().Where(r => r.UserId == e.UserId).Select(r => r.WarehouseId).ToListAsync(ct);
        var overrides = e.UserId is null ? new List<UserPermission>() : await db.Set<UserPermission>().Where(p => p.UserId == e.UserId).ToListAsync(ct);
        return new
        {
            e.Id, e.EmployeeCode, e.FullName, e.Email, e.Mobile, e.DepartmentId, e.DesignationId, e.BranchId, e.ReportingManagerId, e.JoiningDate, e.Address, e.PhotoUrl, e.IsActive,
            e.UserId, Username = e.User?.Username, HasLogin = e.UserId != null, IsOwner = e.User?.IsOrganisationOwner ?? false, RoleIds = roleIds, WarehouseIds = whIds,
            PermissionOverrides = overrides.Select(o => new { o.ModuleCode, o.Allow, o.Deny, o.DataScope })
        };
    }

    public async Task<object> SaveAsync(Guid? id, EmployeeInput input, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("employees", id is null ? PermissionAction.Add : PermissionAction.Edit, ct);
        if (string.IsNullOrWhiteSpace(input.FullName)) throw AppException.Validation("fullName", "Name is required.");
        var e = id is null ? new EmployeeProfile() : await db.Set<EmployeeProfile>().Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Employee");
        e.FullName = input.FullName.Trim(); e.Email = input.Email?.Trim(); e.Mobile = input.Mobile; e.DepartmentId = input.DepartmentId; e.DesignationId = input.DesignationId;
        e.BranchId = input.BranchId; e.ReportingManagerId = input.ReportingManagerId == e.Id ? null : input.ReportingManagerId; e.JoiningDate = input.JoiningDate;
        e.Address = input.Address; e.PhotoUrl = input.PhotoUrl ?? e.PhotoUrl; e.IsActive = input.IsActive;
        e.EmployeeCode = string.IsNullOrWhiteSpace(input.EmployeeCode) ? (string.IsNullOrEmpty(e.EmployeeCode) ? await numbering.NextAsync("EmployeeProfile", false, ct) : e.EmployeeCode) : input.EmployeeCode.Trim().ToUpperInvariant();
        await refs.ValidateAsync(e, ct);
        if (await db.Set<EmployeeProfile>().AnyAsync(x => x.EmployeeCode == e.EmployeeCode && x.Id != e.Id, ct)) throw AppException.Validation("employeeCode", "Employee code already exists.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (id is null) db.Set<EmployeeProfile>().Add(e);
        User? user = e.UserId is null ? null : await db.Set<User>().FirstOrDefaultAsync(u => u.Id == e.UserId && u.OrganisationId == current.OrganisationId, ct);
        if (input.CreateLogin && user is null)
        {
            if (string.IsNullOrWhiteSpace(input.Email)) throw AppException.Validation("email", "Email is required to create a login.");
            var limit = access.Subscription?.MaxUsers ?? 0;
            var count = await db.Set<User>().CountAsync(u => u.OrganisationId == current.OrganisationId && !u.IsDeleted, ct);
            if (limit > 0 && count >= limit) throw new AppException($"Your subscription allows {limit} users. Upgrade to add more.", 402, "PLAN_LIMIT_REACHED");
            await auth.EnsureUniqueIdentityAsync(input.Username ?? input.Email, input.Email, null, ct);
            PasswordPolicy.Validate(input.Password);
            user = new User
            {
                OrganisationId = current.OrganisationId, UserType = UserType.OrganisationUser, Username = input.Username ?? input.Email, Email = input.Email,
                FullName = e.FullName, Mobile = e.Mobile, BranchId = e.BranchId, DepartmentId = e.DepartmentId, IsActive = true, MustChangePassword = true
            };
            AuthService.NormalizeIdentity(user);
            user.PasswordHash = auth.HashPassword(user, input.Password!);
            db.Set<User>().Add(user);
            e.UserId = user.Id;
        }
        else if (user is not null)
        {
            user.FullName = e.FullName; user.Mobile = e.Mobile; user.BranchId = e.BranchId; user.DepartmentId = e.DepartmentId;
            if (!string.IsNullOrWhiteSpace(input.Email) && !input.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase))
            {
                await auth.EnsureUniqueIdentityAsync(user.Username, input.Email, user.Id, ct);
                user.Email = input.Email; AuthService.NormalizeIdentity(user);
            }
            if (!user.IsOrganisationOwner) user.IsActive = input.IsActive;
            if (!string.IsNullOrWhiteSpace(input.Password)) { PasswordPolicy.Validate(input.Password); user.PasswordHash = auth.HashPassword(user, input.Password); user.MustChangePassword = true; }
        }
        await db.SaveChangesAsync(ct);
        if (user is not null)
        {
            var validRoles = await db.Set<Role>().Where(r => input.RoleIds.Contains(r.Id)).Select(r => r.Id).ToListAsync(ct);
            var existing = await db.Set<UserRole>().Where(r => r.UserId == user.Id).ToListAsync(ct);
            if (!user.IsOrganisationOwner || validRoles.Count > 0)
            {
                db.Set<UserRole>().RemoveRange(existing.Where(r => !validRoles.Contains(r.RoleId)));
                foreach (var rid in validRoles.Where(r => existing.All(x => x.RoleId != r))) db.Set<UserRole>().Add(new UserRole { UserId = user.Id, RoleId = rid });
            }
            var validWh = await db.Set<Warehouse>().Where(w => input.WarehouseIds.Contains(w.Id)).Select(w => w.Id).ToListAsync(ct);
            var existingWh = await db.Set<UserWarehouse>().Where(r => r.UserId == user.Id).ToListAsync(ct);
            db.Set<UserWarehouse>().RemoveRange(existingWh.Where(r => !validWh.Contains(r.WarehouseId)));
            foreach (var wid in validWh.Where(w => existingWh.All(x => x.WarehouseId != w))) db.Set<UserWarehouse>().Add(new UserWarehouse { UserId = user.Id, WarehouseId = wid });
            await db.SaveChangesAsync(ct);
            permissions.InvalidateUser(user.Id);
            permissions.InvalidateOrganisation(current.OrganisationId!.Value);
        }
        await tx.CommitAsync(ct);
        return new { e.Id, e.EmployeeCode, e.UserId };
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("employees", PermissionAction.Delete, ct);
        var e = await db.Set<EmployeeProfile>().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Employee");
        if (e.UserId is { } uid)
        {
            var u = await db.Set<User>().FirstAsync(x => x.Id == uid, ct);
            if (u.IsOrganisationOwner) throw AppException.Validation("employee", "The organisation owner cannot be deactivated.");
            if (u.Id == current.UserId) throw AppException.Validation("employee", "You cannot deactivate yourself.");
            u.IsActive = false;
            foreach (var t in await db.Set<RefreshToken>().Where(t => t.UserId == uid && t.RevokedAt == null).ToListAsync(ct)) t.RevokedAt = DateTime.UtcNow;
            permissions.InvalidateUser(uid);
        }
        e.IsActive = false;
        await db.SaveChangesAsync(ct);
    }

    public record PermissionOverride(string ModuleCode, PermissionAction Allow, PermissionAction Deny, DataScope? DataScope);

    public async Task SetUserPermissionsAsync(Guid employeeId, List<PermissionOverride> overrides, CancellationToken ct)
    {
        await permissions.DemandAsync("roles", PermissionAction.Edit, ct);
        var e = await db.Set<EmployeeProfile>().FirstOrDefaultAsync(x => x.Id == employeeId, ct) ?? throw AppException.NotFound("Employee");
        if (e.UserId is not { } uid) throw AppException.Validation("employee", "Employee has no login.");
        db.Set<UserPermission>().RemoveRange(await db.Set<UserPermission>().Where(p => p.UserId == uid).ToListAsync(ct));
        foreach (var o in overrides.Where(o => ModuleCatalog.ByCode.ContainsKey(o.ModuleCode) && (o.Allow != 0 || o.Deny != 0 || o.DataScope != null)))
            db.Set<UserPermission>().Add(new UserPermission { UserId = uid, ModuleCode = o.ModuleCode, Allow = o.Allow, Deny = o.Deny, DataScope = o.DataScope });
        await db.SaveChangesAsync(ct);
        permissions.InvalidateOrganisation(current.OrganisationId!.Value);
    }

    public async Task<string> ResetPasswordAsync(Guid employeeId, CancellationToken ct)
    {
        await permissions.DemandAsync("employees", PermissionAction.Edit, ct);
        var e = await db.Set<EmployeeProfile>().FirstOrDefaultAsync(x => x.Id == employeeId, ct) ?? throw AppException.NotFound("Employee");
        var user = await db.Set<User>().FirstOrDefaultAsync(u => u.Id == e.UserId && u.OrganisationId == current.OrganisationId, ct) ?? throw AppException.Validation("employee", "Employee has no login.");
        var pwd = OrganisationService.GenerateTemporaryPassword();
        await auth.SetPasswordAsync(user, pwd, true, ct);
        user.MustChangePassword = true;
        await db.SaveChangesAsync(ct);
        return pwd;
    }
}

public class RoleService(IAppDbContext db, PermissionService permissions, ICurrentUser current)
{
    public record RoleInput(string Name, string? Code, string? Description, int HierarchyLevel, List<RolePermissionInput> Permissions);
    public record RolePermissionInput(string ModuleCode, PermissionAction Actions, DataScope DataScope);

    public async Task<object> ListAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("roles", PermissionAction.View, ct);
        var roles = await db.Set<Role>().AsNoTracking().Include(r => r.Permissions).OrderBy(r => r.HierarchyLevel).ThenBy(r => r.Name).ToListAsync(ct);
        var counts = await db.Set<UserRole>().GroupBy(r => r.RoleId).Select(g => new { g.Key, c = g.Count() }).ToListAsync(ct);
        return roles.Select(r => new { r.Id, r.Name, r.Code, r.Description, r.IsSystem, r.HierarchyLevel, Users = counts.FirstOrDefault(c => c.Key == r.Id)?.c ?? 0, r.Permissions });
    }

    /// <summary>Module tree for the visual role-rights screen (only modules enabled for the organisation).</summary>
    public async Task<object> ModuleTreeAsync(CancellationToken ct)
    {
        var access = await permissions.DemandAsync("roles", PermissionAction.View, ct);
        return ModuleCatalog.OrganisationModules.Where(m => access.EnabledModules.Contains(m.Code)).GroupBy(m => m.Group)
            .Select(g => new { group = g.Key, modules = g.OrderBy(m => m.Order).Select(m => new { m.Code, m.Name, supportedActions = m.Actions }) });
    }

    public async Task<Role> SaveAsync(Guid? id, RoleInput input, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("roles", id is null ? PermissionAction.Add : PermissionAction.Edit, ct);
        if (string.IsNullOrWhiteSpace(input.Name)) throw AppException.Validation("name", "Role name is required.");
        var role = id is null ? new Role() : await db.Set<Role>().Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw AppException.NotFound("Role");
        if (role.Code == DefaultRoleCatalog.AdminCode && id is not null) throw AppException.Validation("role", "The Organisation Admin role always has full access and cannot be edited.");
        role.Name = input.Name.Trim();
        role.Code = id is null ? (string.IsNullOrWhiteSpace(input.Code) ? System.Text.RegularExpressions.Regex.Replace(role.Name.ToUpperInvariant(), "[^A-Z0-9]+", "_").Trim('_') : input.Code.Trim().ToUpperInvariant()) : role.Code;
        role.Description = input.Description; role.HierarchyLevel = input.HierarchyLevel <= 0 ? 50 : input.HierarchyLevel;
        if (await db.Set<Role>().AnyAsync(r => r.Code == role.Code && r.Id != role.Id, ct)) throw AppException.Validation("code", "A role with this code already exists.");
        db.Set<RolePermission>().RemoveRange(role.Permissions);
        role.Permissions = input.Permissions
            .Where(p => ModuleCatalog.ByCode.TryGetValue(p.ModuleCode, out var m) && !m.Platform && access.EnabledModules.Contains(p.ModuleCode) && p.Actions != PermissionAction.None)
            .GroupBy(p => p.ModuleCode)
            .Select(g => new RolePermission { RoleId = role.Id, ModuleCode = g.Key, Actions = g.Aggregate(PermissionAction.None, (a, p) => a | p.Actions) & ModuleCatalog.ByCode[g.Key].Actions, DataScope = g.First().DataScope == 0 ? DataScope.All : g.First().DataScope })
            .ToList();
        if (id is null) db.Set<Role>().Add(role);
        await db.SaveChangesAsync(ct);
        permissions.InvalidateOrganisation(current.OrganisationId!.Value);
        return role;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("roles", PermissionAction.Delete, ct);
        var role = await db.Set<Role>().FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw AppException.NotFound("Role");
        if (role.Code == DefaultRoleCatalog.AdminCode) throw AppException.Validation("role", "The Organisation Admin role cannot be deleted.");
        if (await db.Set<UserRole>().AnyAsync(r => r.RoleId == id, ct)) throw AppException.Validation("role", "Role is assigned to users. Unassign it first.");
        db.Set<Role>().Remove(role);
        await db.SaveChangesAsync(ct);
        permissions.InvalidateOrganisation(current.OrganisationId!.Value);
    }
}

public class OrganisationSettingsService(IAppDbContext db, PermissionService permissions, ICurrentUser current, ISecretProtector protector, IEmailSender email, ISmsSender sms)
{
    private Guid OrgId => current.OrganisationId ?? throw AppException.Forbidden();

    /// <summary>Public branding for the login page (by organisation code).</summary>
    public async Task<object?> PublicBrandingAsync(string code, CancellationToken ct) =>
        await db.Set<Organisation>().AsNoTracking().Where(o => o.Code == code.ToUpper() && !o.IsDeleted)
            .Select(o => new { o.Name, o.Code, o.LogoUrl, o.FaviconUrl, o.PrimaryColor, o.SecondaryColor, o.LoginBannerText, o.DefaultTheme }).FirstOrDefaultAsync(ct);

    public async Task<object> GetGeneralAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("org-settings", PermissionAction.View, ct);
        var org = await db.Set<Organisation>().AsNoTracking().Include(o => o.BusinessType).Include(o => o.InventoryLevel).FirstAsync(o => o.Id == OrgId, ct);
        var s = await db.Set<OrganisationSettings>().AsNoTracking().FirstAsync(ct);
        return new
        {
            org.Name, org.Code, org.Gstin, org.Pan, org.Cin, org.Email, org.Mobile, org.ContactPerson, org.Website, org.Address, org.Country, org.State, org.City, org.PinCode,
            org.Currency, org.TimeZone, org.FinancialYearStartMonth, BusinessType = org.BusinessType?.Name, InventoryLevel = org.InventoryLevel?.Name,
            s.DateFormat, s.NumberFormat, s.AllowNegativeStock, s.ValuationMethod, s.ReadOnlyOnExpiry, s.ExpiryAlertDays, s.AutoPostGrn
        };
    }

    public async Task UpdateGeneralAsync(JsonElement body, CancellationToken ct)
    {
        await permissions.DemandAsync("org-settings", PermissionAction.Edit, ct);
        var org = await db.Set<Organisation>().FirstAsync(o => o.Id == OrgId, ct);
        var allowedOrg = new[] { "Name", "Gstin", "Pan", "Cin", "Email", "Mobile", "ContactPerson", "Website", "Address", "Country", "State", "City", "PinCode", "Currency", "TimeZone", "FinancialYearStartMonth" };
        EntityPatcher.Apply(org, body, EntityPatcher.WritableScalars(typeof(Organisation)).Select(p => p.Name).Except(allowedOrg));
        var s = await db.Set<OrganisationSettings>().FirstAsync(ct);
        var allowedSettings = new[] { "DateFormat", "NumberFormat", "AllowNegativeStock", "ValuationMethod", "ExpiryAlertDays", "AutoPostGrn" };
        EntityPatcher.Apply(s, body, EntityPatcher.WritableScalars(typeof(OrganisationSettings)).Select(p => p.Name).Except(allowedSettings));
        if (string.IsNullOrWhiteSpace(org.Name)) throw AppException.Validation("name", "Organisation name is required.");
        if (org.FinancialYearStartMonth is < 1 or > 12) throw AppException.Validation("financialYearStartMonth", "Invalid month.");
        await db.SaveChangesAsync(ct);
    }

    public async Task<object> GetBrandingAsync(CancellationToken ct)
    {
        await permissions.CurrentAsync(ct);
        var org = await db.Set<Organisation>().AsNoTracking().FirstAsync(o => o.Id == OrgId, ct);
        var s = await db.Set<OrganisationSettings>().AsNoTracking().FirstOrDefaultAsync(ct);
        return new { org.Name, org.Code, org.LogoUrl, org.FaviconUrl, org.PrimaryColor, org.SecondaryColor, org.SidebarColor, org.HeaderColor, org.ButtonColor, org.DefaultTheme, org.LoginBannerText, org.AllowCustomBranding,
            org.Currency, org.TimeZone, DateFormat = s?.DateFormat ?? "dd-MM-yyyy", BusinessTypeId = org.BusinessTypeId };
    }

    public async Task UpdateBrandingAsync(JsonElement body, CancellationToken ct)
    {
        await permissions.DemandAsync("branding", PermissionAction.Edit, ct);
        var org = await db.Set<Organisation>().FirstAsync(o => o.Id == OrgId, ct);
        if (!org.AllowCustomBranding) throw AppException.Forbidden("Branding is managed by the platform administrator for your organisation.");
        ApplyBranding(org, body);
        await db.SaveChangesAsync(ct);
    }

    public static void ApplyBranding(Organisation org, JsonElement body)
    {
        var allowed = new[] { "LogoUrl", "FaviconUrl", "PrimaryColor", "SecondaryColor", "SidebarColor", "HeaderColor", "ButtonColor", "DefaultTheme", "LoginBannerText" };
        EntityPatcher.Apply(org, body, EntityPatcher.WritableScalars(typeof(Organisation)).Select(p => p.Name).Except(allowed));
        foreach (var c in new[] { org.PrimaryColor, org.SecondaryColor, org.SidebarColor, org.HeaderColor, org.ButtonColor })
            if (!string.IsNullOrEmpty(c) && !System.Text.RegularExpressions.Regex.IsMatch(c, "^#[0-9a-fA-F]{6}$")) throw AppException.Validation("primaryColor", "Colours must be hex values like #2563eb.");
        if (org.DefaultTheme is not ("light" or "dark" or "custom")) throw AppException.Validation("defaultTheme", "Theme must be light, dark or custom.");
    }

    public async Task<object> GetCommunicationAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("communication-settings", PermissionAction.View, ct);
        var s = await db.Set<OrganisationSettings>().AsNoTracking().FirstAsync(ct);
        var templates = await db.Set<NotificationTemplate>().AsNoTracking().ToListAsync(ct);
        // Secrets are never returned – only whether they are configured.
        return new
        {
            s.SmtpHost, s.SmtpPort, s.SmtpUsername, SmtpPasswordConfigured = !string.IsNullOrEmpty(s.SmtpPasswordEncrypted), s.FromEmail, s.FromName, s.SmtpUseSsl,
            s.SmsProvider, s.SmsApiUrl, SmsApiKeyConfigured = !string.IsNullOrEmpty(s.SmsApiKeyEncrypted), s.SmsSenderId, s.WhatsAppEnabled, s.SupportEmail, s.SupportPhone,
            Templates = templates.Select(t => new { t.Id, t.Code, t.Channel, t.Subject, t.Body })
        };
    }

    public async Task UpdateCommunicationAsync(JsonElement body, CancellationToken ct)
    {
        await permissions.DemandAsync("communication-settings", PermissionAction.Edit, ct);
        var s = await db.Set<OrganisationSettings>().FirstAsync(ct);
        var allowed = new[] { "SmtpHost", "SmtpPort", "SmtpUsername", "FromEmail", "FromName", "SmtpUseSsl", "SmsProvider", "SmsApiUrl", "SmsSenderId", "WhatsAppEnabled", "SupportEmail", "SupportPhone" };
        EntityPatcher.Apply(s, body, EntityPatcher.WritableScalars(typeof(OrganisationSettings)).Select(p => p.Name).Except(allowed));
        if (body.TryGetProperty("smtpPassword", out var pw) && pw.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(pw.GetString()))
            s.SmtpPasswordEncrypted = protector.Protect(pw.GetString()!);
        if (body.TryGetProperty("smsApiKey", out var key) && key.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(key.GetString()))
            s.SmsApiKeyEncrypted = protector.Protect(key.GetString()!);
        if (s.SmtpPort is < 1 or > 65535) throw AppException.Validation("smtpPort", "Invalid port.");
        if (body.TryGetProperty("templates", out var templates) && templates.ValueKind == JsonValueKind.Array)
        {
            var existing = await db.Set<NotificationTemplate>().ToListAsync(ct);
            foreach (var t in templates.EnumerateArray())
            {
                var code = t.GetProperty("code").GetString() ?? "";
                var channel = t.TryGetProperty("channel", out var ch) ? ch.GetString() ?? "Email" : "Email";
                var row = existing.FirstOrDefault(e => e.Code == code && e.Channel == channel);
                if (row is null) { row = new NotificationTemplate { Code = code, Channel = channel }; db.Set<NotificationTemplate>().Add(row); }
                row.Subject = t.TryGetProperty("subject", out var sj) ? sj.GetString() ?? "" : "";
                row.Body = t.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "";
            }
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<object> TestEmailAsync(string to, CancellationToken ct)
    {
        await permissions.DemandAsync("communication-settings", PermissionAction.Edit, ct);
        var s = await db.Set<OrganisationSettings>().AsNoTracking().FirstAsync(ct);
        if (string.IsNullOrWhiteSpace(s.SmtpHost) || string.IsNullOrWhiteSpace(s.FromEmail)) throw AppException.Validation("smtpHost", "Configure SMTP host and From email first.");
        try
        {
            await email.SendWithConfigAsync(new SmtpConfig(s.SmtpHost, s.SmtpPort ?? 587, s.SmtpUsername, protector.Unprotect(s.SmtpPasswordEncrypted), s.FromEmail, s.FromName ?? "Inventory", s.SmtpUseSsl),
                new EmailMessage(to, "Test email – Inventory Management", "<p>Your SMTP configuration works.</p>"), ct);
            return new { success = true, message = $"Test email sent to {to}." };
        }
        catch (Exception ex) { return new { success = false, message = "SMTP test failed: " + ex.Message }; }
    }

    public async Task<object> TestSmsAsync(string mobile, CancellationToken ct)
    {
        await permissions.DemandAsync("communication-settings", PermissionAction.Edit, ct);
        var s = await db.Set<OrganisationSettings>().AsNoTracking().FirstAsync(ct);
        if (string.IsNullOrWhiteSpace(s.SmsApiUrl) || string.IsNullOrEmpty(s.SmsApiKeyEncrypted)) throw AppException.Validation("smsApiUrl", "Configure the SMS provider URL and API key first.");
        var (ok, message) = await sms.SendAsync(new SmsConfig(s.SmsProvider ?? "Generic", s.SmsApiUrl, protector.Unprotect(s.SmsApiKeyEncrypted)!, s.SmsSenderId ?? ""), mobile, "Test SMS from Inventory Management", ct);
        return new { success = ok, message };
    }

    // ---- personalisation ----
    public async Task<UserPreference> GetPreferencesAsync(CancellationToken ct)
    {
        var uid = current.UserId ?? throw AppException.Forbidden();
        var p = await db.Set<UserPreference>().FirstOrDefaultAsync(x => x.UserId == uid, ct);
        if (p is null) { p = new UserPreference { UserId = uid }; db.Set<UserPreference>().Add(p); await db.SaveChangesAsync(ct); }
        return p;
    }

    public async Task<UserPreference> UpdatePreferencesAsync(JsonElement body, CancellationToken ct)
    {
        var p = await GetPreferencesAsync(ct);
        EntityPatcher.Apply(p, body, new[] { "UserId" });
        if (p.Theme is not ("light" or "dark")) p.Theme = "light";
        if (p.TableDensity is not ("compact" or "normal" or "comfortable")) p.TableDensity = "normal";
        foreach (var json in new[] { p.DashboardWidgetsJson, p.NotificationPrefsJson })
            try { JsonDocument.Parse(json); } catch { throw AppException.Validation("preferences", "Invalid JSON preferences."); }
        await db.SaveChangesAsync(ct);
        return p;
    }

    public async Task UpdateProfileAsync(string fullName, string? mobile, string? profileImageUrl, CancellationToken ct)
    {
        var user = await db.Set<User>().FirstAsync(u => u.Id == current.UserId, ct);
        if (string.IsNullOrWhiteSpace(fullName)) throw AppException.Validation("fullName", "Name is required.");
        user.FullName = fullName.Trim(); user.Mobile = mobile; user.ProfileImageUrl = profileImageUrl ?? user.ProfileImageUrl;
        await db.SaveChangesAsync(ct);
    }
}

public class TaskService(IAppDbContext db, PermissionService permissions, ICurrentUser current, NotificationService notifications)
{
    public record TaskInput(string Title, string? Description, TaskPriority Priority, TaskState Status, DateTime? DueDate, Guid? DepartmentId, List<Guid> AssigneeIds, List<ChecklistItem>? Checklist);
    public record ChecklistItem(string Text, bool Done);

    public async Task<object> ListAsync(ListQuery q, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("tasks", PermissionAction.View, ct);
        var uid = access.UserId;
        var query = db.Set<TaskItem>().AsNoTracking().Include(t => t.Assignments).ThenInclude(a => a.User).AsQueryable();
        var scope = access.ScopeFor("tasks");
        if (q.Filters.TryGetValue("mine", out var mine) && mine == "true") query = query.Where(t => t.Assignments.Any(a => a.UserId == uid));
        else if (scope == DataScope.Own) query = query.Where(t => t.CreatedBy == uid || t.Assignments.Any(a => a.UserId == uid));
        else if (scope == DataScope.Department) query = query.Where(t => t.CreatedBy == uid || t.Assignments.Any(a => a.UserId == uid) || (access.DepartmentId != null && t.DepartmentId == access.DepartmentId));
        if (q.Filters.TryGetValue("overdue", out var od) && od == "true") query = query.Where(t => t.DueDate < DateTime.UtcNow && t.Status != TaskState.Completed && t.Status != TaskState.Cancelled);
        q.Filters.Remove("mine"); q.Filters.Remove("overdue");
        query = query.SearchIn(q.Search, "Title", "Description").ApplyFilters(q.Filters);
        var page = await query.OrderBy(t => t.Status).ThenBy(t => t.DueDate).ToPagedAsync(q, ct);
        return new PagedResult<object>
        {
            Total = page.Total, Page = page.Page, PageSize = page.PageSize,
            Items = page.Items.Select(t => (object)new
            {
                t.Id, t.Title, t.Description, t.Priority, t.Status, t.DueDate, t.DepartmentId, t.CompletedAt, t.CreatedAt, t.CreatedBy,
                IsOverdue = t.DueDate < DateTime.UtcNow && t.Status is not (TaskState.Completed or TaskState.Cancelled),
                Checklist = JsonSerializer.Deserialize<List<ChecklistItem>>(t.ChecklistJson, EntityPatcher.JsonOptions),
                Assignees = t.Assignments.Select(a => new { a.UserId, a.User!.FullName })
            }).ToList()
        };
    }

    public async Task<object> GetAsync(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("tasks", PermissionAction.View, ct);
        var t = await db.Set<TaskItem>().AsNoTracking().Include(x => x.Assignments).ThenInclude(a => a.User).Include(x => x.Comments).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Task");
        var attachments = await db.Set<Attachment>().AsNoTracking().Where(a => a.EntityType == "Task" && a.EntityId == id).ToListAsync(ct);
        var history = await db.Set<AuditLog>().AsNoTracking().Where(a => a.EntityType == "TaskItem" && a.EntityId == id.ToString()).OrderByDescending(a => a.CreatedAt).ToListAsync(ct);
        return new
        {
            t.Id, t.Title, t.Description, t.Priority, t.Status, t.DueDate, t.DepartmentId, t.CompletedAt, t.CreatedAt, t.CreatedBy,
            Checklist = JsonSerializer.Deserialize<List<ChecklistItem>>(t.ChecklistJson, EntityPatcher.JsonOptions),
            Assignees = t.Assignments.Select(a => new { a.UserId, a.User!.FullName }),
            Comments = t.Comments.OrderBy(c => c.CreatedAt).Select(c => new { c.Id, c.UserName, c.Comment, c.CreatedAt }),
            Attachments = attachments.Select(a => new { a.Id, a.FileName, a.SizeBytes, a.CreatedAt }),
            History = history.Select(h => new { h.Action, h.UserName, h.CreatedAt, h.Changes })
        };
    }

    public async Task<object> SaveAsync(Guid? id, TaskInput input, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("tasks", id is null ? PermissionAction.Add : PermissionAction.Edit, ct);
        if (string.IsNullOrWhiteSpace(input.Title)) throw AppException.Validation("title", "Title is required.");
        if (input.AssigneeIds.Count == 0) throw AppException.Validation("assigneeIds", "Assign the task to at least one person.");
        var validUsers = await db.Set<User>().Where(u => input.AssigneeIds.Contains(u.Id) && u.OrganisationId == access.OrganisationId && u.IsActive).Select(u => u.Id).ToListAsync(ct);
        if (validUsers.Count != input.AssigneeIds.Distinct().Count()) throw AppException.Validation("assigneeIds", "One or more assignees are invalid.");
        var t = id is null ? new TaskItem() : await db.Set<TaskItem>().Include(x => x.Assignments).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Task");
        if (id is not null && !access.IsOrganisationAdmin && t.CreatedBy != access.UserId && t.Assignments.All(a => a.UserId != access.UserId))
            throw AppException.Forbidden("You can only edit tasks you created or are assigned to.");
        var previous = t.Assignments.Select(a => a.UserId).ToList();
        t.Title = input.Title.Trim(); t.Description = input.Description; t.Priority = input.Priority == 0 ? TaskPriority.Medium : input.Priority; t.DueDate = input.DueDate; t.DepartmentId = input.DepartmentId;
        var newStatus = input.Status == 0 ? TaskState.Open : input.Status;
        if (newStatus == TaskState.Completed && t.Status != TaskState.Completed) t.CompletedAt = DateTime.UtcNow;
        if (newStatus != TaskState.Completed) t.CompletedAt = null;
        t.Status = newStatus;
        t.ChecklistJson = JsonSerializer.Serialize(input.Checklist ?? new List<ChecklistItem>());
        db.Set<TaskAssignment>().RemoveRange(t.Assignments.Where(a => !validUsers.Contains(a.UserId)));
        foreach (var uid in validUsers.Where(u => t.Assignments.All(a => a.UserId != u))) t.Assignments.Add(new TaskAssignment { TaskItemId = t.Id, UserId = uid });
        if (id is null) db.Set<TaskItem>().Add(t);
        await db.SaveChangesAsync(ct);
        var newcomers = validUsers.Except(previous).Where(u => u != access.UserId).ToList();
        await notifications.NotifyAsync(newcomers, NotificationType.Task, "New task assigned", $"{t.Title} (due {t.DueDate:dd-MMM-yyyy})", "/app/tasks?open=" + t.Id, access.OrganisationId, sendEmail: true, ct: ct);
        return new { t.Id };
    }

    public async Task CommentAsync(Guid id, string comment, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("tasks", PermissionAction.View, ct);
        if (string.IsNullOrWhiteSpace(comment)) throw AppException.Validation("comment", "Comment cannot be empty.");
        var t = await db.Set<TaskItem>().Include(x => x.Assignments).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Task");
        db.Set<TaskComment>().Add(new TaskComment { TaskItemId = id, UserId = access.UserId, UserName = current.UserName ?? "", Comment = comment.Trim() });
        await db.SaveChangesAsync(ct);
        var others = t.Assignments.Select(a => a.UserId).Append(t.CreatedBy ?? Guid.Empty).Where(u => u != access.UserId && u != Guid.Empty);
        await notifications.NotifyAsync(others, NotificationType.Task, "New comment on task", $"{current.UserName}: {comment}", "/app/tasks?open=" + id, access.OrganisationId, ct: ct);
    }

    public async Task SetStatusAsync(Guid id, TaskState status, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("tasks", PermissionAction.Edit, ct);
        var t = await db.Set<TaskItem>().Include(x => x.Assignments).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Task");
        if (!access.IsOrganisationAdmin && t.CreatedBy != access.UserId && t.Assignments.All(a => a.UserId != access.UserId)) throw AppException.Forbidden();
        t.Status = status;
        t.CompletedAt = status == TaskState.Completed ? DateTime.UtcNow : null;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("tasks", PermissionAction.Delete, ct);
        var t = await db.Set<TaskItem>().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw AppException.NotFound("Task");
        if (!access.IsOrganisationAdmin && t.CreatedBy != access.UserId) throw AppException.Forbidden("Only the creator can delete a task.");
        db.Set<TaskItem>().Remove(t);
        await db.SaveChangesAsync(ct);
    }

    public async Task<object> AssignableUsersAsync(CancellationToken ct)
    {
        var access = await permissions.CurrentAsync(ct);
        return await db.Set<User>().Where(u => u.OrganisationId == access.OrganisationId && u.IsActive && !u.IsDeleted).OrderBy(u => u.FullName)
            .Select(u => new { u.Id, u.FullName, u.Username, u.DepartmentId }).ToListAsync(ct);
    }
}
