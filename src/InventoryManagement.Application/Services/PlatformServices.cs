using System.Security.Cryptography;
using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Modules;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

public class PlanService(IAppDbContext db)
{
    public Task<List<SubscriptionPlan>> ListAsync(CancellationToken ct = default) =>
        db.Set<SubscriptionPlan>().OrderByDescending(p => p.IsFree).ThenBy(p => p.Price).ToListAsync(ct);

    public async Task<SubscriptionPlan> SaveAsync(Guid? id, JsonElement body, CancellationToken ct = default)
    {
        var plan = id is null ? new SubscriptionPlan() : await db.Set<SubscriptionPlan>().FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw AppException.NotFound("Plan");
        var wasFree = plan.IsFree;
        EntityPatcher.Apply(plan, body, new[] { "IsSystem" });
        if (body.TryGetProperty("enabledModules", out var mods) && mods.ValueKind == JsonValueKind.Array)
            plan.EnabledModulesJson = JsonSerializer.Serialize(mods.EnumerateArray().Select(m => m.GetString()).Where(c => c != null && ModuleCatalog.ByCode.ContainsKey(c)).Distinct());
        if (body.TryGetProperty("productSeats", out var seats) && seats.ValueKind == JsonValueKind.Object)
            plan.ProductSeatsJson = JsonSerializer.Serialize(seats.EnumerateObject()
                .Where(p => ModuleCatalog.LicenceProducts.ContainsKey(p.Name.ToUpperInvariant()) && p.Value.ValueKind == JsonValueKind.Number && p.Value.GetInt32() >= 0)
                .ToDictionary(p => p.Name.ToUpperInvariant(), p => p.Value.GetInt32()));
        if (body.TryGetProperty("enabledFeatures", out var feats) && feats.ValueKind == JsonValueKind.Array)
            plan.EnabledFeaturesJson = JsonSerializer.Serialize(feats.EnumerateArray().Select(m => m.GetString()));
        plan.Code = (plan.Code ?? "").Trim().ToUpperInvariant();
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(plan.Name)) errors["name"] = new[] { "Plan name is required." };
        if (string.IsNullOrWhiteSpace(plan.Code)) errors["code"] = new[] { "Plan code is required." };
        if (plan.Price < 0) errors["price"] = new[] { "Price cannot be negative." };
        if (plan.BillingType == BillingType.Custom && (plan.DurationDays is null or < 1)) errors["durationDays"] = new[] { "Custom duration plans need a duration in days." };
        if (plan.MaxUsers < 1) errors["maxUsers"] = new[] { "At least 1 user." };
        if (errors.Count > 0) throw AppException.Validation(errors);
        if (wasFree || plan.BillingType == BillingType.Free) { plan.IsFree = true; plan.IsLifetime = true; plan.Price = 0; plan.BillingType = BillingType.Free; plan.GraceDays = 0; plan.TrialDays = 0; }
        if (plan.BillingType == BillingType.Lifetime) plan.IsLifetime = true;
        if (await db.Set<SubscriptionPlan>().AnyAsync(p => p.Code == plan.Code && p.Id != plan.Id, ct)) throw AppException.Validation("code", "Plan code already exists.");
        if (id is null) db.Set<SubscriptionPlan>().Add(plan);
        await db.SaveChangesAsync(ct);
        return plan;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var plan = await db.Set<SubscriptionPlan>().FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw AppException.NotFound("Plan");
        if (plan.IsFree || plan.IsSystem) throw AppException.Validation("plan", "The permanent Free plan cannot be deleted.");
        var inUse = await db.Set<OrganisationSubscription>().IgnoreQueryFilters().AnyAsync(s => s.PlanId == id, ct)
                 || await db.Set<LicenceKey>().AnyAsync(l => l.PlanId == id, ct);
        if (inUse) { plan.IsActive = false; } else db.Set<SubscriptionPlan>().Remove(plan);
        await db.SaveChangesAsync(ct);
    }
}

