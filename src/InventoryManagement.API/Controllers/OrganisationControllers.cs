using System.Text.Json;
using InventoryManagement.API.Infrastructure;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using InventoryManagement.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.API.Controllers;

[ApiController, Authorize]
[Route("api/v1/me")]
public class MeController(MenuService menu, OrganisationSettingsService settings, PermissionService permissions) : ControllerBase
{
    [HttpGet("menu")] public Task<object> Menu(CancellationToken ct) => menu.GetAsync(ct);
    [HttpGet("preferences")] public Task<UserPreference> Preferences(CancellationToken ct) => settings.GetPreferencesAsync(ct);
    [HttpPut("preferences")] public Task<UserPreference> SavePreferences(JsonElement body, CancellationToken ct) => settings.UpdatePreferencesAsync(body, ct);

    public record ProfileInput(string FullName, string? Mobile, string? ProfileImageUrl);
    [HttpPut("profile")] public async Task<IActionResult> Profile(ProfileInput input, CancellationToken ct) { await settings.UpdateProfileAsync(input.FullName, input.Mobile, input.ProfileImageUrl, ct); return Ok(); }

    [HttpGet("branding")]
    public async Task<object?> Branding(CancellationToken ct)
    {
        var access = await permissions.CurrentAsync(ct);
        return access.OrganisationId is null ? null : await settings.GetBrandingAsync(ct);
    }
}

[ApiController, Authorize]
[Route("api/v1/dashboard")]
public class DashboardController(DashboardService dashboard) : ControllerBase
{
    [HttpGet] public Task<object> Get(CancellationToken ct) => dashboard.GetAsync(ct);
}

[ApiController, Authorize]
[Route("api/v1/payments")]
public class PaymentsController(PaymentService payments) : ControllerBase
{
    [HttpGet("supplier")] public Task<object> Supplier(CancellationToken ct) => payments.ListSupplierAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpPost("supplier")] public Task<object> CreateSupplier(PaymentService.PaymentInput input, CancellationToken ct) => payments.CreateSupplierAsync(input, ct);
    [HttpPost("supplier/{id:guid}/cancel")] public async Task<IActionResult> CancelSupplier(Guid id, CancellationToken ct) { await payments.CancelSupplierAsync(id, ct); return Ok(); }
    [HttpGet("customer")] public Task<object> Customer(CancellationToken ct) => payments.ListCustomerAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpPost("customer")] public Task<object> CreateCustomer(PaymentService.PaymentInput input, CancellationToken ct) => payments.CreateCustomerAsync(input, ct);
    [HttpPost("customer/{id:guid}/cancel")] public async Task<IActionResult> CancelCustomer(Guid id, CancellationToken ct) { await payments.CancelCustomerAsync(id, ct); return Ok(); }
    [HttpGet("ledger/{partyType}/{partyId:guid}")] public Task<object> Ledger(string partyType, Guid partyId, CancellationToken ct) => payments.LedgerAsync(partyType, partyId, ct);
}

[ApiController, Authorize]
[Route("api/v1/assets")]
public class AssetsController(AssetService assets) : ControllerBase
{
    [HttpGet("assignments")] public Task<object> Assignments(CancellationToken ct) => assets.AssignmentsAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpPost("assignments")] public Task<object> Assign(AssetService.AssignInput input, CancellationToken ct) => assets.AssignAsync(input, ct);
    [HttpPost("assignments/{id:guid}/return")] public async Task<IActionResult> Return(Guid id, AssetService.ReturnInput input, CancellationToken ct) { await assets.ReturnAsync(id, input, ct); return Ok(); }
    [HttpPost("transfers")] public Task<object> Transfer(AssetService.TransferInput input, CancellationToken ct) => assets.TransferAsync(input, ct);
    [HttpGet("disposals")] public Task<object> Disposals(CancellationToken ct) => assets.DisposalsAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpPost("disposals")] public Task<object> Dispose(AssetService.DisposalInput input, CancellationToken ct) => assets.DisposeAsync(input, ct);
    public record DepreciationInput(DateTime PeriodEnd);
    [HttpPost("depreciation/run")] public Task<object> Depreciate(DepreciationInput input, CancellationToken ct) => assets.RunDepreciationAsync(input.PeriodEnd, ct);
    [HttpGet("depreciation")] public Task<object> Depreciation(CancellationToken ct) => assets.DepreciationsAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpGet("{id:guid}/history")] public Task<object> History(Guid id, CancellationToken ct) => assets.HistoryAsync(id, ct);
}

