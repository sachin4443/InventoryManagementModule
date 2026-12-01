using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace InventoryManagement.Tests;

/// <summary>
/// Boots the real API against a dedicated PostgreSQL test database (dropped and recreated per test run).
/// Configure with TEST_DB_CONNECTION (default: localhost:5431, database InventryMgmt_Test, password from DB_PASSWORD).
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static string ConnectionString
    {
        get
        {
            var cs = Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
                     ?? $"Host=localhost;Port=5431;Database=InventryMgmt_Test;Username=postgres;Password={Environment.GetEnvironmentVariable("DB_PASSWORD") ?? "devpass"}";
            return cs;
        }
    }

    public readonly string DataPath = Path.Combine(Path.GetTempPath(), "imos-tests-" + Guid.NewGuid().ToString("N")[..8]);
    public string RootToken { get; private set; } = "";
    public JsonObject Plans { get; private set; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var b = new NpgsqlConnectionStringBuilder(ConnectionString);
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", new NpgsqlConnectionStringBuilder(ConnectionString) { Password = null }.ConnectionString);
        builder.UseSetting("Database:Password", b.Password);
        builder.UseSetting("App:DataPath", DataPath);
        builder.UseSetting("RateLimit:AuthPerMinute", "1000");
        builder.UseSetting("Jobs:IntervalMinutes", "600");
    }

    public async Task InitializeAsync()
    {
        // Fresh test database every run (never touches the real database name).
        var target = new NpgsqlConnectionStringBuilder(ConnectionString);
        if (!target.Database!.EndsWith("_Test", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Test database name must end with _Test.");
        var admin = new NpgsqlConnectionStringBuilder(ConnectionString) { Database = "postgres", Pooling = false };
        await using (var conn = new NpgsqlConnection(admin.ConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{target.Database}\" WITH (FORCE)", conn);
            await cmd.ExecuteNonQueryAsync();
        }
        Environment.SetEnvironmentVariable("SETUP_TOKEN", "TEST-SETUP-TOKEN");
        var client = CreateClient();
        var setup = await client.PostAsJsonAsync("/api/v1/setup/complete", new
        {
            setupToken = "TEST-SETUP-TOKEN", username = "root", email = "root@test.local", fullName = "Root", password = "Root@12345", confirmPassword = "Root@12345",
            applicationName = "IMOS Test", applicationUrl = "http://localhost"
        });
        await Api.Ensure(setup);
        RootToken = await LoginAsync("root", "Root@12345");
        await Api.Post(Client(RootToken), "/api/v1/root/plans", new
        {
            name = "Business Test", code = "BIZ-TEST", price = 12000, billingType = "Yearly", maxUsers = 25, maxBranches = 5, maxWarehouses = 10,
            maxProducts = 10000, storageLimitMb = 1024, graceDays = 7, isActive = true, enabledModules = Array.Empty<string>()
        });
    }

    public new Task DisposeAsync() { try { Directory.Delete(DataPath, true); } catch { } return Task.CompletedTask; }

    public async Task<string> LoginAsync(string user, string password)
    {
        var res = await CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { usernameOrEmail = user, password });
        var data = await Api.Ensure(res);
        return data!["accessToken"]!.GetValue<string>();
    }

    public HttpClient Client(string? token)
    {
        var c = CreateClient();
        if (token is not null) c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private int _orgCounter;

    /// <summary>Creates an organisation (with admin) through the root API and returns its admin token.</summary>
    public async Task<(string token, string orgId, string code)> CreateOrganisationAsync(string? planCode = null, string businessType = "GENERAL", string level = "ADVANCED")
    {
        var root = Client(RootToken);
        var types = (await Api.Get(root, "/api/v1/root/business-types"))!.AsArray();
        var levels = (await Api.Get(root, "/api/v1/root/inventory-levels"))!.AsArray();
        var plans = (await Api.Get(root, "/api/v1/root/plans"))!.AsArray();
        var plan = planCode is null ? plans.First(p => p!["isFree"]!.GetValue<bool>()) : plans.First(p => p!["code"]!.GetValue<string>() == planCode);
        var n = Interlocked.Increment(ref _orgCounter);
        var code = $"T{n}{Guid.NewGuid().ToString("N")[..5]}".ToUpperInvariant();
        var created = await Api.Post(root, "/api/v1/root/organisations", new
        {
            name = $"Test Org {code}", code, businessTypeId = types.First(t => t!["code"]!.GetValue<string>() == businessType)!["id"]!.GetValue<string>(),
            inventoryLevelId = levels.First(t => t!["code"]!.GetValue<string>() == level)!["id"]!.GetValue<string>(), planId = plan!["id"]!.GetValue<string>(),
            state = "Maharashtra", sendWelcomeEmail = false,
            admin = new { fullName = "Admin " + code, email = $"admin{code.ToLower()}@test.local", username = $"admin{code.ToLower()}", password = "Admin@12345", confirmPassword = "Admin@12345" }
        });
        var token = await LoginAsync($"admin{code.ToLower()}", "Admin@12345");
        return (token, created!["id"]!.GetValue<string>(), code);
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFactory> { }

public static class Api
{
    public static async Task<JsonNode?> Ensure(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode) throw new ApiCallException((int)res.StatusCode, body);
        var node = JsonNode.Parse(body);
        return node?["data"];
    }

    public static async Task<JsonNode?> Get(HttpClient c, string url) => await Ensure(await c.GetAsync(url));
    public static async Task<JsonNode?> Post(HttpClient c, string url, object? body = null) => await Ensure(await c.PostAsJsonAsync(url, body ?? new { }));
    public static async Task<JsonNode?> Put(HttpClient c, string url, object body) => await Ensure(await c.PutAsJsonAsync(url, body));

    /// <summary>Returns status code and error code for an expected failure.</summary>
    public static async Task<(int status, string? code, string body)> Fail(Task<HttpResponseMessage> call)
    {
        var res = await call;
        var body = await res.Content.ReadAsStringAsync();
        string? code = null;
        try { code = JsonNode.Parse(body)?["code"]?.GetValue<string>(); } catch { }
        return ((int)res.StatusCode, code, body);
    }

    public static string Id(this JsonNode? n) => n!["id"]!.GetValue<string>();
    public static decimal Dec(this JsonNode? n, string prop) => n![prop]!.GetValue<decimal>();
}

public class ApiCallException(int status, string body) : Exception($"HTTP {status}: {body}")
{
    public int Status { get; } = status;
}

/// <summary>Helpers to create common master data for an organisation.</summary>
public class OrgData(HttpClient c)
{
    public async Task<string> UnitAsync(string code = "PCS") =>
        (await Api.Get(c, $"/api/v1/masters/units?search={code}"))!["items"]!.AsArray().First(u => u!["code"]!.GetValue<string>() == code)!["id"]!.GetValue<string>();

    public async Task<string> WarehouseAsync(string? name = null)
    {
        if (name is null) return (await Api.Get(c, "/api/v1/masters/warehouses"))!["items"]![0]!["id"]!.GetValue<string>();
        return (await Api.Post(c, "/api/v1/masters/warehouses", new { name, warehouseType = "Warehouse" })).Id();
    }

    public async Task<string> ProductAsync(string name, decimal price = 100, bool trackBatch = false, bool trackSerial = false, bool trackExpiry = false, decimal reorder = 0) =>
        (await Api.Post(c, "/api/v1/masters/products", new { name, unitId = await UnitAsync(), purchasePrice = price, sellingPrice = price * 1.2m, gstRate = 18, trackBatch, trackSerial, trackExpiry, reorderLevel = reorder, productType = "Simple" })).Id();

    public async Task<string> SupplierAsync(string name = "Supplier") => (await Api.Post(c, "/api/v1/masters/suppliers", new { name, state = "Maharashtra" })).Id();
    public async Task<string> CustomerAsync(string name = "Customer") => (await Api.Post(c, "/api/v1/masters/customers", new { name, customerType = "Retail", state = "Maharashtra" })).Id();

    public async Task<JsonNode?> PostDocAsync(string type, object body)
    {
        var created = await Api.Post(c, $"/api/v1/documents/{type}", body);
        return await Api.Post(c, $"/api/v1/documents/{type}/{created.Id()}/post");
    }

    public async Task<decimal> StockAsync(string productId, string warehouseId)
    {
        var items = (await Api.Get(c, $"/api/v1/stock/balances?productId={productId}&warehouseId={warehouseId}"))!["items"]!.AsArray();
        return items.Count == 0 ? 0 : items[0]!.Dec("quantity");
    }
}
