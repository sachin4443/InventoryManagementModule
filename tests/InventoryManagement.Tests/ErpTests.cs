using System.Net.Http.Json;
using System.Text.Json.Nodes;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Tests;

[Collection("api")]
public class ErpFlowTests(ApiFactory f)
{
    private static async Task<JsonNode?> Report(HttpClient c, string code, object? filter = null) => await Api.Post(c, $"/api/v1/reports/{code}/run", filter ?? new { });
    private static decimal Total(JsonNode? report, string column) => report!["totals"]![column]!.GetValue<decimal>();

    [Fact]
    public async Task Gst_is_split_by_place_of_supply_and_invoices_post_balanced_journals()
    {
        var (token, _, _) = await f.CreateOrganisationAsync("BIZ-TEST", "GENERAL", "ADVANCED");
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var p = await d.ProductAsync("GST item", 100);
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 20, rate = 100 } } });
        var local = await d.CustomerAsync("Local customer");
        var outside = (await Api.Post(c, "/api/v1/masters/customers", new { name = "Karnataka customer", customerType = "Business", state = "Karnataka", gstin = "29ABCDE1234F1Z5" })).Id();

        var intra = await d.PostDocAsync("sales-invoices", new { customerId = local, warehouseId = wh, items = new[] { new { productId = p, quantity = 2, rate = 1000, taxPercent = 18 } } });
        var inter = await d.PostDocAsync("sales-invoices", new { customerId = outside, warehouseId = wh, items = new[] { new { productId = p, quantity = 1, rate = 1000, taxPercent = 18 } } });
        var a = (await Api.Get(c, $"/api/v1/documents/sales-invoices/{intra.Id()}"))!["document"]!;
        var b = (await Api.Get(c, $"/api/v1/documents/sales-invoices/{inter.Id()}"))!["document"]!;
        Assert.Equal(180m, a.Dec("cgstTotal")); Assert.Equal(180m, a.Dec("sgstTotal")); Assert.Equal(0m, a.Dec("igstTotal"));
        Assert.Equal(180m, b.Dec("igstTotal")); Assert.Equal(0m, b.Dec("cgstTotal")); Assert.True(b["isInterState"]!.GetValue<bool>());
        Assert.Equal("29", b["placeOfSupplyCode"]!.GetValue<string>());

        // Receipt against the local invoice, then cancel the inter-state invoice (journal reversed)
        await Api.Post(c, "/api/v1/payments/customer", new { partyId = local, invoiceId = intra.Id(), amount = 1000, mode = "Cash" });
        await Api.Post(c, $"/api/v1/documents/sales-invoices/{inter.Id()}/cancel", new { reason = "Wrong party" });

        var tb = await Report(c, "trial-balance");
        Assert.Equal(Total(tb, "Debit"), Total(tb, "Credit"));
        var rows = tb!["rows"]!.AsArray();
        decimal Closing(string account) => rows.Where(r => r!["Account"]!.GetValue<string>() == account).Sum(r => r!.Dec("ClosingDr") - r!.Dec("ClosingCr"));
        Assert.Equal(-2000m, Closing("Sales"));               // only the surviving invoice
        Assert.Equal(-180m, Closing("Output CGST"));
        Assert.Equal(0m, Closing("Output IGST"));              // reversed by cancellation
        Assert.Equal(2360m - 1000m, Closing("Sundry Debtors"));
        Assert.Equal(1000m, Closing("Cash-in-hand"));

        var gstr1 = await Report(c, "gstr1-b2c");
        Assert.Equal(2000m, Total(gstr1, "Taxable"));
        var bs = await Report(c, "balance-sheet");
        var bsRows = bs!["rows"]!.AsArray();
        decimal Line(string p) => bsRows.First(r => r!["Particulars"]!.GetValue<string>() == p)!.Dec("Amount");
        Assert.Equal(Line("Total Assets"), Line("Total Liabilities") + Line("Total Equity"));
        Assert.DoesNotContain(bsRows, r => r!["Particulars"]!.GetValue<string>() == "Difference in opening balances");
    }

    [Fact]
    public async Task Manual_vouchers_must_balance_and_respect_the_period_lock()
    {
        var (token, _, _) = await f.CreateOrganisationAsync("BIZ-TEST");
        var c = f.Client(token);
        var accounts = (await Api.Get(c, "/api/v1/finance/accounts"))!.AsArray();
        string Acc(string sys) => accounts.First(x => x!["systemCode"]?.GetValue<string>() == sys).Id();
        var (status, _, _) = await Api.Fail(c.PostAsJsonAsync("/api/v1/finance/vouchers", new { voucherType = "Expense", lines = new[] { new { accountId = Acc("GENERAL_EXP"), debit = 500, credit = 0 }, new { accountId = Acc("CASH"), debit = 0, credit = 400 } } }));
        Assert.Equal(422, status);
        var v = await Api.Post(c, "/api/v1/finance/vouchers", new { voucherType = "Expense", narration = "Office tea", lines = new[] { new { accountId = Acc("GENERAL_EXP"), debit = 500, credit = 0 }, new { accountId = Acc("CASH"), debit = 0, credit = 500 } } });
        await Api.Put(c, "/api/v1/finance/settings", new { lockDate = DateTime.UtcNow.Date, autoPostDocuments = true });
        var (locked, _, _) = await Api.Fail(c.PostAsJsonAsync("/api/v1/finance/vouchers", new { voucherType = "Journal", entryDate = DateTime.UtcNow, lines = new[] { new { accountId = Acc("GENERAL_EXP"), debit = 1, credit = 0 }, new { accountId = Acc("CASH"), debit = 0, credit = 1 } } }));
        Assert.Equal(422, locked);
        Assert.Equal(422, (await Api.Fail(c.PostAsJsonAsync($"/api/v1/finance/vouchers/{v.Id()}/reverse", new { reason = "test" }))).status);
    }

    [Fact]
    public async Task Subcontract_order_moves_material_to_job_worker_and_values_output_with_job_work_charge()
    {
        var (token, _, _) = await f.CreateOrganisationAsync("BIZ-TEST", "MANUFACTURING", "ADVANCED");
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var rm = await d.ProductAsync("Grey fabric", 10); var fg = await d.ProductAsync("Dyed fabric", 30); var jw = await d.SupplierAsync("Dyeing house");
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = rm, quantity = 100, rate = 10 } } });
        var order = await Api.Post(c, "/api/v1/subcontracting", new { supplierId = jw, productId = fg, plannedQuantity = 10, serviceRate = 5, warehouseId = wh, materials = new[] { new { productId = rm, quantityPerUnit = 2 } } });
        await Api.Post(c, $"/api/v1/subcontracting/{order.Id()}/dispatch", new { vehicleNo = "MH12AB1234" });
        Assert.Equal(80m, await d.StockAsync(rm, wh));
        var detail = await Api.Get(c, $"/api/v1/subcontracting/{order.Id()}");
        var jwWh = detail!["jobWorkerWarehouse"]!.Id();
        Assert.Equal(20m, await d.StockAsync(rm, jwWh));

        var receipt = await Api.Post(c, $"/api/v1/subcontracting/{order.Id()}/receive", new { quantity = 10 });
        Assert.Equal(25m, receipt.Dec("unitCost"));            // (2 × 10 material + 5 job work) per unit
        Assert.Equal(10m, await d.StockAsync(fg, wh));
        Assert.Equal(0m, await d.StockAsync(rm, jwWh));
        Assert.Equal("Completed", (await Api.Get(c, $"/api/v1/subcontracting/{order.Id()}"))!["order"]!["status"]!.GetValue<string>());

        var inv = await Api.Post(c, $"/api/v1/subcontracting/{order.Id()}/invoice");
        await Api.Post(c, $"/api/v1/documents/purchase-invoices/{inv.Id()}/post");
        var tb = (await Report(c, "trial-balance"))!["rows"]!.AsArray();
        Assert.Equal(50m, tb.First(r => r!["Account"]!.GetValue<string>() == "Job Work Charges")!.Dec("ClosingDr"));
        var itc04 = await Report(c, "itc-04");
        Assert.Equal(2, itc04!["rows"]!.AsArray().Count);       // dispatch + receipt
        var challanId = (await Api.Get(c, $"/api/v1/subcontracting/{order.Id()}"))!["movements"]![0]!.Id();
        Assert.True((await c.GetAsync($"/api/v1/subcontracting/challans/{challanId}/pdf")).IsSuccessStatusCode);
    }

    [Fact]
    public async Task Lead_converts_to_customer_and_opportunity_and_sales_order_wins_it()
    {
        var (token, _, _) = await f.CreateOrganisationAsync("BIZ-TEST");
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var p = await d.ProductAsync("CRM item", 100);
        var lead = await Api.Post(c, "/api/v1/masters/leads", new { name = "Ravi Kumar", companyName = "Ravi Traders", mobile = "9876543210", source = "Website", expectedValue = 50000, state = "Maharashtra" });
        Assert.StartsWith("LEAD", lead!["number"]!.GetValue<string>());
        await Api.Post(c, "/api/v1/masters/crm-activities", new { entityType = "Lead", entityId = lead.Id(), activityType = "Call", subject = "Intro call", nextFollowUpAt = DateTime.UtcNow.AddDays(2) });
        Assert.Equal("Contacted", (await Api.Get(c, $"/api/v1/masters/leads/{lead.Id()}"))!["status"]!.GetValue<string>());

        var conv = await Api.Post(c, $"/api/v1/crm/leads/{lead.Id()}/convert", new { createOpportunity = true });
        var oppId = conv!["opportunityId"]!.GetValue<string>();
        var quote = await Api.Post(c, $"/api/v1/crm/opportunities/{oppId}/quotation", new[] { new { productId = p, quantity = 5, rate = 120 } });
        await Api.Post(c, $"/api/v1/documents/sales-quotations/{quote.Id()}/post");
        var qLine = (await Api.Get(c, $"/api/v1/documents/sales-quotations/{quote.Id()}/pending-lines"))!["items"]![0]!["sourceLineId"]!.GetValue<string>();
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = p, quantity = 10, rate = 100 } } });
        await d.PostDocAsync("sales-orders", new { customerId = conv["customerId"]!.GetValue<string>(), warehouseId = wh, sourceDocumentId = quote.Id(), sourceDocumentType = "sales-quotations", items = new[] { new { productId = p, quantity = 5, rate = 120, sourceLineId = qLine } } });
        var opp = await Api.Get(c, $"/api/v1/masters/opportunities/{oppId}");
        Assert.Equal("Won", opp!["stage"]!.GetValue<string>());
        Assert.Equal("Converted", (await Api.Get(c, $"/api/v1/masters/leads/{lead.Id()}"))!["status"]!.GetValue<string>());
        // Stage / status are server-managed: the generic master API cannot overwrite them
        await Api.Put(c, $"/api/v1/masters/opportunities/{oppId}", new { stage = "Prospecting", name = "Renamed" });
        Assert.Equal("Won", (await Api.Get(c, $"/api/v1/masters/opportunities/{oppId}"))!["stage"]!.GetValue<string>());
    }

    [Fact]
    public async Task Leave_attendance_and_payroll_flow_posts_salary_journal()
    {
        var (token, _, code) = await f.CreateOrganisationAsync("BIZ-TEST");
        var c = f.Client(token);
        var roles = (await Api.Get(c, "/api/v1/roles"))!.AsArray();
        var viewer = roles.First(r => r!["code"]!.GetValue<string>() == "SALES_EXECUTIVE").Id();
        var emp = await Api.Post(c, "/api/v1/employees", new { fullName = "Asha Patil", email = $"asha{code.ToLower()}@test.local", createLogin = true, username = $"asha{code.ToLower()}", password = "Asha@12345", roleIds = new[] { viewer } });
        var empId = emp.Id();
        var leaveType = await Api.Post(c, "/api/v1/masters/leave-types", new { code = "CL", name = "Casual Leave", annualQuota = 12, isPaid = true });
        await Api.Post(c, "/api/v1/masters/salary-structures", new { employeeId = empId, effectiveFrom = DateTime.UtcNow.AddYears(-1), basic = 10000, hra = 4000, specialAllowance = 1000, professionalTax = 200 });

        // Employee applies through self-service; admin approves
        var asha = f.Client(await f.LoginAsync($"asha{code.ToLower()}", "Asha@12345"));
        var me = await Api.Get(asha, "/api/v1/hr/me");
        Assert.True(me!["linked"]!.GetValue<bool>());
        var month = DateTime.UtcNow.AddMonths(-1);
        var day = new DateTime(month.Year, month.Month, 1); while (day.DayOfWeek == DayOfWeek.Sunday) day = day.AddDays(1);
        var leave = await Api.Post(asha, "/api/v1/hr/leaves", new { leaveTypeId = leaveType.Id(), fromDate = day, toDate = day, halfDay = false, reason = "Personal" });
        await Api.Post(c, $"/api/v1/hr/leaves/{leave.Id()}/decide", new { approve = true });
        var absent = day.AddDays(1); while (absent.DayOfWeek == DayOfWeek.Sunday) absent = absent.AddDays(1);
        await Api.Post(c, "/api/v1/hr/attendance", new { date = absent, lines = new[] { new { employeeId = empId, status = "Absent" } } });

        var run = await Api.Post(c, "/api/v1/hr/payroll", new { year = month.Year, month = month.Month });
        var detail = await Api.Get(c, $"/api/v1/hr/payroll/{run.Id()}");
        var slip = detail!["payslips"]![0]!;
        var days = DateTime.DaysInMonth(month.Year, month.Month);
        Assert.Equal(1m, slip.Dec("lopDays"));                 // paid leave is not LOP, the absence is
        var expected = HrService.Calculate(new SalaryStructure { Basic = 10000, Hra = 4000, SpecialAllowance = 1000, ProfessionalTax = 200 }, days, 1);
        Assert.Equal(expected.NetPay, slip.Dec("netPay"));
        Assert.True(slip.Dec("esiEmployee") > 0);              // gross ≤ ₹21,000 → ESI applies

        await Api.Post(c, $"/api/v1/hr/payroll/{run.Id()}/post");
        await Api.Post(c, $"/api/v1/hr/payroll/{run.Id()}/pay", new { });
        var tb = await Report(c, "trial-balance");
        Assert.Equal(Total(tb, "Debit"), Total(tb, "Credit"));
        var salaryPayable = tb!["rows"]!.AsArray().FirstOrDefault(r => r!["Account"]!.GetValue<string>() == "Salary Payable");
        Assert.True(salaryPayable is null || salaryPayable.Dec("ClosingCr") == 0);
        Assert.True((await asha.GetAsync($"/api/v1/hr/payslips/{slip.Id()}/pdf")).IsSuccessStatusCode); // own payslip
    }

    [Fact]
    public async Task Bom_routing_flows_into_production_operations_partial_output_and_mrp()
    {
        var (token, _, _) = await f.CreateOrganisationAsync("BIZ-TEST", "MANUFACTURING", "ADVANCED");
        var c = f.Client(token); var d = new OrgData(c);
        var wh = await d.WarehouseAsync(); var rm = await d.ProductAsync("Steel sheet", 50, reorder: 30); var fg = await d.ProductAsync("Steel cabinet", 400);
        await d.PostDocAsync("stock-inward", new { warehouseId = wh, items = new[] { new { productId = rm, quantity = 40, rate = 50 } } });
        var wc = await Api.Post(c, "/api/v1/masters/work-centres", new { name = "Press shop", costPerHour = 600, capacityHoursPerDay = 8 });
        var bom = await Api.Post(c, "/api/v1/production/boms", new { name = "Cabinet", productId = fg, outputQuantity = 1, labourCost = 0, overheadCost = 0, isActive = true, items = new[] { new { productId = rm, quantity = 2, scrapPercent = 0 } } });
        await Api.Put(c, $"/api/v1/manufacturing/boms/{bom.Id()}/operations", new[] { new { sequence = 10, name = "Press", workCenterId = wc.Id(), setupMinutes = 10, runMinutesPerUnit = 5 } });

        var order = await Api.Post(c, "/api/v1/production/orders", new { jobType = "Production", billOfMaterialId = bom.Id(), productId = fg, plannedQuantity = 10, warehouseId = wh, outputWarehouseId = wh, labourCost = 0, overheadCost = 0, quotedPrice = 0 });
        await Api.Post(c, $"/api/v1/production/orders/{order.Id()}/release");
        await Api.Post(c, $"/api/v1/production/orders/{order.Id()}/issue");
        var detail = await Api.Get(c, $"/api/v1/production/orders/{order.Id()}");
        var op = detail!["operations"]![0]!;
        Assert.Equal(60m, op.Dec("plannedMinutes"));            // 10 setup + 5 × 10
        var progress = await Api.Post(c, $"/api/v1/manufacturing/operations/{op.Id()}/progress", new { minutes = 60, completedQuantity = 10, complete = true });
        Assert.Equal(600m, progress.Dec("orderLabourCost"));    // 1 h × ₹600

        var part = await Api.Post(c, $"/api/v1/production/orders/{order.Id()}/complete", new { quantity = 4, scrapQuantity = 0, rejectedQuantity = 0, partial = true });
        Assert.Equal("InProgress", part!["status"]!.GetValue<string>());
        Assert.Equal(160m, part.Dec("unitCost"));               // (20 × 50 material + 600 labour) / 10 planned
        var last = await Api.Post(c, $"/api/v1/production/orders/{order.Id()}/complete", new { quantity = 6, scrapQuantity = 0, rejectedQuantity = 0 });
        Assert.Equal("Completed", last!["status"]!.GetValue<string>());
        Assert.Equal(160m, last.Dec("unitCost"));
        Assert.Equal(10m, await d.StockAsync(fg, wh));

        // MRP: steel sheet (20 left) is below its reorder level of 30 → purchase suggestion → requisition
        var mrp = (await Api.Get(c, "/api/v1/manufacturing/mrp"))!.AsArray();
        var line = mrp.First(x => x!["productId"]!.GetValue<string>() == rm)!;
        Assert.Equal("Purchase", line["action"]!.GetValue<string>());
        Assert.Equal(10m, line.Dec("netRequirement"));
        var applied = await Api.Post(c, "/api/v1/manufacturing/mrp/apply", new { warehouseId = wh, lines = new[] { new { productId = rm, action = "Purchase", quantity = 10, billOfMaterialId = (string?)null } } });
        Assert.NotNull(applied!["requisition"]);
    }

    [Fact]
    public async Task Profile_can_be_updated_with_photo_and_email_change_requires_password()
    {
        var (token, _, code) = await f.CreateOrganisationAsync();
        var c = f.Client(token);
        var before = await Api.Get(c, "/api/v1/me/profile");
        Assert.True(before!["isOrganisationOwner"]!.GetValue<bool>());
        await Api.Put(c, "/api/v1/me/profile", new { fullName = "Renamed Admin", email = before["email"]!.GetValue<string>(), mobile = "+91 98200 11111", profileImageUrl = "/api/v1/files/public/" + Guid.NewGuid(), removePhoto = false });
        var after = await Api.Get(c, "/api/v1/me/profile");
        Assert.Equal("Renamed Admin", after!["fullName"]!.GetValue<string>());
        Assert.Equal("+91 98200 11111", after["mobile"]!.GetValue<string>());
        Assert.NotNull(after["profileImageUrl"]!.GetValue<string>());
        Assert.Equal("Renamed Admin", after["employee"]!["id"] is null ? null : (await Api.Get(c, $"/api/v1/employees/{after["employee"]!["id"]!.GetValue<string>()}"))!["fullName"]!.GetValue<string>());

        // External image URLs are rejected; photo can be removed
        Assert.Equal(422, (await Api.Fail(c.PutAsJsonAsync("/api/v1/me/profile", new { fullName = "X Y", profileImageUrl = "https://evil.example/x.png" }))).status);
        await Api.Put(c, "/api/v1/me/profile", new { fullName = "Renamed Admin", removePhoto = true });
        Assert.Null((await Api.Get(c, "/api/v1/me/profile"))!["profileImageUrl"]?.GetValue<string>());

        // Changing the e-mail needs the current password and resets verification
        var newEmail = $"new{code.ToLower()}@test.local";
        Assert.Equal(422, (await Api.Fail(c.PutAsJsonAsync("/api/v1/me/profile", new { fullName = "Renamed Admin", email = newEmail, currentPassword = "wrong" }))).status);
        var r = await Api.Put(c, "/api/v1/me/profile", new { fullName = "Renamed Admin", email = newEmail, currentPassword = "Admin@12345" });
        Assert.True(r!["emailChanged"]!.GetValue<bool>());
        Assert.Equal(newEmail, (await Api.Get(c, "/api/v1/auth/me"))!["email"]!.GetValue<string>());
        await f.LoginAsync(newEmail, "Admin@12345");
    }

    [Fact]
    public void Payroll_statutory_calculation_caps_pf_and_skips_esi_above_ceiling()
    {
        var high = HrService.Calculate(new SalaryStructure { Basic = 30000, Hra = 15000, SpecialAllowance = 5000, ProfessionalTax = 200 }, 30, 0);
        Assert.Equal(50000m, high.Gross);
        Assert.Equal(1800m, high.PfEmployee);                   // 12% of the ₹15,000 ceiling
        Assert.Equal(0m, high.EsiEmployee);
        Assert.Equal(50000m - 1800m - 200m, high.NetPay);
        var low = HrService.Calculate(new SalaryStructure { Basic = 9000, Hra = 3000, ProfessionalTax = 0, PfApplicable = false }, 30, 15);
        Assert.Equal(6000m, low.Gross);
        Assert.Equal(45m, low.EsiEmployee);                     // ceil(6000 × 0.75%)
        Assert.Equal(195m, low.EsiEmployer);                    // ceil(6000 × 3.25%)
    }

    [Fact]
    public void Gst_calculator_splits_intra_and_inter_state_tax()
    {
        Assert.Equal("27", GstCalculator.StateCode("27AAAAA0000A1Z5", null));
        Assert.Equal("29", GstCalculator.StateCode(null, "Karnataka"));
        var doc = new SalesInvoice { IsInterState = false };
        doc.Items.Add(new SalesInvoiceItem { TaxableValue = 1000, TaxPercent = 18, TaxAmount = 180, CessAmount = 10 });
        GstCalculator.Apply(doc);
        Assert.Equal(90m, doc.CgstTotal); Assert.Equal(90m, doc.SgstTotal); Assert.Equal(0m, doc.IgstTotal); Assert.Equal(10m, doc.CessTotal);
        doc.IsInterState = true;
        GstCalculator.Apply(doc);
        Assert.Equal(180m, doc.IgstTotal); Assert.Equal(0m, doc.CgstTotal);
    }

    [Fact]
    public async Task Named_user_seats_limit_access_to_licensed_products()
    {
        var root = f.Client(f.RootToken);
        var planCode = "SEAT-" + Guid.NewGuid().ToString("N")[..5].ToUpper();
        await Api.Post(root, "/api/v1/root/plans", new
        {
            name = "Seat plan " + planCode, code = planCode, price = 1000, billingType = "Yearly", maxUsers = 10, maxBranches = 2, maxWarehouses = 2, maxProducts = 100,
            storageLimitMb = 100, graceDays = 7, isActive = true, enabledModules = Array.Empty<string>(), productSeats = new { FINANCE = 1 }
        });
        var (token, _, code) = await f.CreateOrganisationAsync(planCode);
        var c = f.Client(token);
        var roles = (await Api.Get(c, "/api/v1/roles"))!.AsArray();
        var accountant = roles.First(r => r!["code"]!.GetValue<string>() == "ACCOUNTANT").Id();
        await Api.Post(c, "/api/v1/employees", new { fullName = "Accounts User", email = $"acc{code.ToLower()}@test.local", createLogin = true, username = $"acc{code.ToLower()}", password = "Acc@123456", roleIds = new[] { accountant } });
        var acc = f.Client(await f.LoginAsync($"acc{code.ToLower()}", "Acc@123456"));

        var (status, err, _) = await Api.Fail(acc.GetAsync("/api/v1/finance/vouchers"));
        Assert.Equal(403, status); Assert.Equal("NO_LICENCE_SEAT", err);

        var seats = await Api.Get(c, "/api/v1/licence-seats");
        var finance = seats!["products"]!.AsArray().First(p => p!["code"]!.GetValue<string>() == "FINANCE")!;
        Assert.Equal(1, finance["total"]!.GetValue<int>()); Assert.Equal(1, finance["used"]!.GetValue<int>()); // owner holds the only seat
        var users = seats["users"]!.AsArray();
        var owner = users.First(u => u!["isOrganisationOwner"]!.GetValue<bool>()).Id();
        var accUser = users.First(u => !u!["isOrganisationOwner"]!.GetValue<bool>()).Id();
        Assert.Equal(422, (await Api.Fail(c.PutAsJsonAsync("/api/v1/licence-seats", new { userId = accUser, products = new[] { "FINANCE" } }))).status);
        await Api.Put(c, "/api/v1/licence-seats", new { userId = owner, products = Array.Empty<string>() });
        await Api.Put(c, "/api/v1/licence-seats", new { userId = accUser, products = new[] { "FINANCE" } });
        await Api.Get(acc, "/api/v1/finance/vouchers");
    }
}
