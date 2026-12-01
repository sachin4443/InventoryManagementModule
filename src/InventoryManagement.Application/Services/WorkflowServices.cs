using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace InventoryManagement.Application.Services;

public class NotificationService(IAppDbContext db, INotificationPusher pusher, IEmailSender email, ILogger<NotificationService> logger)
{
    /// <summary>Creates in-app notifications (deduplicated by key), pushes them in real time and optionally emails users that opted in.</summary>
    public async Task NotifyAsync(IEnumerable<Guid> userIds, NotificationType type, string title, string message, string? link = null,
        Guid? organisationId = null, string? dedupKey = null, bool sendEmail = false, CancellationToken ct = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return;
        var created = new List<Notification>();
        foreach (var uid in ids)
        {
            var key = dedupKey is null ? null : $"{dedupKey}:{uid}";
            if (key is not null && await db.Set<Notification>().AnyAsync(n => n.DedupKey == key, ct)) continue;
            var n = new Notification { UserId = uid, OrganisationId = organisationId, Type = type, Title = title, Message = message, Link = link, DedupKey = key };
            db.Set<Notification>().Add(n);
            created.Add(n);
        }
        if (created.Count == 0) return;
        await db.SaveChangesAsync(ct);
        foreach (var n in created)
        {
            try { await pusher.PushAsync(n.UserId, new { n.Id, n.Title, n.Message, n.Type, n.Link, n.CreatedAt }); }
            catch (Exception ex) { logger.LogDebug(ex, "Realtime push failed"); }
        }
        if (!sendEmail) return;
        var users = await db.Set<User>().Where(u => ids.Contains(u.Id) && u.IsActive).Select(u => new { u.Id, u.Email, u.OrganisationId }).ToListAsync(ct);
        var prefs = await db.Set<UserPreference>().Where(p => ids.Contains(p.UserId)).ToDictionaryAsync(p => p.UserId, p => p.NotificationPrefsJson, ct);
        foreach (var u in users)
        {
            var wantsEmail = true;
            if (prefs.TryGetValue(u.Id, out var json))
                try { wantsEmail = JsonDocument.Parse(json).RootElement.TryGetProperty("email", out var e) && e.GetBoolean(); } catch { }
            if (!wantsEmail) continue;
            try { await email.SendAsync(u.OrganisationId, new EmailMessage(u.Email, title, $"<p>{System.Net.WebUtility.HtmlEncode(message)}</p>"), ct); }
            catch (Exception ex) { logger.LogWarning(ex, "Notification email to {Email} failed", u.Email); }
        }
    }

    /// <summary>Users of an organisation holding a permission (or org admins).</summary>
    public async Task<List<Guid>> UsersWithModuleAsync(Guid orgId, string module, PermissionAction action, CancellationToken ct = default)
    {
        var admins = await db.Set<User>().Where(u => u.OrganisationId == orgId && u.IsActive && !u.IsDeleted && u.IsOrganisationOwner).Select(u => u.Id).ToListAsync(ct);
        var roleUsers = await (from ur in db.Set<UserRole>().IgnoreQueryFilters()
                               join rp in db.Set<RolePermission>().IgnoreQueryFilters() on ur.RoleId equals rp.RoleId
                               join r in db.Set<Role>().IgnoreQueryFilters() on ur.RoleId equals r.Id
                               where ur.OrganisationId == orgId && (r.Code == "ORG_ADMIN" || (rp.ModuleCode == module && (rp.Actions & action) == action))
                               select ur.UserId).Distinct().ToListAsync(ct);
        return admins.Concat(roleUsers).Distinct().ToList();
    }
}

/// <summary>Multi-level configurable approvals with full history.</summary>
public class ApprovalService(IAppDbContext db, ICurrentUser current, PermissionService permissions, NotificationService notifications, IServiceProvider services)
{
    public static readonly string[] SupportedDocumentTypes =
    {
        "purchase-requisitions", "purchase-orders", "stock-adjustments", "stock-transfers", "purchase-returns", "sales-returns",
        "asset-assignments", "asset-disposals", "stock-audits", "stock-outward", "sales-orders"
    };

