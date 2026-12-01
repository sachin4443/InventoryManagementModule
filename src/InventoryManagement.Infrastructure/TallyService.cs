using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryManagement.Infrastructure;

/// <summary>
/// Tally connector using the documented Tally XML-over-HTTP interface (default port 9000), supported by
/// Tally.ERP 9 and TallyPrime. Version detection reads the server banner; vouchers carry REMOTEID for idempotency.
/// Also produces XML / CSV files for manual import when no live connection is available.
/// </summary>
public class TallyService(IAppDbContext db, IHttpClientFactory http, PermissionService permissions, ICurrentUser current, ILogger<TallyService> logger)
{
    public static readonly string[] SyncableTypes = { "purchase-invoices", "sales-invoices", "purchase-returns", "sales-returns", "stock-transfers", "stock-adjustments", "supplier-payments", "customer-payments" };
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static object CompatibilityReport => new
    {
        protocol = "Tally XML over HTTP (Import Data / Export Collection envelopes)",
        adapters = new[]
        {
            new { product = "TallyPrime (all releases exposing the XML HTTP server)", method = "XML over HTTP", status = "Implemented – protocol verified against the automated mock Tally server only; not yet tested against a live TallyPrime installation" },
            new { product = "Tally.ERP 9 (Release 6.x)", method = "XML over HTTP", status = "Implemented – same envelope format; not yet tested against a live Tally.ERP 9 installation" },
            new { product = "Any Tally edition", method = "XML file export (Import Data → Vouchers)", status = "Implemented – manual import via Gateway of Tally › Import › Vouchers" },
            new { product = "Any Tally edition", method = "CSV export", status = "Implemented – for spreadsheet-based import utilities" },
        },
        note = "Compatibility with a specific Tally edition is claimed only after a successful 'Test Connection' against that installation; the detected product is recorded in the settings."
    };

