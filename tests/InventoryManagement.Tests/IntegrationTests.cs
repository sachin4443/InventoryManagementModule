using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;

namespace InventoryManagement.Tests;

[Collection("api")]
public class AuthAndSetupTests(ApiFactory f)
{
    [Fact]
    public async Task Setup_cannot_be_repeated_once_installed()
    {
        var (status, code, _) = await Api.Fail(f.Client(null).PostAsJsonAsync("/api/v1/setup/complete", new
        {
            setupToken = "TEST-SETUP-TOKEN", username = "root2", email = "r2@test.local", fullName = "x", password = "Root@12345", confirmPassword = "Root@12345", applicationName = "x", applicationUrl = "http://x"
        }));
        Assert.Equal(409, status);
        Assert.Equal("ALREADY_INSTALLED", code);
    }

    [Fact]
    public async Task Login_rejects_wrong_password_and_locks_out_after_five_attempts()
    {
        var (token, _, code) = await f.CreateOrganisationAsync();
        var user = $"admin{code.ToLower()}";
        for (var i = 0; i < 5; i++)
        {
            var (s, c, _) = await Api.Fail(f.Client(null).PostAsJsonAsync("/api/v1/auth/login", new { usernameOrEmail = user, password = "wrong" }));
            Assert.Equal(401, s);
            Assert.Equal("INVALID_CREDENTIALS", c);
        }
        var (status, lockedCode, _) = await Api.Fail(f.Client(null).PostAsJsonAsync("/api/v1/auth/login", new { usernameOrEmail = user, password = "Admin@12345" }));
        Assert.Equal(423, status);
        Assert.Equal("LOCKED_OUT", lockedCode);
        Assert.NotEmpty(token);
    }

    [Fact]
    public async Task Refresh_token_rotation_detects_reuse()
    {
        var (_, _, code) = await f.CreateOrganisationAsync();
        var login = await Api.Post(f.Client(null), "/api/v1/auth/login", new { usernameOrEmail = $"admin{code.ToLower()}", password = "Admin@12345" });
        var rt = login!["refreshToken"]!.GetValue<string>();
        var rotated = await Api.Post(f.Client(null), "/api/v1/auth/refresh", new { refreshToken = rt });
        Assert.NotEqual(rt, rotated!["refreshToken"]!.GetValue<string>());
        var (status, _, _) = await Api.Fail(f.Client(null).PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = rt }));
        Assert.Equal(401, status);
        // Reuse revoked the whole session: the rotated token is no longer valid either.
        var (status2, _, _) = await Api.Fail(f.Client(null).PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = rotated["refreshToken"]!.GetValue<string>() }));
        Assert.Equal(401, status2);
    }

    [Fact]
    public async Task Unauthenticated_requests_are_rejected()
    {
        var (status, _, _) = await Api.Fail(f.Client(null).GetAsync("/api/v1/masters/products"));
        Assert.Equal(401, status);
    }
}

[Collection("api")]
public class OrganisationProvisioningTests(ApiFactory f)
{
    [Fact]
    public async Task Creating_an_organisation_provisions_modules_roles_defaults_and_subscription()
    {
        var (token, orgId, _) = await f.CreateOrganisationAsync(businessType: "MANUFACTURING", level: "COMPLETE");
        var c = f.Client(token);
        var menu = await Api.Get(c, "/api/v1/me/menu");
        var codes = menu!["items"]!.AsArray().Select(i => i!["code"]!.GetValue<string>()).ToList();
        Assert.Contains("bom", codes);                 // manufacturing-specific module
        Assert.Contains("purchase-orders", codes);     // complete level
        Assert.DoesNotContain("tally", codes);         // advanced-only module
        Assert.Equal("Active", menu["subscription"]!["status"]!.GetValue<string>());

        var roles = (await Api.Get(c, "/api/v1/roles"))!.AsArray();
        Assert.Contains(roles, r => r!["code"]!.GetValue<string>() == "ORG_ADMIN");
        Assert.Contains(roles, r => r!["code"]!.GetValue<string>() == "STOREKEEPER");
        var units = await Api.Get(c, "/api/v1/masters/units?pageSize=50");
        Assert.True(units!["total"]!.GetValue<int>() >= 12);
        var warehouses = await Api.Get(c, "/api/v1/masters/warehouses");
        Assert.Equal(1, warehouses!["total"]!.GetValue<int>());

        var details = await Api.Get(f.Client(f.RootToken), $"/api/v1/root/organisations/{orgId}");
        Assert.True(details!["usage"]!["users"]!.GetValue<int>() == 1);
    }