[ApiController, Authorize]
[Route("api/v1/production")]
public class ProductionController(ProductionService production) : ControllerBase
{
    [HttpGet("boms")] public Task<object> Boms(CancellationToken ct) => production.BomsAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpPost("boms")] public Task<BillOfMaterial> CreateBom(ProductionService.BomInput input, CancellationToken ct) => production.SaveBomAsync(null, input, ct);
    [HttpPut("boms/{id:guid}")] public Task<BillOfMaterial> UpdateBom(Guid id, ProductionService.BomInput input, CancellationToken ct) => production.SaveBomAsync(id, input, ct);
    [HttpGet("boms/{id:guid}/estimate")] public Task<object> Estimate(Guid id, [FromQuery] decimal quantity, CancellationToken ct) => production.CostEstimateAsync(id, quantity, ct);
    [HttpGet("orders")] public Task<object> Orders([FromQuery] bool jobOrders, CancellationToken ct) => production.OrdersAsync(QueryBuilder.FromRequest(Request), jobOrders, ct);
    [HttpGet("orders/{id:guid}")] public Task<object> Order(Guid id, CancellationToken ct) => production.GetOrderDetailsAsync(id, ct);
    [HttpPost("orders")] public Task<ProductionOrder> Create(ProductionService.OrderInput input, CancellationToken ct) => production.CreateOrderAsync(input, ct);
    [HttpPost("orders/{id:guid}/release")] public Task<object> Release(Guid id, CancellationToken ct) => production.ReleaseAsync(id, ct);
    [HttpPost("orders/{id:guid}/issue")] public Task<object> Issue(Guid id, CancellationToken ct) => production.IssueMaterialsAsync(id, ct);
    [HttpPost("orders/{id:guid}/complete")] public Task<object> Complete(Guid id, ProductionService.CompleteInput input, CancellationToken ct) => production.CompleteAsync(id, input, ct);
    [HttpPost("orders/{id:guid}/cancel")] public Task<object> Cancel(Guid id, CancellationToken ct) => production.CancelAsync(id, ct);
}

[ApiController, Authorize]
[Route("api/v1/tasks")]
public class TasksController(TaskService tasks) : ControllerBase
{
    [HttpGet] public Task<object> List(CancellationToken ct) => tasks.ListAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpGet("users")] public Task<object> Users(CancellationToken ct) => tasks.AssignableUsersAsync(ct);
    [HttpGet("{id:guid}")] public Task<object> Get(Guid id, CancellationToken ct) => tasks.GetAsync(id, ct);
    [HttpPost] public Task<object> Create(TaskService.TaskInput input, CancellationToken ct) => tasks.SaveAsync(null, input, ct);
    [HttpPut("{id:guid}")] public Task<object> Update(Guid id, TaskService.TaskInput input, CancellationToken ct) => tasks.SaveAsync(id, input, ct);
    [HttpDelete("{id:guid}")] public async Task<IActionResult> Delete(Guid id, CancellationToken ct) { await tasks.DeleteAsync(id, ct); return Ok(); }
    public record CommentInput(string Comment);
    [HttpPost("{id:guid}/comments")] public async Task<IActionResult> Comment(Guid id, CommentInput input, CancellationToken ct) { await tasks.CommentAsync(id, input.Comment, ct); return Ok(); }
    public record StatusInput(TaskState Status);
    [HttpPost("{id:guid}/status")] public async Task<IActionResult> Status(Guid id, StatusInput input, CancellationToken ct) { await tasks.SetStatusAsync(id, input.Status, ct); return Ok(); }
}

