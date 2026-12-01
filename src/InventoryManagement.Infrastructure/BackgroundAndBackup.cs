using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace InventoryManagement.Infrastructure;

/// <summary>ICurrentUser from the HTTP context, with support for impersonation inside background jobs.</summary>
public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private Guid? _userId, _orgId; private UserType? _type; private string? _name; private bool _impersonating;

    public void Impersonate(Guid? userId, Guid? orgId, UserType type, string name)
    {
        _impersonating = true; _userId = userId; _orgId = orgId; _type = type; _name = name;
    }

    private System.Security.Claims.ClaimsPrincipal? P => accessor.HttpContext?.User;
    public bool IsAuthenticated => _impersonating || P?.Identity?.IsAuthenticated == true;
    public Guid? UserId => _impersonating ? _userId : Guid.TryParse(P?.FindFirst("sub")?.Value ?? P?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var g) ? g : null;
    public Guid? OrganisationId => _impersonating ? _orgId : Guid.TryParse(P?.FindFirst("org")?.Value, out var g) ? g : null;
    public UserType? UserType => _impersonating ? _type : int.TryParse(P?.FindFirst("utype")?.Value, out var t) ? (UserType)t : null;
    public string? UserName => _impersonating ? _name : P?.FindFirst("name")?.Value;
    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => accessor.HttpContext?.Request.Headers.UserAgent.ToString();
}

public class BackupService(IAppDbContext db, IConfiguration config, ITenantContext tenant, ICurrentUser current, ILogger<BackupService> logger)
{
    private string Dir => Path.Combine(AppPaths.DataRoot(config), "backups");

    public async Task<object> ListAsync(Guid? organisationId, CancellationToken ct)
    {
        using var _ = tenant.BeginPlatformScope();
        var q = db.Set<BackupRecord>().AsNoTracking();
        // Organisations only ever see their own exports.
        q = organisationId is null ? q : q.Where(b => b.OrganisationId == organisationId);
        return await q.OrderByDescending(b => b.CreatedAt).Take(200).ToListAsync(ct);
    }

    public async Task<BackupRecord> PlatformBackupAsync(string? notes, CancellationToken ct)
    {
        Directory.CreateDirectory(Dir);
        var cs = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
        var file = $"platform-{DateTime.UtcNow:yyyyMMdd-HHmmss}.dump";
        var path = Path.Combine(Dir, file);
        var record = new BackupRecord { Type = BackupType.PlatformDatabase, FileName = file, StoragePath = path, Status = JobStatus.Running, Notes = notes };
        using (tenant.BeginPlatformScope()) { db.Set<BackupRecord>().Add(record); await db.SaveChangesAsync(ct); }
        try
        {
            var pgDump = config["Backup:PgDumpPath"] ?? "pg_dump";
            var psi = new ProcessStartInfo(pgDump) { RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false };
            foreach (var a in new[] { "-h", cs.Host!, "-p", cs.Port.ToString(), "-U", cs.Username!, "-d", cs.Database!, "-F", "c", "-f", path }) psi.ArgumentList.Add(a);
            psi.Environment["PGPASSWORD"] = cs.Password ?? "";
            using var p = Process.Start(psi) ?? throw new InvalidOperationException("Could not start pg_dump.");
            var err = await p.StandardError.ReadToEndAsync(ct);
            await p.WaitForExitAsync(ct);
            if (p.ExitCode != 0) throw new InvalidOperationException($"pg_dump failed ({p.ExitCode}): {err}");
            record.SizeBytes = new FileInfo(path).Length;
            record.Checksum = await ChecksumAsync(path, ct);
            record.Status = JobStatus.Completed;
        }
        catch (Exception ex)
        {
            record.Status = JobStatus.Failed;
            record.Error = ex is System.ComponentModel.Win32Exception ? "pg_dump was not found. Install PostgreSQL client tools or set Backup:PgDumpPath." : ex.Message;
            logger.LogError(ex, "Platform backup failed");
        }
        using (tenant.BeginPlatformScope()) await db.SaveChangesAsync(ct);
        return record;
    }

