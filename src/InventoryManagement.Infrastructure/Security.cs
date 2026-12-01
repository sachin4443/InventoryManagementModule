using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace InventoryManagement.Infrastructure;

public static class AppPaths
{
    /// <summary>Writable data directory (keys, uploads, backups, exports). Configurable via App:DataPath.</summary>
    public static string DataRoot(IConfiguration config)
    {
        var path = config["App:DataPath"];
        if (string.IsNullOrWhiteSpace(path)) path = Path.Combine(AppContext.BaseDirectory, "App_Data");
        if (!Path.IsPathRooted(path)) path = Path.GetFullPath(path);
        Directory.CreateDirectory(path);
        return path;
    }
}

public class JwtTokenService(IConfiguration config) : IJwtTokenService
{
    public static SymmetricSecurityKey SigningKey(IConfiguration config, string dataRoot)
    {
        var secret = config["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
        {
            // Generate and persist a strong random key once per installation (never committed to source control).
            var file = Path.Combine(dataRoot, "keys", "jwt.key");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            if (!File.Exists(file)) File.WriteAllText(file, Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)));
            secret = File.ReadAllText(file).Trim();
        }
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
    }

    public (string token, DateTime expires) CreateAccessToken(User user, Guid sessionId)
    {
        var key = SigningKey(config, AppPaths.DataRoot(config));
        var minutes = config.GetValue("Jwt:AccessTokenMinutes", 30);
        var expires = DateTime.UtcNow.AddMinutes(minutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("name", user.Username),
            new("fullName", user.FullName),
            new("utype", ((int)user.UserType).ToString()),
            new("sid", sessionId.ToString())
        };
        if (user.OrganisationId is { } org) claims.Add(new Claim("org", org.ToString()));
        var token = new JwtSecurityToken(config["Jwt:Issuer"] ?? "InventoryManagement", config["Jwt:Audience"] ?? "InventoryManagement",
            claims, DateTime.UtcNow, expires, new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public string CreateRandomToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(48));
    public string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}

/// <summary>
/// ECDSA P-256 licence signing. The private key is generated on first use and kept only on the server
/// (App_Data/keys/licence-private.pem). Tokens are verifiable with the public key alone (offline).
/// </summary>
public class EcdsaLicenceSigner : ILicenceSigner
{
    private readonly ECDsa _key;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public EcdsaLicenceSigner(IConfiguration config, ILogger<EcdsaLicenceSigner> logger)
    {
        var dir = Path.Combine(AppPaths.DataRoot(config), "keys");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "licence-private.pem");
        _key = ECDsa.Create();
        if (File.Exists(file)) _key.ImportFromPem(File.ReadAllText(file));
        else
        {
            _key.GenerateKey(ECCurve.NamedCurves.nistP256);
            File.WriteAllText(file, _key.ExportECPrivateKeyPem());
            try { if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite); } catch { }
            logger.LogInformation("Generated new licence signing key pair");
        }
        PublicKeyPem = _key.ExportSubjectPublicKeyInfoPem();
    }

    public string PublicKeyPem { get; }

    public string Sign(LicencePayload payload)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(payload, Json);
        var sig = _key.SignData(body, HashAlgorithmName.SHA256);
        return "IMOS1." + Base64UrlEncoder.Encode(body) + "." + Base64UrlEncoder.Encode(sig);
    }

    public LicencePayload? Verify(string token)
    {
        try
        {
            var parts = token.Trim().Split('.');
            if (parts.Length != 3 || parts[0] != "IMOS1") return null;
            var body = Base64UrlEncoder.DecodeBytes(parts[1]);
            var sig = Base64UrlEncoder.DecodeBytes(parts[2]);
            if (!_key.VerifyData(body, sig, HashAlgorithmName.SHA256)) return null;
            return JsonSerializer.Deserialize<LicencePayload>(body, Json);
        }
        catch { return null; }
    }
}

public class SecretProtector(IDataProtectionProvider provider) : ISecretProtector
{
    private readonly IDataProtector _p = provider.CreateProtector("InventoryManagement.Secrets.v1");
    public string Protect(string plain) => _p.Protect(plain);
    public string? Unprotect(string? cipher)
    {
        if (string.IsNullOrEmpty(cipher)) return null;
        try { return _p.Unprotect(cipher); } catch { return null; }
    }
}

public class SetupTokenProvider : ISetupTokenProvider
{
    private readonly string _file;
    private string? _token;

    public SetupTokenProvider(IConfiguration config)
    {
        _file = Path.Combine(AppPaths.DataRoot(config), "setup-token.txt");
        var fromEnv = Environment.GetEnvironmentVariable("SETUP_TOKEN");
        if (!string.IsNullOrWhiteSpace(fromEnv)) _token = fromEnv.Trim();
        else if (File.Exists(_file)) _token = File.ReadAllText(_file).Trim();
    }

    public string? Token => _token;

    public string EnsureToken()
    {
        if (string.IsNullOrEmpty(_token))
        {
            _token = Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
            File.WriteAllText(_file, _token);
        }
        return _token;
    }

    public bool Validate(string? token) => !string.IsNullOrEmpty(_token) && token is not null &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(_token), Encoding.UTF8.GetBytes(token.Trim()));

    public void Invalidate()
    {
        _token = null;
        try { if (File.Exists(_file)) File.Delete(_file); } catch { }
    }
}