    [Fact]
    public async Task Duplicate_organisation_code_is_rejected()
    {
        var (_, _, code) = await f.CreateOrganisationAsync();
        var root = f.Client(f.RootToken);
        var types = (await Api.Get(root, "/api/v1/root/business-types"))!.AsArray();
        var levels = (await Api.Get(root, "/api/v1/root/inventory-levels"))!.AsArray();
        var plans = (await Api.Get(root, "/api/v1/root/plans"))!.AsArray();
        var (status, _, body) = await Api.Fail(root.PostAsJsonAsync("/api/v1/root/organisations", new
        {
            name = "Dup", code, businessTypeId = types[0].Id(), inventoryLevelId = levels[0].Id(), planId = plans[0].Id(),
            admin = new { fullName = "x", email = "dup@test.local", username = "dupuser", password = "Admin@12345", confirmPassword = "Admin@12345" }
        }));
        Assert.Equal(422, status);
        Assert.Contains("code", body);
    }
}

[Collection("api")]
public class TenantIsolationTests(ApiFactory f)
{
    [Fact]
    public async Task Organisation_A_cannot_read_or_modify_organisation_B_data()
    {
        var (tokenA, _, _) = await f.CreateOrganisationAsync();
        var (tokenB, _, _) = await f.CreateOrganisationAsync();
        var a = f.Client(tokenA); var b = f.Client(tokenB);
        var productB = await new OrgData(b).ProductAsync("Secret B product");
        var supplierB = await new OrgData(b).SupplierAsync("B supplier");

        // Lists never contain another tenant's data
        var listA = await Api.Get(a, "/api/v1/masters/products?pageSize=500");
        Assert.DoesNotContain(listA!["items"]!.AsArray(), p => p.Id() == productB);
        // Direct id access is denied (404, not leaked)
        Assert.Equal(404, (await Api.Fail(a.GetAsync($"/api/v1/masters/products/{productB}"))).status);
        Assert.Equal(404, (await Api.Fail(a.PutAsJsonAsync($"/api/v1/masters/products/{productB}", new { name = "hacked" }))).status);
        Assert.Equal(404, (await Api.Fail(a.DeleteAsync($"/api/v1/masters/suppliers/{supplierB}"))).status);
        // Cross-tenant references are rejected
        var whA = await new OrgData(a).WarehouseAsync();
        var (status, _, _) = await Api.Fail(a.PostAsJsonAsync("/api/v1/documents/stock-inward", new { warehouseId = whA, items = new[] { new { productId = productB, quantity = 5, rate = 10 } } }));
        Assert.Equal(422, status);
        // Reports are tenant-scoped
        var report = await Api.Post(a, "/api/v1/reports/current-stock/run", new { });
        Assert.DoesNotContain(report!["rows"]!.AsArray(), r => r!["Product"]?.GetValue<string>() == "Secret B product");
        // Product still intact for B
        Assert.Equal("Secret B product", (await Api.Get(b, $"/api/v1/masters/products/{productB}"))!["name"]!.GetValue<string>());
    }

    [Fact]
    public async Task Organisation_users_cannot_call_root_endpoints_and_root_cannot_operate_tenant_modules()
    {
        var (token, _, _) = await f.CreateOrganisationAsync();
        Assert.Equal(403, (await Api.Fail(f.Client(token).GetAsync("/api/v1/root/organisations"))).status);
        Assert.Equal(403, (await Api.Fail(f.Client(f.RootToken).GetAsync("/api/v1/masters/products"))).status);
    }
}