    /// <summary>Exports all tenant-owned data of one organisation as JSON files in a zip archive.</summary>
    public async Task<BackupRecord> OrganisationExportAsync(Guid organisationId, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.Combine(Dir, organisationId.ToString()));
        var file = $"org-export-{DateTime.UtcNow:yyyyMMdd-HHmmss}.zip";
        var path = Path.Combine(Dir, organisationId.ToString(), file);
        var record = new BackupRecord { OrganisationId = organisationId, Type = BackupType.OrganisationExport, FileName = file, StoragePath = path, Status = JobStatus.Running };
        using (tenant.BeginPlatformScope()) { db.Set<BackupRecord>().Add(record); await db.SaveChangesAsync(ct); }
        try
        {
            using (tenant.BeginOrganisationScope(organisationId))
            await using (var fs = File.Create(path))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                var types = typeof(BaseEntity).Assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && typeof(ITenantEntity).IsAssignableFrom(t)).OrderBy(t => t.Name);
                var manifest = new Dictionary<string, int>();
                foreach (var type in types)
                {
                    var method = typeof(BackupService).GetMethod(nameof(ExportSet), BindingFlags.NonPublic | BindingFlags.Instance)!.MakeGenericMethod(type);
                    var rows = await (Task<List<object>>)method.Invoke(this, new object[] { ct })!;
                    manifest[type.Name] = rows.Count;
                    var entry = zip.CreateEntry($"{type.Name}.json", CompressionLevel.Optimal);
                    await using var es = entry.Open();
                    await JsonSerializer.SerializeAsync(es, rows, new JsonSerializerOptions { WriteIndented = false, ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles }, ct);
                }
                var org = await db.Set<Organisation>().AsNoTracking().FirstAsync(o => o.Id == organisationId, ct);
                var m = zip.CreateEntry("manifest.json");
                await using var ms = m.Open();
                await JsonSerializer.SerializeAsync(ms, new { organisation = org.Name, org.Code, exportedAt = DateTime.UtcNow, exportedBy = current.UserName, tables = manifest }, cancellationToken: ct);
            }
            record.SizeBytes = new FileInfo(path).Length;
            record.Checksum = await ChecksumAsync(path, ct);
            record.Status = JobStatus.Completed;
        }
        catch (Exception ex) { record.Status = JobStatus.Failed; record.Error = ex.Message; logger.LogError(ex, "Organisation export failed"); }
        using (tenant.BeginPlatformScope()) await db.SaveChangesAsync(ct);
        return record;
    }

    private async Task<List<object>> ExportSet<T>(CancellationToken ct) where T : class =>
        (await db.Set<T>().AsNoTracking().IgnoreQueryFilters(new[] { "SoftDelete" }).ToListAsync(ct)).Cast<object>().ToList();

    public async Task<BackupRecord> VerifyAsync(Guid id, Guid? organisationId, CancellationToken ct)
    {
        using var _ = tenant.BeginPlatformScope();
        var r = await db.Set<BackupRecord>().FirstOrDefaultAsync(b => b.Id == id && (organisationId == null || b.OrganisationId == organisationId), ct) ?? throw AppException.NotFound("Backup");
        var ok = File.Exists(r.StoragePath) && await ChecksumAsync(r.StoragePath, ct) == r.Checksum;
        if (ok && r.Type == BackupType.OrganisationExport)
        {
            try
            {
                using var zip = ZipFile.OpenRead(r.StoragePath);
                foreach (var e in zip.Entries) { await using var s = e.Open(); using var _d = await JsonDocument.ParseAsync(s, cancellationToken: ct); }
            }
            catch { ok = false; }
        }
        else if (ok && r.Type == BackupType.PlatformDatabase)
        {
            try
            {
                var psi = new ProcessStartInfo(config["Backup:PgRestorePath"] ?? "pg_restore") { RedirectStandardOutput = true, RedirectStandardError = true };
                psi.ArgumentList.Add("--list"); psi.ArgumentList.Add(r.StoragePath);
                using var p = Process.Start(psi)!;
                await p.StandardOutput.ReadToEndAsync(ct);
                await p.WaitForExitAsync(ct);
                ok = p.ExitCode == 0;
            }
            catch { /* checksum already verified */ }
        }
        r.VerifiedAt = DateTime.UtcNow;
        r.VerificationPassed = ok;
        await db.SaveChangesAsync(ct);
        return r;
    }

    public async Task<(string path, string fileName)> GetFileAsync(Guid id, Guid? organisationId, CancellationToken ct)
    {
        using var _ = tenant.BeginPlatformScope();
        var r = await db.Set<BackupRecord>().AsNoTracking().FirstOrDefaultAsync(b => b.Id == id && (organisationId == null || b.OrganisationId == organisationId), ct) ?? throw AppException.NotFound("Backup");
        if (!File.Exists(r.StoragePath)) throw AppException.NotFound("Backup file");
        return (r.StoragePath, r.FileName);
    }

    public async Task<int> CleanupAsync(int retentionDays, CancellationToken ct)
    {
        using var _ = tenant.BeginPlatformScope();
        var cutoff = DateTime.UtcNow.AddDays(-retentionDays);
        var old = await db.Set<BackupRecord>().Where(b => b.CreatedAt < cutoff && b.Type == BackupType.PlatformDatabase).ToListAsync(ct);
        foreach (var b in old) { try { if (File.Exists(b.StoragePath)) File.Delete(b.StoragePath); } catch { } b.Notes = (b.Notes + " [file removed by retention policy]").Trim(); }
        await db.SaveChangesAsync(ct);
        return old.Count;
    }

    private static async Task<string> ChecksumAsync(string path, CancellationToken ct)
    {
        await using var fs = File.OpenRead(path);
        return Convert.ToHexString(await SHA256.HashDataAsync(fs, ct));
    }
}