[ApiController, Authorize]
[Route("api/v1/approvals")]
public class ApprovalsController(ApprovalService approvals) : ControllerBase
{
    [HttpGet("pending")] public Task<object> Pending(CancellationToken ct) => approvals.PendingForMeAsync(ct);
    [HttpGet] public Task<object> List(CancellationToken ct) => approvals.ListAsync(QueryBuilder.FromRequest(Request), ct);
    public record ActInput(string? Comment);
    [HttpPost("{id:guid}/approve")] public async Task<IActionResult> Approve(Guid id, ActInput input, CancellationToken ct) { await approvals.ActAsync(id, true, input.Comment, ct); return Ok(); }
    [HttpPost("{id:guid}/reject")] public async Task<IActionResult> Reject(Guid id, ActInput input, CancellationToken ct) { await approvals.ActAsync(id, false, input.Comment, ct); return Ok(); }
    [HttpGet("workflows")] public Task<object> Workflows(CancellationToken ct) => approvals.WorkflowsAsync(ct);
    [HttpGet("document-types")] public IEnumerable<string> DocumentTypes() => ApprovalService.SupportedDocumentTypes;
    [HttpPost("workflows")] public Task<ApprovalWorkflow> CreateWorkflow(ApprovalService.WorkflowInput input, CancellationToken ct) => approvals.SaveWorkflowAsync(null, input, ct);
    [HttpPut("workflows/{id:guid}")] public Task<ApprovalWorkflow> UpdateWorkflow(Guid id, ApprovalService.WorkflowInput input, CancellationToken ct) => approvals.SaveWorkflowAsync(id, input, ct);
    [HttpDelete("workflows/{id:guid}")] public async Task<IActionResult> DeleteWorkflow(Guid id, CancellationToken ct) { await approvals.DeleteWorkflowAsync(id, ct); return Ok(); }
}

[ApiController, Authorize]
[Route("api/v1/notifications")]
public class NotificationsController(IAppDbContext db, ICurrentUser current) : ControllerBase
{
    [HttpGet]
    public async Task<object> List([FromQuery] bool unreadOnly = false, [FromQuery] int take = 30, CancellationToken ct = default)
    {
        var uid = current.UserId!.Value;
        var q = db.Set<Notification>().AsNoTracking().Where(n => n.UserId == uid);
        if (unreadOnly) q = q.Where(n => !n.IsRead);
        return new { items = await q.OrderByDescending(n => n.CreatedAt).Take(Math.Clamp(take, 1, 200)).ToListAsync(ct), unread = await db.Set<Notification>().CountAsync(n => n.UserId == uid && !n.IsRead, ct) };
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct)
    {
        var n = await db.Set<Notification>().FirstOrDefaultAsync(x => x.Id == id && x.UserId == current.UserId, ct) ?? throw AppException.NotFound("Notification");
        n.IsRead = true; n.ReadAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken ct)
    {
        var uid = current.UserId!.Value;
        await db.Set<Notification>().Where(n => n.UserId == uid && !n.IsRead).ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadAt, DateTime.UtcNow), ct);
        return Ok();
    }
}

[ApiController, Authorize]
[Route("api/v1/employees")]
public class EmployeesController(EmployeeService employees) : ControllerBase
{
    [HttpGet] public Task<object> List(CancellationToken ct) => employees.ListAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpGet("{id:guid}")] public Task<object> Get(Guid id, CancellationToken ct) => employees.GetAsync(id, ct);
    [HttpPost] public Task<object> Create(EmployeeService.EmployeeInput input, CancellationToken ct) => employees.SaveAsync(null, input, ct);
    [HttpPut("{id:guid}")] public Task<object> Update(Guid id, EmployeeService.EmployeeInput input, CancellationToken ct) => employees.SaveAsync(id, input, ct);
    [HttpDelete("{id:guid}")] public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) { await employees.DeactivateAsync(id, ct); return Ok(); }
    [HttpPut("{id:guid}/permissions")] public async Task<IActionResult> Permissions(Guid id, List<EmployeeService.PermissionOverride> input, CancellationToken ct) { await employees.SetUserPermissionsAsync(id, input, ct); return Ok(); }
    [HttpPost("{id:guid}/reset-password")] public async Task<object> ResetPassword(Guid id, CancellationToken ct) => new { temporaryPassword = await employees.ResetPasswordAsync(id, ct) };
}

[ApiController, Authorize]
[Route("api/v1/roles")]
public class RolesController(RoleService roles) : ControllerBase
{
    [HttpGet] public Task<object> List(CancellationToken ct) => roles.ListAsync(ct);
    [HttpGet("module-tree")] public Task<object> Tree(CancellationToken ct) => roles.ModuleTreeAsync(ct);
    [HttpPost] public Task<Role> Create(RoleService.RoleInput input, CancellationToken ct) => roles.SaveAsync(null, input, ct);
    [HttpPut("{id:guid}")] public Task<Role> Update(Guid id, RoleService.RoleInput input, CancellationToken ct) => roles.SaveAsync(id, input, ct);
    [HttpDelete("{id:guid}")] public async Task<IActionResult> Delete(Guid id, CancellationToken ct) { await roles.DeleteAsync(id, ct); return Ok(); }
}

