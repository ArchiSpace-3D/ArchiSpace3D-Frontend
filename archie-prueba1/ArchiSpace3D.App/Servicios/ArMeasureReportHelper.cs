using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
#if ANDROID || IOS || MACCATALYST || WINDOWS
using ArchiSpace3D.Models;
#endif

namespace ArchiSpace3D.Services;

public sealed record ReportMeasureRow(
    string Etapa,
    string Partida,
    string Descripcion,
    int Veces,
    decimal Largo,
    decimal Ancho,
    decimal Alto,
    string Unidad,
    decimal TotalParcial,
    DateTime? Fecha);

public static class ArMeasureReportHelper
{
    private static readonly Regex SafeFileRegex = new(@"[^a-zA-Z0-9_-]+", RegexOptions.Compiled);

    public static string SanitizeFileName(string? name, string fallback = "Archie_Reporte")
    {
        if (string.IsNullOrWhiteSpace(name)) return fallback;
        string cleaned = SafeFileRegex.Replace(name.Trim(), "_").Trim('_');
        return string.IsNullOrWhiteSpace(cleaned) ? fallback : cleaned;
    }

    public static string CsvEscape(string? value)
    {
        string raw = value ?? string.Empty;
        if (raw.Length > 0 && (raw[0] == '=' || raw[0] == '+' || raw[0] == '-' || raw[0] == '@'))
            raw = "'" + raw;
        if (raw.Contains('"') || raw.Contains(',') || raw.Contains('\n') || raw.Contains('\r'))
            return $"\"{raw.Replace("\"", "\"\"")}\"";
        return raw;
    }

    public static string BuildCsvReport(
        string projectName,
        string location,
        decimal? budget,
        IEnumerable<ReportMeasureRow> items)
    {
        var list = items.ToList();
        var summary = ArMeasureHelper.CalcularResumenTotales(list.Select(x => ((string?)x.Unidad, x.TotalParcial)));
        var sb = new StringBuilder();
        sb.Append('\uFEFF'); // UTF-8 BOM para Excel en español
        sb.AppendLine($"Proyecto,{CsvEscape(projectName)}");
        sb.AppendLine($"Ubicacion,{CsvEscape(location)}");
        sb.AppendLine($"PresupuestoReferencia,{(budget.HasValue && budget > 0 ? budget.Value.ToString("0.00", CultureInfo.InvariantCulture) : "N/A")}");
        sb.AppendLine($"Resumen,{CsvEscape(summary.FormatearResumenCompacto())}");
        sb.AppendLine();
        sb.AppendLine("Etapa,Partida,Descripcion,Veces,Largo,Ancho,Alto,Unidad,TotalParcial,Fecha");

        foreach (var row in list.OrderBy(r => r.Etapa, StringComparer.OrdinalIgnoreCase).ThenBy(r => r.Partida, StringComparer.OrdinalIgnoreCase))
        {
            sb.AppendLine(string.Join(",",
                CsvEscape(string.IsNullOrWhiteSpace(row.Etapa) ? "General" : row.Etapa),
                CsvEscape(row.Partida),
                CsvEscape(row.Descripcion),
                row.Veces.ToString(CultureInfo.InvariantCulture),
                row.Largo.ToString("0.00", CultureInfo.InvariantCulture),
                row.Ancho.ToString("0.00", CultureInfo.InvariantCulture),
                row.Alto.ToString("0.00", CultureInfo.InvariantCulture),
                CsvEscape(row.Unidad),
                row.TotalParcial.ToString("0.00", CultureInfo.InvariantCulture),
                CsvEscape(row.Fecha?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "")));
        }

        return sb.ToString();
    }

    public static string BuildHtmlReport(
        string projectName,
        string location,
        string generatedBy,
        decimal? budget,
        IEnumerable<ReportMeasureRow> items)
    {
        var list = items.ToList();
        var summary = ArMeasureHelper.CalcularResumenTotales(list.Select(x => ((string?)x.Unidad, x.TotalParcial)));
        string enc(string? v) => WebUtility.HtmlEncode(v ?? string.Empty);

        var stageGroups = list
            .GroupBy(i => string.IsNullOrWhiteSpace(i.Etapa) ? "General" : i.Etapa.Trim())
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html><html lang=\"es\"><head><meta charset=\"utf-8\">");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
        sb.AppendLine($"<title>Reporte Técnico · {enc(projectName)}</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("body{font-family:-apple-system,Segoe UI,Roboto,sans-serif;margin:0;padding:24px;background:#f8fafc;color:#0f172a}");
        sb.AppendLine(".card{background:#fff;border:1px solid #e2e8f0;border-radius:14px;padding:20px;margin-bottom:16px}");
        sb.AppendLine("h1{margin:0 0 4px;font-size:22px;color:#0f172a}.sub{color:#475569;font-size:13px}");
        sb.AppendLine(".kpis{display:flex;flex-wrap:wrap;gap:10px;margin-top:14px}");
        sb.AppendLine(".kpi{background:#eff6ff;border:1px solid #bfdbfe;border-radius:10px;padding:10px 14px;min-width:110px}");
        sb.AppendLine(".kpi b{display:block;font-size:17px;color:#1d4ed8}.kpi span{font-size:11px;color:#475569}");
        sb.AppendLine("table{width:100%;border-collapse:collapse;font-size:12.5px}th,td{padding:9px 8px;border-bottom:1px solid #e2e8f0;text-align:left}");
        sb.AppendLine("th{background:#f1f5f9;font-size:11px;text-transform:uppercase;color:#475569}");
        sb.AppendLine(".num{text-align:right;font-variant-numeric:tabular-nums}.ded{color:#dc2626;font-weight:700}");
        sb.AppendLine(".stage{margin-top:14px;font-size:13px;font-weight:700;color:#1e293b}");
        sb.AppendLine("@media print{body{background:#fff;padding:0}.card{border:none;box-shadow:none}}");
        sb.AppendLine("</style></head><body>");

        sb.AppendLine("<div class=\"card\">");
        sb.AppendLine($"<div class=\"sub\">ARCHIE ESTUDIO · CÓMPUTO DE OBRA Y MEDICIONES AR</div>");
        sb.AppendLine($"<h1>{enc(projectName)}</h1>");
        sb.AppendLine($"<div class=\"sub\">{enc(location)} · Emitido por {enc(generatedBy)} · {DateTime.Now:dd/MM/yyyy HH:mm}</div>");
        sb.AppendLine("<div class=\"kpis\">");
        sb.AppendLine($"<div class=\"kpi\"><b>{summary.TotalLinealM.ToString("0.00", CultureInfo.InvariantCulture)} m</b><span>Lineal</span></div>");
        sb.AppendLine($"<div class=\"kpi\"><b>{summary.TotalAreaM2.ToString("0.00", CultureInfo.InvariantCulture)} m²</b><span>Superficie</span></div>");
        sb.AppendLine($"<div class=\"kpi\"><b>{summary.TotalVolumenM3.ToString("0.00", CultureInfo.InvariantCulture)} m³</b><span>Volumen</span></div>");
        sb.AppendLine($"<div class=\"kpi\"><b>{summary.TotalUnidades.ToString("0.##", CultureInfo.InvariantCulture)} U</b><span>Unidades</span></div>");
        if (budget.HasValue && budget.Value > 0)
            sb.AppendLine($"<div class=\"kpi\"><b>${budget.Value.ToString("N0", CultureInfo.InvariantCulture)}</b><span>Presupuesto</span></div>");
        sb.AppendLine("</div></div>");

        foreach (var group in stageGroups)
        {
            sb.AppendLine($"<div class=\"card\"><div class=\"stage\">Etapa: {enc(group.Key)}</div>");
            sb.AppendLine("<table><thead><tr><th>Partida</th><th>Descripción</th><th class=\"num\">Cant.</th><th class=\"num\">Dimensiones</th><th class=\"num\">Total</th></tr></thead><tbody>");
            foreach (var r in group)
            {
                string dims = $"{r.Largo:0.##} × {r.Ancho:0.##}" + (r.Alto != 1m && r.Alto > 0m ? $" × {r.Alto:0.##}" : "");
                string cls = r.TotalParcial < 0 ? "num ded" : "num";
                sb.AppendLine($"<tr><td>{enc(r.Partida)}</td><td>{enc(r.Descripcion)}</td><td class=\"num\">{r.Veces}</td><td class=\"num\">{enc(dims)}</td><td class=\"{cls}\">{r.TotalParcial.ToString("0.00", CultureInfo.InvariantCulture)} {enc(r.Unidad)}</td></tr>");
            }
            sb.AppendLine("</tbody></table></div>");
        }

        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

#if ANDROID || IOS || MACCATALYST || WINDOWS
    public static ReportMeasureRow FromDto(MedicionDto dto) => new(
        Etapa: dto.Etapa ?? "General",
        Partida: dto.Partida ?? dto.DetalleResumen,
        Descripcion: dto.Descripcion ?? string.Empty,
        Veces: dto.Veces ?? 1,
        Largo: dto.Largo ?? dto.Distancia,
        Ancho: dto.Ancho ?? 1m,
        Alto: dto.Alto ?? 1m,
        Unidad: string.IsNullOrWhiteSpace(dto.Unidad) ? "m" : dto.Unidad!,
        TotalParcial: dto.Totalparcial ?? dto.Distancia,
        Fecha: dto.Fechamedicion);

    public static async Task<bool> ExportAndShareAsync(
        Page hostPage,
        ProyectoDto? proyecto,
        IReadOnlyList<MedicionDto> mediciones)
    {
        if (mediciones == null || mediciones.Count == 0)
        {
            await AlertService.ShowAlertAsync("Sin datos", "Agrega al menos una medición o cómputo antes de exportar.");
            return false;
        }

        string? opcion = await hostPage.DisplayActionSheetAsync(
            "Exportar cómputos técnicos",
            "Cancelar",
            null,
            "Reporte Técnico HTML (Imprimible / PDF)",
            "Hoja CSV (Excel)");

        if (string.IsNullOrEmpty(opcion) || opcion == "Cancelar")
            return false;

        string nombre = proyecto?.Nombre ?? "Proyecto_Archie";
        string ubic = proyecto?.UbicacionTexto ?? "Colombia";
        string autor = string.IsNullOrWhiteSpace(UserSession.Nombre) ? "Estudio Archie" : UserSession.Nombre;
        var rows = mediciones.Select(FromDto).ToList();

        bool esCsv = opcion.Contains("CSV", StringComparison.OrdinalIgnoreCase);
        string safeBase = SanitizeFileName(nombre);
        string ext = esCsv ? ".csv" : ".html";
        string mime = esCsv ? "text/csv" : "text/html";
        string content = esCsv
            ? BuildCsvReport(nombre, ubic, proyecto?.Presupuesto, rows)
            : BuildHtmlReport(nombre, ubic, autor, proyecto?.Presupuesto, rows);

        string path = Path.Combine(FileSystem.CacheDirectory, $"{safeBase}_Computos{ext}");
        await File.WriteAllTextAsync(path, content, Encoding.UTF8);

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = $"Compartir cómputos · {nombre}",
            File = new ShareFile(path, mime)
        });

        return true;
    }
#endif
}