[Collection("api")]
public class PermissionTests(ApiFactory f)
{
    [Fact]
    public async Task Backend_enforces_role_permissions_and_data_scope()
    {
        var (adminToken, _, code) = await f.CreateOrganisationAsync();
        var admin = f.Client(adminToken);
        var roles = (await Api.Get(admin, "/api/v1/roles"))!.AsArray();
        var storekeeper = roles.First(r => r!["code"]!.GetValue<string>() == "STOREKEEPER").Id();
        await Api.Post(admin, "/api/v1/employees", new { fullName = "Store Keeper", email = $"sk{code.ToLower()}@test.local", createLogin = true, username = $"sk{code.ToLower()}", password = "Store@12345", roleIds = new[] { storekeeper } });
        var sk = f.Client(await f.LoginAsync($"sk{code.ToLower()}", "Store@12345"));

        // Storekeeper can view products but not delete them or manage roles / suppliers
        await Api.Get(sk, "/api/v1/masters/products");
        var pid = await new OrgData(admin).ProductAsync("Perm product");
        Assert.Equal(403, (await Api.Fail(sk.DeleteAsync($"/api/v1/masters/products/{pid}"))).status);
        Assert.Equal(403, (await Api.Fail(sk.GetAsync("/api/v1/roles"))).status);
        Assert.Equal(403, (await Api.Fail(sk.PostAsJsonAsync("/api/v1/masters/suppliers", new { name = "x" }))).status);

        // Data scope "Own": storekeeper sees only own stock documents
        var wh = await new OrgData(admin).WarehouseAsync();
        await Api.Post(admin, "/api/v1/documents/stock-inward", new { warehouseId = wh, items = new[] { new { productId = pid, quantity = 1, rate = 1 } } });
        await Api.Post(sk, "/api/v1/documents/stock-inward", new { warehouseId = wh, items = new[] { new { productId = pid, quantity = 2, rate = 1 } } });
        var skList = await Api.Get(sk, "/api/v1/documents/stock-inward");
        Assert.Equal(1, skList!["total"]!.GetValue<int>());
        var adminList = await Api.Get(admin, "/api/v1/documents/stock-inward");
        Assert.Equal(2, adminList!["total"]!.GetValue<int>());
    }
}

[Collection("api")]
public class StockLedgerTests(ApiFactory f)
{
    [Fact]
    public async Task Purchase_order_to_GRN_increases_stock_and_tracks_partial_receipt()
    {
        var (token, _, _) = await f.CreateOrganisationAsync("BIZ-TEST", "GENERAL", "ADVANCED");
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var p = await d.ProductAsync("GRN item", 50); var s = await d.SupplierAsync();
        var po = await Api.Post(c, "/api/v1/documents/purchase-orders", new { supplierId = s, warehouseId = wh, items = new[] { new { productId = p, quantity = 10, rate = 50 } } });
        await Api.Post(c, $"/api/v1/documents/purchase-orders/{po.Id()}/post");
        var lineId = (await Api.Get(c, $"/api/v1/documents/purchase-orders/{po.Id()}/pending-lines"))!["items"]![0]!["sourceLineId"]!.GetValue<string>();

        var grn = await Api.Post(c, "/api/v1/documents/goods-receipts", new { supplierId = s, warehouseId = wh, sourceDocumentId = po.Id(), sourceDocumentType = "purchase-orders", items = new[] { new { productId = p, quantity = 4, rate = 50, sourceLineId = lineId } } });
        await Api.Post(c, $"/api/v1/documents/goods-receipts/{grn.Id()}/post");
        Assert.Equal(4, await d.StockAsync(p, wh));
        Assert.Equal("PartiallyProcessed", (await Api.Get(c, $"/api/v1/documents/purchase-orders/{po.Id()}"))!["document"]!["status"]!.GetValue<string>());

        // Over-receipt beyond the PO quantity is rejected
        var grn2 = await Api.Post(c, "/api/v1/documents/goods-receipts", new { supplierId = s, warehouseId = wh, sourceDocumentId = po.Id(), sourceDocumentType = "purchase-orders", items = new[] { new { productId = p, quantity = 7, rate = 50, sourceLineId = lineId } } });
        Assert.Equal(422, (await Api.Fail(c.PostAsJsonAsync($"/api/v1/documents/goods-receipts/{grn2.Id()}/post", new { }))).status);
        Assert.Equal(4, await d.StockAsync(p, wh));
    }