[ApiController, Authorize]
[Route("api/v1/settings")]
public class SettingsController(OrganisationSettingsService settings) : ControllerBase
{
    [HttpGet("general")] public Task<object> General(CancellationToken ct) => settings.GetGeneralAsync(ct);
    [HttpPut("general")] public async Task<IActionResult> SaveGeneral(JsonElement body, CancellationToken ct) { await settings.UpdateGeneralAsync(body, ct); return Ok(); }
    [HttpGet("branding")] public Task<object> Branding(CancellationToken ct) => settings.GetBrandingAsync(ct);
    [HttpPut("branding")] public async Task<IActionResult> SaveBranding(JsonElement body, CancellationToken ct) { await settings.UpdateBrandingAsync(body, ct); return Ok(); }
    [HttpGet("communication")] public Task<object> Communication(CancellationToken ct) => settings.GetCommunicationAsync(ct);
    [HttpPut("communication")] public async Task<IActionResult> SaveCommunication(JsonElement body, CancellationToken ct) { await settings.UpdateCommunicationAsync(body, ct); return Ok(); }
    public record TestInput(string To);
    [HttpPost("communication/test-email")] public Task<object> TestEmail(TestInput input, CancellationToken ct) => settings.TestEmailAsync(input.To, ct);
    [HttpPost("communication/test-sms")] public Task<object> TestSms(TestInput input, CancellationToken ct) => settings.TestSmsAsync(input.To, ct);
}

[ApiController, Authorize]
[Route("api/v1/subscription")]
public class SubscriptionController(SubscriptionService subscriptions, LicenceService licences, PermissionService permissions, IAppDbContext db, ICurrentUser current, ILicenceSigner signer) : ControllerBase
{
    [HttpGet]
    public async Task<object> Status(CancellationToken ct)
    {
        await permissions.DemandAsync("subscription", PermissionAction.View, ct);
        var org = current.OrganisationId!.Value;
        var history = await db.Set<OrganisationSubscription>().AsNoTracking().Include(s => s.Plan).OrderByDescending(s => s.StartDate)
            .Select(s => new { s.Id, Plan = s.Plan!.Name, s.StartDate, s.EndDate, s.Status, s.IsCurrent, s.Notes }).ToListAsync(ct);
        var activations = await db.Set<LicenceActivation>().AsNoTracking().Where(a => a.OrganisationId == org).OrderByDescending(a => a.CreatedAt).Take(20).ToListAsync(ct);
        var plans = await db.Set<SubscriptionPlan>().AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Price)
            .Select(p => new { p.Name, p.Code, p.Price, p.Currency, p.BillingType, p.MaxUsers, p.MaxWarehouses, p.MaxProducts, p.Description, p.IsFree }).ToListAsync(ct);
        var usage = new
        {
            users = await db.Set<User>().CountAsync(u => u.OrganisationId == org && !u.IsDeleted, ct),
            products = await db.Set<Product>().CountAsync(ct),
            warehouses = await db.Set<Warehouse>().CountAsync(ct),
            branches = await db.Set<Branch>().CountAsync(ct)
        };
        return new { state = await subscriptions.GetStateAsync(org, ct), history, activations, plans, usage };
    }

    public record ActivateInput(string LicenceKey);
    [HttpPost("activate")]
    public async Task<object> Activate(ActivateInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("subscription", PermissionAction.Edit, ct);
        return await licences.ActivateAsync(input.LicenceKey, "online", ct);
    }

    [HttpPost("activate-file"), RequestSizeLimit(100_000)]
    public async Task<object> ActivateFile(IFormFile file, CancellationToken ct)
    {
        await permissions.DemandAsync("subscription", PermissionAction.Edit, ct);
        using var reader = new StreamReader(file.OpenReadStream());
        return await licences.ActivateAsync(await reader.ReadToEndAsync(ct), "offline-file", ct);
    }

    [HttpPost("verify")]
    public async Task<object> Verify(ActivateInput input, CancellationToken ct)
    {
        await permissions.CurrentAsync(ct);
        return licences.Verify(input.LicenceKey);
    }

    /// <summary>Public verification key for offline licence validation.</summary>
    [HttpGet("public-key"), AllowAnonymous]
    public IActionResult PublicKey() => Content(signer.PublicKeyPem, "application/x-pem-file");
}

