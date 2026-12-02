using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Common;
using Microsoft.EntityFrameworkCore;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Application.Services;

/// <summary>Indian GST helpers: state codes, place of supply and CGST / SGST / IGST / cess split.</summary>
public static class GstCalculator
{
    public static readonly Dictionary<string, string> StateCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Jammu and Kashmir"] = "01", ["Himachal Pradesh"] = "02", ["Punjab"] = "03", ["Chandigarh"] = "04", ["Uttarakhand"] = "05", ["Haryana"] = "06",
        ["Delhi"] = "07", ["Rajasthan"] = "08", ["Uttar Pradesh"] = "09", ["Bihar"] = "10", ["Sikkim"] = "11", ["Arunachal Pradesh"] = "12", ["Nagaland"] = "13",
        ["Manipur"] = "14", ["Mizoram"] = "15", ["Tripura"] = "16", ["Meghalaya"] = "17", ["Assam"] = "18", ["West Bengal"] = "19", ["Jharkhand"] = "20",
        ["Odisha"] = "21", ["Chhattisgarh"] = "22", ["Madhya Pradesh"] = "23", ["Gujarat"] = "24", ["Dadra and Nagar Haveli and Daman and Diu"] = "26",
        ["Maharashtra"] = "27", ["Karnataka"] = "29", ["Goa"] = "30", ["Lakshadweep"] = "31", ["Kerala"] = "32", ["Tamil Nadu"] = "33", ["Puducherry"] = "34",
        ["Andaman and Nicobar Islands"] = "35", ["Telangana"] = "36", ["Andhra Pradesh"] = "37", ["Ladakh"] = "38", ["Other Territory"] = "97"
    };

    /// <summary>State code from the GSTIN prefix, otherwise from the state name.</summary>
    public static string? StateCode(string? gstin, string? state)
    {
        if (!string.IsNullOrWhiteSpace(gstin) && gstin.Length >= 2 && char.IsDigit(gstin[0]) && char.IsDigit(gstin[1])) return gstin[..2];
        if (string.IsNullOrWhiteSpace(state)) return null;
        var s = state.Trim();
        if (s.Length == 2 && s.All(char.IsDigit)) return s;
        return StateCodes.TryGetValue(s.Replace("&", "and"), out var c) ? c : null;
    }

    public static string? StateName(string? code) => StateCodes.FirstOrDefault(kv => kv.Value == code).Key;

    /// <summary>Splits each line's GST into CGST+SGST (intra-state) or IGST (inter-state) and sums the totals.</summary>
    public static void Apply(DocumentBase doc)
    {
        foreach (var l in doc.GetLines())
        {
            var tax = l.TaxAmount;
            if (doc.IsInterState)
            {
                l.IgstRate = l.TaxPercent; l.IgstAmount = tax;
                l.CgstRate = l.SgstRate = 0; l.CgstAmount = l.SgstAmount = 0;
            }
            else
            {
                l.IgstRate = 0; l.IgstAmount = 0;
                l.CgstRate = l.SgstRate = l.TaxPercent / 2;
                l.CgstAmount = Math.Round(tax / 2, 2);
                l.SgstAmount = tax - l.CgstAmount;
            }
        }
        var lines = doc.GetLines().ToList();
        doc.CgstTotal = lines.Sum(l => l.CgstAmount);
        doc.SgstTotal = lines.Sum(l => l.SgstAmount);
        doc.IgstTotal = lines.Sum(l => l.IgstAmount);
        doc.CessTotal = lines.Sum(l => l.CessAmount);
    }
}

/// <summary>Prevents cancelling a document whose e-invoice (IRN) or e-way bill is still active on the government portal.</summary>
public class GstComplianceGuard(IAppDbContext db) : IDocumentPostingHook
{
    public Task AfterPostAsync(string documentType, DocumentBase doc, CancellationToken ct) => Task.CompletedTask;

    public async Task AfterCancelAsync(string documentType, DocumentBase doc, CancellationToken ct)
    {
        if (await db.Set<EInvoiceRecord>().AnyAsync(r => r.DocumentId == doc.Id && r.Status == "Generated", ct))
            throw AppException.Validation("irn", "Cancel the e-invoice (IRN) first – it is active on the IRP.");
        if (await db.Set<EwayBill>().AnyAsync(r => r.DocumentId == doc.Id && r.Status == "Generated", ct))
            throw AppException.Validation("ewayBill", "Cancel the e-way bill first – it is active on the portal.");
    }
}