    [Fact]
    public async Task Duplicate_posting_is_prevented()
    {
        var (token, _, _) = await f.CreateOrganisationAsync();
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var p = await d.ProductAsync("Dup item");
        var doc = await Api.Post(c, "/api/v1/documents/stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 5, rate = 10 } } });
        await Api.Post(c, $"/api/v1/documents/stock-inward/{doc.Id()}/post");
        // Sequential and concurrent re-posting attempts must not double the stock.
        var attempts = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => c.PostAsJsonAsync($"/api/v1/documents/stock-inward/{doc.Id()}/post", new { })));
        Assert.All(attempts, r => Assert.False(r.IsSuccessStatusCode));
        Assert.Equal(5, await d.StockAsync(p, wh));
    }

    [Fact]
    public async Task Negative_stock_is_blocked_and_outward_reduces_stock()
    {
        var (token, _, _) = await f.CreateOrganisationAsync();
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var p = await d.ProductAsync("Out item");
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 10, rate = 20 } } });
        await d.PostDocAsync("stock-outward", new { warehouseId = wh, issuedTo = "Workshop", items = new[] { new { productId = p, quantity = 3 } } });
        Assert.Equal(7, await d.StockAsync(p, wh));
        var over = await Api.Post(c, "/api/v1/documents/stock-outward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 8 } } });
        var (status, _, body) = await Api.Fail(c.PostAsJsonAsync($"/api/v1/documents/stock-outward/{over.Id()}/post", new { }));
        Assert.Equal(422, status);
        Assert.Contains("Insufficient stock", body);
        Assert.Equal(7, await d.StockAsync(p, wh));
    }

    [Fact]
    public async Task Transfer_creates_matching_movements_and_preserves_value()
    {
        var (token, _, _) = await f.CreateOrganisationAsync("BIZ-TEST");
        var c = f.Client(token); var d = new OrgData(c);
        var wh1 = await d.WarehouseAsync(); var wh2 = await d.WarehouseAsync("Second WH"); var p = await d.ProductAsync("Transfer item");
        await d.PostDocAsync("stock-inward", new { warehouseId = wh1, items = new[] { new { productId = p, quantity = 10, rate = 30 } } });
        var tr = await d.PostDocAsync("stock-transfers", new { warehouseId = wh1, toWarehouseId = wh2, items = new[] { new { productId = p, quantity = 4 } } });
        Assert.Equal(6, await d.StockAsync(p, wh1));
        Assert.Equal(4, await d.StockAsync(p, wh2));
        var view = await Api.Get(c, $"/api/v1/documents/stock-transfers/{tr.Id()}");
        var txns = view!["stockTransactions"]!.AsArray();
        Assert.Equal(-4m, txns.Where(t => t!["transactionType"]!.GetValue<string>() == "TRANSFER_OUT").Sum(t => t.Dec("quantity")));
        Assert.Equal(4m, txns.Where(t => t!["transactionType"]!.GetValue<string>() == "TRANSFER_IN").Sum(t => t.Dec("quantity")));
        Assert.All(txns, t => Assert.Equal(30m, t.Dec("unitCost")));
    }

    [Fact]
    public async Task Adjustment_and_cancellation_use_reversal_entries()
    {
        var (token, _, _) = await f.CreateOrganisationAsync();
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var p = await d.ProductAsync("Adj item");
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 10, rate = 10 } } });
        var adj = await d.PostDocAsync("stock-adjustments", new { warehouseId = wh, adjustmentType = "Damage", reason = "Broken in handling", items = new[] { new { productId = p, quantity = 2 } } });
        Assert.Equal(8, await d.StockAsync(p, wh));
        await Api.Post(c, $"/api/v1/documents/stock-adjustments/{adj.Id()}/cancel", new { reason = "Counted wrongly" });
        Assert.Equal(10, await d.StockAsync(p, wh));
        var ledger = (await Api.Get(c, $"/api/v1/stock/ledger?productId={p}&pageSize=50"))!["items"]!.AsArray();
        Assert.Contains(ledger, t => t!["transactionType"]!.GetValue<string>() == "REVERSAL");
        Assert.Contains(ledger, t => t!["transactionType"]!.GetValue<string>() == "DAMAGE" && t!["isReversed"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Fifo_and_weighted_average_costing_are_accurate()
    {
        var (token, _, _) = await f.CreateOrganisationAsync();
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var p = await d.ProductAsync("Cost item");
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 10, rate = 10 } } });
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 10, rate = 20 } } });
        var bal = (await Api.Get(c, $"/api/v1/stock/balances?productId={p}"))!["items"]![0];
        Assert.Equal(15m, bal.Dec("averageCost"));              // weighted average (default for this level)
        Assert.Equal(300m, bal.Dec("totalValue"));

        await Api.Put(c, "/api/v1/settings/general", new { valuationMethod = "FIFO" });
        var outDoc = await d.PostDocAsync("stock-outward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 15 } } });
        var tx = (await Api.Get(c, $"/api/v1/documents/stock-outward/{outDoc.Id()}"))!["stockTransactions"]![0];
        Assert.Equal(200m, tx.Dec("totalCost"));                // FIFO: 10×10 + 5×20
        var after = (await Api.Get(c, $"/api/v1/stock/balances?productId={p}"))!["items"]![0];
        Assert.Equal(5m, after.Dec("quantity"));
        Assert.Equal(100m, after.Dec("totalValue"));
    }

    [Fact]
    public async Task Serial_tracked_products_require_serials_and_reject_duplicates()
    {
        var (token, _, _) = await f.CreateOrganisationAsync();
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var p = await d.ProductAsync("Laptop", 50000, trackSerial: true);
        var bad = await Api.Post(c, "/api/v1/documents/stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 2, rate = 1, serialNumbers = "SN1" } } });
        Assert.Equal(422, (await Api.Fail(c.PostAsJsonAsync($"/api/v1/documents/stock-inward/{bad.Id()}/post", new { }))).status);
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 2, rate = 1, serialNumbers = "SN1,SN2" } } });
        var dup = await Api.Post(c, "/api/v1/documents/stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 1, rate = 1, serialNumbers = "SN1" } } });
        Assert.Equal(422, (await Api.Fail(c.PostAsJsonAsync($"/api/v1/documents/stock-inward/{dup.Id()}/post", new { }))).status);
        var lookup = await Api.Get(c, "/api/v1/products/lookup?code=SN2");
        Assert.Equal(p, lookup!["product"].Id());
    }

    [Fact]
    public async Task Sales_order_reserves_and_invoice_consumes_stock()
    {
        var (token, _, _) = await f.CreateOrganisationAsync("BIZ-TEST");
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var p = await d.ProductAsync("Sell item", 100); var cust = await d.CustomerAsync();
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 10, rate = 100 } } });
        var so = await d.PostDocAsync("sales-orders", new { customerId = cust, warehouseId = wh, items = new[] { new { productId = p, quantity = 6, rate = 150 } } });
        var bal = (await Api.Get(c, $"/api/v1/stock/balances?productId={p}"))!["items"]![0];
        Assert.Equal(6m, bal.Dec("reservedQuantity"));
        var line = (await Api.Get(c, $"/api/v1/documents/sales-orders/{so.Id()}/pending-lines"))!["items"]![0]!["sourceLineId"]!.GetValue<string>();
        await d.PostDocAsync("sales-invoices", new { customerId = cust, warehouseId = wh, sourceDocumentId = so.Id(), sourceDocumentType = "sales-orders", items = new[] { new { productId = p, quantity = 6, rate = 150, sourceLineId = line } } });
        var after = (await Api.Get(c, $"/api/v1/stock/balances?productId={p}"))!["items"]![0];
        Assert.Equal(4m, after.Dec("quantity"));
        Assert.Equal(0m, after.Dec("reservedQuantity"));
    }
}