[ApiController, Authorize]
[Route("api/v1/reports")]
public class ReportsController(ReportService reports, IExportService exporter, IAppDbContext db, ICurrentUser current, PermissionService permissions, IFileStorage storage) : ControllerBase
{
    [HttpGet] public async Task<object> Catalogue(CancellationToken ct) { await permissions.DemandAsync("reports", PermissionAction.View, ct); return reports.Catalogue(); }

    [HttpPost("{code}/run")]
    public Task<ReportData> Run(string code, ReportFilter filter, CancellationToken ct) => reports.RunAsync(code, filter, ct);

    [HttpPost("{code}/export")]
    public async Task<IActionResult> Export(string code, [FromQuery] string format, ReportFilter filter, CancellationToken ct)
    {
        await permissions.DemandAsync("reports", PermissionAction.Export, ct);
        var data = await reports.RunAsync(code, filter, ct);
        return await FileFor(data, format, ct);
    }

    public record CustomRunInput(string ReportCode, CustomReportConfig Config, string? Format);
    [HttpPost("custom/run")]
    public async Task<IActionResult> RunCustom(CustomRunInput input, CancellationToken ct)
    {
        var data = await reports.RunCustomAsync(input.ReportCode, input.Config, ct);
        if (string.IsNullOrEmpty(input.Format)) return Ok(data);
        await permissions.DemandAsync("report-builder", PermissionAction.Export, ct);
        return await FileFor(data, input.Format, ct);
    }

    private async Task<IActionResult> FileFor(ReportData data, string format, CancellationToken ct)
    {
        var org = await db.Set<Organisation>().AsNoTracking().FirstAsync(o => o.Id == current.OrganisationId, ct);
        var name = $"{data.Code}-{DateTime.UtcNow:yyyyMMdd-HHmm}";
        return format switch
        {
            "pdf" => File(exporter.ToPdf(data, new ExportBranding(org.Name, org.LogoUrl, org.PrimaryColor, string.Join(", ", new[] { org.Address, org.City }.Where(x => !string.IsNullOrWhiteSpace(x))), org.Gstin)), "application/pdf", name + ".pdf"),
            "csv" => File(exporter.ToCsv(data), "text/csv", name + ".csv"),
            "json" => File(JsonSerializer.SerializeToUtf8Bytes(data, InventoryManagement.API.Infrastructure.JsonOptions.Default), "application/json", name + ".json"),
            _ => File(exporter.ToXlsx(data), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name + ".xlsx")
        };
    }

    // ----- background exports for large reports -----
    public record QueueInput(string ReportCode, string Format, ReportFilter Filter);
    [HttpPost("jobs")]
    public async Task<object> Queue(QueueInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("reports", PermissionAction.Export, ct);
        var job = new ReportExportJob { ReportCode = input.ReportCode, Format = input.Format, ParametersJson = JsonSerializer.Serialize(input.Filter) };
        db.Set<ReportExportJob>().Add(job);
        await db.SaveChangesAsync(ct);
        return new { job.Id, job.Status };
    }

    [HttpGet("jobs")]
    public async Task<object> Jobs(CancellationToken ct)
    {
        await permissions.DemandAsync("reports", PermissionAction.View, ct);
        return await db.Set<ReportExportJob>().AsNoTracking().Where(j => j.CreatedBy == current.UserId).OrderByDescending(j => j.CreatedAt).Take(50)
            .Select(j => new { j.Id, j.ReportCode, j.Format, j.Status, j.FileName, j.RowCount, j.Error, j.CreatedAt, j.CompletedAt }).ToListAsync(ct);
    }

