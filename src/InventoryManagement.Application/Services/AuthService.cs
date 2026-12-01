using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace InventoryManagement.Application.Services;

public record LoginRequest(string UsernameOrEmail, string Password);
public record RefreshRequest(string RefreshToken);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record ForgotPasswordRequest(string Email);
public record ResetPasswordRequest(string Token, string NewPassword);
public record AuthUserDto(Guid Id, string Username, string Email, string FullName, UserType UserType, Guid? OrganisationId, string? OrganisationName,
    string? OrganisationCode, bool MustChangePassword, bool EmailConfirmed, string? ProfileImageUrl);
public record LoginResponse(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt, AuthUserDto User);

public static class PasswordPolicy
{
    public static void Validate(string? password, string field = "password")
    {
        var errors = new List<string>();
        if (string.IsNullOrEmpty(password) || password.Length < 8) errors.Add("at least 8 characters");
        if (password is not null && !password.Any(char.IsUpper)) errors.Add("an uppercase letter");
        if (password is not null && !password.Any(char.IsLower)) errors.Add("a lowercase letter");
        if (password is not null && !password.Any(char.IsDigit)) errors.Add("a digit");
        if (password is not null && password.All(char.IsLetterOrDigit)) errors.Add("a special character");
        if (errors.Count > 0) throw AppException.Validation(field, "Password must contain " + string.Join(", ", errors) + ".");
    }
}

