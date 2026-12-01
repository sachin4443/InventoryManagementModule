using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FluentValidation;
using InventoryManagement.API.Infrastructure;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Services;
using InventoryManagement.Application.Validation;
using InventoryManagement.Infrastructure;
using InventoryManagement.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;
using InventoryManagement.API;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false).AddEnvironmentVariables();

builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File(Path.Combine(AppPaths.DataRoot(ctx.Configuration), "logs", "api-.log"), rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14));

builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();
builder.Services.AddSingleton<INotificationPusher, SignalRNotificationPusher>();
builder.Services.AddSingleton<IUserIdProvider, SubClaimUserIdProvider>();
builder.Services.AddSignalR();

builder.Services.AddControllers(o =>
{
    o.Filters.Add<ApiResponseFilter>();
    o.Filters.Add<FluentValidationFilter>();
}).AddJsonOptions(o =>
{
    o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    o.JsonSerializerOptions.NumberHandling = JsonNumberHandling.AllowReadingFromString;
}).ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ctx =>
    new UnprocessableEntityObjectResult(new ApiResponse(false, null, "One or more validation errors occurred.", "VALIDATION_FAILED",
        ctx.ModelState.Where(m => m.Value?.Errors.Count > 0).ToDictionary(m => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(m.Key.TrimStart('$', '.')), m => m.Value!.Errors.Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage).ToArray()))));

var dataRoot = AppPaths.DataRoot(builder.Configuration);
var signingKey = JwtTokenService.SigningKey(builder.Configuration, dataRoot);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "InventoryManagement",
        ValidateAudience = true, ValidAudience = builder.Configuration["Jwt:Audience"] ?? "InventoryManagement",
        ValidateIssuerSigningKey = true, IssuerSigningKey = signingKey, ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = "name"
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            var token = ctx.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments("/hubs")) ctx.Token = token;
            return Task.CompletedTask;
        },
        OnChallenge = async ctx =>
        {
            ctx.HandleResponse();
            ctx.Response.StatusCode = 401;
            await ctx.Response.WriteAsJsonAsync(new ApiResponse(false, null, "Authentication required.", "UNAUTHORIZED"));
        }
    };
});
builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("RateLimit:AuthPerMinute", 20), Window = TimeSpan.FromMinutes(1) }));
    o.OnRejected = async (ctx, ct) => await ctx.HttpContext.Response.WriteAsJsonAsync(new ApiResponse(false, null, "Too many attempts. Please wait a minute and try again.", "RATE_LIMITED"), ct);
});

var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? new[] { "http://localhost:5173" };
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Inventory Management – One Solution API", Version = "v1", Description = "Multi-tenant SaaS ERP & Inventory Management REST API" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT", Description = "JWT access token" });
    c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", doc)] = new List<string>() });
    var xml = Path.Combine(AppContext.BaseDirectory, "InventoryManagement.API.xml");
    if (File.Exists(xml)) c.IncludeXmlComments(xml);
    c.CustomSchemaIds(t => t.FullName!.Replace("+", "."));
});

var app = builder.Build();

// ---------- CLI commands ----------
if (args.Length > 0 && args[0] is "migrate" or "bootstrap-root" or "setup-token")
{
    Environment.ExitCode = await Cli.RunAsync(app, args);
    return;
}

// ---------- Database bootstrap (safe: create-if-missing, migrate, seed; never drops) ----------
var startupLogger = app.Services.GetRequiredService<ILogger<Program>>();
var autoMigrate = app.Configuration.GetValue("Database:AutoMigrate", true);
try
{
    await DatabaseInitializer.InitialiseAsync(app.Services, startupLogger, autoMigrate);
    _ = app.Services.GetRequiredService<ILicenceSigner>();
    using var scope = app.Services.CreateScope();
    var status = await scope.ServiceProvider.GetRequiredService<SetupService>().StatusAsync();
    if (!status.Installed)
    {
        var token = app.Services.GetRequiredService<SetupTokenProvider>().EnsureToken();
        startupLogger.LogWarning("==================================================================");
        startupLogger.LogWarning(" FIRST-RUN SETUP REQUIRED. Open the web app and use setup token: {Token}", token);
        startupLogger.LogWarning(" (also saved in {Path})", Path.Combine(dataRoot, "setup-token.txt"));
        startupLogger.LogWarning("==================================================================");
    }
}
catch (Exception ex)
{
    startupLogger.LogError(ex, "Database initialisation failed. The API is running in setup/degraded mode – check the PostgreSQL connection (ConnectionStrings:Default / DB_PASSWORD).");
    app.Services.GetRequiredService<SetupTokenProvider>().EnsureToken();
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseSerilogRequestLogging(o => o.GetLevel = (ctx, _, ex) => ex is not null || ctx.Response.StatusCode >= 500 ? Serilog.Events.LogEventLevel.Error : Serilog.Events.LogEventLevel.Debug);
app.UseSwagger();
app.UseSwaggerUI(c => { c.SwaggerEndpoint("/swagger/v1/swagger.json", "Inventory Management API v1"); c.DocumentTitle = "Inventory Management API"; });
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications").RequireAuthorization();
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }
