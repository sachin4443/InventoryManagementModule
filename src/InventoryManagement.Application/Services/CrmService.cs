using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

/// <summary>
/// CRM flow: Lead → (activities / follow-ups) → Qualified → Convert (customer + opportunity) → Quotation → Sales order (opportunity auto-won).
/// Leads, opportunities and activities are edited through the generic master API; this service owns the transitions.
/// </summary>
public class CrmService(IAppDbContext db, PermissionService permissions, NumberingService numbering, ICurrentUser current, DocumentRegistry documents) : IDocumentPostingHook
{
    public static readonly Dictionary<string, decimal> StageProbability = new()
    {
        ["Prospecting"] = 10, ["Qualification"] = 25, ["Proposal"] = 50, ["Negotiation"] = 75, ["Won"] = 100, ["Lost"] = 0
    };
    public static readonly string[] LeadStatuses = { "New", "Contacted", "Qualified", "Lost", "Converted" };

    public record ConvertInput(bool CreateOpportunity, string? OpportunityName, decimal? ExpectedValue, DateTime? ExpectedCloseDate, Guid? ExistingCustomerId);
    public record StageInput(string Stage, string? LostReason);
    public record LeadStatusInput(string Status, string? LostReason);

    public async Task<object> SetLeadStatusAsync(Guid leadId, LeadStatusInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("crm-leads", PermissionAction.Edit, ct);
        var lead = await db.Set<Lead>().FirstOrDefaultAsync(l => l.Id == leadId, ct) ?? throw AppException.NotFound("Lead");
        if (!LeadStatuses.Contains(input.Status) || input.Status == "Converted") throw AppException.Validation("status", "Use Convert to convert a lead.");
        if (lead.Status == "Converted") throw AppException.Validation("status", "Converted leads cannot change status.");
        if (input.Status == "Lost" && string.IsNullOrWhiteSpace(input.LostReason)) throw AppException.Validation("lostReason", "Reason is required for lost leads.");
        lead.Status = input.Status; lead.LostReason = input.Status == "Lost" ? input.LostReason : null;
        await db.SaveChangesAsync(ct);
        return new { lead.Id, lead.Status };
    }

    public async Task<object> ConvertLeadAsync(Guid leadId, ConvertInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("crm-leads", PermissionAction.Edit, ct);
        var lead = await db.Set<Lead>().FirstOrDefaultAsync(l => l.Id == leadId, ct) ?? throw AppException.NotFound("Lead");
        if (lead.Status is "Converted" or "Lost") throw AppException.Validation("status", $"Lead is already {lead.Status}.");
        Customer customer;
        if (input.ExistingCustomerId is { } cid)
            customer = await db.Set<Customer>().FirstOrDefaultAsync(c => c.Id == cid, ct) ?? throw AppException.Validation("existingCustomerId", "Customer not found.");
        else
        {
            await permissions.DemandAsync("customers", PermissionAction.Add, ct);
            customer = new Customer
            {
                Code = await numbering.NextAsync("Customer", false, ct), Name = string.IsNullOrWhiteSpace(lead.CompanyName) ? lead.Name : lead.CompanyName!, ContactPerson = lead.Name,
                Email = lead.Email, Mobile = lead.Mobile, BillingAddress = lead.Address, ShippingAddress = lead.Address, City = lead.City, State = lead.State, CustomerType = "Business",
                Notes = $"Converted from lead {lead.Number}"
            };
            db.Set<Customer>().Add(customer);
        }
        Opportunity? opp = null;
        if (input.CreateOpportunity)
        {
            opp = new Opportunity
            {
                Number = await numbering.NextAsync("Opportunity", false, ct), Name = string.IsNullOrWhiteSpace(input.OpportunityName) ? $"{customer.Name} – {lead.Requirement ?? "New business"}" : input.OpportunityName!,
                CustomerId = customer.Id, LeadId = lead.Id, Stage = "Qualification", Probability = StageProbability["Qualification"], ExpectedValue = input.ExpectedValue ?? lead.ExpectedValue,
                ExpectedCloseDate = input.ExpectedCloseDate, OwnerUserId = lead.OwnerUserId ?? current.UserId, Notes = lead.Requirement
            };
            db.Set<Opportunity>().Add(opp);
        }
        lead.Status = "Converted"; lead.ConvertedCustomerId = customer.Id; lead.ConvertedOpportunityId = opp?.Id;
        // Keep the activity history attached to the new records.
        db.Set<CrmActivity>().Add(new CrmActivity { EntityType = "Lead", EntityId = lead.Id, ActivityType = "Note", Subject = "Lead converted", Notes = $"Customer {customer.Code}" + (opp is null ? "" : $", opportunity {opp.Number}"), OwnerUserId = current.UserId });
        await db.SaveChangesAsync(ct);
        return new { customerId = customer.Id, customerCode = customer.Code, opportunityId = opp?.Id, opportunityNumber = opp?.Number };
    }

    public async Task<object> SetStageAsync(Guid oppId, StageInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("crm-opportunities", PermissionAction.Edit, ct);
        var o = await db.Set<Opportunity>().FirstOrDefaultAsync(x => x.Id == oppId, ct) ?? throw AppException.NotFound("Opportunity");
        if (!StageProbability.ContainsKey(input.Stage)) throw AppException.Validation("stage", "Unknown stage.");
        if (o.Stage is "Won" or "Lost") throw AppException.Validation("stage", $"Opportunity is already {o.Stage}.");
        if (input.Stage == "Lost" && string.IsNullOrWhiteSpace(input.LostReason)) throw AppException.Validation("lostReason", "Reason is required.");
        o.Stage = input.Stage; o.Probability = StageProbability[input.Stage];
        if (input.Stage is "Won" or "Lost") { o.ClosedAt = DateTime.UtcNow; o.LostReason = input.LostReason; }
        db.Set<CrmActivity>().Add(new CrmActivity { EntityType = "Opportunity", EntityId = o.Id, ActivityType = "Note", Subject = $"Stage changed to {input.Stage}", Notes = input.LostReason, OwnerUserId = current.UserId });
        await db.SaveChangesAsync(ct);
        return new { o.Id, o.Stage, o.Probability };
    }

