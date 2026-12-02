using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Infrastructure;

/// <summary>
/// E-Invoice (IRN) and E-Way Bill compliance. Builds payloads in the NIC schemas (e-invoice v1.1, EWB GenEwayBill),
/// validates them, and either submits through a configured GSP API or supports the offline flow
/// (download JSON → upload on the government portal → record IRN / EWB number manually).
/// </summary>
public class GstComplianceService(IAppDbContext db, PermissionService permissions, ICurrentUser current, ISecretProtector protector, IHttpClientFactory http)
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    public static readonly string[] EInvoiceTypes = { "sales-invoices", "sales-returns" };
    public static readonly string[] EwayTypes = { "sales-invoices", "delivery-challans", "purchase-returns" };

    // ---------------- settings ----------------
    public async Task<GstComplianceSetting> SettingsEntityAsync(CancellationToken ct)
    {
        var s = await db.Set<GstComplianceSetting>().FirstOrDefaultAsync(ct);
        if (s is null) { s = new GstComplianceSetting(); db.Set<GstComplianceSetting>().Add(s); await db.SaveChangesAsync(ct); }
        return s;
    }

    public async Task<object> GetSettingsAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("gst-settings", PermissionAction.View, ct);
        var s = await SettingsEntityAsync(ct);
        var org = await db.Set<Organisation>().AsNoTracking().FirstAsync(o => o.Id == current.OrganisationId, ct);
        return new
        {
            s.Mode, s.GspBaseUrl, s.ClientId, ClientSecretConfigured = !string.IsNullOrEmpty(s.ClientSecretEncrypted), s.ApiUsername,
            ApiPasswordConfigured = !string.IsNullOrEmpty(s.ApiPasswordEncrypted), s.EInvoiceEnabled, s.EwayBillEnabled, s.EwayBillThreshold, s.LastTestedAt, s.LastTestMessage,
            OrganisationGstin = org.Gstin, OrganisationState = org.State, StateCode = GstCalculator.StateCode(org.Gstin, org.State)
        };
    }

    public async Task SaveSettingsAsync(JsonElement body, CancellationToken ct)
    {
        await permissions.DemandAsync("gst-settings", PermissionAction.Edit, ct);
        var s = await SettingsEntityAsync(ct);
        EntityPatcher.Apply(s, body, new[] { "ClientSecretEncrypted", "ApiPasswordEncrypted", "LastTestedAt", "LastTestMessage" });
        if (body.TryGetProperty("clientSecret", out var cs) && cs.ValueKind == JsonValueKind.String && cs.GetString() is { Length: > 0 } a) s.ClientSecretEncrypted = protector.Protect(a);
        if (body.TryGetProperty("apiPassword", out var pw) && pw.ValueKind == JsonValueKind.String && pw.GetString() is { Length: > 0 } b) s.ApiPasswordEncrypted = protector.Protect(b);
        if (s.Mode is not ("Manual" or "Gsp")) throw AppException.Validation("mode", "Mode must be Manual or Gsp.");
        if (s.Mode == "Gsp" && !Uri.TryCreate(s.GspBaseUrl, UriKind.Absolute, out _)) throw AppException.Validation("gspBaseUrl", "Enter the GSP API base URL.");
        await db.SaveChangesAsync(ct);
    }

    public async Task<object> TestAsync(CancellationToken ct)
    {
        await permissions.DemandAsync("gst-settings", PermissionAction.Edit, ct);
        var s = await SettingsEntityAsync(ct);
        string message; bool ok;
        if (s.Mode != "Gsp") { ok = true; message = "Manual mode: payloads are downloaded as JSON for upload on the IRP / e-way bill portal."; }
        else
        {
            try
            {
                var res = await Client(s).GetAsync($"{s.GspBaseUrl!.TrimEnd('/')}/health", ct);
                ok = res.IsSuccessStatusCode;
                message = ok ? $"GSP reachable ({(int)res.StatusCode})." : $"GSP responded {(int)res.StatusCode}.";
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { ok = false; message = "Cannot reach GSP: " + ex.Message; }
        }
        s.LastTestedAt = DateTime.UtcNow; s.LastTestMessage = message;
        await db.SaveChangesAsync(ct);
        return new { success = ok, message };
    }

    private HttpClient Client(GstComplianceSetting s)
    {
        var c = http.CreateClient("gsp");
        c.Timeout = TimeSpan.FromSeconds(30);
        c.DefaultRequestHeaders.TryAddWithoutValidation("client_id", s.ClientId ?? "");
        c.DefaultRequestHeaders.TryAddWithoutValidation("client_secret", protector.Unprotect(s.ClientSecretEncrypted) ?? "");
        c.DefaultRequestHeaders.TryAddWithoutValidation("user_name", s.ApiUsername ?? "");
        c.DefaultRequestHeaders.TryAddWithoutValidation("password", protector.Unprotect(s.ApiPasswordEncrypted) ?? "");
        return c;
    }

    // ---------------- document data ----------------
    private sealed record DocData(DocumentBase Doc, string Type, Party Seller, Party Buyer, Dictionary<Guid, (string name, string hsn, string unit, bool service)> Products);
    private sealed record Party(string? Gstin, string Name, string? Address, string? City, string? Pin, string? StateCode);

    private async Task<DocData> LoadAsync(string type, Guid id, CancellationToken ct)
    {
        DocumentBase doc = type switch
        {
            "sales-invoices" => await db.Set<SalesInvoice>().AsNoTracking().Include(d => d.Items).FirstOrDefaultAsync(d => d.Id == id, ct) as DocumentBase,
            "sales-returns" => await db.Set<SalesReturn>().AsNoTracking().Include(d => d.Items).FirstOrDefaultAsync(d => d.Id == id, ct),
            "delivery-challans" => await db.Set<DeliveryChallan>().AsNoTracking().Include(d => d.Items).FirstOrDefaultAsync(d => d.Id == id, ct),
            "purchase-returns" => await db.Set<PurchaseReturn>().AsNoTracking().Include(d => d.Items).FirstOrDefaultAsync(d => d.Id == id, ct),
            _ => throw AppException.Validation("documentType", "Unsupported document type for GST compliance.")
        } ?? throw AppException.NotFound("Document");
        if (doc.Status is not (DocumentStatus.Posted or DocumentStatus.Completed or DocumentStatus.PartiallyProcessed))
            throw AppException.Validation("status", "Post the document before generating e-invoice / e-way bill.");
        var org = await db.Set<Organisation>().AsNoTracking().FirstAsync(o => o.Id == current.OrganisationId, ct);
        var us = new Party(org.Gstin, org.Name, org.Address, org.City, org.PinCode, GstCalculator.StateCode(org.Gstin, org.State));
        Party them;
        if (doc.GetType().GetProperty("CustomerId")?.GetValue(doc) is Guid cid)
        {
            var c = await db.Set<Customer>().AsNoTracking().FirstAsync(x => x.Id == cid, ct);
            them = new Party(c.Gstin, c.Name, c.BillingAddress ?? c.ShippingAddress, c.City, c.PinCode, GstCalculator.StateCode(c.Gstin, c.State));
        }
        else
        {
            var sid = (Guid)doc.GetType().GetProperty("SupplierId")!.GetValue(doc)!;
            var s = await db.Set<Supplier>().AsNoTracking().FirstAsync(x => x.Id == sid, ct);
            them = new Party(s.Gstin, s.Name, s.Address, s.City, s.PinCode, GstCalculator.StateCode(s.Gstin, s.State));
        }
        var ids = doc.GetLines().Select(l => l.ProductId).Distinct().ToList();
        var products = await db.Set<Product>().AsNoTracking().Include(p => p.Unit).Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => (p.Name, p.HsnCode ?? "", UqcFor(p.Unit?.Code), p.ProductType == ProductType.Service), ct);
        return type == "purchase-returns" ? new DocData(doc, type, us, them, products) : new DocData(doc, type, us, them, products);
    }

    /// <summary>Maps internal unit codes to GST Unit Quantity Codes.</summary>
    public static string UqcFor(string? unit) => (unit ?? "").ToUpperInvariant() switch
    {
        "PCS" => "PCS", "KG" => "KGS", "GM" => "GMS", "LTR" => "LTR", "ML" => "MLT", "BOX" => "BOX", "PACK" => "PAC", "DOZEN" => "DOZ",
        "METER" => "MTR", "FEET" => "OTH", "SQFT" => "SQF", "CARTON" => "CTN", "NOS" => "NOS", _ => "OTH"
    };

    private static string D(DateTime d) => d.ToString("dd/MM/yyyy", Inv);
    private static decimal R(decimal v) => Math.Round(v, 2);

    // ---------------- E-invoice ----------------
    public async Task<(JsonObject payload, List<string> errors)> BuildEInvoiceAsync(string type, Guid id, CancellationToken ct)
    {
        if (!EInvoiceTypes.Contains(type)) throw AppException.Validation("documentType", "E-invoice applies to sales invoices and credit notes.");
        var d = await LoadAsync(type, id, ct);
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(d.Seller.Gstin) || d.Seller.Gstin.Length != 15) errors.Add("Organisation GSTIN is missing or invalid (Settings).");
        if (string.IsNullOrWhiteSpace(d.Buyer.Gstin) || d.Buyer.Gstin.Length != 15) errors.Add("Customer GSTIN is required for B2B e-invoices.");
        if (!(d.Seller.Pin?.Length == 6)) errors.Add("Organisation PIN code (6 digits) is required.");
        if (!(d.Buyer.Pin?.Length == 6)) errors.Add("Customer PIN code (6 digits) is required.");
        if (string.IsNullOrWhiteSpace(d.Seller.Address)) errors.Add("Organisation address is required.");
        if (string.IsNullOrWhiteSpace(d.Buyer.Address)) errors.Add("Customer billing address is required.");
        var items = new JsonArray();
        var n = 0;
        foreach (var l in d.Doc.GetLines().OrderBy(l => l.LineNo))
        {
            var p = d.Products[l.ProductId];
            var hsn = string.IsNullOrWhiteSpace(l.HsnCode) ? p.hsn : l.HsnCode;
            if (string.IsNullOrWhiteSpace(hsn) || hsn.Length < 4) errors.Add($"Line {l.LineNo}: HSN/SAC code (min 4 digits) is required for {p.name}.");
            items.Add(new JsonObject
            {
                ["SlNo"] = (++n).ToString(), ["PrdDesc"] = p.name, ["IsServc"] = p.service ? "Y" : "N", ["HsnCd"] = hsn, ["Qty"] = R(l.Quantity), ["Unit"] = p.unit,
                ["UnitPrice"] = R(l.Rate), ["TotAmt"] = R(l.Quantity * l.Rate), ["Discount"] = R(l.DiscountAmount), ["AssAmt"] = R(l.TaxableValue),
                ["GstRt"] = l.TaxPercent, ["IgstAmt"] = R(l.IgstAmount), ["CgstAmt"] = R(l.CgstAmount), ["SgstAmt"] = R(l.SgstAmount),
                ["CesRt"] = l.CessRate, ["CesAmt"] = R(l.CessAmount), ["TotItemVal"] = R(l.Amount)
            });
        }
        var doc = d.Doc;
        var payload = new JsonObject
        {
            ["Version"] = "1.1",
            ["TranDtls"] = new JsonObject { ["TaxSch"] = "GST", ["SupTyp"] = "B2B", ["RegRev"] = "N", ["IgstOnIntra"] = "N" },
            ["DocDtls"] = new JsonObject { ["Typ"] = type == "sales-returns" ? "CRN" : "INV", ["No"] = doc.Number.Length > 16 ? doc.Number[^16..] : doc.Number, ["Dt"] = D(doc.DocumentDate) },
            ["SellerDtls"] = PartyJson(d.Seller, null),
            ["BuyerDtls"] = PartyJson(d.Buyer, doc.PlaceOfSupplyCode ?? d.Buyer.StateCode),
            ["ItemList"] = items,
            ["ValDtls"] = new JsonObject
            {
                ["AssVal"] = R(doc.GetLines().Sum(l => l.TaxableValue)), ["CgstVal"] = R(doc.CgstTotal), ["SgstVal"] = R(doc.SgstTotal), ["IgstVal"] = R(doc.IgstTotal),
                ["CesVal"] = R(doc.CessTotal), ["Discount"] = 0, ["OthChrg"] = R(doc.OtherCharges), ["TotInvVal"] = R(doc.GrandTotal)
            }
        };
        if (doc.Number.Length > 16) errors.Add($"Document number {doc.Number} exceeds 16 characters; the last 16 characters are used.");
        return (payload, errors.Where(e => !e.StartsWith("Document number")).ToList());
    }

    private static JsonObject PartyJson(Party p, string? pos)
    {
        var o = new JsonObject { ["Gstin"] = p.Gstin ?? "URP", ["LglNm"] = p.Name, ["Addr1"] = (p.Address ?? "").Length > 100 ? p.Address![..100] : p.Address ?? "", ["Loc"] = p.City ?? "", ["Pin"] = int.TryParse(p.Pin, out var pin) ? pin : 0, ["Stcd"] = p.StateCode ?? "" };
        if (pos is not null) o["Pos"] = pos;
        return o;
    }

    public async Task<EInvoiceRecord?> EInvoiceFor(string type, Guid id, CancellationToken ct) =>
        await db.Set<EInvoiceRecord>().Where(r => r.DocumentType == type && r.DocumentId == id).OrderByDescending(r => r.CreatedAt).FirstOrDefaultAsync(ct);

    public async Task<object> GenerateIrnAsync(string type, Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("gst-compliance", PermissionAction.Add, ct);
        var existing = await EInvoiceFor(type, id, ct);
        if (existing?.Status == "Generated") throw AppException.Conflict($"IRN already generated for this document ({existing.Irn}).");
        var (payload, errors) = await BuildEInvoiceAsync(type, id, ct);
        if (errors.Count > 0) throw AppException.Validation(new Dictionary<string, string[]> { ["einvoice"] = errors.ToArray() });
        var s = await SettingsEntityAsync(ct);
        if (s.Mode != "Gsp") throw AppException.Validation("mode", "GST settings are in Manual mode. Download the JSON, upload it on the IRP and record the IRN here.");
        var number = payload["DocDtls"]!["No"]!.GetValue<string>();
        var rec = new EInvoiceRecord { DocumentType = type, DocumentId = id, DocumentNumber = number, RequestJson = payload.ToJsonString(), Source = "Gsp" };
        db.Set<EInvoiceRecord>().Add(rec);
        try
        {
            var res = await Client(s).PostAsJsonAsync($"{s.GspBaseUrl!.TrimEnd('/')}/einvoice/generate", payload, ct);
            var body = await res.Content.ReadAsStringAsync(ct);
            rec.ResponseJson = body.Length > 20000 ? body[..20000] : body;
            var node = JsonNode.Parse(body);
            var data = node?["data"] ?? node;
            var irn = data?["Irn"]?.GetValue<string>();
            if (!res.IsSuccessStatusCode || string.IsNullOrEmpty(irn))
            {
                rec.Status = "Failed";
                rec.Error = node?["message"]?.ToString() ?? node?["error"]?.ToString() ?? $"GSP responded {(int)res.StatusCode}";
            }
            else
            {
                rec.Status = "Generated"; rec.Irn = irn; rec.AckNo = data?["AckNo"]?.ToString();
                rec.AckDate = DateTime.TryParse(data?["AckDt"]?.ToString(), Inv, DateTimeStyles.AssumeLocal, out var ad) ? ad.ToUniversalTime() : DateTime.UtcNow;
                rec.SignedQrCode = data?["SignedQRCode"]?.GetValue<string>(); rec.SignedInvoice = data?["SignedInvoice"]?.GetValue<string>();
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            rec.Status = "Failed"; rec.Error = "GSP call failed: " + ex.Message;
        }
        await db.SaveChangesAsync(ct);
        if (rec.Status == "Failed") throw new AppException($"E-invoice generation failed: {rec.Error}", 422, "EINVOICE_FAILED");
        return rec;
    }

    public record ManualIrnInput(string Irn, string? AckNo, DateTime? AckDate, string? SignedQrCode);

    public async Task<object> RecordIrnAsync(string type, Guid id, ManualIrnInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("gst-compliance", PermissionAction.Add, ct);
        if (string.IsNullOrWhiteSpace(input.Irn) || input.Irn.Trim().Length != 64) throw AppException.Validation("irn", "IRN must be the 64-character hash returned by the IRP.");
        var existing = await EInvoiceFor(type, id, ct);
        if (existing?.Status == "Generated") throw AppException.Conflict("IRN already recorded for this document.");
        var (payload, _) = await BuildEInvoiceAsync(type, id, ct);
        var rec = new EInvoiceRecord
        {
            DocumentType = type, DocumentId = id, DocumentNumber = payload["DocDtls"]!["No"]!.GetValue<string>(), Status = "Generated", Irn = input.Irn.Trim(),
            AckNo = input.AckNo, AckDate = input.AckDate ?? DateTime.UtcNow, SignedQrCode = input.SignedQrCode, RequestJson = payload.ToJsonString(), Source = "Manual"
        };
        db.Set<EInvoiceRecord>().Add(rec);
        await db.SaveChangesAsync(ct);
        return rec;
    }

    public async Task<object> CancelIrnAsync(string type, Guid id, string reason, CancellationToken ct)
    {
        await permissions.DemandAsync("gst-compliance", PermissionAction.Delete, ct);
        var rec = await EInvoiceFor(type, id, ct);
        if (rec is null || rec.Status != "Generated") throw AppException.Validation("irn", "No active IRN for this document.");
        if (rec.AckDate is { } ack && DateTime.UtcNow - ack > TimeSpan.FromHours(24)) throw AppException.Validation("irn", "An IRN can only be cancelled within 24 hours of generation. Issue a credit note instead.");
        if (string.IsNullOrWhiteSpace(reason)) throw AppException.Validation("reason", "Cancellation reason is required.");
        var s = await SettingsEntityAsync(ct);
        if (rec.Source == "Gsp" && s.Mode == "Gsp")
        {
            var res = await Client(s).PostAsJsonAsync($"{s.GspBaseUrl!.TrimEnd('/')}/einvoice/cancel", new { Irn = rec.Irn, CnlRsn = "2", CnlRem = reason }, ct);
            if (!res.IsSuccessStatusCode) throw new AppException($"GSP refused cancellation ({(int)res.StatusCode}): {await res.Content.ReadAsStringAsync(ct)}", 422, "EINVOICE_FAILED");
        }
        rec.Status = "Cancelled"; rec.CancelReason = reason; rec.CancelledAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return rec;
    }

    // ---------------- E-way bill ----------------
    public record EwbInput(int DistanceKm, string? TransMode, string? TransporterId, string? TransporterName, string? TransDocNo, DateTime? TransDocDate, string? VehicleNo, string? VehicleType);

    public async Task<(JsonObject payload, List<string> errors)> BuildEwayAsync(string type, Guid id, EwbInput t, CancellationToken ct)
    {
        if (!EwayTypes.Contains(type)) throw AppException.Validation("documentType", "E-way bill applies to sales invoices, delivery challans and purchase returns.");
        var d = await LoadAsync(type, id, ct);
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(d.Seller.Gstin)) errors.Add("Organisation GSTIN is required.");
        if (!(d.Seller.Pin?.Length == 6)) errors.Add("Organisation PIN code is required.");
        if (!(d.Buyer.Pin?.Length == 6)) errors.Add("Consignee PIN code is required.");
        if (t.DistanceKm is < 1 or > 4000) errors.Add("Approximate distance must be between 1 and 4000 km.");
        var mode = t.TransMode ?? "1";
        if (mode == "1" && string.IsNullOrWhiteSpace(t.VehicleNo) && string.IsNullOrWhiteSpace(t.TransporterId)) errors.Add("Vehicle number (Part-B) or transporter ID is required for road transport.");
        if (!string.IsNullOrWhiteSpace(t.VehicleNo) && !System.Text.RegularExpressions.Regex.IsMatch(t.VehicleNo.Replace(" ", "").ToUpperInvariant(), "^[A-Z]{2}[0-9]{1,2}[A-Z]{0,3}[0-9]{4}$"))
            errors.Add("Vehicle number format is invalid (e.g. MH12AB1234).");
        if (!string.IsNullOrWhiteSpace(t.TransporterId) && t.TransporterId.Trim().Length != 15) errors.Add("Transporter ID must be 15 characters (GSTIN / TRANSIN).");
        var doc = d.Doc;
        var outward = type != "purchase-returns" || true;
        var items = new JsonArray();
        foreach (var l in doc.GetLines().OrderBy(l => l.LineNo))
        {
            var p = d.Products[l.ProductId];
            items.Add(new JsonObject
            {
                ["productName"] = p.name, ["hsnCode"] = int.TryParse(string.IsNullOrWhiteSpace(l.HsnCode) ? p.hsn : l.HsnCode, out var h) ? h : 0, ["quantity"] = R(l.Quantity), ["qtyUnit"] = p.unit,
                ["taxableAmount"] = R(l.TaxableValue == 0 ? l.Quantity * l.Rate - l.DiscountAmount : l.TaxableValue),
                ["cgstRate"] = l.CgstRate, ["sgstRate"] = l.SgstRate, ["igstRate"] = l.IgstRate, ["cessRate"] = l.CessRate
            });
        }
        var docTyp = type == "delivery-challans" ? "CHL" : "INV";
        var payload = new JsonObject
        {
            ["supplyType"] = outward ? "O" : "I", ["subSupplyType"] = type == "delivery-challans" ? "5" : type == "purchase-returns" ? "8" : "1",
            ["docType"] = docTyp, ["docNo"] = doc.Number.Length > 16 ? doc.Number[^16..] : doc.Number, ["docDate"] = D(doc.DocumentDate),
            ["fromGstin"] = d.Seller.Gstin, ["fromTrdName"] = d.Seller.Name, ["fromAddr1"] = d.Seller.Address ?? "", ["fromPlace"] = d.Seller.City ?? "",
            ["fromPincode"] = int.TryParse(d.Seller.Pin, out var fp) ? fp : 0, ["fromStateCode"] = int.TryParse(d.Seller.StateCode, out var fs) ? fs : 0, ["actFromStateCode"] = int.TryParse(d.Seller.StateCode, out var afs) ? afs : 0,
            ["toGstin"] = string.IsNullOrWhiteSpace(d.Buyer.Gstin) ? "URP" : d.Buyer.Gstin, ["toTrdName"] = d.Buyer.Name, ["toAddr1"] = d.Buyer.Address ?? "", ["toPlace"] = d.Buyer.City ?? "",
            ["toPincode"] = int.TryParse(d.Buyer.Pin, out var tp) ? tp : 0, ["toStateCode"] = int.TryParse(doc.PlaceOfSupplyCode ?? d.Buyer.StateCode, out var ts) ? ts : 0, ["actToStateCode"] = int.TryParse(d.Buyer.StateCode, out var ats) ? ats : 0,
            ["transactionType"] = 1, ["totalValue"] = R(doc.GetLines().Sum(l => l.TaxableValue)), ["cgstValue"] = R(doc.CgstTotal), ["sgstValue"] = R(doc.SgstTotal),
            ["igstValue"] = R(doc.IgstTotal), ["cessValue"] = R(doc.CessTotal), ["totInvValue"] = R(doc.GrandTotal),
            ["transporterId"] = t.TransporterId ?? "", ["transporterName"] = t.TransporterName ?? "", ["transDocNo"] = t.TransDocNo ?? "",
            ["transDocDate"] = t.TransDocDate is { } td ? D(td) : "", ["transMode"] = mode, ["transDistance"] = t.DistanceKm.ToString(Inv),
            ["vehicleNo"] = (t.VehicleNo ?? "").Replace(" ", "").ToUpperInvariant(), ["vehicleType"] = t.VehicleType ?? "R", ["itemList"] = items
        };
        return (payload, errors);
    }

    /// <summary>Validity: 1 day up to 200 km and one more day for every further 200 km (regular cargo), ending at midnight.</summary>
    public static DateTime ValidUpto(DateTime generated, int distanceKm)
    {
        var days = Math.Max(1, (int)Math.Ceiling(distanceKm / 200m));
        return generated.Date.AddDays(days).AddHours(23).AddMinutes(59).AddSeconds(59);
    }

    public async Task<EwayBill?> EwayFor(string type, Guid id, CancellationToken ct) =>
        await db.Set<EwayBill>().Where(r => r.DocumentType == type && r.DocumentId == id).OrderByDescending(r => r.CreatedAt).FirstOrDefaultAsync(ct);

    private static void Fill(EwayBill e, EwbInput t)
    {
        e.DistanceKm = t.DistanceKm; e.TransMode = t.TransMode ?? "1"; e.TransporterId = t.TransporterId; e.TransporterName = t.TransporterName;
        e.TransDocNo = t.TransDocNo; e.TransDocDate = t.TransDocDate; e.VehicleNo = t.VehicleNo?.Replace(" ", "").ToUpperInvariant(); e.VehicleType = t.VehicleType ?? "R";
    }

    public async Task<object> GenerateEwbAsync(string type, Guid id, EwbInput t, CancellationToken ct)
    {
        await permissions.DemandAsync("gst-compliance", PermissionAction.Add, ct);
        var existing = await EwayFor(type, id, ct);
        if (existing?.Status == "Generated") throw AppException.Conflict($"E-way bill {existing.EwbNo} already exists for this document.");
        var (payload, errors) = await BuildEwayAsync(type, id, t, ct);
        if (errors.Count > 0) throw AppException.Validation(new Dictionary<string, string[]> { ["ewaybill"] = errors.ToArray() });
        var s = await SettingsEntityAsync(ct);
        if (s.Mode != "Gsp") throw AppException.Validation("mode", "GST settings are in Manual mode. Download the JSON, upload it on the e-way bill portal and record the EWB number here.");
        var e = new EwayBill { DocumentType = type, DocumentId = id, DocumentNumber = payload["docNo"]!.GetValue<string>(), RequestJson = payload.ToJsonString(), TotalValue = payload["totInvValue"]!.GetValue<decimal>(), Source = "Gsp" };
        Fill(e, t);
        db.Set<EwayBill>().Add(e);
        try
        {
            var res = await Client(s).PostAsJsonAsync($"{s.GspBaseUrl!.TrimEnd('/')}/ewaybill/generate", payload, ct);
            var body = await res.Content.ReadAsStringAsync(ct);
            e.ResponseJson = body.Length > 20000 ? body[..20000] : body;
            var node = JsonNode.Parse(body); var data = node?["data"] ?? node;
            var no = data?["ewayBillNo"]?.ToString();
            if (!res.IsSuccessStatusCode || string.IsNullOrEmpty(no)) { e.Status = "Failed"; e.Error = node?["message"]?.ToString() ?? $"GSP responded {(int)res.StatusCode}"; }
            else
            {
                e.Status = "Generated"; e.EwbNo = no; e.EwbDate = DateTime.UtcNow;
                e.ValidUpto = DateTime.TryParse(data?["validUpto"]?.ToString(), Inv, DateTimeStyles.AssumeLocal, out var vu) ? vu.ToUniversalTime() : ValidUpto(DateTime.UtcNow, t.DistanceKm);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { e.Status = "Failed"; e.Error = "GSP call failed: " + ex.Message; }
        await db.SaveChangesAsync(ct);
        if (e.Status == "Failed") throw new AppException($"E-way bill generation failed: {e.Error}", 422, "EWAYBILL_FAILED");
        return e;
    }

    public record ManualEwbInput(string EwbNo, DateTime? EwbDate, EwbInput Transport);

    public async Task<object> RecordEwbAsync(string type, Guid id, ManualEwbInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("gst-compliance", PermissionAction.Add, ct);
        if (string.IsNullOrWhiteSpace(input.EwbNo) || !System.Text.RegularExpressions.Regex.IsMatch(input.EwbNo.Trim(), "^[0-9]{12}$")) throw AppException.Validation("ewbNo", "E-way bill number must be 12 digits.");
        var existing = await EwayFor(type, id, ct);
        if (existing?.Status == "Generated") throw AppException.Conflict("An active e-way bill is already recorded.");
        var (payload, _) = await BuildEwayAsync(type, id, input.Transport, ct);
        var when = input.EwbDate ?? DateTime.UtcNow;
        var e = new EwayBill
        {
            DocumentType = type, DocumentId = id, DocumentNumber = payload["docNo"]!.GetValue<string>(), Status = "Generated", EwbNo = input.EwbNo.Trim(), EwbDate = when,
            ValidUpto = ValidUpto(when, input.Transport.DistanceKm), TotalValue = payload["totInvValue"]!.GetValue<decimal>(), RequestJson = payload.ToJsonString(), Source = "Manual"
        };
        Fill(e, input.Transport);
        db.Set<EwayBill>().Add(e);
        await db.SaveChangesAsync(ct);
        return e;
    }

    public record VehicleInput(string VehicleNo, string? Reason, string? TransDocNo);

    public async Task<object> UpdateVehicleAsync(string type, Guid id, VehicleInput input, CancellationToken ct)
    {
        await permissions.DemandAsync("gst-compliance", PermissionAction.Edit, ct);
        var e = await EwayFor(type, id, ct);
        if (e is null || e.Status != "Generated") throw AppException.Validation("ewb", "No active e-way bill.");
        if (e.ValidUpto < DateTime.UtcNow) throw AppException.Validation("ewb", "E-way bill has expired.");
        var s = await SettingsEntityAsync(ct);
        if (e.Source == "Gsp" && s.Mode == "Gsp")
        {
            var res = await Client(s).PostAsJsonAsync($"{s.GspBaseUrl!.TrimEnd('/')}/ewaybill/vehicle", new { ewbNo = e.EwbNo, vehicleNo = input.VehicleNo, reasonCode = "4", reasonRem = input.Reason ?? "Transhipment", transDocNo = input.TransDocNo }, ct);
            if (!res.IsSuccessStatusCode) throw new AppException($"GSP refused Part-B update ({(int)res.StatusCode}).", 422, "EWAYBILL_FAILED");
        }
        e.VehicleNo = input.VehicleNo.Replace(" ", "").ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(input.TransDocNo)) e.TransDocNo = input.TransDocNo;
        await db.SaveChangesAsync(ct);
        return e;
    }

    public async Task<object> CancelEwbAsync(string type, Guid id, string reason, CancellationToken ct)
    {
        await permissions.DemandAsync("gst-compliance", PermissionAction.Delete, ct);
        var e = await EwayFor(type, id, ct);
        if (e is null || e.Status != "Generated") throw AppException.Validation("ewb", "No active e-way bill.");
        if (e.EwbDate is { } dt && DateTime.UtcNow - dt > TimeSpan.FromHours(24)) throw AppException.Validation("ewb", "An e-way bill can only be cancelled within 24 hours of generation.");
        if (string.IsNullOrWhiteSpace(reason)) throw AppException.Validation("reason", "Cancellation reason is required.");
        var s = await SettingsEntityAsync(ct);
        if (e.Source == "Gsp" && s.Mode == "Gsp")
        {
            var res = await Client(s).PostAsJsonAsync($"{s.GspBaseUrl!.TrimEnd('/')}/ewaybill/cancel", new { ewbNo = e.EwbNo, cancelRsnCode = 2, cancelRmrk = reason }, ct);
            if (!res.IsSuccessStatusCode) throw new AppException($"GSP refused cancellation ({(int)res.StatusCode}).", 422, "EWAYBILL_FAILED");
        }
        e.Status = "Cancelled"; e.CancelReason = reason; e.CancelledAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return e;
    }

    // ---------------- dashboard ----------------
    public async Task<object> StatusAsync(string type, Guid id, CancellationToken ct)
    {
        await permissions.DemandAsync("gst-compliance", PermissionAction.View, ct);
        var s = await SettingsEntityAsync(ct);
        return new { einvoice = await EInvoiceFor(type, id, ct), ewaybill = await EwayFor(type, id, ct), mode = s.Mode, s.EwayBillThreshold,
            einvoiceApplicable = EInvoiceTypes.Contains(type), ewaybillApplicable = EwayTypes.Contains(type) };
    }

    public async Task<object> DashboardAsync(ListQuery q, CancellationToken ct)
    {
        await permissions.DemandAsync("gst-compliance", PermissionAction.View, ct);
        var s = await SettingsEntityAsync(ct);
        var from = q.DateFrom ?? DateTime.UtcNow.Date.AddDays(-30);
        var invoices = await db.Set<SalesInvoice>().AsNoTracking().Include(i => i.Customer)
            .Where(i => i.DocumentDate >= from && (i.Status == DocumentStatus.Posted || i.Status == DocumentStatus.Completed || i.Status == DocumentStatus.PartiallyProcessed))
            .OrderByDescending(i => i.DocumentDate).Take(500)
            .Select(i => new { i.Id, i.Number, i.DocumentDate, Customer = i.Customer!.Name, CustomerGstin = i.Customer.Gstin, i.GrandTotal, i.IsInterState, i.CgstTotal, i.SgstTotal, i.IgstTotal }).ToListAsync(ct);
        var ids = invoices.Select(i => i.Id).ToList();
        var einv = await db.Set<EInvoiceRecord>().AsNoTracking().Where(r => ids.Contains(r.DocumentId)).ToListAsync(ct);
        var ewb = await db.Set<EwayBill>().AsNoTracking().Where(r => ids.Contains(r.DocumentId)).ToListAsync(ct);
        var rows = invoices.Select(i =>
        {
            var e = einv.Where(x => x.DocumentId == i.Id).OrderByDescending(x => x.CreatedAt).FirstOrDefault();
            var w = ewb.Where(x => x.DocumentId == i.Id).OrderByDescending(x => x.CreatedAt).FirstOrDefault();
            return new
            {
                i.Id, i.Number, i.DocumentDate, i.Customer, i.CustomerGstin, i.GrandTotal, i.IsInterState, i.CgstTotal, i.SgstTotal, i.IgstTotal,
                EInvoiceRequired = !string.IsNullOrWhiteSpace(i.CustomerGstin), EInvoiceStatus = e?.Status ?? "Pending", Irn = e?.Irn,
                EwayRequired = i.GrandTotal >= s.EwayBillThreshold, EwayStatus = w?.Status ?? "Pending", EwbNo = w?.EwbNo, w?.ValidUpto
            };
        }).ToList();
        return new
        {
            mode = s.Mode,
            summary = new
            {
                invoices = rows.Count, einvoicePending = rows.Count(r => r.EInvoiceRequired && r.EInvoiceStatus != "Generated"),
                einvoiceGenerated = rows.Count(r => r.EInvoiceStatus == "Generated"), ewayPending = rows.Count(r => r.EwayRequired && r.EwayStatus != "Generated"),
                ewayGenerated = rows.Count(r => r.EwayStatus == "Generated")
            },
            rows
        };
    }
}