[Collection("api")]
public class SubscriptionAndLicenceTests(ApiFactory f)
{
    [Fact]
    public async Task Free_plan_never_expires()
    {
        var (token, _, _) = await f.CreateOrganisationAsync();
        var state = (await Api.Get(f.Client(token), "/api/v1/subscription"))!["state"];
        Assert.Equal("Active", state!["status"]!.GetValue<string>());
        Assert.Null(state["endDate"]?.GetValue<DateTime?>());
        // Pure evaluation far in the future
        var plan = new SubscriptionPlan { IsFree = true, IsLifetime = true, Name = "Free", Code = "FREE" };
        var eval = SubscriptionService.Evaluate(new OrganisationSubscription { StartDate = DateTime.UtcNow.AddYears(-50) }, plan, true, DateTime.UtcNow.AddYears(100));
        Assert.True(eval.CanWrite);
        Assert.Equal(SubscriptionStatus.Active, eval.Status);
    }

    [Fact]
    public async Task Expired_subscription_blocks_writes_but_preserves_data_and_licence_renews_it()
    {
        var root = f.Client(f.RootToken);
        var (token, orgId, _) = await f.CreateOrganisationAsync("BIZ-TEST");
        var c = f.Client(token);
        var pid = await new OrgData(c).ProductAsync("Before expiry");
        var plans = (await Api.Get(root, "/api/v1/root/plans"))!.AsArray();
        var paid = plans.First(p => p!["code"]!.GetValue<string>() == "BIZ-TEST").Id();
        // Expire: subscription ended 30 days ago (grace 7 days)
        await Api.Post(root, $"/api/v1/root/organisations/{orgId}/subscription", new { planId = paid, startDate = DateTime.UtcNow.AddDays(-60), endDate = DateTime.UtcNow.AddDays(-30) });

        var (status, code, _) = await Api.Fail(c.PostAsJsonAsync("/api/v1/masters/products", new { name = "After expiry", unitId = await new OrgData(c).UnitAsync() }));
        Assert.Equal(402, status);
        Assert.Equal("SUBSCRIPTION_EXPIRED", code);
        Assert.Equal("Before expiry", (await Api.Get(c, $"/api/v1/masters/products/{pid}"))!["name"]!.GetValue<string>()); // read-only access, data preserved

        // Activate a new licence key → writes allowed again
        var key = await Api.Post(root, "/api/v1/root/licences", new { organisationId = orgId, planId = paid });
        var token2 = key!["token"]!.GetValue<string>();
        await Api.Post(c, "/api/v1/subscription/activate", new { licenceKey = token2 });
        await new OrgData(c).ProductAsync("After renewal");

        // The same key cannot be activated twice
        var (s2, _, body) = await Api.Fail(c.PostAsJsonAsync("/api/v1/subscription/activate", new { licenceKey = token2 }));
        Assert.Equal(422, s2);
        Assert.Contains("already been activated", body);
    }