    public async Task<IntegrationSetting> GetSettingsAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("tally", PermissionAction.View, ct);
        var s = await db.Set<IntegrationSetting>().FirstOrDefaultAsync(x => x.Provider == "Tally", ct);
        if (s is null) { s = new IntegrationSetting { Provider = "Tally" }; db.Set<IntegrationSetting>().Add(s); await db.SaveChangesAsync(ct); }
        return s;
    }

    public async Task<IntegrationSetting> SaveSettingsAsync(JsonElement body, CancellationToken ct)
    {
        await permissions.DemandAsync("tally", PermissionAction.Edit, ct);
        var s = await GetSettingsAsync(ct);
        EntityPatcher.Apply(s, body, new[] { "Provider", "DetectedProduct", "DetectedVersion", "LastTestedAt", "LastTestSuccess", "LastTestMessage", "LastSyncAt" });
        if (string.IsNullOrWhiteSpace(s.Host) || s.Host.Contains('/') || s.Host.Contains(' ')) throw AppException.Validation("host", "Enter a host name or IP address (no scheme).");
        if (s.Port is < 1 or > 65535) throw AppException.Validation("port", "Invalid port.");
        if (s.SyncIntervalMinutes < 5) s.SyncIntervalMinutes = 5;
        await db.SaveChangesAsync(ct);
        return s;
    }

    private HttpClient Client()
    {
        var c = http.CreateClient("tally");
        c.Timeout = TimeSpan.FromSeconds(20);
        return c;
    }

    private static string BaseUrl(IntegrationSetting s) => $"http://{s.Host}:{s.Port}";

    public async Task<object> TestConnectionAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("tally", PermissionAction.Edit, ct);
        var s = await GetSettingsAsync(ct);
        var result = await ProbeAsync(s, ct);
        s.LastTestedAt = DateTime.UtcNow;
        s.LastTestSuccess = result.ok;
        s.LastTestMessage = result.message;
        if (result.ok) { s.DetectedProduct = result.product; s.DetectedVersion = result.version; }
        await db.SaveChangesAsync(ct);
        return new { success = result.ok, result.message, product = result.product, version = result.version, companies = result.companies };
    }

    public async Task<(bool ok, string message, string? product, string? version, List<string> companies)> ProbeAsync(IntegrationSetting s, CancellationToken ct)
    {
        var companies = new List<string>();
        try
        {
            var client = Client();
            var banner = await client.GetStringAsync(BaseUrl(s), ct);
            string product = banner.Contains("TallyPrime", StringComparison.OrdinalIgnoreCase) ? "TallyPrime"
                : banner.Contains("ERP 9", StringComparison.OrdinalIgnoreCase) || banner.Contains("Tally.ERP", StringComparison.OrdinalIgnoreCase) ? "Tally.ERP 9"
                : banner.Contains("Tally", StringComparison.OrdinalIgnoreCase) ? "Tally (unidentified edition)" : "";
            if (product.Length == 0) return (false, $"A server responded at {BaseUrl(s)} but it does not identify as Tally: \"{Trim(banner)}\"", null, null, companies);

            var request = """
                <ENVELOPE><HEADER><VERSION>1</VERSION><TALLYREQUEST>Export</TALLYREQUEST><TYPE>Collection</TYPE><ID>ListOfCompanies</ID></HEADER>
                <BODY><DESC><STATICVARIABLES><SVEXPORTFORMAT>$$SysName:XML</SVEXPORTFORMAT></STATICVARIABLES>
                <TDL><TDLMESSAGE><COLLECTION NAME="ListOfCompanies" ISMODIFY="No"><TYPE>Company</TYPE><FETCH>NAME</FETCH></COLLECTION></TDLMESSAGE></TDL></DESC></BODY></ENVELOPE>
                """;
            var xml = await PostAsync(s, request, ct);
            companies = ParseNames(xml, "COMPANY");
            var version = Extract(xml, "VERSION") ?? Extract(banner, "VERSION");
            var msg = $"Connected to {product} at {BaseUrl(s)}. {companies.Count} compan{(companies.Count == 1 ? "y" : "ies")} open.";
            if (!string.IsNullOrWhiteSpace(s.CompanyName) && companies.Count > 0 && !companies.Contains(s.CompanyName, StringComparer.OrdinalIgnoreCase))
                msg += $" Warning: configured company '{s.CompanyName}' is not open in Tally.";
            return (true, msg, product, version, companies);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return (false, $"Could not reach Tally at {BaseUrl(s)}: {ex.Message}. Ensure Tally is running with 'Enable ODBC/HTTP server' on port {s.Port}.", null, null, companies);
        }
    }

    private async Task<string> PostAsync(IntegrationSetting s, string xml, CancellationToken ct)
    {
        using var content = new StringContent(xml, Encoding.UTF8, "text/xml");
        var res = await Client().PostAsync(BaseUrl(s), content, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode) throw new HttpRequestException($"Tally returned HTTP {(int)res.StatusCode}: {Trim(body)}");
        return body;
    }

    private static string Trim(string s) => s.Length > 200 ? s[..200] : s;
    private static string? Extract(string xml, string tag)
    {
        var i = xml.IndexOf("<" + tag + ">", StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        var j = xml.IndexOf("</" + tag + ">", i, StringComparison.OrdinalIgnoreCase);
        return j < 0 ? null : xml[(i + tag.Length + 2)..j].Trim();
    }

    private static List<string> ParseNames(string xml, string element)
    {
        try
        {
            var doc = XDocument.Parse(xml);
            return doc.Descendants(element).Select(e => (string?)e.Attribute("NAME") ?? e.Element("NAME")?.Value ?? e.Value).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().ToList()!;
        }
        catch { return new List<string>(); }
    }

    /// <summary>Two-way master sync (import direction): reads ledgers / stock items / godowns / units from Tally for mapping.</summary>
    public async Task<object> FetchMastersAsync(string type, CancellationToken ct)
    {
        await permissions.DemandAsync("tally", PermissionAction.View, ct);
        var s = await GetSettingsAsync(ct);
        var tallyType = type switch { "ledgers" => "Ledger", "stockitems" => "StockItem", "godowns" => "Godown", "units" => "Unit", _ => throw AppException.Validation("type", "Unknown master type.") };
        var request = $"""
            <ENVELOPE><HEADER><VERSION>1</VERSION><TALLYREQUEST>Export</TALLYREQUEST><TYPE>Collection</TYPE><ID>IMOSMasters</ID></HEADER>
            <BODY><DESC><STATICVARIABLES><SVEXPORTFORMAT>$$SysName:XML</SVEXPORTFORMAT>{CompanyVar(s)}</STATICVARIABLES>
            <TDL><TDLMESSAGE><COLLECTION NAME="IMOSMasters" ISMODIFY="No"><TYPE>{tallyType}</TYPE><FETCH>NAME</FETCH></COLLECTION></TDLMESSAGE></TDL></DESC></BODY></ENVELOPE>
            """;
        try { return new { success = true, names = ParseNames(await PostAsync(s, request, ct), tallyType.ToUpperInvariant()) }; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { return new { success = false, message = ex.Message, names = new List<string>() }; }
    }

    private static string CompanyVar(IntegrationSetting s) => string.IsNullOrWhiteSpace(s.CompanyName) ? "" : $"<SVCURRENTCOMPANY>{Esc(s.CompanyName)}</SVCURRENTCOMPANY>";
    private static string Esc(string? v) => System.Security.SecurityElement.Escape(v ?? "") ?? "";
    private static string Amt(decimal v) => v.ToString("0.00", Inv);

    // ---------------- Mappings ----------------
    public async Task<object> MappingsAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("tally", PermissionAction.View, ct);
        var existing = await db.Set<TallyMapping>().AsNoTracking().ToListAsync(ct);
        string Map(string type, string local) => existing.FirstOrDefault(m => m.MappingType == type && m.LocalName == local)?.TallyName ?? local;
        var suppliers = await db.Set<Supplier>().AsNoTracking().Select(x => new { x.Id, x.Name }).ToListAsync(ct);
        var customers = await db.Set<Customer>().AsNoTracking().Select(x => new { x.Id, x.Name }).ToListAsync(ct);
        var products = await db.Set<Product>().AsNoTracking().Select(x => new { x.Id, x.Name }).ToListAsync(ct);
        var units = await db.Set<Unit>().AsNoTracking().Select(x => new { x.Id, Name = x.Code }).ToListAsync(ct);
        var whs = await db.Set<Warehouse>().AsNoTracking().Select(x => new { x.Id, x.Name }).ToListAsync(ct);
        var gst = new[] { 0m, 5m, 12m, 18m, 28m }.Select(r => new { Id = (Guid?)null, Name = $"GST {r:0}%" });
        var vouchers = new[] { "Purchase", "Sales", "Debit Note", "Credit Note", "Stock Journal", "Payment", "Receipt" }.Select(v => new { Id = (Guid?)null, Name = v });
        return new
        {
            Supplier = suppliers.Select(x => new { localId = (Guid?)x.Id, localName = x.Name, tallyName = Map("Supplier", x.Name) }),
            Customer = customers.Select(x => new { localId = (Guid?)x.Id, localName = x.Name, tallyName = Map("Customer", x.Name) }),
            StockItem = products.Select(x => new { localId = (Guid?)x.Id, localName = x.Name, tallyName = Map("StockItem", x.Name) }),
            Unit = units.Select(x => new { localId = (Guid?)x.Id, localName = x.Name, tallyName = Map("Unit", x.Name == "PCS" ? "Nos" : x.Name) }),
            Godown = whs.Select(x => new { localId = (Guid?)x.Id, localName = x.Name, tallyName = Map("Godown", x.Name) }),
            Gst = gst.Select(x => new { localId = x.Id, localName = x.Name, tallyName = Map("Gst", x.Name) }),
            Voucher = vouchers.Select(x => new { localId = x.Id, localName = x.Name, tallyName = Map("Voucher", x.Name) }),
        };
    }

    public record MappingInput(string MappingType, Guid? LocalId, string LocalName, string TallyName);

    public async Task SaveMappingsAsync(List<MappingInput> input, CancellationToken ct)
    {
        await permissions.DemandAsync("tally", PermissionAction.Edit, ct);
        var existing = await db.Set<TallyMapping>().ToListAsync(ct);
        foreach (var m in input.Where(m => !string.IsNullOrWhiteSpace(m.TallyName)))
        {
            var row = existing.FirstOrDefault(e => e.MappingType == m.MappingType && e.LocalName == m.LocalName);
            if (row is null) { row = new TallyMapping { MappingType = m.MappingType, LocalName = m.LocalName }; db.Set<TallyMapping>().Add(row); existing.Add(row); }
            row.LocalId = m.LocalId; row.TallyName = m.TallyName.Trim();
        }
        await db.SaveChangesAsync(ct);
    }

    // ---------------- Voucher building ----------------
    private sealed class Ctx(Dictionary<(string, string), string> maps, IntegrationSetting s, Organisation org)
    {
        public string Map(string type, string local) => maps.GetValueOrDefault((type, local)) ?? (type == "Unit" && local == "PCS" ? "Nos" : local);
        public IntegrationSetting S => s;
        public Organisation Org => org;
    }

    private async Task<Ctx> ContextAsync(IntegrationSetting s, CancellationToken ct)
    {
        var maps = await db.Set<TallyMapping>().AsNoTracking().ToDictionaryAsync(m => (m.MappingType, m.LocalName), m => m.TallyName, ct);
        var org = await db.Set<Organisation>().AsNoTracking().FirstAsync(o => o.Id == current.OrganisationId, ct);
        return new Ctx(maps, s, org);
    }

    public record VoucherXml(string Type, Guid Id, string Number, string Xml);

    public async Task<List<VoucherXml>> BuildVouchersAsync(string type, IEnumerable<Guid>? ids, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var s = await GetSettingsAsync(ct);
        var ctx = await ContextAsync(s, ct);
        var units = await db.Set<Unit>().AsNoTracking().ToDictionaryAsync(u => u.Id, u => u.Code, ct);
        var whs = await db.Set<Warehouse>().AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.Name, ct);
        var idList = ids?.ToList();
        var list = new List<VoucherXml>();

        IQueryable<T> Filter<T>(IQueryable<T> q) where T : DocumentBase
        {
            q = q.Where(d => d.Status == DocumentStatus.Posted || d.Status == DocumentStatus.Completed || d.Status == DocumentStatus.PartiallyProcessed);
            if (idList is { Count: > 0 }) q = q.Where(d => idList.Contains(d.Id));
            if (from is { } f) q = q.Where(d => d.DocumentDate >= f);
            if (to is { } t) q = q.Where(d => d.DocumentDate < t.AddDays(1));
            return q;
        }

        switch (type)
        {
            case "purchase-invoices":
                foreach (var d in await Filter(db.Set<PurchaseInvoice>().AsNoTracking().Include(x => x.Supplier).Include(x => x.Items).ThenInclude(i => i.Product)).ToListAsync(ct))
                    list.Add(new(type, d.Id, d.Number, InvoiceVoucher(ctx, d, "Purchase", ctx.Map("Supplier", d.Supplier!.Name), d.Supplier.State, s.PurchaseLedger!, isSale: false, units, whs)));
                break;
            case "sales-invoices":
                foreach (var d in await Filter(db.Set<SalesInvoice>().AsNoTracking().Include(x => x.Customer).Include(x => x.Items).ThenInclude(i => i.Product)).ToListAsync(ct))
                    list.Add(new(type, d.Id, d.Number, InvoiceVoucher(ctx, d, "Sales", ctx.Map("Customer", d.Customer!.Name), d.Customer.State, s.SalesLedger!, isSale: true, units, whs)));
                break;
            case "purchase-returns":
                foreach (var d in await Filter(db.Set<PurchaseReturn>().AsNoTracking().Include(x => x.Supplier).Include(x => x.Items).ThenInclude(i => i.Product)).ToListAsync(ct))
                    list.Add(new(type, d.Id, d.Number, InvoiceVoucher(ctx, d, "Debit Note", ctx.Map("Supplier", d.Supplier!.Name), d.Supplier.State, s.PurchaseLedger!, isSale: true, units, whs)));
                break;
            case "sales-returns":
                foreach (var d in await Filter(db.Set<SalesReturn>().AsNoTracking().Include(x => x.Customer).Include(x => x.Items).ThenInclude(i => i.Product)).ToListAsync(ct))
                    list.Add(new(type, d.Id, d.Number, InvoiceVoucher(ctx, d, "Credit Note", ctx.Map("Customer", d.Customer!.Name), d.Customer.State, s.SalesLedger!, isSale: false, units, whs)));
                break;
            case "stock-transfers":
            case "stock-adjustments":
                var txQuery = db.Set<StockTransaction>().AsNoTracking().Include(t => t.Product).Where(t => t.ReferenceType == type && !t.IsReversed && t.ReversalOfId == null);
                if (idList is { Count: > 0 }) txQuery = txQuery.Where(t => t.ReferenceId != null && idList.Contains(t.ReferenceId.Value));
                if (from is { } ff) txQuery = txQuery.Where(t => t.TransactionDate >= ff);
                if (to is { } tt) txQuery = txQuery.Where(t => t.TransactionDate < tt.AddDays(1));
                foreach (var g in (await txQuery.ToListAsync(ct)).GroupBy(t => t.ReferenceId!.Value))
                    list.Add(new(type, g.Key, g.First().ReferenceNumber ?? "", StockJournal(ctx, g.ToList(), units, whs)));
                break;
            case "supplier-payments":
                var sp = db.Set<SupplierPayment>().AsNoTracking().Include(p => p.Supplier).Where(p => !p.IsCancelled);
                if (idList is { Count: > 0 }) sp = sp.Where(p => idList.Contains(p.Id));
                foreach (var p in await sp.ToListAsync(ct))
                    list.Add(new(type, p.Id, p.Number, PaymentVoucher(ctx, "Payment", p.Id, p.Number, p.PaymentDate, ctx.Map("Supplier", p.Supplier!.Name), p.Mode, p.Amount, p.Reference)));
                break;
            case "customer-payments":
                var cp = db.Set<CustomerPayment>().AsNoTracking().Include(p => p.Customer).Where(p => !p.IsCancelled);
                if (idList is { Count: > 0 }) cp = cp.Where(p => idList.Contains(p.Id));
                foreach (var p in await cp.ToListAsync(ct))
                    list.Add(new(type, p.Id, p.Number, PaymentVoucher(ctx, "Receipt", p.Id, p.Number, p.PaymentDate, ctx.Map("Customer", p.Customer!.Name), p.Mode, p.Amount, p.Reference)));
                break;
            default: throw AppException.Validation("type", "Unsupported voucher type.");
        }
        return list;
    }

    private static string Envelope(Ctx ctx, string body) =>
        $"<ENVELOPE><HEADER><TALLYREQUEST>Import Data</TALLYREQUEST></HEADER><BODY><IMPORTDATA><REQUESTDESC><REPORTNAME>Vouchers</REPORTNAME><STATICVARIABLES>{CompanyVar(ctx.S)}</STATICVARIABLES></REQUESTDESC><REQUESTDATA><TALLYMESSAGE xmlns:UDF=\"TallyUDF\">{body}</TALLYMESSAGE></REQUESTDATA></IMPORTDATA></BODY></ENVELOPE>";

    /// <summary>Invoice-mode voucher. Tally sign convention: debit = negative amount with ISDEEMEDPOSITIVE=Yes.</summary>
    private static string InvoiceVoucher(Ctx ctx, DocumentBase d, string vchType, string party, string? partyState, string accountLedger, bool isSale,
        Dictionary<Guid, string> units, Dictionary<Guid, string> whs)
    {
        var mappedType = ctx.Map("Voucher", vchType);
        var interState = !string.IsNullOrWhiteSpace(partyState) && !string.IsNullOrWhiteSpace(ctx.Org.State) && !partyState.Equals(ctx.Org.State, StringComparison.OrdinalIgnoreCase);
        // Party is debited on sales (negative) and credited on purchases (positive).
        var partySign = isSale ? -1 : 1;
        var sb = new StringBuilder();
        sb.Append($"<VOUCHER REMOTEID=\"{d.Id}\" VCHTYPE=\"{Esc(mappedType)}\" ACTION=\"Create\" OBJVIEW=\"Invoice Voucher View\">");
        sb.Append($"<DATE>{d.DocumentDate:yyyyMMdd}</DATE><VOUCHERTYPENAME>{Esc(mappedType)}</VOUCHERTYPENAME><VOUCHERNUMBER>{Esc(d.Number)}</VOUCHERNUMBER>");
        sb.Append($"<REFERENCE>{Esc(d.Reference ?? d.Number)}</REFERENCE><PARTYLEDGERNAME>{Esc(party)}</PARTYLEDGERNAME><PERSISTEDVIEW>Invoice Voucher View</PERSISTEDVIEW><ISINVOICE>Yes</ISINVOICE>");
        if (!string.IsNullOrWhiteSpace(d.Remarks)) sb.Append($"<NARRATION>{Esc(d.Remarks)}</NARRATION>");
        sb.Append($"<LEDGERENTRIES.LIST><LEDGERNAME>{Esc(party)}</LEDGERNAME><ISDEEMEDPOSITIVE>{(isSale ? "Yes" : "No")}</ISDEEMEDPOSITIVE><ISPARTYLEDGER>Yes</ISPARTYLEDGER><AMOUNT>{Amt(partySign * d.GrandTotal)}</AMOUNT></LEDGERENTRIES.LIST>");
        foreach (var l in d.GetLines())
        {
            var unit = ctx.Map("Unit", l.UnitId is { } u ? units.GetValueOrDefault(u, "Nos") : "Nos");
            var item = ctx.Map("StockItem", l.Product?.Name ?? l.Description ?? "Item");
            var godown = ctx.Map("Godown", d.WarehouseId is { } w ? whs.GetValueOrDefault(w, "Main Location") : "Main Location");
            var taxable = l.Quantity * l.Rate - l.DiscountAmount;
            var itemAmt = Amt(-partySign * taxable);
            var qty = $"{l.Quantity.ToString("0.###", Inv)} {Esc(unit)}";
            sb.Append($"<ALLINVENTORYENTRIES.LIST><STOCKITEMNAME>{Esc(item)}</STOCKITEMNAME><ISDEEMEDPOSITIVE>{(isSale ? "No" : "Yes")}</ISDEEMEDPOSITIVE>");
            sb.Append($"<RATE>{l.Rate.ToString("0.00", Inv)}/{Esc(unit)}</RATE><DISCOUNT>{l.DiscountPercent.ToString("0.##", Inv)}</DISCOUNT><AMOUNT>{itemAmt}</AMOUNT><ACTUALQTY>{qty}</ACTUALQTY><BILLEDQTY>{qty}</BILLEDQTY>");
            sb.Append($"<BATCHALLOCATIONS.LIST><GODOWNNAME>{Esc(godown)}</GODOWNNAME><BATCHNAME>{Esc(l.BatchNo ?? "Primary Batch")}</BATCHNAME><AMOUNT>{itemAmt}</AMOUNT><ACTUALQTY>{qty}</ACTUALQTY><BILLEDQTY>{qty}</BILLEDQTY></BATCHALLOCATIONS.LIST>");
            sb.Append($"<ACCOUNTINGALLOCATIONS.LIST><LEDGERNAME>{Esc(accountLedger)}</LEDGERNAME><ISDEEMEDPOSITIVE>{(isSale ? "No" : "Yes")}</ISDEEMEDPOSITIVE><AMOUNT>{itemAmt}</AMOUNT></ACCOUNTINGALLOCATIONS.LIST>");
            sb.Append("</ALLINVENTORYENTRIES.LIST>");
        }
        var tax = d.TaxTotal;
        if (tax != 0)
        {
            void TaxLine(string ledger, decimal amount) =>
                sb.Append($"<LEDGERENTRIES.LIST><LEDGERNAME>{Esc(ledger)}</LEDGERNAME><ISDEEMEDPOSITIVE>{(isSale ? "No" : "Yes")}</ISDEEMEDPOSITIVE><AMOUNT>{Amt(-partySign * amount)}</AMOUNT></LEDGERENTRIES.LIST>");
            if (interState) TaxLine(ctx.S.IgstLedger ?? "IGST", tax);
            else { var half = Math.Round(tax / 2, 2); TaxLine(ctx.S.CgstLedger ?? "CGST", half); TaxLine(ctx.S.SgstLedger ?? "SGST", tax - half); }
        }
        if (d.OtherCharges != 0)
            sb.Append($"<LEDGERENTRIES.LIST><LEDGERNAME>Other Charges</LEDGERNAME><ISDEEMEDPOSITIVE>{(isSale ? "No" : "Yes")}</ISDEEMEDPOSITIVE><AMOUNT>{Amt(-partySign * d.OtherCharges)}</AMOUNT></LEDGERENTRIES.LIST>");
        sb.Append("</VOUCHER>");
        return Envelope(ctx, sb.ToString());
    }

    private static string StockJournal(Ctx ctx, List<StockTransaction> txns, Dictionary<Guid, string> units, Dictionary<Guid, string> whs)
    {
        var first = txns[0];
        var type = ctx.Map("Voucher", "Stock Journal");
        var sb = new StringBuilder($"<VOUCHER REMOTEID=\"{first.ReferenceId}\" VCHTYPE=\"{Esc(type)}\" ACTION=\"Create\" OBJVIEW=\"Consumption Voucher View\">");
        sb.Append($"<DATE>{first.TransactionDate:yyyyMMdd}</DATE><VOUCHERTYPENAME>{Esc(type)}</VOUCHERTYPENAME><VOUCHERNUMBER>{Esc(first.ReferenceNumber)}</VOUCHERNUMBER><NARRATION>{Esc(first.Reason)}</NARRATION>");
        foreach (var t in txns)
        {
            var unit = ctx.Map("Unit", units.GetValueOrDefault(t.Product!.UnitId, "Nos"));
            var qty = $"{Math.Abs(t.Quantity).ToString("0.###", Inv)} {Esc(unit)}";
            var tag = t.Quantity > 0 ? "INVENTORYENTRIESIN.LIST" : "INVENTORYENTRIESOUT.LIST";
            var amount = Amt(t.Quantity > 0 ? -t.TotalCost : t.TotalCost);
            sb.Append($"<{tag}><STOCKITEMNAME>{Esc(ctx.Map("StockItem", t.Product.Name))}</STOCKITEMNAME><ISDEEMEDPOSITIVE>{(t.Quantity > 0 ? "Yes" : "No")}</ISDEEMEDPOSITIVE><RATE>{t.UnitCost.ToString("0.00", Inv)}/{Esc(unit)}</RATE><AMOUNT>{amount}</AMOUNT><ACTUALQTY>{qty}</ACTUALQTY><BILLEDQTY>{qty}</BILLEDQTY>");
            sb.Append($"<BATCHALLOCATIONS.LIST><GODOWNNAME>{Esc(ctx.Map("Godown", whs.GetValueOrDefault(t.WarehouseId, "Main Location")))}</GODOWNNAME><BATCHNAME>{Esc(t.BatchNo ?? "Primary Batch")}</BATCHNAME><AMOUNT>{amount}</AMOUNT><ACTUALQTY>{qty}</ACTUALQTY><BILLEDQTY>{qty}</BILLEDQTY></BATCHALLOCATIONS.LIST></{tag}>");
        }
        sb.Append("</VOUCHER>");
        return Envelope(ctx, sb.ToString());
    }

    private static string PaymentVoucher(Ctx ctx, string kind, Guid id, string number, DateTime date, string party, string mode, decimal amount, string? reference)
    {
        var type = ctx.Map("Voucher", kind);
        var bank = mode.Equals("Cash", StringComparison.OrdinalIgnoreCase) ? "Cash" : ctx.Map("Ledger", "Bank Accounts");
        var isPayment = kind == "Payment";
        return Envelope(ctx,
            $"<VOUCHER REMOTEID=\"{id}\" VCHTYPE=\"{Esc(type)}\" ACTION=\"Create\"><DATE>{date:yyyyMMdd}</DATE><VOUCHERTYPENAME>{Esc(type)}</VOUCHERTYPENAME><VOUCHERNUMBER>{Esc(number)}</VOUCHERNUMBER><NARRATION>{Esc(reference)}</NARRATION>" +
            $"<ALLLEDGERENTRIES.LIST><LEDGERNAME>{Esc(party)}</LEDGERNAME><ISDEEMEDPOSITIVE>{(isPayment ? "Yes" : "No")}</ISDEEMEDPOSITIVE><AMOUNT>{Amt(isPayment ? -amount : amount)}</AMOUNT></ALLLEDGERENTRIES.LIST>" +
            $"<ALLLEDGERENTRIES.LIST><LEDGERNAME>{Esc(bank)}</LEDGERNAME><ISDEEMEDPOSITIVE>{(isPayment ? "No" : "Yes")}</ISDEEMEDPOSITIVE><AMOUNT>{Amt(isPayment ? amount : -amount)}</AMOUNT></ALLLEDGERENTRIES.LIST></VOUCHER>");
    }

    /// <summary>Pushes vouchers to Tally. Documents already exported successfully are skipped unless forced (duplicate prevention).</summary>
    public async Task<object> SyncAsync(string type, List<Guid>? ids, bool force, bool manual, CancellationToken ct)
    {
        if (manual) await permissions.DemandAsync("tally", PermissionAction.Add, ct);
        var s = await GetSettingsAsync(ct);
        var vouchers = await BuildVouchersAsync(type, ids, null, null, ct);
        var done = await db.Set<TallySyncLog>().Where(l => l.DocumentType == type && l.Success).Select(l => l.DocumentId).ToListAsync(ct);
        int ok = 0, failed = 0, skipped = 0;
        foreach (var v in vouchers)
        {
            if (!force && done.Contains(v.Id)) { skipped++; continue; }
            var log = new TallySyncLog { DocumentType = type, DocumentId = v.Id, DocumentNumber = v.Number, Direction = "Export", IsManual = manual, RequestXml = v.Xml, ContentHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(v.Xml))) };
            try
            {
                var response = await PostAsync(s, v.Xml, ct);
                log.ResponseText = Trim(response);
                var created = int.TryParse(Extract(response, "CREATED"), out var c) ? c : 0;
                var altered = int.TryParse(Extract(response, "ALTERED"), out var a) ? a : 0;
                var errors = int.TryParse(Extract(response, "ERRORS"), out var e) ? e : 0;
                var lineError = Extract(response, "LINEERROR");
                log.Success = errors == 0 && lineError is null && (created + altered) > 0;
                log.Error = log.Success ? null : lineError ?? $"Tally reported {errors} error(s).";
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                log.Success = false;
                log.Error = ex.Message;
            }
            db.Set<TallySyncLog>().Add(log);
            if (log.Success) ok++; else failed++;
        }
        s.LastSyncAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Tally sync {Type}: {Ok} ok, {Failed} failed, {Skipped} skipped", type, ok, failed, skipped);
        return new { type, exported = ok, failed, skipped, total = vouchers.Count };
    }

    public async Task<(byte[] content, string fileName, string contentType)> ExportFileAsync(string type, string format, DateTime? from, DateTime? to, CancellationToken ct)
    {
        await permissions.DemandAsync("tally", PermissionAction.Export, ct);
        var vouchers = await BuildVouchersAsync(type, null, from, to, ct);
        if (format == "csv")
        {
            var sb = new StringBuilder("VoucherType,Number,RemoteId\n");
            foreach (var v in vouchers) sb.AppendLine($"{type},{v.Number},{v.Id}");
            return (Encoding.UTF8.GetBytes(sb.ToString()), $"tally-{type}.csv", "text/csv");
        }
        // Merge all TALLYMESSAGE bodies into one import file.
        var bodies = vouchers.Select(v => v.Xml[(v.Xml.IndexOf("<VOUCHER", StringComparison.Ordinal))..v.Xml.LastIndexOf("</TALLYMESSAGE>", StringComparison.Ordinal)]);
        var s = await GetSettingsAsync(ct);
        var ctx = await ContextAsync(s, ct);
        var xml = Envelope(ctx, string.Concat(bodies));
        return (Encoding.UTF8.GetBytes(xml), $"tally-{type}-{DateTime.UtcNow:yyyyMMdd}.xml", "application/xml");
    }

    public async Task<object> LogsAsync(ListQuery q, CancellationToken ct)
    {
        await permissions.DemandAsync("tally", PermissionAction.View, ct);
        var query = db.Set<TallySyncLog>().AsNoTracking().ApplyFilters(q.Filters).OrderByDescending(l => l.CreatedAt)
            .Select(l => new { l.Id, l.CreatedAt, l.DocumentType, l.DocumentNumber, l.Direction, l.Success, l.Error, l.IsManual, l.ResponseText });
        return await query.ToPagedAsync(q, ct);
    }
}
