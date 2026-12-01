using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;

namespace InventoryManagement.Tests;

/// <summary>Minimal stand-in for the Tally XML HTTP server used to verify the connector protocol.</summary>
public sealed class MockTallyServer : IDisposable
{
    private readonly HttpListener _listener = new();
    public int Port { get; }
    public List<string> ReceivedXml { get; } = new();

    public MockTallyServer()
    {
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); Port = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop();
        _listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
        _listener.Start();
        _ = Task.Run(LoopAsync);
    }

    private async Task LoopAsync()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext ctx;
            try { ctx = await _listener.GetContextAsync(); } catch { return; }
            string response;
            if (ctx.Request.HttpMethod == "GET") response = "<RESPONSE>TallyPrime Server is Running</RESPONSE>";
            else
            {
                using var reader = new StreamReader(ctx.Request.InputStream);
                var xml = await reader.ReadToEndAsync();
                lock (ReceivedXml) ReceivedXml.Add(xml);
                response = xml.Contains("ListOfCompanies")
                    ? "<ENVELOPE><COLLECTION><COMPANY NAME=\"Demo Company\"><NAME>Demo Company</NAME></COMPANY></COLLECTION></ENVELOPE>"
                    : xml.Contains("<VOUCHER") ? "<RESPONSE><CREATED>1</CREATED><ALTERED>0</ALTERED><ERRORS>0</ERRORS></RESPONSE>"
                    : "<ENVELOPE><COLLECTION><LEDGER NAME=\"Purchase Accounts\"/></COLLECTION></ENVELOPE>";
            }
            var bytes = Encoding.UTF8.GetBytes(response);
            ctx.Response.ContentType = "text/xml";
            await ctx.Response.OutputStream.WriteAsync(bytes);
            ctx.Response.Close();
        }
    }

    public void Dispose() { _listener.Stop(); _listener.Close(); }
}

[Collection("api")]
public class TallyIntegrationTests(ApiFactory f)
{
    [Fact]
    public async Task Connector_detects_tally_and_exports_vouchers_once()
    {
        using var tally = new MockTallyServer();
        var (token, _, _) = await f.CreateOrganisationAsync("BIZ-TEST");
        var c = f.Client(token); var d = new OrgData(c);
        await Api.Put(c, "/api/v1/tally/settings", new { host = "127.0.0.1", port = tally.Port, companyName = "Demo Company", isEnabled = true });
        var test = await Api.Post(c, "/api/v1/tally/test");
        Assert.True(test!["success"]!.GetValue<bool>(), test.ToJsonString());
        Assert.Equal("TallyPrime", test["product"]!.GetValue<string>());

        var s = await d.SupplierAsync("Tally Supplier"); var p = await d.ProductAsync("Tally Item");
        await d.PostDocAsync("purchase-invoices", new { supplierId = s, items = new[] { new { productId = p, quantity = 2, rate = 100, taxPercent = 18 } } });
        var sync = await Api.Post(c, "/api/v1/tally/sync", new { type = "purchase-invoices", force = false });
        Assert.Equal(1, sync!["exported"]!.GetValue<int>());
        var again = await Api.Post(c, "/api/v1/tally/sync", new { type = "purchase-invoices", force = false });
        Assert.Equal(1, again!["skipped"]!.GetValue<int>());   // duplicate prevention
        var voucher = tally.ReceivedXml.First(x => x.Contains("<VOUCHER"));
        Assert.Contains("VCHTYPE=\"Purchase\"", voucher);
        Assert.Contains("<LEDGERNAME>Tally Supplier</LEDGERNAME>", voucher);
        Assert.Contains("<AMOUNT>236.00</AMOUNT>", voucher);    // party credited with grand total
        Assert.Contains("<LEDGERNAME>CGST</LEDGERNAME>", voucher);
    }

