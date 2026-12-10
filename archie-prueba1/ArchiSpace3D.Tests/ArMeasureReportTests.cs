using ArchiSpace3D.Services;

namespace ArchiSpace3D.Frontend.Tests;

public class ArMeasureReportTests
{
    private static readonly ReportMeasureRow[] SampleRows = [
        new("Estructura", "Vigas IPE 200", "Cubierta principal", 4, 7.00m, 1.00m, 1.00m, "m", 28.00m, new DateTime(2026, 12, 2, 15, 14, 0)),
        new("Cerramiento", "Ventanal Embalse", "Vidrio \"termoacústico\"", 1, 5.20m, 1.00m, 2.60m, "m²", 13.52m, new DateTime(2026, 12, 2, 15, 14, 0)),
        new("Cerramiento", "Deducción puerta", "Descuento vano acceso", 1, 2.10m, 1.00m, 1.00m, "m²", -2.10m, null)
    ];

    [Fact]
    public void BuildCsvReport_IncludesBomHeadersTotalsAndRfc4180Escaping()
    {
        string csv = ArMeasureReportHelper.BuildCsvReport(
            "Pabellón Mirador Guatapé",
            "Guatapé, Antioquia",
            410000000m,
            SampleRows);

        Assert.StartsWith("\uFEFFProyecto,Pabellón Mirador Guatapé", csv);
        Assert.Contains("Ubicacion,\"Guatapé, Antioquia\"", csv);
        Assert.Contains("\"Vidrio \"\"termoacústico\"\"\"", csv);
        Assert.Contains("28.00 m · 11.42 m² · 3 ítems", csv);
        Assert.Contains("-2.10", csv);
    }

    [Fact]
    public void CsvEscape_MitigatesFormulaInjection()
    {
        Assert.Equal("'=SUM(A1:A2)", ArMeasureReportHelper.CsvEscape("=SUM(A1:A2)"));
        Assert.Equal("'+123", ArMeasureReportHelper.CsvEscape("+123"));
    }

    [Fact]
    public void BuildHtmlReport_EncodesHtmlAndGroupsStages()
    {
        string html = ArMeasureReportHelper.BuildHtmlReport(
            "Casa <script>alert(1)</script>",
            "El Retiro, Antioquia",
            "Angel Poveda",
            685000000m,
            SampleRows);

        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains("Casa &lt;script&gt;alert(1)&lt;/script&gt;", html);
        Assert.Contains("Etapa: Cerramiento", html);
        Assert.Contains("Etapa: Estructura", html);
        Assert.Contains("$685,000,000", html);
        Assert.Contains("class=\"num ded\">-2.10 m&#178;", html);
    }

    [Fact]
    public void SanitizeFileName_RemovesUnsafeCharacters()
    {
        Assert.Equal("Casa_El_Retiro", ArMeasureReportHelper.SanitizeFileName("  Casa / El:Retiro* "));
        Assert.Equal("Archie_Reporte", ArMeasureReportHelper.SanitizeFileName("///"));
    }
}