/// <summary>Scheduled operations: subscription status & expiry alerts, low-stock / expiry alerts, task & asset reminders,
/// scheduled reports, Tally auto-sync and scheduled platform backups.</summary>
public class ScheduledJobsService(IServiceProvider services, ILogger<ScheduledJobsService> logger, IConfiguration config) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(config.GetValue("Jobs:IntervalMinutes", 15));
        await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnceAsync(stoppingToken); }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested) { logger.LogError(ex, "Scheduled jobs failed"); }
            await Task.Delay(interval, stoppingToken);
        }
    }

    public async Task RunOnceAsync(CancellationToken ct)
    {
        List<Guid> orgIds;
        using (var scope = services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
            var installed = await db.Set<SystemSetting>().AnyAsync(s => s.Key == SettingKeys.Installed && s.Value == "true", ct);
            if (!installed) return;
            orgIds = await db.Set<Organisation>().Where(o => !o.IsDeleted && o.Status == OrganisationStatus.Active).Select(o => o.Id).ToListAsync(ct);
            await PlatformBackupIfDueAsync(scope.ServiceProvider, ct);
        }
        foreach (var orgId in orgIds)
        {
            using var scope = services.CreateScope();
            try { await RunForOrganisationAsync(scope.ServiceProvider, orgId, ct); }
            catch (Exception ex) { logger.LogError(ex, "Scheduled jobs failed for organisation {Org}", orgId); }
        }
    }

    private static async Task PlatformBackupIfDueAsync(IServiceProvider sp, CancellationToken ct)
    {
        var settings = sp.GetRequiredService<SystemSettingsService>();
        if (!int.TryParse(await settings.GetAsync(SettingKeys.BackupScheduleHours, ct), out var hours) || hours <= 0) return;
        var db = sp.GetRequiredService<IAppDbContext>();
        var tenant = sp.GetRequiredService<ITenantContext>();
        using var _ = tenant.BeginPlatformScope();
        var last = await db.Set<BackupRecord>().Where(b => b.Type == BackupType.PlatformDatabase && b.Status == JobStatus.Completed).MaxAsync(b => (DateTime?)b.CreatedAt, ct);
        if (last is not null && last > DateTime.UtcNow.AddHours(-hours)) return;
        var backup = sp.GetRequiredService<BackupService>();
        await backup.PlatformBackupAsync("Scheduled backup", ct);
        if (int.TryParse(await settings.GetAsync(SettingKeys.BackupRetentionDays, ct), out var days) && days > 0) await backup.CleanupAsync(days, ct);
    }

    private async Task RunForOrganisationAsync(IServiceProvider sp, Guid orgId, CancellationToken ct)
    {
        var db = sp.GetRequiredService<IAppDbContext>();
        var tenant = sp.GetRequiredService<ITenantContext>();
        var notifier = sp.GetRequiredService<NotificationService>();
        var subs = sp.GetRequiredService<SubscriptionService>();
        using var _ = tenant.BeginOrganisationScope(orgId);
        var today = DateTime.UtcNow.Date.ToString("yyyyMMdd");
        var admins = await db.Set<User>().Where(u => u.OrganisationId == orgId && u.IsOrganisationOwner && u.IsActive).Select(u => u.Id).ToListAsync(ct);

        // Subscription status & expiry alerts
        var state = await subs.GetStateAsync(orgId, ct);
        var sub = await db.Set<OrganisationSubscription>().FirstOrDefaultAsync(s => s.IsCurrent, ct);
        if (sub is not null && sub.Status is not SubscriptionStatus.Cancelled && sub.Status != state.Status && state.Status is SubscriptionStatus.Expired or SubscriptionStatus.Grace or SubscriptionStatus.Active)
        {
            sub.Status = state.Status;
            await db.SaveChangesAsync(ct);
            sp.GetRequiredService<PermissionService>().InvalidateOrganisation(orgId);
        }
        if (state.EndDate is not null && state.DaysRemaining is > 0 and <= 7)
            await notifier.NotifyAsync(admins, NotificationType.Subscription, "Subscription expiring soon", state.Message, "/app/subscription", orgId, $"sub-exp-{today}", sendEmail: true, ct: ct);
        if (state.Status is SubscriptionStatus.Expired or SubscriptionStatus.Grace)
            await notifier.NotifyAsync(admins, NotificationType.Subscription, "Subscription expired", state.Message, "/app/subscription", orgId, $"sub-expired-{today}", sendEmail: true, ct: ct);
        if (!state.CanWrite) return;

        // Low stock alerts
        var stockUsers = await notifier.UsersWithModuleAsync(orgId, "reorder", PermissionAction.View, ct);
        var low = await db.Set<StockBalance>().GroupBy(b => b.ProductId).Select(g => new { g.Key, Qty = g.Sum(x => x.Quantity) })
            .Join(db.Set<Product>(), s => s.Key, p => p.Id, (s, p) => new { p.Id, p.Name, s.Qty, p.ReorderLevel, p.MinimumStock })
            .Where(x => x.ReorderLevel > 0 && x.Qty <= x.ReorderLevel).ToListAsync(ct);
        foreach (var p in low)
            await notifier.NotifyAsync(stockUsers, NotificationType.LowStock, "Low stock alert", $"{p.Name}: {p.Qty:0.###} left (reorder level {p.ReorderLevel:0.###}).", "/app/reorder", orgId, $"low-{p.Id}-{today}", ct: ct);

        // Expiry alerts
        var settings = await db.Set<OrganisationSettings>().FirstAsync(ct);
        var horizon = DateTime.UtcNow.AddDays(settings.ExpiryAlertDays);
        var expiring = await db.Set<StockBatch>().Include(b => b.Product).Where(b => b.QuantityAvailable > 0 && b.ExpiryDate != null && b.ExpiryDate <= horizon).ToListAsync(ct);
        foreach (var b in expiring)
            await notifier.NotifyAsync(stockUsers, NotificationType.Expiry, "Batch expiring", $"{b.Product!.Name} batch {b.BatchNo} expires {b.ExpiryDate:dd-MMM-yyyy} ({b.QuantityAvailable:0.###} in stock).", "/app/batches", orgId, $"exp-{b.Id}-{today}", ct: ct);

        // Task reminders (overdue or due within 24h)
        var dueSoon = await db.Set<TaskItem>().Include(t => t.Assignments).Where(t => t.DueDate != null && t.DueDate <= DateTime.UtcNow.AddDays(1) && t.Status != TaskState.Completed && t.Status != TaskState.Cancelled).ToListAsync(ct);
        foreach (var t in dueSoon)
            await notifier.NotifyAsync(t.Assignments.Select(a => a.UserId), NotificationType.Task, t.DueDate < DateTime.UtcNow ? "Task overdue" : "Task due soon", $"{t.Title} – due {t.DueDate:dd-MMM-yyyy HH:mm}", "/app/tasks?open=" + t.Id, orgId, $"task-{t.Id}-{today}", sendEmail: true, ct: ct);

        // Asset return reminders
        var returns = await db.Set<AssetAssignment>().Include(a => a.Asset).Include(a => a.Employee).Where(a => a.IsActive && a.ExpectedReturnDate != null && a.ExpectedReturnDate <= DateTime.UtcNow.AddDays(2)).ToListAsync(ct);
        foreach (var a in returns)
        {
            var targets = new List<Guid>(admins);
            if (a.Employee?.UserId is { } uid) targets.Add(uid);
            await notifier.NotifyAsync(targets, NotificationType.AssetReturn, "Asset return due", $"{a.Asset!.Name} ({a.Asset.AssetCode}) assigned to {a.Employee?.FullName} is due back {a.ExpectedReturnDate:dd-MMM-yyyy}.", "/app/asset-assignments", orgId, $"asset-{a.Id}-{today}", ct: ct);
        }

        await RunScheduledReportsAsync(sp, orgId, ct);

        // Tally automatic sync
        var tally = await db.Set<IntegrationSetting>().FirstOrDefaultAsync(s => s.Provider == "Tally" && s.IsEnabled && s.AutoSync, ct);
        if (tally is not null && (tally.LastSyncAt is null || tally.LastSyncAt < DateTime.UtcNow.AddMinutes(-tally.SyncIntervalMinutes)))
        {
            var owner = await db.Set<User>().FirstOrDefaultAsync(u => u.OrganisationId == orgId && u.IsOrganisationOwner, ct);
            if (owner is not null)
            {
                ((CurrentUser)sp.GetRequiredService<ICurrentUser>()).Impersonate(owner.Id, orgId, UserType.OrganisationUser, "system:tally-sync");
                var svc = sp.GetRequiredService<TallyService>();
                foreach (var type in TallyService.SyncableTypes)
                    try { await svc.SyncAsync(type, null, false, false, ct); } catch (Exception ex) { logger.LogWarning(ex, "Tally auto-sync failed for {Type}", type); }
            }
        }
    }

    private async Task RunScheduledReportsAsync(IServiceProvider sp, Guid orgId, CancellationToken ct)
    {
        var db = sp.GetRequiredService<IAppDbContext>();
        var due = await db.Set<ReportTemplate>().Where(r => r.Schedule != "None" && (r.NextRunAt == null || r.NextRunAt <= DateTime.UtcNow)).ToListAsync(ct);
        foreach (var t in due)
        {
            if (t.CreatedBy is null) continue;
            var creator = await db.Set<User>().FirstOrDefaultAsync(u => u.Id == t.CreatedBy, ct);
            if (creator is null) continue;
            ((CurrentUser)sp.GetRequiredService<ICurrentUser>()).Impersonate(creator.Id, orgId, creator.UserType, creator.Username);
            db.Set<ReportExportJob>().Add(new ReportExportJob { ReportCode = t.ReportCode, Format = t.ScheduleFormat, ParametersJson = JsonSerializer.Serialize(new { templateId = t.Id, recipients = t.Recipients }), CreatedBy = creator.Id, OrganisationId = orgId });
            t.LastRunAt = DateTime.UtcNow;
            t.NextRunAt = t.Schedule switch { "Daily" => DateTime.UtcNow.Date.AddDays(1).AddHours(6), "Weekly" => DateTime.UtcNow.Date.AddDays(7).AddHours(6), _ => DateTime.UtcNow.Date.AddMonths(1).AddHours(6) };
            await db.SaveChangesAsync(ct);
        }
    }
}