public class LicenceService(IAppDbContext db, ILicenceSigner signer, ITenantContext tenant, ICurrentUser current, PermissionService permissions, IJwtTokenService jwt)
{
    public record GenerateRequest(Guid OrganisationId, Guid PlanId, DateTime? StartDate, DateTime? ExpiryDate, int? AllowedUsers, int? AllowedBranches,
        int? AllowedWarehouses, List<string>? Modules, string? Notes, Dictionary<string, int>? Seats = null);

    public async Task<LicenceKey> GenerateAsync(GenerateRequest req, Guid? reissuedFrom = null, CancellationToken ct = default)
    {
        var org = await db.Set<Organisation>().FirstOrDefaultAsync(o => o.Id == req.OrganisationId && !o.IsDeleted, ct) ?? throw AppException.Validation("organisationId", "Select an organisation.");
        var plan = await db.Set<SubscriptionPlan>().FirstOrDefaultAsync(p => p.Id == req.PlanId, ct) ?? throw AppException.Validation("planId", "Select a plan.");
        var start = (req.StartDate ?? DateTime.UtcNow).ToUniversalTime();
        var expiry = plan.IsFree || plan.IsLifetime ? null : req.ExpiryDate?.ToUniversalTime() ?? OrganisationService.ComputeEnd(plan, start);
        if (expiry is not null && expiry <= start) throw AppException.Validation("expiryDate", "Expiry must be after the start date.");
        var modules = req.Modules is { Count: > 0 } ? req.Modules.Where(ModuleCatalog.ByCode.ContainsKey).ToArray()
            : JsonSerializer.Deserialize<string[]>(plan.EnabledModulesJson) ?? Array.Empty<string>();
        var number = $"LIC-{DateTime.UtcNow:yyyyMM}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}";
        var seats = req.Seats is { Count: > 0 } ? req.Seats.Where(s => ModuleCatalog.LicenceProducts.ContainsKey(s.Key.ToUpperInvariant()) && s.Value >= 0).ToDictionary(s => s.Key.ToUpperInvariant(), s => s.Value)
            : JsonSerializer.Deserialize<Dictionary<string, int>>(plan.ProductSeatsJson) ?? new();
        var payload = new LicencePayload(number, org.Id, org.Code, plan.Id, plan.Code, start, expiry,
            req.AllowedUsers ?? plan.MaxUsers, req.AllowedBranches ?? plan.MaxBranches, req.AllowedWarehouses ?? plan.MaxWarehouses, modules, DateTime.UtcNow, seats);
        var token = signer.Sign(payload);
        var key = new LicenceKey
        {
            LicenceNumber = number, OrganisationId = org.Id, PlanId = plan.Id, StartDate = start, ExpiryDate = expiry,
            AllowedUsers = payload.Users, AllowedBranches = payload.Branches, AllowedWarehouses = payload.Warehouses,
            AllowedModulesJson = JsonSerializer.Serialize(modules), ProductSeatsJson = JsonSerializer.Serialize(seats), Token = token, TokenHash = jwt.Hash(token), Status = LicenceStatus.Generated,
            GeneratedByName = current.UserName, ReissuedFromId = reissuedFrom, Notes = req.Notes
        };
        db.Set<LicenceKey>().Add(key);
        await db.SaveChangesAsync(ct);
        return key;
    }

    public async Task<PagedResult<object>> ListAsync(ListQuery q, CancellationToken ct = default)
    {
        var query = db.Set<LicenceKey>().Include(l => l.Organisation).Include(l => l.Plan)
            .SearchIn(q.Search, "LicenceNumber").ApplyFilters(q.Filters).SortBy(q.Sort, q.Desc || q.Sort is null, "CreatedAt");
        var page = await query.ToPagedAsync(q, ct);
        return new PagedResult<object>
        {
            Total = page.Total, Page = page.Page, PageSize = page.PageSize,
            Items = page.Items.Select(l => (object)new
            {
                l.Id, l.LicenceNumber, l.OrganisationId, Organisation = l.Organisation?.Name, OrganisationCode = l.Organisation?.Code, Plan = l.Plan?.Name,
                l.StartDate, l.ExpiryDate, l.AllowedUsers, l.AllowedBranches, l.AllowedWarehouses, l.Status, l.GeneratedByName, l.CreatedAt,
                l.ActivatedAt, l.RevokedAt, l.RevocationReason, l.ReissuedFromId, Modules = JsonSerializer.Deserialize<string[]>(l.AllowedModulesJson)
            }).ToList()
        };
    }