    [Fact]
    public async Task Connection_failure_is_reported_clearly()
    {
        var (token, _, _) = await f.CreateOrganisationAsync();
        var c = f.Client(token);
        await Api.Put(c, "/api/v1/tally/settings", new { host = "127.0.0.1", port = 1, isEnabled = true });
        var test = await Api.Post(c, "/api/v1/tally/test");
        Assert.False(test!["success"]!.GetValue<bool>());
        Assert.Contains("Could not reach Tally", test["message"]!.GetValue<string>());
    }
}

public class UnitTests
{
    [Fact]
    public void Subscription_grace_and_expiry_are_computed()
    {
        var plan = new SubscriptionPlan { Name = "Pro", Code = "PRO", BillingType = BillingType.Monthly };
        var sub = new OrganisationSubscription { StartDate = DateTime.UtcNow.AddDays(-40), EndDate = DateTime.UtcNow.AddDays(-3), GraceDays = 7 };
        var grace = SubscriptionService.Evaluate(sub, plan, true, DateTime.UtcNow);
        Assert.Equal(SubscriptionStatus.Grace, grace.Status);
        Assert.True(grace.CanWrite);
        var expired = SubscriptionService.Evaluate(sub, plan, true, DateTime.UtcNow.AddDays(10));
        Assert.Equal(SubscriptionStatus.Expired, expired.Status);
        Assert.False(expired.CanWrite);
        Assert.True(expired.CanRead);
        var expiredNoRead = SubscriptionService.Evaluate(sub, plan, false, DateTime.UtcNow.AddDays(10));
        Assert.False(expiredNoRead.CanRead);
    }

    [Fact]
    public void Entity_patcher_never_overposts_ownership_or_system_columns()
    {
        var p = new Product { Name = "A", OrganisationId = Guid.NewGuid() };
        var org = p.OrganisationId; var id = p.Id;
        var body = JsonDocument.Parse($$"""{"name":"B","organisationId":"{{Guid.NewGuid()}}","id":"{{Guid.NewGuid()}}","isDeleted":true,"sellingPrice":"12.5"}""").RootElement;
        EntityPatcher.Apply(p, body);
        Assert.Equal("B", p.Name);
        Assert.Equal(12.5m, p.SellingPrice);
        Assert.Equal(org, p.OrganisationId);
        Assert.Equal(id, p.Id);
        Assert.False(p.IsDeleted);
    }

    [Fact]
    public void Document_totals_are_calculated_with_discount_and_tax()
    {
        var doc = new SalesInvoice();
        var line = new SalesInvoiceItem { Quantity = 10, Rate = 100, DiscountPercent = 10, TaxPercent = 18 };
        DocumentService<SalesInvoice, SalesInvoiceItem>.ComputeLine(line);
        doc.Items.Add(line);
        doc.OtherCharges = 50;
        DocumentService<SalesInvoice, SalesInvoiceItem>.ComputeTotals(doc);
        Assert.Equal(100m, line.DiscountAmount);
        Assert.Equal(162m, line.TaxAmount);
        Assert.Equal(1062m, line.Amount);
        Assert.Equal(1112m, doc.GrandTotal);
    }

    [Fact]
    public void Password_policy_requires_complexity()
    {
        Assert.Throws<AppException>(() => PasswordPolicy.Validate("password"));
        Assert.Throws<AppException>(() => PasswordPolicy.Validate("Password1"));
        PasswordPolicy.Validate("Password1!");
    }

    [Fact]
    public void Module_templates_include_level_and_business_specific_modules()
    {
        var basic = InventoryManagement.Application.Modules.TemplateCatalog.ModulesFor("RETAIL", 1);
        Assert.Contains("pos", basic);
        Assert.Contains("stock-inward", basic);
        Assert.DoesNotContain("tally", basic);
        var erp = InventoryManagement.Application.Modules.TemplateCatalog.ModulesFor("IT_HARDWARE", 3);
        Assert.Contains("software-licences", erp);
        Assert.Contains("tally", erp);
        Assert.Contains("dashboard", erp);
    }
}