    [Fact]
    public async Task Licence_keys_are_signature_and_organisation_bound()
    {
        var root = f.Client(f.RootToken);
        var (tokenA, orgA, _) = await f.CreateOrganisationAsync();
        var (tokenB, _, _) = await f.CreateOrganisationAsync();
        var plan = (await Api.Get(root, "/api/v1/root/plans"))!.AsArray().First(p => p!["code"]!.GetValue<string>() == "BIZ-TEST").Id();
        var key = (await Api.Post(root, "/api/v1/root/licences", new { organisationId = orgA, planId = plan }))!["token"]!.GetValue<string>();
        // Another organisation cannot use it
        var (s1, _, b1) = await Api.Fail(f.Client(tokenB).PostAsJsonAsync("/api/v1/subscription/activate", new { licenceKey = key }));
        Assert.Equal(422, s1); Assert.Contains("different organisation", b1);
        // Tampering breaks the signature
        var parts = key.Split('.');
        var tampered = parts[0] + "." + parts[1][..^2] + "AA." + parts[2];
        var (s2, _, b2) = await Api.Fail(f.Client(tokenA).PostAsJsonAsync("/api/v1/subscription/activate", new { licenceKey = tampered }));
        Assert.Equal(422, s2); Assert.Contains("signature", b2);
        // Revoked keys are refused
        var id = (await Api.Get(root, "/api/v1/root/licences?pageSize=100"))!["items"]!.AsArray().First(l => l!["organisationId"]!.GetValue<string>() == orgA).Id();
        await Api.Post(root, $"/api/v1/root/licences/{id}/revoke", new { reason = "test" });
        var (s3, _, b3) = await Api.Fail(f.Client(tokenA).PostAsJsonAsync("/api/v1/subscription/activate", new { licenceKey = key }));
        Assert.Equal(422, s3); Assert.Contains("revoked", b3);
    }
}