    [HttpGet("jobs/{id:guid}/download")]
    public async Task<IActionResult> DownloadJob(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("reports", PermissionAction.Export, ct);
        var j = await db.Set<ReportExportJob>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.CreatedBy == current.UserId && x.Status == JobStatus.Completed, ct) ?? throw AppException.NotFound("Export");
        var stream = await storage.OpenAsync(j.StoragePath!, ct) ?? throw AppException.NotFound("Export file");
        return File(stream, "application/octet-stream", j.FileName);
    }

    // ----- saved custom report templates -----
    [HttpGet("templates")]
    public async Task<object> Templates(CancellationToken ct)
    {
        var access = await permissions.DemandAsync("report-builder", PermissionAction.View, ct);
        return await db.Set<ReportTemplate>().AsNoTracking().Where(t => t.IsShared || t.CreatedBy == access.UserId).OrderBy(t => t.Name).ToListAsync(ct);
    }

    [HttpPost("templates")]
    public async Task<object> SaveTemplate(JsonElement body, [FromQuery] Guid? id, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("report-builder", id is null ? PermissionAction.Add : PermissionAction.Edit, ct);
        var t = id is null ? new ReportTemplate() : await db.Set<ReportTemplate>().FirstOrDefaultAsync(x => x.Id == id && x.CreatedBy == access.UserId, ct) ?? throw AppException.NotFound("Template");
        EntityPatcher.Apply(t, body, new[] { "LastRunAt" });
        if (body.TryGetProperty("config", out var cfg)) t.ConfigJson = cfg.GetRawText();
        if (string.IsNullOrWhiteSpace(t.Name) || string.IsNullOrWhiteSpace(t.ReportCode)) throw AppException.Validation("name", "Name and base report are required.");
        if (t.Schedule is not ("None" or "Daily" or "Weekly" or "Monthly")) throw AppException.Validation("schedule", "Schedule must be None, Daily, Weekly or Monthly.");
        t.NextRunAt = t.Schedule == "None" ? null : t.NextRunAt ?? DateTime.UtcNow;
        if (id is null) db.Set<ReportTemplate>().Add(t);
        await db.SaveChangesAsync(ct);
        return t;
    }

    [HttpDelete("templates/{id:guid}")]
    public async Task<IActionResult> DeleteTemplate(Guid id, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("report-builder", PermissionAction.Delete, ct);
        var t = await db.Set<ReportTemplate>().FirstOrDefaultAsync(x => x.Id == id && x.CreatedBy == access.UserId, ct) ?? throw AppException.NotFound("Template");
        db.Set<ReportTemplate>().Remove(t);
        await db.SaveChangesAsync(ct);
        return Ok();
    }
}

[ApiController, Authorize]
[Route("api/v1/tally")]
public class TallyController(TallyService tally) : ControllerBase
{
    [HttpGet("settings")] public Task<IntegrationSetting> Settings(CancellationToken ct) => tally.GetSettingsAsync(ct);
    [HttpPut("settings")] public Task<IntegrationSetting> Save(JsonElement body, CancellationToken ct) => tally.SaveSettingsAsync(body, ct);
    [HttpPost("test")] public Task<object> Test(CancellationToken ct) => tally.TestConnectionAsync(ct);
    [HttpGet("compatibility")] public object Compatibility() => TallyService.CompatibilityReport;
    [HttpGet("masters/{type}")] public Task<object> Masters(string type, CancellationToken ct) => tally.FetchMastersAsync(type, ct);
    [HttpGet("mappings")] public Task<object> Mappings(CancellationToken ct) => tally.MappingsAsync(ct);
    [HttpPut("mappings")] public async Task<IActionResult> SaveMappings(List<TallyService.MappingInput> input, CancellationToken ct) { await tally.SaveMappingsAsync(input, ct); return Ok(); }
    public record SyncInput(string Type, List<Guid>? Ids, bool Force);
    [HttpPost("sync")] public Task<object> Sync(SyncInput input, CancellationToken ct) => tally.SyncAsync(input.Type, input.Ids, input.Force, true, ct);
    [HttpGet("logs")] public Task<object> Logs(CancellationToken ct) => tally.LogsAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string type, [FromQuery] string format = "xml", [FromQuery] DateTime? dateFrom = null, [FromQuery] DateTime? dateTo = null, CancellationToken ct = default)
    {
        var (content, name, contentType) = await tally.ExportFileAsync(type, format, dateFrom, dateTo, ct);
        return File(content, contentType, name);
    }
}

[ApiController, Authorize]
[Route("api/v1/backups")]
public class OrganisationBackupsController(BackupService backups, PermissionService permissions, ICurrentUser current) : ControllerBase
{
    [HttpGet] public async Task<object> List(CancellationToken ct) { await permissions.DemandAsync("backups", PermissionAction.View, ct); return await backups.ListAsync(current.OrganisationId, ct); }
    [HttpPost("export")] public async Task<BackupRecord> Export(CancellationToken ct) { await permissions.DemandAsync("backups", PermissionAction.Add, ct); return await backups.OrganisationExportAsync(current.OrganisationId!.Value, ct); }
    [HttpPost("{id:guid}/verify")] public async Task<BackupRecord> Verify(Guid id, CancellationToken ct) { await permissions.DemandAsync("backups", PermissionAction.View, ct); return await backups.VerifyAsync(id, current.OrganisationId, ct); }
    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("backups", PermissionAction.Export, ct);
        var (path, name) = await backups.GetFileAsync(id, current.OrganisationId, ct);
        return PhysicalFile(path, "application/zip", name);
    }
}

