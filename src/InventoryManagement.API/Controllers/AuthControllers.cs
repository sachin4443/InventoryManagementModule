using InventoryManagement.API.Infrastructure;
using InventoryManagement.Application.Services;
using InventoryManagement.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InventoryManagement.API.Controllers;

[ApiController]
[Route("api/v1/setup")]
[EnableRateLimiting("auth")]
public class SetupController(SetupService setup, IConfiguration config, IWebHostEnvironment env) : ControllerBase
{
    /// <summary>Installation status (public). Never reveals secrets.</summary>
    [HttpGet("status")]
    public async Task<SetupStatus> Status(CancellationToken ct)
    {
        try { return await setup.StatusAsync(ct); }
        catch { return new SetupStatus(false, false, null, false, "Inventory Management – One Solution", true); }
    }

    /// <summary>Completes first-run setup: creates the first Root Admin. Requires the one-time setup token.</summary>
    [HttpPost("complete")]
    public async Task<IActionResult> Complete(SetupRequest req, CancellationToken ct)
    {
        await setup.CompleteAsync(req, ct);
        return Ok(new { message = "Setup completed. You can now sign in as Root Admin." });
    }

    public record DbConnectionInput(string SetupToken, string Host, int Port, string Database, string Username, string Password);

    /// <summary>Tests a PostgreSQL connection (only before installation).</summary>
    [HttpPost("test-database")]
    public async Task<IActionResult> TestDatabase(DbConnectionInput input, [FromServices] Application.Services.ISetupTokenProvider tokens, CancellationToken ct)
    {
        if ((await setup.StatusAsync(ct)).Installed) return Forbid();
        if (!tokens.Validate(input.SetupToken)) return BadRequest(new ApiResponse(false, Message: "Invalid setup token.", Code: "INVALID_SETUP_TOKEN"));
        var cs = new Npgsql.NpgsqlConnectionStringBuilder { Host = input.Host, Port = input.Port, Database = input.Database, Username = input.Username, Password = input.Password }.ConnectionString;
        var (ok, message) = await DatabaseInitializer.TestConnectionAsync(cs);
        return Ok(new { success = ok, message });
    }

    /// <summary>Saves the PostgreSQL connection (without password) to appsettings.Local.json. Password must be supplied via DB_PASSWORD environment variable. Restart required.</summary>
    [HttpPost("save-database")]
    public async Task<IActionResult> SaveDatabase(DbConnectionInput input, [FromServices] Application.Services.ISetupTokenProvider tokens, CancellationToken ct)
    {
        if ((await setup.StatusAsync(ct)).Installed) return Forbid();
        if (!tokens.Validate(input.SetupToken)) return BadRequest(new ApiResponse(false, Message: "Invalid setup token.", Code: "INVALID_SETUP_TOKEN"));
        var cs = new Npgsql.NpgsqlConnectionStringBuilder { Host = input.Host, Port = input.Port, Database = input.Database, Username = input.Username }.ConnectionString;
        var file = Path.Combine(env.ContentRootPath, "appsettings.Local.json");
        await System.IO.File.WriteAllTextAsync(file, System.Text.Json.JsonSerializer.Serialize(new { ConnectionStrings = new { Default = cs } }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }), ct);
        return Ok(new { saved = true, message = "Connection saved (password excluded). Set DB_PASSWORD in your environment / .env and restart the application." });
    }
}

[ApiController]
[Route("api/v1/auth")]
public class AuthController(AuthService auth, SystemSettingsService settings) : ControllerBase
{
    [HttpPost("login"), EnableRateLimiting("auth")]
    public Task<LoginResponse> Login(LoginRequest req, CancellationToken ct) => auth.LoginAsync(req, ct);

    [HttpPost("refresh"), EnableRateLimiting("auth")]
    public Task<LoginResponse> Refresh(RefreshRequest req, CancellationToken ct) => auth.RefreshAsync(req, ct);

    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout(RefreshRequest req, CancellationToken ct) { await auth.LogoutAsync(req.RefreshToken, ct); return Ok(); }

    [HttpGet("me"), Authorize]
    public Task<AuthUserDto> Me(CancellationToken ct) => auth.MeAsync(ct);

    [HttpPost("change-password"), Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest req, CancellationToken ct) { await auth.ChangePasswordAsync(req, ct); return Ok(); }

    [HttpPost("forgot-password"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Forgot(ForgotPasswordRequest req, CancellationToken ct)
    {
        await auth.ForgotPasswordAsync(req, await AppUrl(ct), ct);
        return Ok(new { message = "If the email is registered, a reset link has been sent." });
    }

    [HttpPost("reset-password"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Reset(ResetPasswordRequest req, CancellationToken ct) { await auth.ResetPasswordAsync(req, ct); return Ok(new { message = "Password updated. Please sign in." }); }

    [HttpPost("send-verification"), Authorize]
    public async Task<IActionResult> SendVerification(CancellationToken ct) { await auth.SendEmailVerificationAsync(await AppUrl(ct), ct); return Ok(new { message = "Verification email sent." }); }

    public record TokenInput(string Token);
    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(TokenInput input, CancellationToken ct) { await auth.VerifyEmailAsync(input.Token, ct); return Ok(new { message = "Email verified." }); }

    [HttpGet("sessions"), Authorize]
    public Task<object> Sessions(CancellationToken ct) => auth.SessionsAsync(ct);

    [HttpDelete("sessions/{id:guid}"), Authorize]
    public async Task<IActionResult> RevokeSession(Guid id, CancellationToken ct) { await auth.RevokeSessionAsync(id, ct); return Ok(); }

    private async Task<string> AppUrl(CancellationToken ct) =>
        await settings.GetAsync(SettingKeys.AppUrl, ct) ?? $"{Request.Scheme}://{Request.Host}";
}

[ApiController]
[Route("api/v1/public")]
public class PublicController(OrganisationSettingsService settings, SystemSettingsService system) : ControllerBase
{
    /// <summary>Organisation login-page branding by code.</summary>
    [HttpGet("branding/{code}")]
    public async Task<IActionResult> Branding(string code, CancellationToken ct) =>
        await settings.PublicBrandingAsync(code, ct) is { } b ? Ok(b) : NotFound(new ApiResponse(false, Message: "Organisation not found", Code: "NOT_FOUND"));

    [HttpGet("app-info")]
    public async Task<object> AppInfo(CancellationToken ct)
    {
        try
        {
            return new
            {
                name = await system.GetAsync(SettingKeys.AppName, ct) ?? "Inventory Management – One Solution",
                supportEmail = await system.GetAsync(SettingKeys.SupportEmail, ct),
                supportPhone = await system.GetAsync(SettingKeys.SupportPhone, ct)
            };
        }
        catch { return new { name = "Inventory Management – One Solution", supportEmail = (string?)null, supportPhone = (string?)null }; }
    }

    [HttpGet("health")]
    public async Task<object> Health([FromServices] AppDbContext db, CancellationToken ct)
    {
        bool dbOk;
        try { dbOk = await db.Database.CanConnectAsync(ct); } catch { dbOk = false; }
        return new { status = dbOk ? "Healthy" : "Degraded", database = dbOk, time = DateTime.UtcNow };
    }
}
