using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Modules;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace InventoryManagement.Application.Services;

public record EffectivePermission(PermissionAction Actions, DataScope Scope);

public record SubscriptionState(
    SubscriptionStatus Status, string PlanName, string PlanCode, bool IsFree, DateTime? EndDate, DateTime? GraceEndsAt,
    int DaysRemaining, bool CanWrite, bool CanRead, int MaxUsers, int MaxBranches, int MaxWarehouses, int MaxProducts, string[] PlanModules, string Message)
{
    /// <summary>Named-user seats per licence product (only limited products are listed).</summary>
    public Dictionary<string, int> Seats { get; init; } = new();
}

public class AccessContext
{
    public Guid UserId { get; init; }
    public Guid? OrganisationId { get; init; }
    public UserType UserType { get; init; }
    public bool IsActive { get; init; }
    public bool IsOrganisationAdmin { get; init; }
    public Guid? BranchId { get; init; }
    public Guid? DepartmentId { get; init; }
    public OrganisationStatus? OrganisationStatus { get; init; }
    public Dictionary<string, EffectivePermission> Permissions { get; init; } = new();
    public HashSet<string> EnabledModules { get; init; } = new();
    public List<Guid> RestrictedWarehouseIds { get; init; } = new();
    public SubscriptionState? Subscription { get; init; }
    public HashSet<string> SeatProducts { get; init; } = new();
    /// <summary>Modules hidden because the user has no seat for the module's licence product.</summary>
    public HashSet<string> UnlicensedModules { get; init; } = new();

    public bool Has(string module, PermissionAction action) =>
        Permissions.TryGetValue(module, out var p) && (p.Actions & action) == action;
    public DataScope ScopeFor(string module) => Permissions.TryGetValue(module, out var p) ? p.Scope : DataScope.Own;
}

public static class PermissionActions
{
    public static bool IsWrite(PermissionAction a) => (a & (PermissionAction.View | PermissionAction.Export | PermissionAction.Print)) != a;
}

/// <summary>Computes subscription state; free / lifetime plans never expire.</summary>
public class SubscriptionService(IAppDbContext db)
{
    public async Task<SubscriptionState> GetStateAsync(Guid organisationId, CancellationToken ct = default)
    {
        var sub = await db.Set<OrganisationSubscription>().IgnoreQueryFilters()
            .Include(s => s.Plan)
            .Where(s => s.OrganisationId == organisationId && s.IsCurrent)
            .OrderByDescending(s => s.StartDate).FirstOrDefaultAsync(ct);
        var settings = await db.Set<OrganisationSettings>().IgnoreQueryFilters().FirstOrDefaultAsync(s => s.OrganisationId == organisationId, ct);
        var readOnly = settings?.ReadOnlyOnExpiry ?? true;
        if (sub?.Plan is null)
            return new SubscriptionState(SubscriptionStatus.Expired, "None", "NONE", false, null, null, 0, false, readOnly, 0, 0, 0, 0, Array.Empty<string>(),
                "No active subscription. Please activate a licence.");
        return Evaluate(sub, sub.Plan, readOnly, DateTime.UtcNow);
    }

    public static SubscriptionState Evaluate(OrganisationSubscription sub, SubscriptionPlan plan, bool readOnlyOnExpiry, DateTime now)
    {
        Dictionary<string, int> seats;
        try { seats = JsonSerializer.Deserialize<Dictionary<string, int>>(string.IsNullOrWhiteSpace(sub.ProductSeatsJson) || sub.ProductSeatsJson == "{}" ? plan.ProductSeatsJson : sub.ProductSeatsJson) ?? new(); }
        catch { seats = new(); }
        return EvaluateCore(sub, plan, readOnlyOnExpiry, now) with { Seats = seats };
    }