    public async Task<ApprovalWorkflow?> ActiveWorkflowAsync(string documentType, decimal amount, CancellationToken ct = default) =>
        await db.Set<ApprovalWorkflow>().Include(w => w.Steps)
            .Where(w => w.DocumentType == documentType && w.IsActive && w.Steps.Any() && amount >= w.MinimumAmount)
            .OrderByDescending(w => w.MinimumAmount).FirstOrDefaultAsync(ct);

    public async Task<bool> HasWorkflowAsync(string documentType, CancellationToken ct = default) =>
        await db.Set<ApprovalWorkflow>().AnyAsync(w => w.DocumentType == documentType && w.IsActive && w.Steps.Any(), ct);

    /// <summary>Starts an approval. Returns false when no workflow applies (auto-approved).</summary>
    public async Task<bool> StartAsync(string documentType, Guid documentId, string number, decimal amount, CancellationToken ct = default)
    {
        var wf = await ActiveWorkflowAsync(documentType, amount, ct);
        if (wf is null) return false;
        foreach (var old in await db.Set<ApprovalRequest>().Where(r => r.DocumentType == documentType && r.DocumentId == documentId && r.Status == ApprovalStatus.Pending).ToListAsync(ct))
            old.Status = ApprovalStatus.Cancelled;
        var resubmission = await db.Set<ApprovalRequest>().AnyAsync(r => r.DocumentType == documentType && r.DocumentId == documentId, ct);
        var req = new ApprovalRequest
        {
            DocumentType = documentType, DocumentId = documentId, DocumentNumber = number, WorkflowId = wf.Id, CurrentLevel = wf.Steps.Min(s => s.Level),
            TotalLevels = wf.Steps.Count, RequestedBy = current.UserId!.Value, Status = ApprovalStatus.Pending
        };
        req.History.Add(new ApprovalHistory
        {
            Level = 0, Action = resubmission ? ApprovalStatus.Resubmitted : ApprovalStatus.Pending, UserId = current.UserId!.Value,
            UserName = current.UserName ?? "", Comment = resubmission ? "Resubmitted for approval" : "Submitted for approval"
        });
        db.Set<ApprovalRequest>().Add(req);
        await db.SaveChangesAsync(ct);
        await NotifyApproversAsync(req, wf, ct);
        return true;
    }

    private async Task NotifyApproversAsync(ApprovalRequest req, ApprovalWorkflow wf, CancellationToken ct)
    {
        var step = wf.Steps.FirstOrDefault(s => s.Level == req.CurrentLevel);
        if (step is null) return;
        var users = await ApproversForStepAsync(step, ct);
        await notifications.NotifyAsync(users, NotificationType.Approval, "Approval required",
            $"{req.DocumentNumber} ({req.DocumentType}) is awaiting your approval (level {req.CurrentLevel}).", "/app/approvals",
            req.OrganisationId == Guid.Empty ? current.OrganisationId : req.OrganisationId, sendEmail: true, ct: ct);
    }

    private async Task<List<Guid>> ApproversForStepAsync(ApprovalStep step, CancellationToken ct)
    {
        if (step.UserId is { } uid) return new List<Guid> { uid };
        if (step.RoleId is { } rid) return await db.Set<UserRole>().Where(r => r.RoleId == rid).Select(r => r.UserId).ToListAsync(ct);
        return await db.Set<User>().Where(u => u.OrganisationId == current.OrganisationId && u.IsOrganisationOwner).Select(u => u.Id).ToListAsync(ct);
    }

    private async Task<bool> CanActAsync(ApprovalRequest req, AccessContext access, CancellationToken ct)
    {
        var wf = await db.Set<ApprovalWorkflow>().Include(w => w.Steps).FirstAsync(w => w.Id == req.WorkflowId, ct);
        var step = wf.Steps.FirstOrDefault(s => s.Level == req.CurrentLevel);
        if (step is null) return false;
        if (step.UserId is { } uid) return uid == access.UserId;
        if (step.RoleId is { } rid) return await db.Set<UserRole>().AnyAsync(r => r.RoleId == rid && r.UserId == access.UserId, ct) || access.IsOrganisationAdmin;
        return access.IsOrganisationAdmin;
    }

