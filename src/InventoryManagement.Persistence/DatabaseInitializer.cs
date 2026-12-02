using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Modules;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace InventoryManagement.Persistence;

public class TenantContext : ITenantContext
{
    private Guid? _organisationId;
    private int _bypassDepth;

    public Guid? OrganisationId => _organisationId;
    public bool BypassFilter => _bypassDepth > 0;

    public void SetOrganisation(Guid? organisationId) => _organisationId = organisationId;

    public IDisposable BeginPlatformScope()
    {
        _bypassDepth++;
        return new Scope(() => _bypassDepth--);
    }

    public IDisposable BeginOrganisationScope(Guid organisationId)
    {
        var previous = _organisationId;
        var previousBypass = _bypassDepth;
        _organisationId = organisationId;
        _bypassDepth = 0;
        return new Scope(() => { _organisationId = previous; _bypassDepth = previousBypass; });
    }

    private sealed class Scope(Action onDispose) : IDisposable
    {
        private bool _disposed;
        public void Dispose() { if (!_disposed) { _disposed = true; onDispose(); } }
    }
}

public static class PersistenceRegistration
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration config)
    {
        var cs = DatabaseInitializer.BuildConnectionString(config);
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(cs, npg => npg.MigrationsHistoryTable("__EFMigrationsHistory")));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        return services;
    }
}

/// <summary>Safe database bootstrap: create database if missing, apply pending migrations, seed system data. Never drops data.</summary>
public static class DatabaseInitializer
{
    public static string BuildConnectionString(IConfiguration config)
    {
        var cs = config.GetConnectionString("Default") ?? "Host=localhost;Port=5431;Database=InventryMgmt;Username=postgres";
        var builder = new NpgsqlConnectionStringBuilder(cs);
        var envPassword = Environment.GetEnvironmentVariable("DB_PASSWORD") ?? config["Database:Password"];
        if (!string.IsNullOrEmpty(envPassword)) builder.Password = envPassword;
        foreach (var (key, setter) in new (string, Action<string>)[]
        {
            ("DB_HOST", v => builder.Host = v), ("DB_PORT", v => builder.Port = int.Parse(v)),
            ("DB_NAME", v => builder.Database = v), ("DB_USER", v => builder.Username = v)
        })
        {
            var v = Environment.GetEnvironmentVariable(key);
            if (!string.IsNullOrWhiteSpace(v)) setter(v);
        }
        return builder.ConnectionString;
    }

    public static async Task<(bool ok, string message)> TestConnectionAsync(string connectionString)
    {
        try
        {
            var b = new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres", Timeout = 5 };
            await using var conn = new NpgsqlConnection(b.ConnectionString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("select version()", conn);
            return (true, (string)(await cmd.ExecuteScalarAsync())!);
        }
        catch (Exception ex) { return (false, ex.Message); }
    }

    public static async Task EnsureDatabaseExistsAsync(string connectionString, ILogger logger)
    {
        var target = new NpgsqlConnectionStringBuilder(connectionString);
        var dbName = target.Database ?? throw new InvalidOperationException("Database name missing in connection string.");
        var admin = new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres", Pooling = false };
        await using var conn = new NpgsqlConnection(admin.ConnectionString);
        await conn.OpenAsync();
        await using var check = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @n", conn);
        check.Parameters.AddWithValue("n", dbName);
        if (await check.ExecuteScalarAsync() is null)
        {
            // Identifier cannot be parameterised; quote it safely.
            var quoted = "\"" + dbName.Replace("\"", "\"\"") + "\"";
            await using var create = new NpgsqlCommand($"CREATE DATABASE {quoted} ENCODING 'UTF8'", conn);
            await create.ExecuteNonQueryAsync();
            logger.LogInformation("Created database {Database}", dbName);
        }
    }

    public static async Task InitialiseAsync(IServiceProvider services, ILogger logger, bool applyMigrations = true)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cs = db.Database.GetConnectionString()!;
        await EnsureDatabaseExistsAsync(cs, logger);
        if (applyMigrations)
        {
            var history = db.Database.GetService<Microsoft.EntityFrameworkCore.Migrations.IHistoryRepository>();
            var pending = await history.ExistsAsync()
                ? (await db.Database.GetPendingMigrationsAsync()).ToList()
                : db.Database.GetMigrations().ToList();
            if (pending.Count > 0)
            {
                logger.LogInformation("Applying {Count} pending migration(s): {Migrations}", pending.Count, string.Join(", ", pending));
                await db.Database.MigrateAsync();
            }
        }
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        using (tenant.BeginPlatformScope())
            await SystemSeeder.SeedAsync(db, logger);
    }
}

