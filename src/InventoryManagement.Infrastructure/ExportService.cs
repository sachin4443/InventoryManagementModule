using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventoryManagement.Infrastructure;

public class ExportService(IAppDbContext db, IFileStorage storage, ITenantContext tenant) : IExportService
{
    static ExportService() => QuestPDF.Settings.License = LicenseType.Community;

    private static string Format(object? v, string type) => v switch
    {
        null => "",
        DateTime d => d.ToString(d.TimeOfDay == TimeSpan.Zero ? "dd-MM-yyyy" : "dd-MM-yyyy HH:mm", CultureInfo.InvariantCulture),
        decimal m when type == "currency" => m.ToString("N2", CultureInfo.GetCultureInfo("en-IN")),
        decimal m => m.ToString("0.###", CultureInfo.InvariantCulture),
        double d => d.ToString("0.###", CultureInfo.InvariantCulture),
        bool b => b ? "Yes" : "No",
        _ => v.ToString() ?? ""
    };

    public byte[] ToCsv(ReportData data)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", data.Columns.Select(c => Escape(c.Label))));
        foreach (var row in data.Rows)
            sb.AppendLine(string.Join(",", data.Columns.Select(c => Escape(row.GetValueOrDefault(c.Key) is DateTime d ? d.ToString("yyyy-MM-dd HH:mm") : row.GetValueOrDefault(c.Key) is decimal m ? m.ToString(CultureInfo.InvariantCulture) : Format(row.GetValueOrDefault(c.Key), "")))));
        if (data.Totals.Count > 0)
            sb.AppendLine(string.Join(",", data.Columns.Select((c, i) => i == 0 ? "TOTAL" : data.Totals.TryGetValue(c.Key, out var t) ? Convert.ToString(t, CultureInfo.InvariantCulture) : "")));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static string Escape(string s)
    {
        // Neutralise spreadsheet formula injection and quote special characters.
        if (s.Length > 0 && "=+-@".Contains(s[0]) && !decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out _)) s = "'" + s;
        return s.Contains(',') || s.Contains('"') || s.Contains('\n') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }

    public byte[] ToXlsx(ReportData data)
    {
        using var wb = new XLWorkbook();
        var name = new string(data.Title.Where(ch => !"[]*?/\\:".Contains(ch)).ToArray());
        var ws = wb.Worksheets.Add(name.Length > 31 ? name[..31] : string.IsNullOrEmpty(name) ? "Report" : name);
        ws.Cell(1, 1).Value = data.Title;
        ws.Cell(1, 1).Style.Font.Bold = true; ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = "Generated " + data.GeneratedAt.ToString("dd-MM-yyyy HH:mm") + " UTC" + (data.AppliedFilters.Count > 0 ? " | " + string.Join(", ", data.AppliedFilters.Select(f => $"{f.Key}: {f.Value}")) : "");
        var r = 4;
        for (var i = 0; i < data.Columns.Count; i++)
        {
            var cell = ws.Cell(r, i + 1);
            cell.Value = data.Columns[i].Label;
            cell.Style.Font.Bold = true; cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
        }
        foreach (var row in data.Rows)
        {
            r++;
            for (var i = 0; i < data.Columns.Count; i++)
            {
                var v = row.GetValueOrDefault(data.Columns[i].Key);
                var cell = ws.Cell(r, i + 1);
                switch (v)
                {
                    case null: break;
                    case decimal m: cell.Value = m; cell.Style.NumberFormat.Format = data.Columns[i].Type == "currency" ? "#,##0.00" : "0.###"; break;
                    case int n: cell.Value = n; break;
                    case long l: cell.Value = l; break;
                    case double d: cell.Value = d; break;
                    case DateTime dt: cell.Value = dt; cell.Style.DateFormat.Format = "dd-mm-yyyy"; break;
                    case bool b: cell.Value = b ? "Yes" : "No"; break;
                    default: cell.Value = v.ToString(); break;
                }
            }
        }
        if (data.Totals.Count > 0)
        {
            r++;
            ws.Cell(r, 1).Value = "TOTAL";
            for (var i = 0; i < data.Columns.Count; i++)
                if (data.Totals.TryGetValue(data.Columns[i].Key, out var t) && t is not null) ws.Cell(r, i + 1).Value = Convert.ToDecimal(t, CultureInfo.InvariantCulture);
            ws.Row(r).Style.Font.Bold = true;
        }
        ws.Columns().AdjustToContents(4, r, 10, 60);
        ws.SheetView.FreezeRows(4);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private byte[]? LoadLogo(string? logoUrl)
    {
        if (string.IsNullOrWhiteSpace(logoUrl)) return null;
        var idPart = logoUrl.Split('/').LastOrDefault();
        if (!Guid.TryParse(idPart, out var id)) return null;
        using var _ = tenant.BeginPlatformScope();
        var att = db.Set<Attachment>().AsNoTracking().FirstOrDefault(a => a.Id == id);
        if (att is null) return null;
        var path = storage.GetAbsolutePath(att.StoragePath);
        if (!File.Exists(path) || att.ContentType.Contains("svg")) return null;
        return File.ReadAllBytes(path);
    }

    private void Header(IContainer c, ExportBranding b, string title, string? subtitle)
    {
        var logo = LoadLogo(b.LogoPath);
        c.PaddingBottom(8).BorderBottom(2).BorderColor(b.PrimaryColor).PaddingBottom(6).Row(row =>
        {
            if (logo is not null) row.ConstantItem(60).Height(40).Image(logo).FitArea();
            row.RelativeItem().PaddingLeft(logo is null ? 0 : 8).Column(col =>
            {
                col.Item().Text(b.OrganisationName).FontSize(14).Bold().FontColor(b.PrimaryColor);
                if (!string.IsNullOrWhiteSpace(b.Address)) col.Item().Text(b.Address).FontSize(8).FontColor(Colors.Grey.Darken1);
                if (!string.IsNullOrWhiteSpace(b.Gstin)) col.Item().Text("GSTIN: " + b.Gstin).FontSize(8).FontColor(Colors.Grey.Darken1);
            });
            row.RelativeItem().AlignRight().Column(col =>
            {
                col.Item().AlignRight().Text(title).FontSize(13).Bold();
                if (!string.IsNullOrWhiteSpace(subtitle)) col.Item().AlignRight().Text(subtitle).FontSize(8).FontColor(Colors.Grey.Darken1);
            });
        });
    }

    private static void Footer(IContainer c) => c.AlignCenter().Text(t =>
    {
        t.DefaultTextStyle(x => x.FontSize(8).FontColor(Colors.Grey.Darken1));
        t.Span("Inventory Management – One Solution  |  Page ");
        t.CurrentPageNumber();
        t.Span(" of ");
        t.TotalPages();
    });

    public byte[] ToPdf(ReportData data, ExportBranding branding)
    {
        var landscape = data.Columns.Count > 6;
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
            page.Margin(24);
            page.DefaultTextStyle(x => x.FontSize(8));
            page.Header().Element(c => Header(c, branding, data.Title, $"Generated {data.GeneratedAt:dd-MM-yyyy HH:mm} UTC"));
            page.Content().Column(col =>
            {
                if (data.AppliedFilters.Count > 0)
                    col.Item().PaddingBottom(6).Text("Filters: " + string.Join("  •  ", data.AppliedFilters.Select(f => $"{f.Key}: {f.Value}"))).FontSize(8).Italic();
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(cd => { foreach (var _ in data.Columns) cd.RelativeColumn(); });
                    table.Header(h =>
                    {
                        foreach (var c in data.Columns)
                            h.Cell().Background(branding.PrimaryColor).Padding(3).Text(c.Label).FontColor(Colors.White).Bold();
                    });
                    var i = 0;
                    foreach (var row in data.Rows)
                    {
                        var bg = i++ % 2 == 0 ? Colors.White : Colors.Grey.Lighten4;
                        foreach (var c in data.Columns)
                        {
                            var cell = table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(3);
                            var text = Format(row.GetValueOrDefault(c.Key), c.Type);
                            if (c.Type is "number" or "currency") cell.AlignRight().Text(text); else cell.Text(text);
                        }
                    }
                    if (data.Totals.Count > 0)
                        for (var k = 0; k < data.Columns.Count; k++)
                        {
                            var c = data.Columns[k];
                            var cell = table.Cell().Background(Colors.Grey.Lighten3).Padding(3);
                            if (k == 0) cell.Text("TOTAL").Bold();
                            else if (data.Totals.TryGetValue(c.Key, out var t)) cell.AlignRight().Text(Format(t is null ? null : Convert.ToDecimal(t, CultureInfo.InvariantCulture), c.Type)).Bold();
                            else cell.Text("");
                        }
                });
                if (data.Rows.Count == 0) col.Item().PaddingTop(20).AlignCenter().Text("No records for the selected filters.").Italic();
                col.Item().PaddingTop(6).Text($"{data.Rows.Count} record(s)").FontSize(8).FontColor(Colors.Grey.Darken1);
            });
            page.Footer().Element(Footer);
        })).GeneratePdf();
    }

    public byte[] DocumentPdf(DocumentBase document, string title, ExportBranding branding, string? partyName, string? partyDetails, IReadOnlyDictionary<Guid, string> productNames, string? complianceNote = null, string? qrPayload = null)
    {
        byte[]? qr = null;
        if (!string.IsNullOrWhiteSpace(qrPayload))
        {
            using var gen = new QRCoder.QRCodeGenerator();
            using var data = gen.CreateQrCode(qrPayload, QRCoder.QRCodeGenerator.ECCLevel.M);
            qr = new QRCoder.PngByteQRCode(data).GetGraphic(6);
        }
        var lines = document.GetLines().OrderBy(l => l.LineNo).ToList();
        var inr = CultureInfo.GetCultureInfo("en-IN");
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(28);
            page.DefaultTextStyle(x => x.FontSize(9));
            page.Header().Element(c => Header(c, branding, title.ToUpperInvariant(), document.Number));
            page.Content().Column(col =>
            {
                if (complianceNote is not null || qr is not null)
                    col.Item().PaddingTop(6).Row(r =>
                    {
                        r.RelativeItem().Text(complianceNote ?? "").FontSize(7.5f);
                        if (qr is not null) r.ConstantItem(80).Height(80).Image(qr).FitArea();
                    });
                col.Item().PaddingVertical(8).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        if (partyName is not null) { c.Item().Text(partyName).Bold(); }
                        if (!string.IsNullOrWhiteSpace(partyDetails)) c.Item().Text(partyDetails).FontSize(8);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().AlignRight().Text($"Number: {document.Number}");
                        c.Item().AlignRight().Text($"Date: {document.DocumentDate:dd-MM-yyyy}");
                        c.Item().AlignRight().Text($"Status: {document.Status}");
                        if (!string.IsNullOrWhiteSpace(document.Reference)) c.Item().AlignRight().Text($"Reference: {document.Reference}");
                        if (!string.IsNullOrWhiteSpace(document.SourceDocumentNumber)) c.Item().AlignRight().Text($"Against: {document.SourceDocumentNumber}");
                    });
                });
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cd => { cd.ConstantColumn(24); cd.RelativeColumn(4); cd.RelativeColumn(1.2f); cd.RelativeColumn(1.4f); cd.RelativeColumn(1); cd.RelativeColumn(1.4f); cd.RelativeColumn(1.6f); });
                    t.Header(h =>
                    {
                        foreach (var label in new[] { "#", "Item", "Qty", "Rate", "GST %", "Tax", "Amount" })
                            h.Cell().Background(branding.PrimaryColor).Padding(4).Text(label).FontColor(Colors.White).Bold();
                    });
                    foreach (var l in lines)
                    {
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(l.LineNo.ToString());
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Column(c =>
                        {
                            c.Item().Text(productNames.GetValueOrDefault(l.ProductId) ?? l.Description ?? "");
                            var extra = string.Join("  ", new[] { l.BatchNo is null ? null : "Batch: " + l.BatchNo, l.ExpiryDate is null ? null : "Exp: " + l.ExpiryDate.Value.ToString("MM/yy"), l.SerialNumbers is null ? null : "S/N: " + l.SerialNumbers }.Where(x => x != null));
                            if (extra.Length > 0) c.Item().Text(extra).FontSize(7).FontColor(Colors.Grey.Darken1);
                        });
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(l.Quantity.ToString("0.###"));
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(l.Rate.ToString("N2", inr));
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(l.TaxPercent.ToString("0.##"));
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(l.TaxAmount.ToString("N2", inr));
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(l.Amount.ToString("N2", inr));
                    }
                });
                col.Item().PaddingTop(8).AlignRight().Width(220).Table(t =>
                {
                    t.ColumnsDefinition(cd => { cd.RelativeColumn(); cd.RelativeColumn(); });
                    void Row(string k, decimal v, bool bold = false)
                    {
                        t.Cell().Padding(2).Text(k);
                        var cell = t.Cell().Padding(2).AlignRight().Text(v.ToString("N2", inr));
                        if (bold) cell.Bold();
                    }
                    Row("Sub total", document.SubTotal);
                    Row("Discount", -document.DiscountTotal);
                    if (document.IgstTotal != 0) Row("IGST", document.IgstTotal);
                    if (document.CgstTotal != 0) { Row("CGST", document.CgstTotal); Row("SGST", document.SgstTotal); }
                    if (document.CessTotal != 0) Row("Cess", document.CessTotal);
                    if (document.IgstTotal == 0 && document.CgstTotal == 0 && document.TaxTotal != 0) Row("Tax", document.TaxTotal);
                    if (document.OtherCharges != 0) Row("Other charges", document.OtherCharges);
                    Row("Grand total", document.GrandTotal, true);
                });
                if (!string.IsNullOrWhiteSpace(document.Remarks)) col.Item().PaddingTop(10).Text("Remarks: " + document.Remarks).FontSize(8);
                col.Item().PaddingTop(40).Row(r =>
                {
                    r.RelativeItem().Text("Prepared by").FontSize(8);
                    r.RelativeItem().AlignRight().Text("Authorised signatory").FontSize(8);
                });
            });
            page.Footer().Element(Footer);
        })).GeneratePdf();
    }

    public List<Dictionary<string, string?>> ReadTable(Stream stream, string fileName)
    {
        var result = new List<Dictionary<string, string?>>();
        if (fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            using var wb = new XLWorkbook(stream);
            var ws = wb.Worksheets.First();
            var used = ws.RangeUsed();
            if (used is null) return result;
            var headerRow = used.FirstRow();
            var headers = headerRow.Cells().Select(c => c.GetString().Trim()).ToList();
            foreach (var row in used.RowsUsed().Skip(1))
            {
                var d = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < headers.Count; i++) if (headers[i].Length > 0) d[headers[i].Replace(" ", "")] = row.Cell(i + 1).GetString();
                result.Add(d);
            }
            return result;
        }
        using var reader = new StreamReader(stream);
        var all = ParseCsv(reader.ReadToEnd());
        if (all.Count == 0) return result;
        var h = all[0].Select(x => x.Trim().Replace(" ", "")).ToList();
        foreach (var line in all.Skip(1).Where(l => l.Any(v => !string.IsNullOrWhiteSpace(v))))
        {
            var d = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < h.Count && i < line.Count; i++) d[h[i]] = line[i];
            result.Add(d);
        }
        return result;
    }

    private static List<List<string>> ParseCsv(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        text = text.TrimStart('﻿');
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (inQuotes)
            {
                if (ch == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (ch == '"') inQuotes = false;
                else field.Append(ch);
            }
            else if (ch == '"') inQuotes = true;
            else if (ch == ',') { row.Add(field.ToString()); field.Clear(); }
            else if (ch == '\n') { row.Add(field.ToString().TrimEnd('\r')); field.Clear(); rows.Add(row); row = new(); }
            else field.Append(ch);
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row); }
        return rows;
    }
}