    /// <summary>Creates a draft sales quotation for the opportunity's customer and links it (stage → Proposal).</summary>
    public async Task<object> CreateQuotationAsync(Guid oppId, List<LineInput>? lines, CancellationToken ct)
    {
        await permissions.DemandAsync("crm-opportunities", PermissionAction.Edit, ct);
        var o = await db.Set<Opportunity>().FirstOrDefaultAsync(x => x.Id == oppId, ct) ?? throw AppException.NotFound("Opportunity");
        if (o.CustomerId is null) throw AppException.Validation("customerId", "Link a customer to the opportunity first.");
        if (lines is null || lines.Count == 0) throw AppException.Validation("items", "Add at least one product to quote.");
        var input = new DocumentInput { CustomerId = o.CustomerId, Reference = o.Number, Remarks = $"Quotation for opportunity {o.Number} – {o.Name}", ValidUntil = DateTime.UtcNow.AddDays(15), Items = lines };
        var created = await documents.Get("sales-quotations").CreateAsync(input, ct);
        var id = (Guid)created.GetType().GetProperty("Id")!.GetValue(created)!;
        o.SalesQuotationId = id;
        if (o.Stage is "Prospecting" or "Qualification") { o.Stage = "Proposal"; o.Probability = StageProbability["Proposal"]; }
        await db.SaveChangesAsync(ct);
        return new { id };
    }

    public async Task<object> PipelineAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("crm-opportunities", PermissionAction.View, ct);
        var opps = await db.Set<Opportunity>().AsNoTracking().Include(o => o.Customer).OrderByDescending(o => o.ExpectedValue).ToListAsync(ct);
        var stages = StageProbability.Keys.Select(s => new
        {
            stage = s, count = opps.Count(o => o.Stage == s), value = opps.Where(o => o.Stage == s).Sum(o => o.ExpectedValue),
            weighted = opps.Where(o => o.Stage == s).Sum(o => o.ExpectedValue * o.Probability / 100m),
            items = opps.Where(o => o.Stage == s).Select(o => new { o.Id, o.Number, o.Name, customer = o.Customer?.Name, o.ExpectedValue, o.Probability, o.ExpectedCloseDate, o.SalesQuotationId, o.SalesOrderId })
        });
        var now = DateTime.UtcNow;
        var leads = await db.Set<Lead>().AsNoTracking().GroupBy(l => l.Status).Select(g => new { status = g.Key, count = g.Count() }).ToListAsync(ct);
        var dueFollowUps = await db.Set<Lead>().AsNoTracking().Where(l => l.NextFollowUpAt != null && l.NextFollowUpAt <= now.AddDays(1) && l.Status != "Converted" && l.Status != "Lost")
            .OrderBy(l => l.NextFollowUpAt).Select(l => new { l.Id, l.Number, l.Name, l.Mobile, l.NextFollowUpAt }).Take(20).ToListAsync(ct);
        var won = opps.Where(o => o.Stage == "Won").Sum(o => o.ExpectedValue);
        var closed = opps.Count(o => o.Stage is "Won" or "Lost");
        return new { stages, leads, dueFollowUps, wonValue = won, winRate = closed == 0 ? 0 : Math.Round(100m * opps.Count(o => o.Stage == "Won") / closed, 1) };
    }

    public async Task<object> ActivitiesForAsync(string entityType, Guid entityId, CancellationToken ct)
    {
        await permissions.DemandAsync("crm-activities", PermissionAction.View, ct);
        return await db.Set<CrmActivity>().AsNoTracking().Where(a => a.EntityType == entityType && a.EntityId == entityId).OrderByDescending(a => a.ActivityDate).ToListAsync(ct);
    }

    /// <summary>Logging an activity with a next follow-up date moves the follow-up on the lead / opportunity.</summary>
    public async Task SyncFollowUpAsync(CrmActivity a, CancellationToken ct)
    {
        if (a.EntityType == "Lead" && await db.Set<Lead>().FirstOrDefaultAsync(l => l.Id == a.EntityId, ct) is { } lead)
        {
            lead.NextFollowUpAt = a.NextFollowUpAt;
            if (lead.Status == "New") lead.Status = "Contacted";
            await db.SaveChangesAsync(ct);
        }
    }

    // A posted sales order created from an opportunity's quotation wins the opportunity.
    public async Task AfterPostAsync(string documentType, DocumentBase doc, CancellationToken ct)
    {
        if (documentType != "sales-orders" || doc.SourceDocumentType != "sales-quotations" || doc.SourceDocumentId is null) return;
        var opp = await db.Set<Opportunity>().FirstOrDefaultAsync(o => o.SalesQuotationId == doc.SourceDocumentId && o.Stage != "Won" && o.Stage != "Lost", ct);
        if (opp is null) return;
        opp.Stage = "Won"; opp.Probability = 100; opp.SalesOrderId = doc.Id; opp.ClosedAt = DateTime.UtcNow;
        db.Set<CrmActivity>().Add(new CrmActivity { EntityType = "Opportunity", EntityId = opp.Id, ActivityType = "Note", Subject = $"Won – sales order {doc.Number}", OwnerUserId = current.UserId });
        await db.SaveChangesAsync(ct);
    }

    public Task AfterCancelAsync(string documentType, DocumentBase doc, CancellationToken ct) => Task.CompletedTask;
}