public class AuthService(
    IAppDbContext db, IJwtTokenService jwt, ICurrentUser current, IEmailSender email, IConfiguration config,
    PermissionService permissions, ILogger<AuthService> logger)
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(User user, string password) => _hasher.HashPassword(user, password);

    public async Task<LoginResponse> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var key = (req.UsernameOrEmail ?? "").Trim().ToUpperInvariant();
        var user = await db.Set<User>().Include(u => u.Organisation)
            .FirstOrDefaultAsync(u => (u.NormalizedUsername == key || u.NormalizedEmail == key) && !u.IsDeleted, ct);

        async Task Fail(string reason, string message, int status = 401)
        {
            db.Set<LoginHistory>().Add(new LoginHistory
            {
                UserId = user?.Id, OrganisationId = user?.OrganisationId, Username = req.UsernameOrEmail ?? "", Success = false,
                FailureReason = reason, IpAddress = current.IpAddress, UserAgent = current.UserAgent
            });
            await db.SaveChangesAsync(ct);
            throw new AppException(message, status, reason);
        }

        if (user is null) { await Fail("INVALID_CREDENTIALS", "Invalid username or password."); return null!; }
        if (user.LockoutEnd is { } until && until > DateTime.UtcNow)
            await Fail("LOCKED_OUT", $"Account locked due to repeated failed logins. Try again after {until.ToLocalTime():HH:mm}.", 423);

        var verify = _hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password ?? "");
        if (verify == PasswordVerificationResult.Failed)
        {
            user.AccessFailedCount++;
            if (user.AccessFailedCount >= MaxFailedAttempts)
            {
                user.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
                user.AccessFailedCount = 0;
            }
            await Fail("INVALID_CREDENTIALS", "Invalid username or password.");
        }
        if (!user.IsActive) await Fail("ACCOUNT_INACTIVE", "Your account is inactive. Contact your administrator.", 403);
        if (user.Organisation is { } org)
        {
            if (org.IsDeleted || org.Status == OrganisationStatus.Inactive) await Fail("ORGANISATION_INACTIVE", "Your organisation is inactive.", 403);
            if (org.Status == OrganisationStatus.Suspended) await Fail("ORGANISATION_SUSPENDED", $"Your organisation is suspended. {org.SuspensionReason}", 403);
        }
        if (verify == PasswordVerificationResult.SuccessRehashNeeded) user.PasswordHash = _hasher.HashPassword(user, req.Password!);

        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = DateTime.UtcNow;
        db.Set<LoginHistory>().Add(new LoginHistory
        {
            UserId = user.Id, OrganisationId = user.OrganisationId, Username = user.Username, Success = true,
            IpAddress = current.IpAddress, UserAgent = current.UserAgent
        });
        var pair = await IssueTokensAsync(user, Guid.CreateVersion7(), ct);
        await db.SaveChangesAsync(ct);
        return new LoginResponse(pair.AccessToken, pair.AccessTokenExpiresAt, pair.RefreshToken, pair.RefreshTokenExpiresAt, ToDto(user));
    }

    private Task<TokenPair> IssueTokensAsync(User user, Guid sessionId, CancellationToken ct)
    {
        var (access, exp) = jwt.CreateAccessToken(user, sessionId);
        var refresh = jwt.CreateRandomToken();
        var days = config.GetValue("Jwt:RefreshTokenDays", 7);
        var rt = new RefreshToken
        {
            UserId = user.Id, SessionId = sessionId, TokenHash = jwt.Hash(refresh), ExpiresAt = DateTime.UtcNow.AddDays(days),
            CreatedByIp = current.IpAddress, UserAgent = current.UserAgent
        };
        db.Set<RefreshToken>().Add(rt);
        return Task.FromResult(new TokenPair(access, exp, refresh, rt.ExpiresAt));
    }

    /// <summary>Refresh token rotation with reuse detection: presenting a rotated token revokes the whole session.</summary>
    public async Task<LoginResponse> RefreshAsync(RefreshRequest req, CancellationToken ct = default)
    {
        var hash = jwt.Hash(req.RefreshToken ?? "");
        var token = await db.Set<RefreshToken>().FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new AppException("Invalid refresh token.", 401, "INVALID_REFRESH_TOKEN");
        if (token.RevokedAt is not null)
        {
            if (token.ReplacedByHash is not null)
            {
                var family = await db.Set<RefreshToken>().Where(t => t.SessionId == token.SessionId && t.RevokedAt == null).ToListAsync(ct);
                foreach (var t in family) t.RevokedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
                logger.LogWarning("Refresh token reuse detected for user {UserId}; session {Session} revoked", token.UserId, token.SessionId);
            }
            throw new AppException("Session has been revoked. Please log in again.", 401, "INVALID_REFRESH_TOKEN");
        }
        if (token.ExpiresAt < DateTime.UtcNow) throw new AppException("Session expired. Please log in again.", 401, "INVALID_REFRESH_TOKEN");
        var user = await db.Set<User>().Include(u => u.Organisation).FirstAsync(u => u.Id == token.UserId, ct);
        if (!user.IsActive || user.IsDeleted) throw new AppException("Account inactive.", 401, "ACCOUNT_INACTIVE");
        if (user.Organisation is { Status: not OrganisationStatus.Active } or { IsDeleted: true })
            throw new AppException("Organisation is not active.", 403, "ORGANISATION_INACTIVE");

        var pair = await IssueTokensAsync(user, token.SessionId, ct);
        token.RevokedAt = DateTime.UtcNow;
        token.ReplacedByHash = jwt.Hash(pair.RefreshToken);
        token.LastUsedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return new LoginResponse(pair.AccessToken, pair.AccessTokenExpiresAt, pair.RefreshToken, pair.RefreshTokenExpiresAt, ToDto(user));
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(refreshToken)) return;
        var hash = jwt.Hash(refreshToken);
        var token = await db.Set<RefreshToken>().FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null || token.UserId != current.UserId) return;
        foreach (var t in await db.Set<RefreshToken>().Where(t => t.SessionId == token.SessionId && t.RevokedAt == null).ToListAsync(ct))
            t.RevokedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task<object> SessionsAsync(CancellationToken ct = default)
    {
        var uid = current.UserId!.Value;
        return await db.Set<RefreshToken>().Where(t => t.UserId == uid && t.RevokedAt == null && t.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(t => t.LastUsedAt)
            .Select(t => new { t.SessionId, t.CreatedAt, t.LastUsedAt, t.CreatedByIp, t.UserAgent, t.ExpiresAt }).ToListAsync(ct);
    }

    public async Task RevokeSessionAsync(Guid sessionId, CancellationToken ct = default)
    {
        var uid = current.UserId!.Value;
        foreach (var t in await db.Set<RefreshToken>().Where(t => t.UserId == uid && t.SessionId == sessionId && t.RevokedAt == null).ToListAsync(ct))
            t.RevokedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task<AuthUserDto> MeAsync(CancellationToken ct = default)
    {
        var user = await db.Set<User>().Include(u => u.Organisation).FirstOrDefaultAsync(u => u.Id == current.UserId, ct)
            ?? throw new AppException("User not found", 401, "UNAUTHORIZED");
        return ToDto(user);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest req, CancellationToken ct = default)
    {
        var user = await db.Set<User>().FirstAsync(u => u.Id == current.UserId, ct);
        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, req.CurrentPassword ?? "") == PasswordVerificationResult.Failed)
            throw AppException.Validation("currentPassword", "Current password is incorrect.");
        PasswordPolicy.Validate(req.NewPassword, "newPassword");
        await SetPasswordAsync(user, req.NewPassword, revokeSessions: false, ct);
    }

    public async Task SetPasswordAsync(User user, string password, bool revokeSessions, CancellationToken ct)
    {
        user.PasswordHash = _hasher.HashPassword(user, password);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.MustChangePassword = false;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        if (revokeSessions)
            foreach (var t in await db.Set<RefreshToken>().Where(t => t.UserId == user.Id && t.RevokedAt == null).ToListAsync(ct))
                t.RevokedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        permissions.InvalidateUser(user.Id);
    }

    /// <summary>Always returns success to avoid account enumeration.</summary>
    public async Task ForgotPasswordAsync(ForgotPasswordRequest req, string appUrl, CancellationToken ct = default)
    {
        var key = (req.Email ?? "").Trim().ToUpperInvariant();
        var user = await db.Set<User>().FirstOrDefaultAsync(u => u.NormalizedEmail == key && u.IsActive && !u.IsDeleted, ct);
        if (user is null) return;
        var link = await CreateUserTokenLinkAsync(user, "PasswordReset", TimeSpan.FromHours(2), appUrl, "/reset-password", ct);
        var sent = await email.SendAsync(user.OrganisationId, new EmailMessage(user.Email, "Reset your password",
            $"<p>Hello {System.Net.WebUtility.HtmlEncode(user.FullName)},</p><p>Use the link below to reset your password (valid for 2 hours):</p><p><a href=\"{link}\">{link}</a></p>"), ct);
        if (!sent) logger.LogWarning("SMTP not configured – password reset link for {User}: {Link}", user.Username, link);
    }

    public async Task<string> CreateUserTokenLinkAsync(User user, string purpose, TimeSpan validity, string appUrl, string path, CancellationToken ct)
    {
        var raw = jwt.CreateRandomToken();
        db.Set<UserToken>().Add(new UserToken { UserId = user.Id, Purpose = purpose, TokenHash = jwt.Hash(raw), ExpiresAt = DateTime.UtcNow.Add(validity) });
        await db.SaveChangesAsync(ct);
        return $"{appUrl.TrimEnd('/')}{path}?token={Uri.EscapeDataString(raw)}";
    }

    private async Task<(UserToken token, User user)> ConsumeTokenAsync(string raw, string purpose, CancellationToken ct)
    {
        var hash = jwt.Hash(raw ?? "");
        var token = await db.Set<UserToken>().FirstOrDefaultAsync(t => t.TokenHash == hash && t.Purpose == purpose, ct);
        if (token is null || token.UsedAt is not null || token.ExpiresAt < DateTime.UtcNow)
            throw AppException.Validation("token", "The link is invalid or has expired.");
        token.UsedAt = DateTime.UtcNow;
        var user = await db.Set<User>().FirstAsync(u => u.Id == token.UserId, ct);
        return (token, user);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest req, CancellationToken ct = default)
    {
        PasswordPolicy.Validate(req.NewPassword, "newPassword");
        var (_, user) = await ConsumeTokenAsync(req.Token, "PasswordReset", ct);
        user.EmailConfirmed = true;
        await SetPasswordAsync(user, req.NewPassword, revokeSessions: true, ct);
    }

    public async Task SendEmailVerificationAsync(string appUrl, CancellationToken ct = default)
    {
        var user = await db.Set<User>().FirstAsync(u => u.Id == current.UserId, ct);
        if (user.EmailConfirmed) return;
        var link = await CreateUserTokenLinkAsync(user, "EmailVerify", TimeSpan.FromDays(2), appUrl, "/verify-email", ct);
        var sent = await email.SendAsync(user.OrganisationId, new EmailMessage(user.Email, "Verify your email",
            $"<p>Please verify your email address by opening: <a href=\"{link}\">{link}</a></p>"), ct);
        if (!sent) throw new AppException("Email is not configured for your organisation. Ask your administrator to configure SMTP.", 400, "SMTP_NOT_CONFIGURED");
    }

    public async Task VerifyEmailAsync(string token, CancellationToken ct = default)
    {
        var (_, user) = await ConsumeTokenAsync(token, "EmailVerify", ct);
        user.EmailConfirmed = true;
        await db.SaveChangesAsync(ct);
    }

    public static AuthUserDto ToDto(User u) => new(u.Id, u.Username, u.Email, u.FullName, u.UserType, u.OrganisationId, u.Organisation?.Name,
        u.Organisation?.Code, u.MustChangePassword, u.EmailConfirmed, u.ProfileImageUrl);

    public static void NormalizeIdentity(User u)
    {
        u.Username = u.Username.Trim();
        u.Email = u.Email.Trim();
        u.NormalizedUsername = u.Username.ToUpperInvariant();
        u.NormalizedEmail = u.Email.ToUpperInvariant();
    }

    public async Task EnsureUniqueIdentityAsync(string username, string email, Guid? exceptUserId, CancellationToken ct)
    {
        var nu = username.Trim().ToUpperInvariant();
        var ne = email.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(nu)) throw AppException.Validation("username", "Username is required.");
        if (string.IsNullOrWhiteSpace(ne) || !ne.Contains('@')) throw AppException.Validation("email", "A valid email is required.");
        if (await db.Set<User>().AnyAsync(u => u.Id != exceptUserId && (u.NormalizedUsername == nu || u.NormalizedUsername == ne), ct))
            throw AppException.Validation("username", "This username is already taken.");
        if (await db.Set<User>().AnyAsync(u => u.Id != exceptUserId && (u.NormalizedEmail == ne || u.NormalizedEmail == nu), ct))
            throw AppException.Validation("email", "This email is already registered.");
    }
}
