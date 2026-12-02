using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace InventoryManagement.Application.Abstractions;

/// <summary>Application view of the EF Core context (implemented in Persistence).</summary>
public interface IAppDbContext
{
    DbSet<T> Set<T>() where T : class;
    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }
    EntityEntry<T> Entry<T>(T entity) where T : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Who is calling. Populated from the validated JWT.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
    Guid? OrganisationId { get; }
    UserType? UserType { get; }
    string? UserName { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
    bool IsPlatformAdmin => UserType is Domain.Enums.UserType.RootAdmin or Domain.Enums.UserType.SuperAdmin;
}

/// <summary>Scoped tenant context used by the global query filters.</summary>
public interface ITenantContext
{
    Guid? OrganisationId { get; }
    /// <summary>True only inside explicitly privileged platform operations.</summary>
    bool BypassFilter { get; }
    void SetOrganisation(Guid? organisationId);
    IDisposable BeginPlatformScope();
    IDisposable BeginOrganisationScope(Guid organisationId);
}

public record TokenPair(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt);

public interface IJwtTokenService
{
    (string token, DateTime expires) CreateAccessToken(User user, Guid sessionId);
    string CreateRandomToken();
    string Hash(string value);
}

public record LicencePayload(
    string Lid, Guid Org, string OrgCode, Guid Plan, string PlanCode, DateTime Start, DateTime? Exp,
    int Users, int Branches, int Warehouses, string[] Modules, DateTime Iat, Dictionary<string, int>? Seats = null);

public interface ILicenceSigner
{
    string Sign(LicencePayload payload);
    /// <summary>Returns the payload when the signature is valid, otherwise null.</summary>
    LicencePayload? Verify(string token);
    string PublicKeyPem { get; }
}

public interface ISecretProtector
{
    string Protect(string plain);
    string? Unprotect(string? cipher);
}

public record EmailMessage(string To, string Subject, string HtmlBody);
public record SmtpConfig(string Host, int Port, string? Username, string? Password, string FromEmail, string FromName, bool UseSsl);

public interface IEmailSender
{
    /// <summary>Sends using the organisation SMTP settings (or platform settings). Returns false when no SMTP is configured.</summary>
    Task<bool> SendAsync(Guid? organisationId, EmailMessage message, CancellationToken ct = default);
    Task SendWithConfigAsync(SmtpConfig config, EmailMessage message, CancellationToken ct = default);
}

public record SmsConfig(string Provider, string ApiUrl, string ApiKey, string SenderId);
public interface ISmsSender
{
    Task<(bool ok, string message)> SendAsync(SmsConfig config, string mobile, string text, CancellationToken ct = default);
    Task<bool> SendAsync(Guid organisationId, string mobile, string text, CancellationToken ct = default);
}

public record StoredFile(string StoragePath, long Size, string ContentType);
public interface IFileStorage
{
    Task<StoredFile> SaveAsync(Guid? organisationId, string folder, string fileName, Stream content, string contentType, CancellationToken ct = default);
    Task<Stream?> OpenAsync(string storagePath, CancellationToken ct = default);
    Task DeleteAsync(string storagePath, CancellationToken ct = default);
    string GetAbsolutePath(string storagePath);
}

public interface INotificationPusher
{
    Task PushAsync(Guid userId, object payload);
}

public record ReportColumn(string Key, string Label, string Type = "string", bool Total = false);
public class ReportData
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public List<ReportColumn> Columns { get; set; } = new();
    public List<Dictionary<string, object?>> Rows { get; set; } = new();
    public Dictionary<string, object?> Totals { get; set; } = new();
    public Dictionary<string, string> AppliedFilters { get; set; } = new();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public record ExportBranding(string OrganisationName, string? LogoPath, string PrimaryColor, string? Address, string? Gstin);

public interface IExportService
{
    byte[] ToCsv(ReportData data);
    byte[] ToXlsx(ReportData data);
    byte[] ToPdf(ReportData data, ExportBranding branding);
    byte[] DocumentPdf(Domain.Entities.DocumentBase document, string title, ExportBranding branding, string? partyName, string? partyDetails, IReadOnlyDictionary<Guid, string> productNames, string? complianceNote = null, string? qrPayload = null);
    List<Dictionary<string, string?>> ReadTable(Stream stream, string fileName);
}