    public async Task<object> PendingForMeAsync(CancellationToken ct = default)
    {
        var access = await permissions.DemandAsync("approvals", PermissionAction.View, ct);
        var pending = await db.Set<ApprovalRequest>().Where(r => r.Status == ApprovalStatus.Pending).OrderBy(r => r.CreatedAt).ToListAsync(ct);
        var mine = new List<object>();
        var userNames = await db.Set<User>().Where(u => u.OrganisationId == access.OrganisationId).ToDictionaryAsync(u => u.Id, u => u.FullName, ct);
        foreach (var r in pending)
            if (await CanActAsync(r, access, ct))
                mine.Add(new { r.Id, r.DocumentType, r.DocumentId, r.DocumentNumber, r.CurrentLevel, r.TotalLevels, r.CreatedAt, RequestedBy = userNames.GetValueOrDefault(r.RequestedBy) });
        return mine;
    }

    public async Task<object> HistoryAsync(string documentType, Guid documentId, CancellationToken ct = default) =>
        await db.Set<ApprovalRequest>().Include(r => r.History.OrderBy(h => h.CreatedAt))
            .Where(r => r.DocumentType == documentType && r.DocumentId == documentId).OrderByDescending(r => r.CreatedAt).ToListAsync(ct);

    public async Task<object> ListAsync(ListQuery q, CancellationToken ct = default)
    {
        await permissions.DemandAsync("approvals", PermissionAction.View, ct);
        return await db.Set<ApprovalRequest>().Include(r => r.History).ApplyFilters(q.Filters).OrderByDescending(r => r.CreatedAt).ToPagedAsync(q, ct);
    }

    public async Task ActAsync(Guid requestId, bool approve, string? comment, CancellationToken ct = default)
    {
        var access = await permissions.DemandAsync("approvals", approve ? PermissionAction.Approve : PermissionAction.Reject, ct);
        var req = await db.Set<ApprovalRequest>().Include(r => r.History).FirstOrDefaultAsync(r => r.Id == requestId, ct) ?? throw AppException.NotFound("Approval request");
        if (req.Status != ApprovalStatus.Pending) throw AppException.Validation("status", "This request is no longer pending.");
        if (!await CanActAsync(req, access, ct)) throw AppException.Forbidden("You are not an approver for the current level of this request.");
        if (!approve && string.IsNullOrWhiteSpace(comment)) throw AppException.Validation("comment", "A reason is required when rejecting.");
        if (req.RequestedBy == access.UserId && !access.IsOrganisationAdmin) throw AppException.Forbidden("You cannot approve your own request.");

        req.History.Add(new ApprovalHistory { Level = req.CurrentLevel, Action = approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected, UserId = access.UserId, UserName = current.UserName ?? "", Comment = comment });
        var wf = await db.Set<ApprovalWorkflow>().Include(w => w.Steps).FirstAsync(w => w.Id == req.WorkflowId, ct);
        var next = wf.Steps.Where(s => s.Level > req.CurrentLevel).OrderBy(s => s.Level).FirstOrDefault();
        bool? final = null;
        if (!approve) { req.Status = ApprovalStatus.Rejected; req.CompletedAt = DateTime.UtcNow; final = false; }
        else if (next is null) { req.Status = ApprovalStatus.Approved; req.CompletedAt = DateTime.UtcNow; final = true; }
        else req.CurrentLevel = next.Level;
        await db.SaveChangesAsync(ct);

        if (final is not null)
        {
            var handler = services.GetServices<IApprovalTarget>().FirstOrDefault(h => h.Handles(req.DocumentType))
                ?? throw new InvalidOperationException($"No approval handler for {req.DocumentType}");
            await handler.OnApprovalCompletedAsync(req.DocumentType, req.DocumentId, final.Value, comment, ct);
            await notifications.NotifyAsync(new[] { req.RequestedBy }, NotificationType.Approval, final.Value ? "Request approved" : "Request rejected",
                $"{req.DocumentNumber} was {(final.Value ? "approved" : "rejected")}{(string.IsNullOrWhiteSpace(comment) ? "" : ": " + comment)}", null, current.OrganisationId, ct: ct);
        }
        else await NotifyApproversAsync(req, wf, ct);
    }