    public async Task<LicenceKey> GetAsync(Guid id, CancellationToken ct = default) =>
        await db.Set<LicenceKey>().Include(l => l.Organisation).Include(l => l.Plan).FirstOrDefaultAsync(l => l.Id == id, ct) ?? throw AppException.NotFound("Licence");

    public async Task<object> HistoryAsync(Guid id, CancellationToken ct = default) =>
        await db.Set<LicenceActivation>().Where(a => a.LicenceKeyId == id).OrderByDescending(a => a.CreatedAt).ToListAsync(ct);

    public async Task RevokeAsync(Guid id, string? reason, CancellationToken ct = default)
    {
        var key = await db.Set<LicenceKey>().FirstOrDefaultAsync(l => l.Id == id, ct) ?? throw AppException.NotFound("Licence");
        if (key.Status == LicenceStatus.Revoked) return;
        key.Status = LicenceStatus.Revoked;
        key.RevokedAt = DateTime.UtcNow;
        key.RevocationReason = reason;
        using (tenant.BeginPlatformScope())
        {
            var sub = await db.Set<OrganisationSubscription>().FirstOrDefaultAsync(s => s.LicenceKeyId == id && s.IsCurrent, ct);
            if (sub is not null) sub.Status = SubscriptionStatus.Cancelled;
            await db.SaveChangesAsync(ct);
        }
        permissions.InvalidateOrganisation(key.OrganisationId);
    }

    public async Task<LicenceKey> ReissueAsync(Guid id, CancellationToken ct = default)
    {
        var old = await db.Set<LicenceKey>().FirstOrDefaultAsync(l => l.Id == id, ct) ?? throw AppException.NotFound("Licence");
        if (old.Status == LicenceStatus.Activated) throw AppException.Validation("status", "An activated licence cannot be reissued. Revoke it first.");
        old.Status = LicenceStatus.Superseded;
        await db.SaveChangesAsync(ct);
        return await GenerateAsync(new GenerateRequest(old.OrganisationId, old.PlanId, old.StartDate, old.ExpiryDate, old.AllowedUsers, old.AllowedBranches,
            old.AllowedWarehouses, JsonSerializer.Deserialize<List<string>>(old.AllowedModulesJson), $"Reissue of {old.LicenceNumber}", JsonSerializer.Deserialize<Dictionary<string, int>>(old.ProductSeatsJson)), old.Id, ct);
    }

    /// <summary>Verifies a token's signature without touching subscriptions (works offline with the public key).</summary>
    public object Verify(string token)
    {
        var payload = signer.Verify(token?.Trim() ?? "");
        return payload is null ? new { valid = false, message = "Invalid or tampered licence key." } : new { valid = true, payload };
    }

    /// <summary>Organisation admin activation. Validates signature, organisation, revocation, duplicate use and expiry.</summary>
    public async Task<object> ActivateAsync(string token, string mode, CancellationToken ct = default)
    {
        var orgId = current.OrganisationId ?? throw AppException.Forbidden();
        token = (token ?? "").Trim();
        async Task<AppException> Fail(string message, Guid? keyId = null)
        {
            using (tenant.BeginPlatformScope())
            {
                db.Set<LicenceActivation>().Add(new LicenceActivation { LicenceKeyId = keyId, OrganisationId = orgId, Success = false, Message = message, IpAddress = current.IpAddress, Mode = mode });
                await db.SaveChangesAsync(ct);
            }
            return AppException.Validation("licenceKey", message);
        }

        var payload = signer.Verify(token);
        if (payload is null) throw await Fail("Invalid licence key: signature verification failed.");
        if (payload.Org != orgId) throw await Fail("This licence key was issued for a different organisation.");
        var hash = jwt.Hash(token);
        using var platform = tenant.BeginPlatformScope();
        var key = await db.Set<LicenceKey>().FirstOrDefaultAsync(l => l.TokenHash == hash, ct);
        if (key is null)
        {
            // Offline-issued key (same signing key) not yet registered on this server
            key = new LicenceKey
            {
                LicenceNumber = payload.Lid, OrganisationId = payload.Org, PlanId = payload.Plan, StartDate = payload.Start, ExpiryDate = payload.Exp,
                AllowedUsers = payload.Users, AllowedBranches = payload.Branches, AllowedWarehouses = payload.Warehouses,
                AllowedModulesJson = JsonSerializer.Serialize(payload.Modules), Token = token, TokenHash = hash, Status = LicenceStatus.Generated, GeneratedByName = "offline"
            };
            if (await db.Set<LicenceKey>().AnyAsync(l => l.LicenceNumber == payload.Lid, ct)) throw await Fail("Licence number conflict.");
            db.Set<LicenceKey>().Add(key);
        }
        if (key.Status == LicenceStatus.Revoked) throw await Fail("This licence key has been revoked.", key.Id);
        if (key.Status == LicenceStatus.Superseded) throw await Fail("This licence key was superseded by a reissued key.", key.Id);
        if (key.Status == LicenceStatus.Activated) throw await Fail("This licence key has already been activated and cannot be reused.", key.Id);
        if (payload.Exp is { } exp && exp < DateTime.UtcNow) throw await Fail("This licence key has already expired.", key.Id);
        var plan = await db.Set<SubscriptionPlan>().FirstOrDefaultAsync(p => p.Id == payload.Plan, ct);
        if (plan is null) throw await Fail("The plan of this licence no longer exists.", key.Id);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        foreach (var s in await db.Set<OrganisationSubscription>().Where(s => s.OrganisationId == orgId && s.IsCurrent).ToListAsync(ct)) s.IsCurrent = false;
        db.Set<OrganisationSubscription>().Add(new OrganisationSubscription
        {
            OrganisationId = orgId, PlanId = plan.Id, StartDate = payload.Start, EndDate = payload.Exp, GraceDays = plan.GraceDays,
            Status = SubscriptionStatus.Active, IsCurrent = true, LicenceKeyId = key.Id,
            MaxUsers = payload.Users, MaxBranches = payload.Branches, MaxWarehouses = payload.Warehouses, MaxProducts = plan.MaxProducts,
            ProductSeatsJson = JsonSerializer.Serialize(payload.Seats ?? new Dictionary<string, int>()),
            Notes = $"Activated with licence {key.LicenceNumber}"
        });
        await LicenceSeatService.TrimAsync(db, orgId, payload.Seats ?? new Dictionary<string, int>(), ct);
        // Licence may grant extra modules: enable them for the organisation
        foreach (var code in payload.Modules.Where(ModuleCatalog.ByCode.ContainsKey))
        {
            var row = await db.Set<OrganisationModule>().FirstOrDefaultAsync(m => m.OrganisationId == orgId && m.ModuleCode == code, ct);
            if (row is null) db.Set<OrganisationModule>().Add(new OrganisationModule { OrganisationId = orgId, ModuleCode = code, IsEnabled = true, SortOrder = ModuleCatalog.ByCode[code].Order, AllowedActions = ModuleCatalog.ByCode[code].Actions });
        }
        key.Status = LicenceStatus.Activated;
        key.ActivatedAt = DateTime.UtcNow;
        key.ActivatedBy = current.UserId;
        db.Set<LicenceActivation>().Add(new LicenceActivation { LicenceKeyId = key.Id, OrganisationId = orgId, Success = true, Message = "Activated", IpAddress = current.IpAddress, Mode = mode });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        permissions.InvalidateOrganisation(orgId);
        return new { key.LicenceNumber, plan = plan.Name, payload.Start, expiry = payload.Exp };
    }
}