[Collection("api")]
public class WorkflowTests(ApiFactory f)
{
    [Fact]
    public async Task Approval_workflow_blocks_posting_until_approved()
    {
        var (token, _, code) = await f.CreateOrganisationAsync("BIZ-TEST");
        var c = f.Client(token); var d = new OrgData(c);
        var roles = (await Api.Get(c, "/api/v1/roles"))!.AsArray();
        var mgr = roles.First(r => r!["code"]!.GetValue<string>() == "INVENTORY_MANAGER").Id();
        await Api.Post(c, "/api/v1/approvals/workflows", new { documentType = "stock-adjustments", name = "Adjustments", isActive = true, minimumAmount = 0, steps = new[] { new { level = 1, name = "Manager", roleId = mgr } } });
        var wh = await d.WarehouseAsync(); var p = await d.ProductAsync("Wf item");
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 5, rate = 1 } } });
        var adj = await Api.Post(c, "/api/v1/documents/stock-adjustments", new { warehouseId = wh, adjustmentType = "Decrease", reason = "x", items = new[] { new { productId = p, quantity = 1 } } });
        Assert.Equal(422, (await Api.Fail(c.PostAsJsonAsync($"/api/v1/documents/stock-adjustments/{adj.Id()}/post", new { }))).status);
        var submitted = await Api.Post(c, $"/api/v1/documents/stock-adjustments/{adj.Id()}/submit");
        Assert.Equal("PendingApproval", submitted!["status"]!.GetValue<string>());
        var pending = (await Api.Get(c, "/api/v1/approvals/pending"))!.AsArray();
        await Api.Post(c, $"/api/v1/approvals/{pending.First(x => x!["documentId"]!.GetValue<string>() == adj.Id()).Id()}/approve", new { comment = "ok" });
        await Api.Post(c, $"/api/v1/documents/stock-adjustments/{adj.Id()}/post");
        Assert.Equal(4, await d.StockAsync(p, wh));
        Assert.NotEmpty(code);
    }

    [Fact]
    public async Task Asset_can_be_assigned_and_returned_and_tasks_assigned()
    {
        var (token, _, _) = await f.CreateOrganisationAsync();
        var c = f.Client(token);
        var cat = (await Api.Post(c, "/api/v1/masters/asset-categories", new { name = "Laptops", kind = "Hardware", depreciationMethod = "StraightLine", usefulLifeYears = 3, salvagePercent = 5 })).Id();
        var asset = (await Api.Post(c, "/api/v1/masters/assets", new { name = "ThinkPad", categoryId = cat, purchaseCost = 90000, purchaseDate = DateTime.UtcNow.AddYears(-1) })).Id();
        var emp = (await Api.Post(c, "/api/v1/employees", new { fullName = "Ravi" }))!["id"]!.GetValue<string>();
        var a = await Api.Post(c, "/api/v1/assets/assignments", new { assetId = asset, employeeId = emp });
        Assert.False(a!["pendingApproval"]!.GetValue<bool>());
        Assert.Equal("Assigned", (await Api.Get(c, $"/api/v1/masters/assets/{asset}"))!["status"]!.GetValue<string>());
        await Api.Post(c, $"/api/v1/assets/assignments/{a.Id()}/return", new { condition = "Good" });
        Assert.Equal("Available", (await Api.Get(c, $"/api/v1/masters/assets/{asset}"))!["status"]!.GetValue<string>());
        var dep = await Api.Post(c, "/api/v1/assets/depreciation/run", new { periodEnd = DateTime.UtcNow });
        Assert.True(dep!["totalDepreciation"]!.GetValue<decimal>() > 0);

        var users = (await Api.Get(c, "/api/v1/tasks/users"))!.AsArray();
        var task = await Api.Post(c, "/api/v1/tasks", new { title = "Count stock", priority = "High", status = "Open", assigneeIds = new[] { users[0].Id() }, checklist = new[] { new { text = "Rack A", done = false } } });
        await Api.Post(c, $"/api/v1/tasks/{task.Id()}/comments", new { comment = "Started" });
        var t = await Api.Get(c, $"/api/v1/tasks/{task.Id()}");
        Assert.Single(t!["comments"]!.AsArray());
    }

    [Fact]
    public async Task Reports_generate_and_export_in_all_formats()
    {
        var (token, _, _) = await f.CreateOrganisationAsync("BIZ-TEST");
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var p = await d.ProductAsync("Report item");
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 3, rate = 7 } } });
        var catalogue = (await Api.Get(c, "/api/v1/reports"))!.AsArray();
        Assert.True(catalogue.Count >= 50);
        foreach (var r in catalogue) await Api.Post(c, $"/api/v1/reports/{r!["code"]!.GetValue<string>()}/run", new { });
        var stock = await Api.Post(c, "/api/v1/reports/current-stock/run", new { });
        Assert.Equal(21m, stock!["totals"]!["Value"]!.GetValue<decimal>());
        foreach (var (fmt, type) in new[] { ("pdf", "application/pdf"), ("xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"), ("csv", "text/csv"), ("json", "application/json") })
        {
            var res = await c.PostAsJsonAsync($"/api/v1/reports/current-stock/export?format={fmt}", new { });
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            Assert.StartsWith(type, res.Content.Headers.ContentType!.ToString());
            Assert.True((await res.Content.ReadAsByteArrayAsync()).Length > 50);
        }
        var custom = await Api.Post(c, "/api/v1/reports/custom/run", new { reportCode = "stock-ledger", config = new { groupBy = "Product", columns = new[] { "Product", "In", "Value" } } });
        Assert.Single(custom!["rows"]!.AsArray());
    }
}