/// <summary>Idempotent system seed: module catalogue, business types, inventory levels, templates and the permanent Free plan. No user accounts are created.</summary>
public static class SystemSeeder
{
    public static async Task SeedAsync(AppDbContext db, ILogger logger)
    {
        // Modules: insert missing, refresh metadata of existing system modules.
        var existing = await db.Set<ModuleDefinition>().ToDictionaryAsync(m => m.Code);
        foreach (var m in ModuleCatalog.All)
        {
            if (!existing.TryGetValue(m.Code, out var def))
            {
                def = new ModuleDefinition { Code = m.Code };
                db.Add(def);
            }
            def.Name = m.Name; def.Group = m.Group; def.Route = m.Route; def.Icon = m.Icon; def.SortOrder = m.Order;
            def.SupportedActions = m.Actions; def.IsCore = m.Core; def.ParentCode = m.Parent;
        }

        var levels = await db.Set<InventoryLevel>().ToDictionaryAsync(l => l.Code);
        foreach (var l in TemplateCatalog.Levels)
            if (!levels.ContainsKey(l.Code))
            {
                var lv = new InventoryLevel { Code = l.Code, Name = l.Name, Description = l.Description, Rank = l.Rank };
                db.Add(lv); levels[l.Code] = lv;
            }

        var types = await db.Set<BusinessType>().ToDictionaryAsync(b => b.Code);
        foreach (var b in TemplateCatalog.BusinessTypes)
            if (!types.ContainsKey(b.Code))
            {
                var bt = new BusinessType { Code = b.Code, Name = b.Name, Description = b.Description, IsSystem = true, SortOrder = b.Order };
                db.Add(bt); types[b.Code] = bt;
            }
        await db.SaveChangesAsync();

        // Default templates: only create when no template exists for the combination (never overwrite admin edits).
        var templateKeys = await db.Set<ModuleTemplate>().Select(t => new { t.BusinessTypeId, t.InventoryLevelId }).ToListAsync();
        foreach (var b in TemplateCatalog.BusinessTypes)
            foreach (var l in TemplateCatalog.Levels)
            {
                var bt = types[b.Code]; var lv = levels[l.Code];
                if (templateKeys.Any(k => k.BusinessTypeId == bt.Id && k.InventoryLevelId == lv.Id)) continue;
                var t = new ModuleTemplate
                {
                    Name = $"{b.Name} – {l.Name}", BusinessTypeId = bt.Id, InventoryLevelId = lv.Id, IsDefault = true,
                    Description = $"Default template for {b.Name} at {l.Name} level."
                };
                var order = 0;
                foreach (var code in TemplateCatalog.ModulesFor(b.Code, l.Rank).OrderBy(c => ModuleCatalog.ByCode[c].Order))
                    t.Items.Add(new ModuleTemplateItem { ModuleCode = code, SortOrder = order++, AllowedActions = ModuleCatalog.ByCode[code].Actions });
                db.Add(t);
            }

        // Template upgrades: add modules introduced in newer versions to the default templates (never removes admin choices).
        const int templateVersion = 2;
        var versionSetting = await db.Set<SystemSetting>().FirstOrDefaultAsync(x => x.Key == "Templates.Version");
        if (versionSetting is null || int.Parse(versionSetting.Value ?? "1") < templateVersion)
        {
            await db.SaveChangesAsync();
            var defaults = await db.Set<ModuleTemplate>().Include(t => t.Items).Include(t => t.BusinessType).Include(t => t.InventoryLevel).Where(t => t.IsDefault).ToListAsync();
            foreach (var t in defaults)
            {
                var wanted = TemplateCatalog.ModulesFor(t.BusinessType!.Code, t.InventoryLevel!.Rank);
                var order = t.Items.Count == 0 ? 0 : t.Items.Max(i => i.SortOrder) + 1;
                foreach (var code in wanted.Where(c => t.Items.All(i => i.ModuleCode != c)))
                    db.Add(new ModuleTemplateItem { ModuleTemplateId = t.Id, ModuleCode = code, SortOrder = order++, AllowedActions = ModuleCatalog.ByCode[code].Actions });
            }
            if (versionSetting is null) db.Add(new SystemSetting { Key = "Templates.Version", Value = templateVersion.ToString() });
            else versionSetting.Value = templateVersion.ToString();
            logger.LogInformation("Module templates upgraded to version {Version}", templateVersion);
        }

        if (!await db.Set<SubscriptionPlan>().AnyAsync(p => p.IsFree))
        {
            db.Add(new SubscriptionPlan
            {
                Name = "Free", Code = "FREE", Description = "Permanent free plan – lifetime validity, no renewal and no charges.",
                Price = 0, BillingType = BillingType.Free, IsFree = true, IsLifetime = true, IsSystem = true,
                MaxUsers = 3, MaxBranches = 1, MaxWarehouses = 1, MaxProducts = 200, StorageLimitMb = 256,
                EnabledModulesJson = "[]", SupportLevel = "Community", GraceDays = 0
            });
            logger.LogInformation("Seeded permanent Free plan");
        }
        await db.SaveChangesAsync();
    }
}