public class TemplateService(IAppDbContext db)
{
    public async Task<object> ListAsync(CancellationToken ct = default) =>
        await db.Set<ModuleTemplate>().Include(t => t.BusinessType).Include(t => t.InventoryLevel).Include(t => t.Items)
            .OrderBy(t => t.BusinessType!.SortOrder).ThenBy(t => t.InventoryLevel!.Rank)
            .Select(t => new
            {
                t.Id, t.Name, t.Description, t.BusinessTypeId, BusinessType = t.BusinessType!.Name, t.InventoryLevelId, InventoryLevel = t.InventoryLevel!.Name,
                t.IsDefault, t.IsActive, ModuleCount = t.Items.Count, t.DefaultRolesJson
            }).ToListAsync(ct);

    public async Task<ModuleTemplate> GetAsync(Guid id, CancellationToken ct = default) =>
        await db.Set<ModuleTemplate>().Include(t => t.Items.OrderBy(i => i.SortOrder)).FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw AppException.NotFound("Template");

    public record TemplateInput(string Name, string? Description, Guid BusinessTypeId, Guid InventoryLevelId, bool IsDefault, bool IsActive, string? DefaultRolesJson, List<TemplateItemInput> Items);
    public record TemplateItemInput(string ModuleCode, string? CustomLabel, string? ParentCode, int SortOrder, PermissionAction AllowedActions);

    public async Task<ModuleTemplate> SaveAsync(Guid? id, TemplateInput input, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input.Name)) throw AppException.Validation("name", "Template name is required.");
        if (!await db.Set<BusinessType>().AnyAsync(b => b.Id == input.BusinessTypeId, ct)) throw AppException.Validation("businessTypeId", "Invalid business type.");
        if (!await db.Set<InventoryLevel>().AnyAsync(b => b.Id == input.InventoryLevelId, ct)) throw AppException.Validation("inventoryLevelId", "Invalid inventory level.");
        if (!string.IsNullOrWhiteSpace(input.DefaultRolesJson))
            try { JsonDocument.Parse(input.DefaultRolesJson); } catch { throw AppException.Validation("defaultRolesJson", "Default roles must be valid JSON."); }
        var t = id is null ? new ModuleTemplate() : await GetAsync(id.Value, ct);
        t.Name = input.Name.Trim(); t.Description = input.Description; t.BusinessTypeId = input.BusinessTypeId; t.InventoryLevelId = input.InventoryLevelId;
        t.IsDefault = input.IsDefault; t.IsActive = input.IsActive; t.DefaultRolesJson = string.IsNullOrWhiteSpace(input.DefaultRolesJson) ? null : input.DefaultRolesJson;
        db.Set<ModuleTemplateItem>().RemoveRange(t.Items);
        t.Items = input.Items.Where(i => ModuleCatalog.ByCode.TryGetValue(i.ModuleCode, out var m) && !m.Platform)
            .Concat(ModuleCatalog.CoreCodes.Where(c => input.Items.All(i => i.ModuleCode != c)).Select(c => new TemplateItemInput(c, null, null, 0, ModuleCatalog.ByCode[c].Actions)))
            .Select(i => new ModuleTemplateItem
            {
                ModuleTemplateId = t.Id, ModuleCode = i.ModuleCode, CustomLabel = i.CustomLabel, ParentCode = i.ParentCode, SortOrder = i.SortOrder,
                AllowedActions = i.AllowedActions == PermissionAction.None ? ModuleCatalog.ByCode[i.ModuleCode].Actions : i.AllowedActions & ModuleCatalog.ByCode[i.ModuleCode].Actions
            }).ToList();
        if (id is null) db.Set<ModuleTemplate>().Add(t);
        if (t.IsDefault)
            foreach (var other in await db.Set<ModuleTemplate>().Where(o => o.Id != t.Id && o.BusinessTypeId == t.BusinessTypeId && o.InventoryLevelId == t.InventoryLevelId && o.IsDefault).ToListAsync(ct))
                other.IsDefault = false;
        await db.SaveChangesAsync(ct);
        return t;
    }

    public async Task<ModuleTemplate> DuplicateAsync(Guid id, CancellationToken ct = default)
    {
        var src = await GetAsync(id, ct);
        return await SaveAsync(null, new TemplateInput(src.Name + " (Copy)", src.Description, src.BusinessTypeId, src.InventoryLevelId, false, true, src.DefaultRolesJson,
            src.Items.Select(i => new TemplateItemInput(i.ModuleCode, i.CustomLabel, i.ParentCode, i.SortOrder, i.AllowedActions)).ToList()), ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var t = await GetAsync(id, ct);
        if (await db.Set<Organisation>().AnyAsync(o => o.ModuleTemplateId == id, ct)) { t.IsActive = false; t.IsDefault = false; }
        else db.Set<ModuleTemplate>().Remove(t);
        await db.SaveChangesAsync(ct);
    }
}

