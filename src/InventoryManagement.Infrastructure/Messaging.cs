using System.Net.Http.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace InventoryManagement.Infrastructure;

public class SmtpEmailSender(IAppDbContext db, ISecretProtector protector, ITenantContext tenant, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task<bool> SendAsync(Guid? organisationId, EmailMessage message, CancellationToken ct = default)
    {
        var config = await ResolveAsync(organisationId, ct);
        if (config is null) return false;
        await SendWithConfigAsync(config, message, ct);
        return true;
    }

    private async Task<SmtpConfig?> ResolveAsync(Guid? organisationId, CancellationToken ct)
    {
        using var _ = tenant.BeginPlatformScope();
        if (organisationId is { } org)
        {
            var s = await db.Set<OrganisationSettings>().AsNoTracking().FirstOrDefaultAsync(x => x.OrganisationId == org, ct);
            if (s is { SmtpHost: { Length: > 0 }, FromEmail: { Length: > 0 } })
                return new SmtpConfig(s.SmtpHost, s.SmtpPort ?? 587, s.SmtpUsername, protector.Unprotect(s.SmtpPasswordEncrypted), s.FromEmail, s.FromName ?? "Inventory Management", s.SmtpUseSsl);
        }
        var settings = await db.Set<SystemSetting>().AsNoTracking().Where(x => x.Key.StartsWith("Smtp.")).ToDictionaryAsync(x => x.Key, x => x, ct);
        string? Get(string k) => settings.TryGetValue(k, out var v) ? (v.IsEncrypted ? protector.Unprotect(v.Value) : v.Value) : null;
        var host = Get(SettingKeys.SmtpHost);
        var from = Get(SettingKeys.SmtpFrom);
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from)) return null;
        return new SmtpConfig(host, int.TryParse(Get(SettingKeys.SmtpPort), out var p) ? p : 587, Get(SettingKeys.SmtpUser), Get(SettingKeys.SmtpPassword), from,
            Get(SettingKeys.SmtpFromName) ?? "Inventory Management", Get(SettingKeys.SmtpSsl) != "false");
    }

    public async Task SendWithConfigAsync(SmtpConfig config, EmailMessage message, CancellationToken ct = default)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(config.FromName, config.FromEmail));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;
        mime.Body = new BodyBuilder { HtmlBody = message.HtmlBody }.ToMessageBody();
        using var client = new SmtpClient { Timeout = 20000 };
        var options = config.UseSsl ? (config.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls) : SecureSocketOptions.None;
        await client.ConnectAsync(config.Host, config.Port, options, ct);
        if (!string.IsNullOrEmpty(config.Username)) await client.AuthenticateAsync(config.Username, config.Password ?? "", ct);
        await client.SendAsync(mime, ct);
        await client.DisconnectAsync(true, ct);
        logger.LogInformation("Email sent to {To}: {Subject}", message.To, message.Subject);
    }
}

/// <summary>Generic HTTP SMS gateway adapter: POST JSON {apiKey, sender, to, message} to the configured URL.</summary>
public class HttpSmsSender(IHttpClientFactory http, IAppDbContext db, ISecretProtector protector, ITenantContext tenant) : ISmsSender
{
    public async Task<(bool ok, string message)> SendAsync(SmsConfig config, string mobile, string text, CancellationToken ct = default)
    {
        try
        {
            var client = http.CreateClient("sms");
            client.Timeout = TimeSpan.FromSeconds(15);
            using var req = new HttpRequestMessage(HttpMethod.Post, config.ApiUrl)
            {
                Content = JsonContent.Create(new { apiKey = config.ApiKey, sender = config.SenderId, to = mobile, message = text })
            };
            req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + config.ApiKey);
            var res = await client.SendAsync(req, ct);
            var body = await res.Content.ReadAsStringAsync(ct);
            return (res.IsSuccessStatusCode, $"Gateway responded {(int)res.StatusCode}: {(body.Length > 300 ? body[..300] : body)}");
        }
        catch (Exception ex) { return (false, "SMS gateway error: " + ex.Message); }
    }

    public async Task<bool> SendAsync(Guid organisationId, string mobile, string text, CancellationToken ct = default)
    {
        using var _ = tenant.BeginPlatformScope();
        var s = await db.Set<OrganisationSettings>().AsNoTracking().FirstOrDefaultAsync(x => x.OrganisationId == organisationId, ct);
        if (s is null || string.IsNullOrWhiteSpace(s.SmsApiUrl) || string.IsNullOrEmpty(s.SmsApiKeyEncrypted)) return false;
        var (ok, _) = await SendAsync(new SmsConfig(s.SmsProvider ?? "Generic", s.SmsApiUrl, protector.Unprotect(s.SmsApiKeyEncrypted)!, s.SmsSenderId ?? ""), mobile, text, ct);
        return ok;
    }
}

/// <summary>Local disk storage under App_Data/uploads/{organisation}/... Swap with an S3 implementation via DI.</summary>
public class LocalFileStorage(IConfiguration config) : IFileStorage
{
    private string Root => Path.Combine(AppPaths.DataRoot(config), "uploads");

    public async Task<StoredFile> SaveAsync(Guid? organisationId, string folder, string fileName, Stream content, string contentType, CancellationToken ct = default)
    {
        var safeFolder = string.Join("_", folder.Split(Path.GetInvalidFileNameChars())).Replace("..", "");
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var relative = Path.Combine(organisationId?.ToString() ?? "platform", safeFolder, $"{Guid.CreateVersion7():N}{ext}");
        var full = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await using var fs = File.Create(full);
        await content.CopyToAsync(fs, ct);
        return new StoredFile(relative.Replace('\\', '/'), fs.Length, contentType);
    }

    public Task<Stream?> OpenAsync(string storagePath, CancellationToken ct = default)
    {
        var full = GetAbsolutePath(storagePath);
        return Task.FromResult<Stream?>(File.Exists(full) ? File.OpenRead(full) : null);
    }

    public Task DeleteAsync(string storagePath, CancellationToken ct = default)
    {
        var full = GetAbsolutePath(storagePath);
        if (File.Exists(full)) File.Delete(full);
        return Task.CompletedTask;
    }

    public string GetAbsolutePath(string storagePath)
    {
        var full = Path.GetFullPath(Path.Combine(Root, storagePath));
        if (!full.StartsWith(Path.GetFullPath(Root))) throw new UnauthorizedAccessException("Invalid path.");
        return full;
    }
}
