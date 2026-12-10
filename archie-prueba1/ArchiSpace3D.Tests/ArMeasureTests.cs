using ArchiSpace3D.Services;

namespace ArchiSpace3D.Frontend.Tests;

[Collection("LocalCache")]
public class ArMeasureTests
{
    [Theory]
    [InlineData("archispace://medida?d=3.45", 3.45)]
    [InlineData("archispace://medida?valor=125cm", 1.25)]
    [InlineData("archispace://medida?d=2,75", 2.75)]
    public void TryParseArMeasureUrl_ParsesValidUnits(string url, decimal expectedMeters)
    {
        Assert.True(ArMeasureHelper.TryParseArMeasureUrl(url, out decimal meters));
        Assert.Equal(expectedMeters, meters);
    }

    [Fact]
    public void TryParseArMeasurePayload_ParsesAreaAndHeightModesWithCoordinates()
    {
        string areaUrl =
            "archispace://medida?modo=area&d=4.50&w=3.20&area=14.40&p=15.40" +
            "&p1=%7B%22x%22%3A0%2C%22y%22%3A0%2C%22z%22%3A0%7D" +
            "&p2=%7B%22x%22%3A4.5%2C%22y%22%3A0%2C%22z%22%3A3.2%7D";

        Assert.True(ArMeasureHelper.TryParseArMeasurePayload(areaUrl, out var areaRes));
        Assert.Equal("area", areaRes.Modo);
        Assert.Equal(4.50m, areaRes.Largo);
        Assert.Equal(3.20m, areaRes.Ancho);
        Assert.Equal(14.40m, areaRes.Area);
        Assert.Equal(15.40m, areaRes.Perimetro);
        Assert.Contains("\"x\":0", areaRes.PuntoInicialJson);

        string heightUrl = "archispace://medida?modo=altura&d=2.65&h=2.65";
        Assert.True(ArMeasureHelper.TryParseArMeasurePayload(heightUrl, out var hRes));
        Assert.Equal("altura", hRes.Modo);
        Assert.Equal(2.65m, hRes.Alto);
    }

    [Fact]
    public void CalcularAreaPoligono2D_ComputesExactPolygonArea()
    {
        var rect = new (double X, double Z)[] { (0, 0), (4, 0), (4, 3), (0, 3) };
        Assert.Equal(12.0, ArMeasureHelper.CalcularAreaPoligono2D(rect), 3);

        // Polígono en L: rectángulo 4x4 (16) menos esquina 2x2 (4) = 12 m² (o 4x3 + 1x1...)
        var lShape = new (double X, double Z)[] { (0, 0), (4, 0), (4, 2), (2, 2), (2, 4), (0, 4) };
        Assert.Equal(12.0, ArMeasureHelper.CalcularAreaPoligono2D(lShape), 3);

        Assert.Equal(0.0, ArMeasureHelper.CalcularAreaPoligono2D([(0, 0), (2, 0)]));
    }

    [Fact]
    public void CalcularAlturaCalibrada_ScalesProportionallyAndClampsBounds()
    {
        // Si medía 0.80 m algo que realmente mide 1.00 m a altura 1.50 m -> altura real = 1.875 m
        double calibrated = ArMeasureHelper.CalcularAlturaCalibrada(1.50, 0.80, 1.00);
        Assert.Equal(1.875, calibrated, 3);

        Assert.Equal(3.50, ArMeasureHelper.CalcularAlturaCalibrada(1.50, 0.10, 2.00));
        Assert.Equal(0.25, ArMeasureHelper.CalcularAlturaCalibrada(1.50, 5.00, 0.20));
    }

    [Fact]
    public void CalcularResumenTotales_GroupsUnitsAndAppliesDeductions()
    {
        var summary = ArMeasureHelper.CalcularResumenTotales([
            ("m", 4.50m),
            ("m", 3.20m),
            ("m²", 16.00m),
            ("m²", -2.20m), // deducción de vano
            ("m³", 6.40m),
            ("U", 3m)
        ]);

        Assert.Equal(6, summary.TotalItems);
        Assert.Equal(7.70m, summary.TotalLinealM);
        Assert.Equal(13.80m, summary.TotalAreaM2);
        Assert.Equal(6.40m, summary.TotalVolumenM3);
        Assert.Equal(3m, summary.TotalUnidades);
        Assert.Contains("7.70 m", summary.FormatearResumenCompacto());
        Assert.Contains("13.80 m²", summary.FormatearResumenCompacto());
    }

    [Fact]
    public async Task LocalCacheService_PersistsAndReadsMeasurementsJsonPerProject()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"archie_med_cache_{Guid.NewGuid():N}");
        LocalCacheService.ConfigureStorageDirectoryForTests(tempDir);

        try
        {
            await LocalCacheService.SaveMeasurementsJsonAsync(userId: 5, projectId: 22, "[{\"distancia\":3.5}]");
            string? loaded = await LocalCacheService.LoadMeasurementsJsonAsync(5, 22);
            Assert.Equal("[{\"distancia\":3.5}]", loaded);
            Assert.Null(await LocalCacheService.LoadMeasurementsJsonAsync(5, 999));
        }
        finally
        {
            LocalCacheService.ConfigureStorageDirectoryForTests(null);
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }
}
