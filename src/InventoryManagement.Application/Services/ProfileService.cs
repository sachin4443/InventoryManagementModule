using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

/// <summary>Self-service profile of the signed-in user (root or organisation user): details, photo, e-mail and account information.</summary>
public class ProfileService(IAppDbContext db, ICurrentUser current, AuthService auth, PermissionService permissions)
{
    public record ProfileUpdate(string FullName, string? Email, string? Mobile, string? ProfileImageUrl, bool RemovePhoto, string? Address, string? CurrentPassword);

    private async Task<User> MeAsync(CancellationToken ct) =>
        await db.Set<User>().Include(u => u.Organisation).FirstOrDefaultAsync(u => u.Id == current.UserId && !u.IsDeleted, ct)
        ?? throw new AppException("User not found", 401, "UNAUTHORIZED");

    public async Task<object> GetAsync(CancellationToken ct)
    {
        await permissions.CurrentAsync(ct);
        var u = await MeAsync(ct);
        var roles = await db.Set<UserRole>().AsNoTracking().Where(r => r.UserId == u.Id).Select(r => r.Role!.Name).ToListAsync(ct);
        var emp = await db.Set<EmployeeProfile>().AsNoTracking().Include(e => e.Department).Include(e => e.Designation).Include(e => e.Branch)
            .FirstOrDefaultAsync(e => e.UserId == u.Id, ct);
        var lastLogins = await db.Set<LoginHistory>().AsNoTracking().Where(l => l.UserId == u.Id).OrderByDescending(l => l.CreatedAt).Take(5)
            .Select(l => new { l.CreatedAt, l.Success, l.IpAddress, l.UserAgent, l.FailureReason }).ToListAsync(ct);
        return new
        {
            u.Id, u.Username, u.Email, u.FullName, u.Mobile, u.ProfileImageUrl, UserType = u.UserType.ToString(), u.EmailConfirmed, u.IsOrganisationOwner,
            u.MustChangePassword, u.CreatedAt, u.LastLoginAt, Organisation = u.Organisation?.Name, OrganisationCode = u.Organisation?.Code, Roles = roles,
            Employee = emp is null ? null : new
            {
                emp.Id, emp.EmployeeCode, Department = emp.Department?.Name, Designation = emp.Designation?.Name, Branch = emp.Branch?.Name, emp.JoiningDate, emp.Address
            },
            RecentLogins = lastLogins
        };
    }

    public async Task<object> UpdateAsync(ProfileUpdate input, CancellationToken ct)
    {
        await permissions.CurrentAsync(ct);
        var u = await MeAsync(ct);
        if (string.IsNullOrWhiteSpace(input.FullName) || input.FullName.Trim().Length < 2) throw AppException.Validation("fullName", "Enter your full name.");
        if (input.FullName.Trim().Length > 150) throw AppException.Validation("fullName", "Name is too long.");
        var mobile = string.IsNullOrWhiteSpace(input.Mobile) ? null : input.Mobile.Trim();
        if (mobile is not null && !System.Text.RegularExpressions.Regex.IsMatch(mobile, @"^\+?[0-9 ()-]{7,20}$")) throw AppException.Validation("mobile", "Enter a valid mobile number.");

        var newEmail = (input.Email ?? u.Email).Trim();
        var emailChanged = !string.Equals(newEmail, u.Email, StringComparison.OrdinalIgnoreCase);
        if (emailChanged)
        {
            // Changing the sign-in e-mail requires the current password.
            if (new PasswordHasher<User>().VerifyHashedPassword(u, u.PasswordHash, input.CurrentPassword ?? "") == PasswordVerificationResult.Failed)
                throw AppException.Validation("currentPassword", "Enter your current password to change the e-mail address.");
            await auth.EnsureUniqueIdentityAsync(u.Username, newEmail, u.Id, ct);
            u.Email = newEmail;
            u.EmailConfirmed = false;
            AuthService.NormalizeIdentity(u);
        }
        if (input.ProfileImageUrl is { Length: > 0 } url)
        {
            if (!url.StartsWith("/api/v1/files/", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("/files/", StringComparison.OrdinalIgnoreCase))
                throw AppException.Validation("profileImageUrl", "Upload the photo through the file upload.");
            u.ProfileImageUrl = url;
        }
        else if (input.RemovePhoto) u.ProfileImageUrl = null;
        u.FullName = input.FullName.Trim();
        u.Mobile = mobile;

        // Keep the linked employee record in sync.
        var emp = await db.Set<EmployeeProfile>().FirstOrDefaultAsync(e => e.UserId == u.Id, ct);
        if (emp is not null)
        {
            emp.FullName = u.FullName; emp.Mobile = u.Mobile; emp.Email = u.Email; emp.PhotoUrl = u.ProfileImageUrl;
            if (input.Address is not null) emp.Address = string.IsNullOrWhiteSpace(input.Address) ? null : input.Address.Trim();
        }
        await db.SaveChangesAsync(ct);
        permissions.InvalidateUser(u.Id);
        return new { emailChanged, emailConfirmed = u.EmailConfirmed };
    }
}