public class RootDashboardService(IAppDbContext db, ITenantContext tenant)
{
    public async Task<object> GetAsync(CancellationToken ct = default)
    {
        using var _ = tenant.BeginPlatformScope();
        var now = DateTime.UtcNow;
        var orgs = await db.Set<Organisation>().Where(o => !o.IsDeleted).Select(o => new { o.Id, o.Name, o.Code, o.Status, o.CreatedAt, o.City }).ToListAsync(ct);
        var subs = await db.Set<OrganisationSubscription>().Include(s => s.Plan).Where(s => s.IsCurrent).ToListAsync(ct);
        var states = subs.Where(s => s.Plan != null).Select(s => new { s.OrganisationId, s.Plan, State = SubscriptionService.Evaluate(s, s.Plan!, true, now) }).ToList();
        decimal Monthly(SubscriptionPlan p) => p.BillingType switch
        {
            BillingType.Monthly => p.Price, BillingType.Quarterly => p.Price / 3, BillingType.HalfYearly => p.Price / 6, BillingType.Yearly => p.Price / 12,
            BillingType.Custom => p.DurationDays is > 0 ? p.Price / (p.DurationDays.Value / 30m) : 0, _ => 0
        };
        var activePaid = states.Where(s => !s.Plan!.IsFree && s.State.Status is SubscriptionStatus.Active or SubscriptionStatus.Grace).ToList();
        var mrr = activePaid.Sum(s => Monthly(s.Plan!));
        var users = await db.Set<User>().Where(u => u.UserType == UserType.OrganisationUser && !u.IsDeleted).Select(u => new { u.IsActive, u.LastLoginAt }).ToListAsync(ct);
        var payments = await db.Set<Payment>().Include(p => p.Organisation).OrderByDescending(p => p.PaymentDate).Take(10)
            .Select(p => new { p.Id, Organisation = p.Organisation!.Name, p.Amount, p.Currency, p.PaymentDate, p.Method, p.Status }).ToListAsync(ct);
        var activations = await db.Set<LicenceActivation>().Where(a => a.Success).OrderByDescending(a => a.CreatedAt).Take(10).ToListAsync(ct);
        var orgNames = orgs.ToDictionary(o => o.Id, o => o.Name);
        var renewals = states.Where(s => s.State.EndDate is { } e && e >= now && e <= now.AddDays(30))
            .Select(s => new { Organisation = orgNames.GetValueOrDefault(s.OrganisationId), Plan = s.Plan!.Name, s.State.EndDate, s.State.DaysRemaining }).ToList();
        var monthlyRegistrations = orgs.Where(o => o.CreatedAt >= now.AddMonths(-11).AddDays(-now.Day + 1))
            .GroupBy(o => o.CreatedAt.ToString("yyyy-MM")).Select(g => new { month = g.Key, count = g.Count() }).OrderBy(x => x.month).ToList();
        var revenueByMonth = await db.Set<Payment>().Where(p => p.Status == PaymentStatus.Completed && p.PaymentDate >= now.AddMonths(-11))
            .GroupBy(p => new { p.PaymentDate.Year, p.PaymentDate.Month }).Select(g => new { g.Key.Year, g.Key.Month, amount = g.Sum(x => x.Amount) }).ToListAsync(ct);
        bool dbOk;
        try { dbOk = await db.Database.CanConnectAsync(ct); } catch { dbOk = false; }
        var proc = System.Diagnostics.Process.GetCurrentProcess();
        return new
        {
            totalOrganisations = orgs.Count,
            activeOrganisations = orgs.Count(o => o.Status == OrganisationStatus.Active),
            suspendedOrganisations = orgs.Count(o => o.Status == OrganisationStatus.Suspended),
            inactiveOrganisations = orgs.Count(o => o.Status == OrganisationStatus.Inactive),
            freeOrganisations = states.Count(s => s.Plan!.IsFree),
            paidOrganisations = states.Count(s => !s.Plan!.IsFree),
            expiredSubscriptions = states.Count(s => s.State.Status is SubscriptionStatus.Expired or SubscriptionStatus.Cancelled),
            graceSubscriptions = states.Count(s => s.State.Status == SubscriptionStatus.Grace),
            totalUsers = users.Count,
            activeUsers = users.Count(u => u.IsActive),
            activeUsersLast30Days = users.Count(u => u.LastLoginAt >= now.AddDays(-30)),
            mrr = Math.Round(mrr, 2),
            arr = Math.Round(mrr * 12, 2),
            upcomingRenewals = renewals,
            recentOrganisations = orgs.OrderByDescending(o => o.CreatedAt).Take(8),
            recentPayments = payments,
            licenceActivations = activations.Select(a => new { a.CreatedAt, Organisation = orgNames.GetValueOrDefault(a.OrganisationId), a.Mode, a.Message }),
            monthlyRegistrations,
            revenueByMonth = revenueByMonth.Select(r => new { month = $"{r.Year}-{r.Month:00}", r.amount }).OrderBy(r => r.month),
            systemHealth = new
            {
                database = dbOk ? "Healthy" : "Unreachable",
                uptimeMinutes = (int)(DateTime.Now - proc.StartTime).TotalMinutes,
                memoryMb = Math.Round(proc.WorkingSet64 / 1024d / 1024d, 1),
                serverTimeUtc = now,
                version = typeof(RootDashboardService).Assembly.GetName().Version?.ToString()
            }
        };
    }
}

