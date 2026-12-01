using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Application.Services;

public record SetupRequest(string SetupToken, string Username, string Email, string FullName, string Password, string ConfirmPassword,
    string ApplicationName, string ApplicationUrl);

public record SetupStatus(bool Installed, bool DatabaseConnected, string? DatabaseInfo, bool RootAdminExists, string ApplicationName, bool SetupTokenRequired);

/// <summary>Holds the one-time setup token generated at startup when the platform is not installed.</summary>
public interface ISetupTokenProvider
{
    string? Token { get; }
    bool Validate(string? token);
    void Invalidate();
}

public static class SettingKeys
{
    public const string Installed = "Installation.Completed";
    public const string InstalledAt = "Installation.CompletedAt";
    public const string AppName = "App.Name";
    public const string AppUrl = "App.Url";
    public const string SmtpHost = "Smtp.Host";
    public const string SmtpPort = "Smtp.Port";
    public const string SmtpUser = "Smtp.Username";
    public const string SmtpPassword = "Smtp.Password";
    public const string SmtpFrom = "Smtp.FromEmail";
    public const string SmtpFromName = "Smtp.FromName";
    public const string SmtpSsl = "Smtp.UseSsl";
    public const string BackupScheduleHours = "Backup.ScheduleHours";
    public const string BackupRetentionDays = "Backup.RetentionDays";
    public const string DataRetentionDays = "Data.AuditRetentionDays";
    public const string SupportEmail = "Support.Email";
    public const string SupportPhone = "Support.Phone";
}

public class SystemSettingsService(IAppDbContext db, ISecretProtector protector)
{
    public async Task<string?> GetAsync(string key, CancellationToken ct = default)
    {
        var s = await db.Set<SystemSetting>().AsNoTracking().FirstOrDefaultAsync(x => x.Key == key, ct);
        return s is null ? null : s.IsEncrypted ? protector.Unprotect(s.Value) : s.Value;
    }

    public async Task SetAsync(string key, string? value, bool encrypt = false, CancellationToken ct = default)
    {
        var s = await db.Set<SystemSetting>().FirstOrDefaultAsync(x => x.Key == key, ct);
        if (s is null) { s = new SystemSetting { Key = key }; db.Set<SystemSetting>().Add(s); }
        s.IsEncrypted = encrypt;
        s.Value = encrypt && !string.IsNullOrEmpty(value) ? protector.Protect(value) : value;
        await db.SaveChangesAsync(ct);
    }

    public async Task<Dictionary<string, string?>> GetAllPublicAsync(CancellationToken ct = default)
    {
        var all = await db.Set<SystemSetting>().AsNoTracking().ToListAsync(ct);
        return all.ToDictionary(s => s.Key, s => s.IsEncrypted ? (string.IsNullOrEmpty(s.Value) ? null : "********") : s.Value);
    }

    public async Task<bool> IsInstalledAsync(CancellationToken ct = default) => await GetAsync(SettingKeys.Installed, ct) == "true";
}

public class SetupService(IAppDbContext db, SystemSettingsService settings, AuthService auth, ISetupTokenProvider tokens)
{
    public async Task<SetupStatus> StatusAsync(CancellationToken ct = default)
    {
        bool connected; string? info = null;
        try
        {
            connected = await db.Database.CanConnectAsync(ct);
            var cs = db.Database.GetDbConnection();
            info = $"{cs.DataSource} / {cs.Database}";
        }
        catch { connected = false; }
        if (!connected) return new SetupStatus(false, false, info, false, "Inventory Management – One Solution", true);
        var installed = await settings.IsInstalledAsync(ct);
        var rootExists = await db.Set<User>().AnyAsync(u => u.UserType == UserType.RootAdmin, ct);
        var name = await settings.GetAsync(SettingKeys.AppName, ct) ?? "Inventory Management – One Solution";
        return new SetupStatus(installed || rootExists, true, info, rootExists, name, !(installed || rootExists));
    }

    public async Task CompleteAsync(SetupRequest req, CancellationToken ct = default)
    {
        if (await settings.IsInstalledAsync(ct) || await db.Set<User>().AnyAsync(u => u.UserType == UserType.RootAdmin, ct))
            throw new AppException("Setup has already been completed.", 409, "ALREADY_INSTALLED");
        if (!tokens.Validate(req.SetupToken))
            throw AppException.Validation("setupToken", "Invalid setup token. Use the token printed in the server console / App_Data/setup-token.txt.");
        await CreateRootAdminAsync(req.Username, req.Email, req.FullName, req.Password, req.ConfirmPassword, ct);
        await settings.SetAsync(SettingKeys.AppName, string.IsNullOrWhiteSpace(req.ApplicationName) ? "Inventory Management – One Solution" : req.ApplicationName.Trim(), ct: ct);
        await settings.SetAsync(SettingKeys.AppUrl, req.ApplicationUrl?.Trim(), ct: ct);
        await settings.SetAsync(SettingKeys.Installed, "true", ct: ct);
        await settings.SetAsync(SettingKeys.InstalledAt, DateTime.UtcNow.ToString("O"), ct: ct);
        tokens.Invalidate();
    }

    /// <summary>Also used by the CLI bootstrap command. Only succeeds when no root admin exists.</summary>
    public async Task<User> CreateRootAdminAsync(string username, string email, string fullName, string password, string confirm, CancellationToken ct = default)
    {
        if (await db.Set<User>().AnyAsync(u => u.UserType == UserType.RootAdmin, ct))
            throw new AppException("A root administrator already exists.", 409, "ALREADY_INSTALLED");
        if (password != confirm) throw AppException.Validation("confirmPassword", "Passwords do not match.");
        PasswordPolicy.Validate(password);
        await auth.EnsureUniqueIdentityAsync(username, email, null, ct);
        var user = new User
        {
            Username = username, Email = email, FullName = string.IsNullOrWhiteSpace(fullName) ? username : fullName.Trim(),
            UserType = UserType.RootAdmin, IsActive = true, EmailConfirmed = true
        };
        AuthService.NormalizeIdentity(user);
        user.PasswordHash = auth.HashPassword(user, password);
        db.Set<User>().Add(user);
        await db.SaveChangesAsync(ct);
        return user;
    }
}