[ApiController, Authorize]
[Route("api/v1/audit-logs")]
public class AuditLogsController(IAppDbContext db, PermissionService permissions, ICurrentUser current) : ControllerBase
{
    [HttpGet]
    public async Task<object> List(CancellationToken ct)
    {
        await permissions.DemandAsync("audit-logs", PermissionAction.View, ct);
        var q = QueryBuilder.FromRequest(Request);
        var query = db.Set<AuditLog>().AsNoTracking().Where(a => a.OrganisationId == current.OrganisationId).SearchIn(q.Search, "Action", "EntityType", "UserName", "EntityId").ApplyFilters(q.Filters);
        if (q.DateFrom is { } f) query = query.Where(a => a.CreatedAt >= f);
        if (q.DateTo is { } t) query = query.Where(a => a.CreatedAt < t.AddDays(1));
        return await query.OrderByDescending(a => a.CreatedAt).ToPagedAsync(q, ct);
    }
}

/// <summary>Uploads with type/size/content validation and tenant-scoped access.</summary>
[ApiController, Authorize]
[Route("api/v1/files")]
public class FilesController(IAppDbContext db, IFileStorage storage, ICurrentUser current, ITenantContext tenant, PermissionService permissions) : ControllerBase
{
    private static readonly HashSet<string> PublicTypes = new() { "OrganisationLogo", "OrganisationFavicon", "ProductImage", "CategoryImage", "ProfileImage", "EmployeePhoto" };
    private static readonly Dictionary<string, string> ImageTypes = new() { [".png"] = "image/png", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".gif"] = "image/gif", [".webp"] = "image/webp", [".ico"] = "image/x-icon" };
    private static readonly Dictionary<string, string> DocTypes = new()
    {
        [".pdf"] = "application/pdf", [".doc"] = "application/msword", [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xls"] = "application/vnd.ms-excel", [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", [".csv"] = "text/csv", [".txt"] = "text/plain"
    };

    public class UploadForm
    {
        public IFormFile? File { get; set; }
        public string EntityType { get; set; } = "";
        public Guid? EntityId { get; set; }
    }

    [HttpPost, RequestSizeLimit(21_000_000), Consumes("multipart/form-data")]
    public async Task<object> Upload([FromForm] UploadForm form, CancellationToken ct)
    {
        var file = form.File!; var entityType = form.EntityType; var entityId = form.EntityId;
        var access = await permissions.CurrentAsync(ct);
        if (form.File is null || file.Length == 0) throw AppException.Validation("file", "Choose a file.");
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var isImage = ImageTypes.ContainsKey(ext);
        if (!isImage && !DocTypes.ContainsKey(ext)) throw AppException.Validation("file", "File type not allowed. Allowed: images (png, jpg, gif, webp, ico) and documents (pdf, doc, docx, xls, xlsx, csv, txt).");
        if (PublicTypes.Contains(entityType) && !isImage) throw AppException.Validation("file", "Only image files are allowed here.");
        var max = isImage ? 5_000_000 : 20_000_000;
        if (file.Length > max) throw AppException.Validation("file", $"File too large (max {max / 1_000_000} MB).");
        await using var stream = file.OpenReadStream();
        var head = new byte[8];
        var read = await stream.ReadAsync(head, ct);
        stream.Position = 0;
        if (!MagicMatches(ext, head, read)) throw AppException.Validation("file", "File content does not match its extension.");

        if (access.Subscription is { } sub && access.OrganisationId is { } orgId)
        {
            var planLimit = await db.Set<SubscriptionPlan>().Where(p => p.Code == sub.PlanCode).Select(p => p.StorageLimitMb).FirstOrDefaultAsync(ct);
            var used = await db.Set<Attachment>().SumAsync(a => (long?)a.SizeBytes, ct) ?? 0;
            if (planLimit > 0 && used + file.Length > planLimit * 1024L * 1024L) throw new AppException($"Storage limit of {planLimit} MB reached for your plan.", 402, "PLAN_LIMIT_REACHED");
        }
        if (access.OrganisationId is null && !access.Permissions.ContainsKey("root.organisations")) throw AppException.Forbidden();
        var contentType = isImage ? ImageTypes[ext] : DocTypes[ext];
        var stored = await storage.SaveAsync(access.OrganisationId, entityType, file.FileName, stream, contentType, ct);
        var att = new Attachment
        {
            OrganisationId = access.OrganisationId ?? Guid.Empty, EntityType = entityType, EntityId = entityId ?? Guid.Empty,
            FileName = Path.GetFileName(file.FileName), StoragePath = stored.StoragePath, ContentType = contentType, SizeBytes = stored.Size
        };
        if (access.OrganisationId is null)
        {
            // Platform admins upload branding for an organisation they manage (entityId = organisation id).
            if (entityId is null || !await db.Set<Organisation>().AnyAsync(o => o.Id == entityId, ct)) throw AppException.Validation("entityId", "Organisation required.");
            att.OrganisationId = entityId.Value;
            using var _ = tenant.BeginPlatformScope();
            db.Set<Attachment>().Add(att);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            db.Set<Attachment>().Add(att);
            if (entityType == "ProductImage" && entityId is { } pid && await db.Set<Product>().AnyAsync(p => p.Id == pid, ct))
            {
                var url = $"/api/v1/files/public/{att.Id}";
                var hasPrimary = await db.Set<ProductImage>().AnyAsync(i => i.ProductId == pid, ct);
                db.Set<ProductImage>().Add(new ProductImage { ProductId = pid, Url = url, IsPrimary = !hasPrimary });
                if (!hasPrimary) (await db.Set<Product>().FirstAsync(p => p.Id == pid, ct)).ImageUrl = url;
            }
            await db.SaveChangesAsync(ct);
        }
        return new { att.Id, att.FileName, att.SizeBytes, att.ContentType, url = PublicTypes.Contains(entityType) ? $"/api/v1/files/public/{att.Id}" : $"/api/v1/files/{att.Id}" };
    }

    private static bool MagicMatches(string ext, byte[] h, int n)
    {
        if (n < 4) return ext is ".txt" or ".csv";
        return ext switch
        {
            ".png" => h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47,
            ".jpg" or ".jpeg" => h[0] == 0xFF && h[1] == 0xD8,
            ".gif" => h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46,
            ".webp" => h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46,
            ".ico" => h[0] == 0 && h[1] == 0 && h[2] == 1,
            ".pdf" => h[0] == 0x25 && h[1] == 0x50 && h[2] == 0x44 && h[3] == 0x46,
            ".docx" or ".xlsx" => h[0] == 0x50 && h[1] == 0x4B,
            ".doc" or ".xls" => h[0] == 0xD0 && h[1] == 0xCF,
            _ => true
        };
    }

    [HttpGet]
    public async Task<object> List([FromQuery] string entityType, [FromQuery] Guid entityId, CancellationToken ct)
    {
        await permissions.CurrentAsync(ct);
        return await db.Set<Attachment>().AsNoTracking().Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .Select(a => new { a.Id, a.FileName, a.SizeBytes, a.ContentType, a.CreatedAt }).ToListAsync(ct);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        await permissions.CurrentAsync(ct);
        var att = await db.Set<Attachment>().AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw AppException.NotFound("File");
        var stream = await storage.OpenAsync(att.StoragePath, ct) ?? throw AppException.NotFound("File");
        return File(stream, att.ContentType, att.FileName);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await permissions.CurrentAsync(ct);
        var att = await db.Set<Attachment>().FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw AppException.NotFound("File");
        if (att.CreatedBy != current.UserId && !(await permissions.CurrentAsync(ct)).IsOrganisationAdmin) throw AppException.Forbidden("Only the uploader or an administrator can delete this file.");
        db.Set<Attachment>().Remove(att);
        foreach (var img in await db.Set<ProductImage>().Where(i => i.Url.EndsWith(id.ToString())).ToListAsync(ct)) db.Set<ProductImage>().Remove(img);
        await db.SaveChangesAsync(ct);
        await storage.DeleteAsync(att.StoragePath, ct);
        return Ok();
    }

    /// <summary>Non-sensitive images (logos, product images) for use in &lt;img&gt; tags.</summary>
    [HttpGet("public/{id:guid}"), AllowAnonymous, ResponseCache(Duration = 3600)]
    public async Task<IActionResult> Public(Guid id, CancellationToken ct)
    {
        using var _ = tenant.BeginPlatformScope();
        var att = await db.Set<Attachment>().AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct);
        if (att is null || !PublicTypes.Contains(att.EntityType)) return NotFound();
        var stream = await storage.OpenAsync(att.StoragePath, ct);
        return stream is null ? NotFound() : File(stream, att.ContentType);
    }
}
