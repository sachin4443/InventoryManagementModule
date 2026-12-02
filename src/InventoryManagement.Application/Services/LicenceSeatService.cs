using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Modules;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

/// <summary>Named-user licence seats: the organisation admin assigns licensed products (seats) to users.</summary>
public class LicenceSeatService(IAppDbContext db, PermissionService permissions, ICurrentUser current)
{
    public record SeatAssignment(Guid UserId, List<string> Products);

    public async Task<object> GetAsync(CancellationToken ct)
    {
        var access = await permissions.DemandAsync("licence-seats", PermissionAction.View, ct);
        var seats = access.Subscription?.Seats ?? new();
        var users = await db.Set<User>().Where(u => u.OrganisationId == access.OrganisationId && !u.IsDeleted && u.IsActive)
            .OrderByDescending(u => u.IsOrganisationOwner).ThenBy(u => u.FullName)
            .Select(u => new { u.Id, u.FullName, u.Username, u.Email, u.IsOrganisationOwner }).ToListAsync(ct);
        var assigned = await db.Set<UserLicenceSeat>().ToListAsync(ct);
        var enabledProducts = access.EnabledModules.Select(ModuleCatalog.ProductOf).Where(p => p != null).Distinct().ToHashSet();
        return new
        {
            products = ModuleCatalog.LicenceProducts.Where(p => enabledProducts.Contains(p.Key)).Select(p => new
            {
                code = p.Key, name = p.Value, limited = seats.ContainsKey(p.Key), total = seats.GetValueOrDefault(p.Key),
                used = assigned.Count(a => a.ProductCode == p.Key)
            }),
            users = users.Select(u => new { u.Id, u.FullName, u.Username, u.Email, u.IsOrganisationOwner, products = assigned.Where(a => a.UserId == u.Id).Select(a => a.ProductCode) })
        };
    }

    public async Task SetAsync(SeatAssignment input, CancellationToken ct)
    {
        var access = await permissions.DemandAsync("licence-seats", PermissionAction.Edit, ct);
        var user = await db.Set<User>().FirstOrDefaultAsync(u => u.Id == input.UserId && u.OrganisationId == access.OrganisationId && !u.IsDeleted, ct)
            ?? throw AppException.NotFound("User");
        var seats = access.Subscription?.Seats ?? new();
        var wanted = input.Products.Where(ModuleCatalog.LicenceProducts.ContainsKey).Distinct().ToList();
        var existing = await db.Set<UserLicenceSeat>().Where(s => s.UserId == user.Id).ToListAsync(ct);
        foreach (var p in wanted.Where(p => existing.All(e => e.ProductCode != p)))
        {
            if (seats.TryGetValue(p, out var total))
            {
                var used = await db.Set<UserLicenceSeat>().CountAsync(s => s.ProductCode == p, ct);
                if (used >= total) throw AppException.Validation("products", $"All {total} seat(s) of {ModuleCatalog.LicenceProducts[p]} are in use. Release a seat or buy more.");
            }
            db.Set<UserLicenceSeat>().Add(new UserLicenceSeat { UserId = user.Id, ProductCode = p });
        }
        db.Set<UserLicenceSeat>().RemoveRange(existing.Where(e => !wanted.Contains(e.ProductCode)));
        await db.SaveChangesAsync(ct);
        permissions.InvalidateUser(user.Id);
        permissions.InvalidateOrganisation(access.OrganisationId!.Value);
    }

    /// <summary>When a licence / plan with fewer seats is applied, release the most recently assigned seats above the limit.</summary>
    public static async Task TrimAsync(IAppDbContext db, Guid orgId, Dictionary<string, int> seats, CancellationToken ct)
    {
        foreach (var (product, total) in seats)
        {
            var rows = await db.Set<UserLicenceSeat>().IgnoreQueryFilters().Include(s => s.User)
                .Where(s => s.OrganisationId == orgId && s.ProductCode == product)
                .OrderByDescending(s => s.User!.IsOrganisationOwner).ThenBy(s => s.CreatedAt).ToListAsync(ct);
            if (rows.Count > total) db.Set<UserLicenceSeat>().RemoveRange(rows.Skip(Math.Max(0, total)));
        }
        await db.SaveChangesAsync(ct);
    }
}