/// <summary>Processes queued report exports (large reports / scheduled reports) in the background.</summary>
public class ReportExportWorker(IServiceProvider services, ILogger<ReportExportWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessAsync(stoppingToken); }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested) { logger.LogError(ex, "Report export worker error"); }
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    public async Task ProcessAsync(CancellationToken ct)
    {
        ReportExportJob? job;
        using (var scope = services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
            using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().BeginPlatformScope();
            job = await db.Set<ReportExportJob>().Where(j => j.Status == JobStatus.Queued).OrderBy(j => j.CreatedAt).FirstOrDefaultAsync(ct);
            if (job is null) return;
            job.Status = JobStatus.Running;
            await db.SaveChangesAsync(ct);
        }
        using var work = services.CreateScope();
        var sp = work.ServiceProvider;
        var wdb = sp.GetRequiredService<IAppDbContext>();
        var tenant = sp.GetRequiredService<ITenantContext>();
        using var orgScope = tenant.BeginOrganisationScope(job.OrganisationId);
        var j = await wdb.Set<ReportExportJob>().FirstAsync(x => x.Id == job.Id, ct);
        try
        {
            var user = await wdb.Set<User>().FirstAsync(u => u.Id == j.CreatedBy, ct);
            ((CurrentUser)sp.GetRequiredService<ICurrentUser>()).Impersonate(user.Id, j.OrganisationId, user.UserType, user.Username);
            var reports = sp.GetRequiredService<ReportService>();
            var exporter = sp.GetRequiredService<IExportService>();
            using var p = JsonDocument.Parse(j.ParametersJson);
            ReportData data;
            string? recipients = null;
            if (p.RootElement.TryGetProperty("templateId", out var tid))
            {
                var template = await wdb.Set<ReportTemplate>().FirstAsync(t => t.Id == tid.GetGuid(), ct);
                recipients = template.Recipients;
                var cfg = JsonSerializer.Deserialize<CustomReportConfig>(template.ConfigJson, EntityPatcher.JsonOptions) ?? new CustomReportConfig();
                data = await reports.RunCustomAsync(template.ReportCode, cfg, ct);
                data.Title = template.Name;
            }
            else data = await reports.RunAsync(j.ReportCode, JsonSerializer.Deserialize<ReportFilter>(j.ParametersJson, EntityPatcher.JsonOptions) ?? new ReportFilter(), ct);
            var org = await wdb.Set<Organisation>().FirstAsync(o => o.Id == j.OrganisationId, ct);
            var bytes = j.Format switch
            {
                "pdf" => exporter.ToPdf(data, new ExportBranding(org.Name, org.LogoUrl, org.PrimaryColor, org.Address, org.Gstin)),
                "csv" => exporter.ToCsv(data),
                "json" => JsonSerializer.SerializeToUtf8Bytes(data),
                _ => exporter.ToXlsx(data)
            };
            var storage = sp.GetRequiredService<IFileStorage>();
            var fileName = $"{j.ReportCode}-{DateTime.UtcNow:yyyyMMddHHmm}.{(j.Format == "xlsx" ? "xlsx" : j.Format)}";
            var stored = await storage.SaveAsync(j.OrganisationId, "reports", fileName, new MemoryStream(bytes), "application/octet-stream", ct);
            j.StoragePath = stored.StoragePath; j.FileName = fileName; j.RowCount = data.Rows.Count; j.Status = JobStatus.Completed; j.CompletedAt = DateTime.UtcNow;
            await wdb.SaveChangesAsync(ct);
            await sp.GetRequiredService<NotificationService>().NotifyAsync(new[] { user.Id }, NotificationType.Success, "Report ready", $"{data.Title} ({data.Rows.Count} rows) is ready to download.", "/app/reports?tab=exports", j.OrganisationId, ct: ct);
            if (!string.IsNullOrWhiteSpace(recipients))
            {
                var email = sp.GetRequiredService<IEmailSender>();
                foreach (var to in recipients.Split(',', ';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    try { await email.SendAsync(j.OrganisationId, new EmailMessage(to, $"Scheduled report: {data.Title}", $"<p>The scheduled report <b>{data.Title}</b> ({data.Rows.Count} rows) was generated. Download it from Reports › Exports.</p>"), ct); }
                    catch (Exception ex) { logger.LogWarning(ex, "Scheduled report email failed"); }
            }
        }
        catch (Exception ex)
        {
            j.Status = JobStatus.Failed; j.Error = ex is AppException ae ? ae.Message : ex.Message; j.CompletedAt = DateTime.UtcNow;
            await wdb.SaveChangesAsync(ct);
            logger.LogError(ex, "Report export {Id} failed", j.Id);
        }
    }
}