public class PlatformUserService(IAppDbContext db, AuthService auth)
{
    public async Task<object> ListAsync(CancellationToken ct = default) =>
        await db.Set<User>().Where(u => u.UserType != UserType.OrganisationUser && !u.IsDeleted)
            .Select(u => new { u.Id, u.Username, u.Email, u.FullName, u.UserType, u.IsActive, u.LastLoginAt, u.CreatedAt }).ToListAsync(ct);

    public record PlatformUserInput(string Username, string Email, string FullName, string? Password, UserType UserType, bool IsActive);

    public async Task<Guid> SaveAsync(Guid? id, PlatformUserInput input, CancellationToken ct = default)
    {
        if (input.UserType == UserType.OrganisationUser) throw AppException.Validation("userType", "Invalid user type.");
        await auth.EnsureUniqueIdentityAsync(input.Username, input.Email, id, ct);
        var user = id is null ? new User() : await db.Set<User>().FirstOrDefaultAsync(u => u.Id == id && u.UserType != UserType.OrganisationUser, ct) ?? throw AppException.NotFound("User");
        user.Username = input.Username; user.Email = input.Email; user.FullName = input.FullName; user.UserType = input.UserType; user.IsActive = input.IsActive;
        AuthService.NormalizeIdentity(user);
        if (id is null || !string.IsNullOrEmpty(input.Password))
        {
            PasswordPolicy.Validate(input.Password);
            user.PasswordHash = auth.HashPassword(user, input.Password!);
        }
        if (id is null) db.Set<User>().Add(user);
        if (user.UserType != UserType.RootAdmin || !user.IsActive)
        {
            var remainingRoots = await db.Set<User>().CountAsync(u => u.UserType == UserType.RootAdmin && u.IsActive && !u.IsDeleted && u.Id != user.Id, ct);
            if (remainingRoots == 0) throw AppException.Validation("userType", "At least one active Root Admin must remain.");
        }
        await db.SaveChangesAsync(ct);
        return user.Id;
    }
}