    public async Task CancelPendingAsync(string documentType, Guid documentId, CancellationToken ct = default)
    {
        foreach (var r in await db.Set<ApprovalRequest>().Where(r => r.DocumentType == documentType && r.DocumentId == documentId && r.Status == ApprovalStatus.Pending).ToListAsync(ct))
        {
            r.Status = ApprovalStatus.Cancelled;
            r.CompletedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync(ct);
    }

    // ---- workflow configuration ----
    public record WorkflowInput(string DocumentType, string Name, bool IsActive, decimal MinimumAmount, List<StepInput> Steps);
    public record StepInput(int Level, string Name, Guid? RoleId, Guid? UserId);

    public async Task<object> WorkflowsAsync(CancellationToken ct = default)
    {
        await permissions.DemandAsync("approval-workflows", PermissionAction.View, ct);
        return await db.Set<ApprovalWorkflow>().Include(w => w.Steps.OrderBy(s => s.Level)).OrderBy(w => w.DocumentType).ToListAsync(ct);
    }

    public async Task<ApprovalWorkflow> SaveWorkflowAsync(Guid? id, WorkflowInput input, CancellationToken ct = default)
    {
        await permissions.DemandAsync("approval-workflows", id is null ? PermissionAction.Add : PermissionAction.Edit, ct);
        if (!SupportedDocumentTypes.Contains(input.DocumentType)) throw AppException.Validation("documentType", "Unsupported document type.");
        if (string.IsNullOrWhiteSpace(input.Name)) throw AppException.Validation("name", "Name is required.");
        if (input.Steps.Count == 0) throw AppException.Validation("steps", "Add at least one approval level.");
        if (input.Steps.Any(s => s.RoleId is null && s.UserId is null)) throw AppException.Validation("steps", "Each level needs an approver role or user.");
        foreach (var s in input.Steps)
        {
            if (s.RoleId is { } r && !await db.Set<Role>().AnyAsync(x => x.Id == r, ct)) throw AppException.Validation("steps", "Invalid role.");
            if (s.UserId is { } u && !await db.Set<User>().AnyAsync(x => x.Id == u && x.OrganisationId == current.OrganisationId, ct)) throw AppException.Validation("steps", "Invalid user.");
        }
        var wf = id is null ? new ApprovalWorkflow() : await db.Set<ApprovalWorkflow>().Include(w => w.Steps).FirstOrDefaultAsync(w => w.Id == id, ct) ?? throw AppException.NotFound("Workflow");
        wf.DocumentType = input.DocumentType; wf.Name = input.Name; wf.IsActive = input.IsActive; wf.MinimumAmount = input.MinimumAmount;
        db.Set<ApprovalStep>().RemoveRange(wf.Steps);
        wf.Steps = input.Steps.OrderBy(s => s.Level).Select((s, i) => new ApprovalStep { WorkflowId = wf.Id, Level = i + 1, Name = string.IsNullOrWhiteSpace(s.Name) ? $"Level {i + 1}" : s.Name, RoleId = s.RoleId, UserId = s.UserId }).ToList();
        if (id is null) db.Set<ApprovalWorkflow>().Add(wf);
        await db.SaveChangesAsync(ct);
        return wf;
    }

    public async Task DeleteWorkflowAsync(Guid id, CancellationToken ct = default)
    {
        await permissions.DemandAsync("approval-workflows", PermissionAction.Delete, ct);
        var wf = await db.Set<ApprovalWorkflow>().FirstOrDefaultAsync(w => w.Id == id, ct) ?? throw AppException.NotFound("Workflow");
        if (await db.Set<ApprovalRequest>().AnyAsync(r => r.WorkflowId == id && r.Status == ApprovalStatus.Pending, ct))
            throw AppException.Validation("workflow", "Workflow has pending requests. Deactivate it instead.");
        if (await db.Set<ApprovalRequest>().AnyAsync(r => r.WorkflowId == id, ct)) wf.IsActive = false;
        else db.Set<ApprovalWorkflow>().Remove(wf);
        await db.SaveChangesAsync(ct);
    }
}

/// <summary>Implemented by services whose records can go through approval.</summary>
public interface IApprovalTarget
{
    bool Handles(string documentType);
    Task OnApprovalCompletedAsync(string documentType, Guid id, bool approved, string? comment, CancellationToken ct);
}