    private static SubscriptionState EvaluateCore(OrganisationSubscription sub, SubscriptionPlan plan, bool readOnlyOnExpiry, DateTime now)
    {
        var modules = JsonSerializer.Deserialize<string[]>(plan.EnabledModulesJson) ?? Array.Empty<string>();
        if (sub.Status == SubscriptionStatus.Cancelled)
            return new(SubscriptionStatus.Cancelled, plan.Name, plan.Code, plan.IsFree, sub.EndDate, null, 0, false, readOnlyOnExpiry,
                sub.MaxUsers, sub.MaxBranches, sub.MaxWarehouses, sub.MaxProducts, modules, "Subscription cancelled or licence revoked. Data is preserved; activate a new licence to continue.");
        if (plan.IsFree || plan.IsLifetime || sub.EndDate is null)
            return new(SubscriptionStatus.Active, plan.Name, plan.Code, plan.IsFree, null, null, int.MaxValue, true, true,
                sub.MaxUsers, sub.MaxBranches, sub.MaxWarehouses, sub.MaxProducts, modules, plan.IsFree ? "Free plan – never expires." : "Lifetime licence.");
        var end = sub.EndDate.Value;
        var graceEnd = end.AddDays(sub.GraceDays);
        var days = (int)Math.Ceiling((end - now).TotalDays);
        if (now <= end)
            return new(sub.Status == SubscriptionStatus.Trial ? SubscriptionStatus.Trial : SubscriptionStatus.Active, plan.Name, plan.Code, false, end, graceEnd, days, true, true,
                sub.MaxUsers, sub.MaxBranches, sub.MaxWarehouses, sub.MaxProducts, modules, days <= 7 ? $"Subscription expires in {days} day(s)." : "Active");
        if (now <= graceEnd)
            return new(SubscriptionStatus.Grace, plan.Name, plan.Code, false, end, graceEnd, (int)Math.Ceiling((graceEnd - now).TotalDays), true, true,
                sub.MaxUsers, sub.MaxBranches, sub.MaxWarehouses, sub.MaxProducts, modules, $"Subscription expired on {end:dd-MMM-yyyy}. Grace period ends {graceEnd:dd-MMM-yyyy}.");
        return new(SubscriptionStatus.Expired, plan.Name, plan.Code, false, end, graceEnd, 0, false, readOnlyOnExpiry,
            sub.MaxUsers, sub.MaxBranches, sub.MaxWarehouses, sub.MaxProducts, modules,
            $"Subscription expired on {end:dd-MMM-yyyy}. Business operations are blocked{(readOnlyOnExpiry ? " (read-only access)" : "")}. Your data is preserved – renew or activate a licence.");
    }
}

/// <summary>Central authorisation: module entitlement ∩ role/user permissions ∩ subscription state.</summary>
public class PermissionService(IAppDbContext db, ICurrentUser currentUser, IMemoryCache cache, SubscriptionService subscriptions)
{
    private static readonly HashSet<string> SubscriptionExempt = new() { "subscription", "dashboard" };

    public static string OrgVersionKey(Guid orgId) => $"orgver:{orgId}";

    public void InvalidateOrganisation(Guid organisationId)
    {
        var v = cache.TryGetValue(OrgVersionKey(organisationId), out int ver) ? ver : 0;
        cache.Set(OrgVersionKey(organisationId), v + 1);
    }

    public void InvalidateUser(Guid userId) => cache.Remove($"access:{userId}");

