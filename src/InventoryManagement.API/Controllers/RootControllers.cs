using System.Text.Json;
using InventoryManagement.API.Infrastructure;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Modules;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using InventoryManagement.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.API.Controllers;

/// <summary>Root Admin / SaaS administration endpoints.</summary>
[ApiController, Authorize]
[Route("api/v1/root")]
public class RootController(
    IAppDbContext db, ITenantContext tenant, OrganisationService orgs, PlanService plans, LicenceService licences, TemplateService templates,
    RootDashboardService dashboard, PlatformUserService platformUsers, SystemSettingsService settings, BackupService backups, ICurrentUser current) : ControllerBase
{
    [HttpGet("dashboard"), Permission("root.dashboard", PermissionAction.View)]
    public Task<object> Dashboard(CancellationToken ct) => dashboard.GetAsync(ct);

    // ---------- Reference data ----------
    [HttpGet("business-types"), Permission("root.dashboard", PermissionAction.View)]
    public async Task<object> BusinessTypes(CancellationToken ct) => await db.Set<BusinessType>().OrderBy(b => b.SortOrder).ToListAsync(ct);

    [HttpPost("business-types"), Permission("root.business-types", PermissionAction.Add)]
    public async Task<object> CreateBusinessType(JsonElement body, CancellationToken ct) => await SaveBusinessType(null, body, ct);

    [HttpPut("business-types/{id:guid}"), Permission("root.business-types", PermissionAction.Edit)]
    public async Task<object> UpdateBusinessType(Guid id, JsonElement body, CancellationToken ct) => await SaveBusinessType(id, body, ct);

    private async Task<BusinessType> SaveBusinessType(Guid? id, JsonElement body, CancellationToken ct)
    {
        var bt = id is null ? new BusinessType() : await db.Set<BusinessType>().FirstOrDefaultAsync(b => b.Id == id, ct) ?? throw AppException.NotFound("Business type");
        EntityPatcher.Apply(bt, body, new[] { "IsSystem" });
        bt.Code = bt.Code.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(bt.Name) || string.IsNullOrWhiteSpace(bt.Code)) throw AppException.Validation("name", "Code and name are required.");
        if (await db.Set<BusinessType>().AnyAsync(b => b.Code == bt.Code && b.Id != bt.Id, ct)) throw AppException.Validation("code", "Code already exists.");
        if (id is null)
        {
            db.Set<BusinessType>().Add(bt);
            // New custom category gets templates for every inventory level (base modules of that level).
            foreach (var lv in await db.Set<InventoryLevel>().ToListAsync(ct))
            {
                var t = new ModuleTemplate { Name = $"{bt.Name} – {lv.Name}", BusinessTypeId = bt.Id, InventoryLevelId = lv.Id, IsDefault = true };
                var i = 0;
                foreach (var code in TemplateCatalog.ModulesFor("OTHER", lv.Rank)) t.Items.Add(new ModuleTemplateItem { ModuleCode = code, SortOrder = i++, AllowedActions = ModuleCatalog.ByCode[code].Actions });
                db.Set<ModuleTemplate>().Add(t);
            }
        }
        await db.SaveChangesAsync(ct);
        return bt;
    }

    [HttpGet("inventory-levels"), Permission("root.dashboard", PermissionAction.View)]
    public async Task<object> Levels(CancellationToken ct) => await db.Set<InventoryLevel>().OrderBy(l => l.Rank).ToListAsync(ct);

    [HttpGet("modules"), Permission("root.dashboard", PermissionAction.View)]
    public async Task<object> Modules(CancellationToken ct) => await db.Set<ModuleDefinition>().Where(m => !m.Code.StartsWith("root.")).OrderBy(m => m.SortOrder).ToListAsync(ct);

    [HttpPut("modules/{code}"), Permission("root.modules", PermissionAction.Edit)]
    public async Task<object> UpdateModule(string code, JsonElement body, CancellationToken ct)
    {
        var m = await db.Set<ModuleDefinition>().FirstOrDefaultAsync(x => x.Code == code, ct) ?? throw AppException.NotFound("Module");
        EntityPatcher.Apply(m, body, new[] { "Code", "Route", "IsCore", "SupportedActions", "Group" });
        await db.SaveChangesAsync(ct);
        return m;
    }

    // ---------- Organisations ----------
    [HttpGet("organisations"), Permission("root.organisations", PermissionAction.View)]
    public Task<PagedResult<object>> Organisations(CancellationToken ct) => orgs.ListAsync(QueryBuilder.FromRequest(Request), ct);

    [HttpPost("organisations"), Permission("root.organisations", PermissionAction.Add)]
    public async Task<object> CreateOrganisation(CreateOrganisationRequest req, CancellationToken ct)
    {
        var org = await orgs.CreateAsync(req, ct);
        return new { org.Id, org.Code, org.Name };
    }

    [HttpGet("organisations/{id:guid}"), Permission("root.organisations", PermissionAction.View)]
    public Task<object> Organisation(Guid id, CancellationToken ct) => orgs.GetDetailsAsync(id, ct);

    [HttpPut("organisations/{id:guid}"), Permission("root.organisations", PermissionAction.Edit)]
    public async Task<IActionResult> UpdateOrganisation(Guid id, JsonElement body, CancellationToken ct) { await orgs.UpdateAsync(id, body, ct); return Ok(); }

    public record StatusInput(OrganisationStatus Status, string? Reason);
    [HttpPost("organisations/{id:guid}/status"), Permission("root.organisations", PermissionAction.Edit)]
    public async Task<IActionResult> SetStatus(Guid id, StatusInput input, CancellationToken ct) { await orgs.SetStatusAsync(id, input.Status, input.Reason, ct); return Ok(); }

    public record DeleteInput(string ConfirmCode);
    [HttpPost("organisations/{id:guid}/delete"), Permission("root.organisations", PermissionAction.Delete)]
    public async Task<IActionResult> Delete(Guid id, DeleteInput input, CancellationToken ct) { await orgs.DeleteAsync(id, input.ConfirmCode, ct); return Ok(); }

    public record ResetInput(string? NewPassword);
    [HttpPost("organisations/{id:guid}/reset-admin-password"), Permission("root.organisations", PermissionAction.Edit)]
    public async Task<object> ResetAdmin(Guid id, ResetInput input, CancellationToken ct) => new { temporaryPassword = await orgs.ResetAdminPasswordAsync(id, input.NewPassword, ct) };

    public record PlanInput(Guid PlanId, DateTime? StartDate, DateTime? EndDate, string? Notes);
    [HttpPost("organisations/{id:guid}/subscription"), Permission("root.organisations", PermissionAction.Edit)]
    public async Task<IActionResult> ChangePlan(Guid id, PlanInput input, CancellationToken ct) { await orgs.ChangePlanAsync(id, input.PlanId, input.StartDate, input.EndDate, input.Notes, ct); return Ok(); }

    public record ExtendInput(int Days);
    [HttpPost("organisations/{id:guid}/extend"), Permission("root.organisations", PermissionAction.Edit)]
    public async Task<IActionResult> Extend(Guid id, ExtendInput input, CancellationToken ct) { await orgs.ExtendAsync(id, input.Days, ct); return Ok(); }

    [HttpPut("organisations/{id:guid}/modules"), Permission("root.organisations", PermissionAction.Edit)]
    public async Task<IActionResult> Modules(Guid id, List<OrganisationModuleInput> input, CancellationToken ct) { await orgs.ConfigureModulesAsync(id, input, ct); return Ok(); }

    public record ConfigInput(Guid BusinessTypeId, Guid InventoryLevelId, bool ApplyTemplate);
    [HttpPost("organisations/{id:guid}/configuration"), Permission("root.organisations", PermissionAction.Edit)]
    public async Task<IActionResult> Configuration(Guid id, ConfigInput input, CancellationToken ct) { await orgs.ChangeConfigurationAsync(id, input.BusinessTypeId, input.InventoryLevelId, input.ApplyTemplate, ct); return Ok(); }

    [HttpPut("organisations/{id:guid}/branding"), Permission("root.organisations", PermissionAction.Edit)]
    public async Task<IActionResult> Branding(Guid id, JsonElement body, CancellationToken ct)
    {
        var org = await db.Set<Organisation>().FirstOrDefaultAsync(o => o.Id == id, ct) ?? throw AppException.NotFound("Organisation");
        OrganisationSettingsService.ApplyBranding(org, body);
        if (body.TryGetProperty("allowCustomBranding", out var a) && a.ValueKind is JsonValueKind.True or JsonValueKind.False) org.AllowCustomBranding = a.GetBoolean();
        await db.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpGet("organisations/{id:guid}/users"), Permission("root.organisations", PermissionAction.View)]
    public Task<object> Users(Guid id, CancellationToken ct) => orgs.UsersAsync(id, ct);

    [HttpGet("organisations/{id:guid}/login-history"), Permission("root.organisations", PermissionAction.View)]
    public Task<object> LoginHistory(Guid id, [FromQuery] int take = 100, CancellationToken ct = default) => orgs.LoginHistoryAsync(id, take, ct);

    [HttpGet("organisations/{id:guid}/activity"), Permission("root.organisations", PermissionAction.View)]
    public Task<object> Activity(Guid id, [FromQuery] int take = 100, CancellationToken ct = default) => orgs.ActivityAsync(id, take, ct);

    [HttpGet("organisations/{id:guid}/usage"), Permission("root.organisations", PermissionAction.View)]
    public Task<object> Usage(Guid id, CancellationToken ct) => orgs.UsageAsync(id, ct);

    [HttpPost("organisations/{id:guid}/export"), Permission("root.backups", PermissionAction.Add)]
    public async Task<object> ExportOrganisation(Guid id, CancellationToken ct) => await backups.OrganisationExportAsync(id, ct);

    // ---------- Plans ----------
    [HttpGet("plans"), Permission("root.dashboard", PermissionAction.View)]
    public Task<List<SubscriptionPlan>> Plans(CancellationToken ct) => plans.ListAsync(ct);

    [HttpPost("plans"), Permission("root.plans", PermissionAction.Add)]
    public Task<SubscriptionPlan> CreatePlan(JsonElement body, CancellationToken ct) => plans.SaveAsync(null, body, ct);

    [HttpPut("plans/{id:guid}"), Permission("root.plans", PermissionAction.Edit)]
    public Task<SubscriptionPlan> UpdatePlan(Guid id, JsonElement body, CancellationToken ct) => plans.SaveAsync(id, body, ct);

    [HttpDelete("plans/{id:guid}"), Permission("root.plans", PermissionAction.Delete)]
    public async Task<IActionResult> DeletePlan(Guid id, CancellationToken ct) { await plans.DeleteAsync(id, ct); return Ok(); }

    // ---------- Licences ----------
    [HttpGet("licences"), Permission("root.licences", PermissionAction.View)]
    public Task<PagedResult<object>> Licences(CancellationToken ct) => licences.ListAsync(QueryBuilder.FromRequest(Request), ct);

    [HttpPost("licences"), Permission("root.licences", PermissionAction.Add)]
    public async Task<object> Generate(LicenceService.GenerateRequest req, CancellationToken ct)
    {
        var key = await licences.GenerateAsync(req, null, ct);
        return new { key.Id, key.LicenceNumber, key.Token, key.ExpiryDate };
    }

    [HttpGet("licences/{id:guid}"), Permission("root.licences", PermissionAction.View)]
    public async Task<object> Licence(Guid id, CancellationToken ct)
    {
        var k = await licences.GetAsync(id, ct);
        return new { k.Id, k.LicenceNumber, k.Token, k.Status, k.StartDate, k.ExpiryDate, Organisation = k.Organisation?.Name, Plan = k.Plan?.Name, k.AllowedUsers, k.AllowedBranches, k.AllowedWarehouses, k.AllowedModulesJson, k.GeneratedByName, k.ActivatedAt, k.RevokedAt, k.RevocationReason, history = await licences.HistoryAsync(id, ct) };
    }

    [HttpGet("licences/{id:guid}/download"), Permission("root.licences", PermissionAction.Export)]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var k = await licences.GetAsync(id, ct);
        return File(System.Text.Encoding.UTF8.GetBytes(k.Token), "application/octet-stream", $"{k.LicenceNumber}.lic");
    }

    public record RevokeInput(string? Reason);
    [HttpPost("licences/{id:guid}/revoke"), Permission("root.licences", PermissionAction.Edit)]
    public async Task<IActionResult> Revoke(Guid id, RevokeInput input, CancellationToken ct) { await licences.RevokeAsync(id, input.Reason, ct); return Ok(); }

    [HttpPost("licences/{id:guid}/reissue"), Permission("root.licences", PermissionAction.Add)]
    public async Task<object> Reissue(Guid id, CancellationToken ct) { var k = await licences.ReissueAsync(id, ct); return new { k.Id, k.LicenceNumber, k.Token }; }

    // ---------- Payments ----------
    [HttpGet("payments"), Permission("root.payments", PermissionAction.View)]
    public async Task<object> Payments(CancellationToken ct) => await db.Set<Payment>().Include(p => p.Organisation).OrderByDescending(p => p.PaymentDate)
        .Select(p => new { p.Id, p.OrganisationId, Organisation = p.Organisation!.Name, p.PlanId, p.Amount, p.Currency, p.PaymentDate, p.Method, p.Reference, p.Status, p.Notes, p.LicenceKeyId }).ToListAsync(ct);

    [HttpPost("payments"), Permission("root.payments", PermissionAction.Add)]
    public async Task<object> RecordPayment(JsonElement body, CancellationToken ct)
    {
        var p = new Payment();
        EntityPatcher.Apply(p, body);
        if (p.Amount <= 0) throw AppException.Validation("amount", "Amount must be positive.");
        if (!await db.Set<Organisation>().AnyAsync(o => o.Id == p.OrganisationId, ct)) throw AppException.Validation("organisationId", "Select an organisation.");
        db.Set<Payment>().Add(p);
        await db.SaveChangesAsync(ct);
        return p;
    }

    // ---------- Templates ----------
    [HttpGet("templates"), Permission("root.templates", PermissionAction.View)]
    public Task<object> Templates(CancellationToken ct) => templates.ListAsync(ct);

    [HttpGet("templates/{id:guid}"), Permission("root.organisations", PermissionAction.View)]
    public Task<ModuleTemplate> Template(Guid id, CancellationToken ct) => templates.GetAsync(id, ct);

    [HttpGet("templates/resolve"), Permission("root.organisations", PermissionAction.View)]
    public async Task<object?> ResolveTemplate([FromQuery] Guid businessTypeId, [FromQuery] Guid inventoryLevelId, CancellationToken ct) =>
        await db.Set<ModuleTemplate>().Include(t => t.Items).Where(t => t.BusinessTypeId == businessTypeId && t.InventoryLevelId == inventoryLevelId && t.IsActive)
            .OrderByDescending(t => t.IsDefault).FirstOrDefaultAsync(ct);

    [HttpPost("templates"), Permission("root.templates", PermissionAction.Add)]
    public Task<ModuleTemplate> CreateTemplate(TemplateService.TemplateInput input, CancellationToken ct) => templates.SaveAsync(null, input, ct);

    [HttpPut("templates/{id:guid}"), Permission("root.templates", PermissionAction.Edit)]
    public Task<ModuleTemplate> UpdateTemplate(Guid id, TemplateService.TemplateInput input, CancellationToken ct) => templates.SaveAsync(id, input, ct);

    [HttpPost("templates/{id:guid}/duplicate"), Permission("root.templates", PermissionAction.Add)]
    public Task<ModuleTemplate> Duplicate(Guid id, CancellationToken ct) => templates.DuplicateAsync(id, ct);

    [HttpDelete("templates/{id:guid}"), Permission("root.templates", PermissionAction.Delete)]
    public async Task<IActionResult> DeleteTemplate(Guid id, CancellationToken ct) { await templates.DeleteAsync(id, ct); return Ok(); }

    // ---------- Platform users ----------
    [HttpGet("users"), Permission("root.users", PermissionAction.View)]
    public Task<object> PlatformUsers(CancellationToken ct) => platformUsers.ListAsync(ct);

    [HttpPost("users"), Permission("root.users", PermissionAction.Add)]
    public async Task<object> CreatePlatformUser(PlatformUserService.PlatformUserInput input, CancellationToken ct) => new { id = await platformUsers.SaveAsync(null, input, ct) };

    [HttpPut("users/{id:guid}"), Permission("root.users", PermissionAction.Edit)]
    public async Task<object> UpdatePlatformUser(Guid id, PlatformUserService.PlatformUserInput input, CancellationToken ct) => new { id = await platformUsers.SaveAsync(id, input, ct) };

    // ---------- Audit ----------
    [HttpGet("audit"), Permission("root.audit", PermissionAction.View)]
    public async Task<object> Audit(CancellationToken ct)
    {
        var q = QueryBuilder.FromRequest(Request);
        var query = db.Set<AuditLog>().AsNoTracking().SearchIn(q.Search, "Action", "EntityType", "UserName").ApplyFilters(q.Filters);
        if (q.DateFrom is { } f) query = query.Where(a => a.CreatedAt >= f);
        if (q.DateTo is { } t) query = query.Where(a => a.CreatedAt < t.AddDays(1));
        return await query.OrderByDescending(a => a.CreatedAt).ToPagedAsync(q, ct);
    }

    // ---------- Platform settings ----------
    [HttpGet("settings"), Permission("root.settings", PermissionAction.View)]
    public Task<Dictionary<string, string?>> Settings(CancellationToken ct) => settings.GetAllPublicAsync(ct);

    [HttpPut("settings"), Permission("root.settings", PermissionAction.Edit)]
    public async Task<IActionResult> SaveSettings(Dictionary<string, string?> values, CancellationToken ct)
    {
        var allowed = new[] { SettingKeys.AppName, SettingKeys.AppUrl, SettingKeys.SmtpHost, SettingKeys.SmtpPort, SettingKeys.SmtpUser, SettingKeys.SmtpPassword, SettingKeys.SmtpFrom,
            SettingKeys.SmtpFromName, SettingKeys.SmtpSsl, SettingKeys.BackupScheduleHours, SettingKeys.BackupRetentionDays, SettingKeys.DataRetentionDays, SettingKeys.SupportEmail, SettingKeys.SupportPhone };
        foreach (var (k, v) in values.Where(kv => allowed.Contains(kv.Key)))
        {
            if (k == SettingKeys.SmtpPassword && (string.IsNullOrEmpty(v) || v == "********")) continue;
            await settings.SetAsync(k, v, encrypt: k == SettingKeys.SmtpPassword, ct);
        }
        return Ok();
    }

    public record TestEmailInput(string To);
    [HttpPost("settings/test-email"), Permission("root.settings", PermissionAction.Edit)]
    public async Task<object> TestEmail(TestEmailInput input, [FromServices] IEmailSender email, CancellationToken ct)
    {
        try
        {
            var sent = await email.SendAsync(null, new EmailMessage(input.To, "Platform SMTP test", "<p>Platform SMTP configuration works.</p>"), ct);
            return new { success = sent, message = sent ? $"Test email sent to {input.To}." : "Platform SMTP is not configured." };
        }
        catch (Exception ex) { return new { success = false, message = ex.Message }; }
    }

    // ---------- Backups ----------
    [HttpGet("backups"), Permission("root.backups", PermissionAction.View)]
    public Task<object> Backups(CancellationToken ct) => backups.ListAsync(null, ct);

    [HttpPost("backups"), Permission("root.backups", PermissionAction.Add)]
    public Task<BackupRecord> CreateBackup(CancellationToken ct) => backups.PlatformBackupAsync("Manual backup by " + current.UserName, ct);

    [HttpPost("backups/{id:guid}/verify"), Permission("root.backups", PermissionAction.Edit)]
    public Task<BackupRecord> Verify(Guid id, CancellationToken ct) => backups.VerifyAsync(id, null, ct);

    [HttpGet("backups/{id:guid}/download"), Permission("root.backups", PermissionAction.Export)]
    public async Task<IActionResult> DownloadBackup(Guid id, CancellationToken ct)
    {
        var (path, name) = await backups.GetFileAsync(id, null, ct);
        return PhysicalFile(path, "application/octet-stream", name);
    }

    /// <summary>Runs scheduled jobs immediately (subscription status refresh, alerts).</summary>
    [HttpPost("jobs/run"), Permission("root.settings", PermissionAction.Edit)]
    public async Task<IActionResult> RunJobs([FromServices] ScheduledJobsService jobs, CancellationToken ct) { await jobs.RunOnceAsync(ct); return Ok(); }
}