    public async Task<AccessContext> GetAccessAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await cache.GetOrCreateAsync($"user:{userId}", async e =>
        {
            e.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
            return await db.Set<User>().AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        });
        if (user is null) throw new AppException("User not found.", 401, "UNAUTHORIZED");
        var orgVer = user.OrganisationId is { } o && cache.TryGetValue(OrgVersionKey(o), out int v) ? v : 0;
        var key = $"access:{userId}:{orgVer}";
        if (cache.TryGetValue(key, out AccessContext? cached) && cached is not null) return cached;
        var ctx = await BuildAsync(user, ct);
        cache.Set(key, ctx, TimeSpan.FromSeconds(60));
        return ctx;
    }

    private async Task<AccessContext> BuildAsync(User user, CancellationToken ct)
    {
        if (user.UserType != UserType.OrganisationUser || user.OrganisationId is null)
        {
            var perms = ModuleCatalog.All.Where(m => m.Platform)
                .Where(m => user.UserType == UserType.RootAdmin || m.Code is not ("root.users" or "root.settings"))
                .ToDictionary(m => m.Code, m => new EffectivePermission(m.Actions, DataScope.All));
            return new AccessContext { UserId = user.Id, UserType = user.UserType, IsActive = user.IsActive, Permissions = perms, EnabledModules = perms.Keys.ToHashSet() };
        }

        var orgId = user.OrganisationId.Value;
        var org = await db.Set<Organisation>().AsNoTracking().FirstAsync(x => x.Id == orgId, ct);
        var subscription = await subscriptions.GetStateAsync(orgId, ct);
        var orgModules = await db.Set<OrganisationModule>().IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.OrganisationId == orgId && m.IsEnabled).ToListAsync(ct);
        var planModules = subscription.PlanModules.ToHashSet();
        var enabled = orgModules
            .Where(m => planModules.Count == 0 || planModules.Contains(m.ModuleCode) || ModuleCatalog.CoreCodes.Contains(m.ModuleCode))
            .ToDictionary(m => m.ModuleCode, m => m.AllowedActions);
        foreach (var core in ModuleCatalog.CoreCodes) enabled.TryAdd(core, ModuleCatalog.ByCode[core].Actions);

        var roleIds = await db.Set<UserRole>().IgnoreQueryFilters().Where(r => r.UserId == user.Id && r.OrganisationId == orgId).Select(r => r.RoleId).ToListAsync(ct);
        var roles = await db.Set<Role>().IgnoreQueryFilters().AsNoTracking().Include(r => r.Permissions)
            .Where(r => roleIds.Contains(r.Id) && r.OrganisationId == orgId).ToListAsync(ct);
        var isAdmin = user.IsOrganisationOwner || roles.Any(r => r.Code == DefaultRoleCatalog.AdminCode);

        var result = new Dictionary<string, EffectivePermission>();
        if (isAdmin)
        {
            foreach (var (code, allowed) in enabled)
                if (ModuleCatalog.ByCode.TryGetValue(code, out var info))
                    result[code] = new EffectivePermission(info.Actions & allowed, DataScope.All);
        }
        else
        {
            foreach (var rp in roles.SelectMany(r => r.Permissions))
            {
                if (!enabled.TryGetValue(rp.ModuleCode, out var allowed)) continue;
                var actions = rp.Actions & allowed;
                if (result.TryGetValue(rp.ModuleCode, out var existing))
                    result[rp.ModuleCode] = new EffectivePermission(existing.Actions | actions, (DataScope)Math.Max((int)existing.Scope, (int)rp.DataScope));
                else result[rp.ModuleCode] = new EffectivePermission(actions, rp.DataScope);
            }
            var overrides = await db.Set<UserPermission>().IgnoreQueryFilters().AsNoTracking().Where(p => p.UserId == user.Id && p.OrganisationId == orgId).ToListAsync(ct);
            foreach (var o in overrides)
            {
                if (!enabled.TryGetValue(o.ModuleCode, out var allowed)) continue;
                var current = result.TryGetValue(o.ModuleCode, out var e) ? e : new EffectivePermission(PermissionAction.None, DataScope.Own);
                var actions = ((current.Actions | o.Allow) & ~o.Deny) & allowed;
                result[o.ModuleCode] = new EffectivePermission(actions, o.DataScope ?? current.Scope);
            }
            // Everyone can see the dashboard
            result.TryAdd("dashboard", new EffectivePermission(PermissionAction.View, DataScope.Own));
        }
        foreach (var k in result.Where(r => r.Value.Actions == PermissionAction.None).Select(r => r.Key).ToList()) result.Remove(k);

        // Named-user licence seats: limited products require an assigned seat (the organisation owner always has access).
        var seatProducts = (await db.Set<UserLicenceSeat>().IgnoreQueryFilters().Where(x => x.UserId == user.Id && x.OrganisationId == orgId).Select(x => x.ProductCode).ToListAsync(ct)).ToHashSet();
        var unlicensed = new HashSet<string>();
        if (!user.IsOrganisationOwner)
            foreach (var code in result.Keys.ToList())
            {
                var product = ModuleCatalog.ProductOf(code);
                if (product is not null && subscription.Seats.ContainsKey(product) && !seatProducts.Contains(product)) { result.Remove(code); unlicensed.Add(code); }
            }

        var warehouses = await db.Set<UserWarehouse>().IgnoreQueryFilters().Where(w => w.UserId == user.Id && w.OrganisationId == orgId).Select(w => w.WarehouseId).ToListAsync(ct);
        return new AccessContext
        {
            UserId = user.Id, OrganisationId = orgId, UserType = user.UserType, IsActive = user.IsActive && !user.IsDeleted,
            IsOrganisationAdmin = isAdmin, BranchId = user.BranchId, DepartmentId = user.DepartmentId,
            OrganisationStatus = org.IsDeleted ? OrganisationStatus.Inactive : org.Status, Permissions = result,
            EnabledModules = enabled.Keys.ToHashSet(), RestrictedWarehouseIds = warehouses, Subscription = subscription,
            SeatProducts = seatProducts, UnlicensedModules = unlicensed
        };
    }

    public async Task<AccessContext> CurrentAsync(CancellationToken ct = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null) throw new AppException("Authentication required.", 401, "UNAUTHORIZED");
        var access = await GetAccessAsync(currentUser.UserId.Value, ct);
        if (!access.IsActive) throw new AppException("Your account is inactive.", 401, "ACCOUNT_INACTIVE");
        if (access.OrganisationStatus is OrganisationStatus.Suspended) throw new AppException("Your organisation is suspended. Contact the platform administrator.", 403, "ORGANISATION_SUSPENDED");
        if (access.OrganisationStatus is OrganisationStatus.Inactive) throw new AppException("Your organisation is inactive.", 403, "ORGANISATION_INACTIVE");
        return access;
    }

    /// <summary>Throws 403 when the current user may not perform <paramref name="action"/> on <paramref name="module"/>.</summary>
    public async Task<AccessContext> DemandAsync(string module, PermissionAction action, CancellationToken ct = default)
    {
        var access = await CurrentAsync(ct);
        var isPlatformModule = module.StartsWith("root.");
        if (access.UserType != UserType.OrganisationUser)
        {
            if (!isPlatformModule) throw AppException.Forbidden("Platform administrators cannot operate organisation business modules directly.");
        }
        else
        {
            if (isPlatformModule) throw AppException.Forbidden();
            if (!access.EnabledModules.Contains(module))
                throw new AppException($"The '{ModuleCatalog.ByCode.GetValueOrDefault(module)?.Name ?? module}' module is not enabled for your organisation or subscription.", 403, "MODULE_NOT_ENABLED");
            if (access.UnlicensedModules.Contains(module))
                throw new AppException($"You do not have a licence seat for {ModuleCatalog.LicenceProducts.GetValueOrDefault(ModuleCatalog.ProductOf(module) ?? "", module)}. Ask your administrator to assign one (Administration › Licence Seats).", 403, "NO_LICENCE_SEAT");
            EnsureSubscription(access, module, action);
        }
        if (!access.Has(module, action))
            throw AppException.Forbidden($"You do not have '{action}' permission on '{ModuleCatalog.ByCode.GetValueOrDefault(module)?.Name ?? module}'.");
        return access;
    }

    public async Task<bool> HasAsync(string module, PermissionAction action, CancellationToken ct = default)
    {
        try { await DemandAsync(module, action, ct); return true; }
        catch (AppException) { return false; }
    }

    public static void EnsureSubscription(AccessContext access, string module, PermissionAction action)
    {
        var sub = access.Subscription;
        if (sub is null || SubscriptionExempt.Contains(module)) return;
        if (PermissionActions.IsWrite(action) && !sub.CanWrite)
            throw new AppException(sub.Message, 402, "SUBSCRIPTION_EXPIRED");
        if (!sub.CanRead)
            throw new AppException(sub.Message, 402, "SUBSCRIPTION_EXPIRED");
    }

    /// <summary>Warehouses the user may operate on (null = unrestricted).</summary>
    public static IReadOnlyCollection<Guid>? AllowedWarehouses(AccessContext access) =>
        access.IsOrganisationAdmin || access.RestrictedWarehouseIds.Count == 0 ? null : access.RestrictedWarehouseIds;

    public static void EnsureWarehouse(AccessContext access, Guid? warehouseId)
    {
        if (warehouseId is null) return;
        var allowed = AllowedWarehouses(access);
        if (allowed is not null && !allowed.Contains(warehouseId.Value))
            throw AppException.Forbidden("You are not permitted to operate on this warehouse.");
    }
}
