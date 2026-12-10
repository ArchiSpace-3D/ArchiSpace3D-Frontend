using System.Globalization;
#if ANDROID || IOS || MACCATALYST || WINDOWS
using ArchiSpace3D.Models;
#endif

namespace ArchiSpace3D.Services;

public sealed record ArMeasureResult(
    string Modo,
    decimal Largo,
    decimal Ancho,
    decimal Alto,
    decimal Area,
    decimal Perimetro,
    string? PuntoInicialJson,
    string? PuntoFinalJson);

public sealed record MeasurementsSummary(
    int TotalItems,
    decimal TotalLinealM,
    decimal TotalAreaM2,
    decimal TotalVolumenM3,
    decimal TotalUnidades)
{
    public string FormatearResumenCompacto()
    {
        if (TotalItems == 0) return "Sin cómputos registrados";

        var partes = new List<string>();
        if (TotalLinealM != 0) partes.Add($"{TotalLinealM.ToString("0.00", CultureInfo.InvariantCulture)} m");
        if (TotalAreaM2 != 0) partes.Add($"{TotalAreaM2.ToString("0.00", CultureInfo.InvariantCulture)} m²");
        if (TotalVolumenM3 != 0) partes.Add($"{TotalVolumenM3.ToString("0.00", CultureInfo.InvariantCulture)} m³");
        if (TotalUnidades != 0) partes.Add($"{TotalUnidades.ToString("0.##", CultureInfo.InvariantCulture)} U");
        partes.Add($"{TotalItems} {(TotalItems == 1 ? "ítem" : "ítems")}");
        return string.Join(" · ", partes);
    }
}

public static class ArMeasureHelper
{
#if ANDROID || IOS || MACCATALYST || WINDOWS
    public static async Task<bool> EnsureCameraPermissionAsync()
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.Camera>();
            return status == PermissionStatus.Granted;
        }
        catch
        {
            return false;
        }
    }

    public static UrlWebViewSource GetArViewerSource()
    {
#if ANDROID
        return new UrlWebViewSource { Url = "file:///android_asset/ar_viewer.html" };
#elif IOS || MACCATALYST
        return new UrlWebViewSource { Url = Foundation.NSBundle.MainBundle.BundlePath + "/ar_viewer.html" };
#else
        return new UrlWebViewSource { Url = "ar_viewer.html" };
#endif
    }

    public static MeasurementsSummary CalcularResumenMedidasProyecto(IEnumerable<MedicionDto> mediciones) =>
        CalcularResumenTotales(mediciones.Select(m => (m.Unidad, m.Totalparcial ?? m.Distancia)));

    public static async Task<List<ProyectoDto>> LoadProjectsForMeasureAsync(bool isArchitect)
    {
        var (ok, proyectos, _, _) = await StudioDataService.LoadProjectsFastAsync(isArchitect);
        return ok ? proyectos : new List<ProyectoDto>();
    }

    public static bool TryHandleArWebViewNavigation(
        Page hostPage,
        WebNavigatingEventArgs e,
        Func<string, Task> showToastAsync)
    {
        if (string.IsNullOrEmpty(e.Url) ||
            !e.Url.StartsWith("archispace://medida", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        e.Cancel = true;

        if (!TryParseArMeasurePayload(e.Url, out var arResult))
            return true;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (UserSession.ActiveProject == null)
            {
                await showToastAsync("Selecciona un proyecto primero.");
                return;
            }
            await hostPage.Navigation.PushModalAsync(new Views.SaveMeasurementPage(arResult));
        });
        return true;
    }

    public static async Task ShowMeasurementDetailAsync(MedicionDto med)
    {
        string dims = $"{(med.Largo ?? med.Distancia):0.00} m";
        if ((med.Ancho ?? 0m) > 0 && !string.Equals(med.Unidad, "m", StringComparison.OrdinalIgnoreCase))
            dims += $" × {med.Ancho:0.00} m";
        if ((med.Alto ?? 0m) > 0 && string.Equals(med.Unidad, "m³", StringComparison.OrdinalIgnoreCase))
            dims += $" × {med.Alto:0.00} m";
        else if ((med.Alto ?? 0m) > 0 && string.Equals(med.Partida, "Altura libre", StringComparison.OrdinalIgnoreCase))
            dims = $"Alto: {med.Alto:0.00} m";

        string cuerpo =
            $"Etapa: {(string.IsNullOrWhiteSpace(med.Etapa) ? "General" : med.Etapa)}\n" +
            $"Partida: {(string.IsNullOrWhiteSpace(med.Partida) ? "Medición" : med.Partida)}\n" +
            $"Dimensiones: {dims}\n" +
            $"Veces: {med.Veces ?? 1}\n" +
            $"Total: {(med.Totalparcial ?? med.Distancia):0.00} {med.Unidad ?? "m"}\n" +
            $"Fecha: {med.FechaFormateada}";

        await AlertService.ShowAlertAsync(med.DetalleResumen, cuerpo, "Cerrar");
    }
#endif

    public static MeasurementsSummary CalcularResumenTotales(IEnumerable<(string? Unidad, decimal TotalParcial)> registros)
    {
        int count = 0;
        decimal lin = 0m, area = 0m, vol = 0m, uni = 0m;

        foreach (var (unidadRaw, total) in registros)
        {
            count++;
            string u = (unidadRaw ?? "m").Trim().ToLowerInvariant();
            switch (u)
            {
                case "m2":
                case "m²":
                    area += total;
                    break;
                case "m3":
                case "m³":
                    vol += total;
                    break;
                case "u":
                case "und":
                    uni += total;
                    break;
                default:
                    lin += total;
                    break;
            }
        }

        return new MeasurementsSummary(count, lin, area, vol, uni);
    }

    /// <summary>
    /// Interpreta URL simple (?d=1.25 o ?valor=125cm) conservando retrocompatibilidad.
    /// </summary>
    public static bool TryParseArMeasureUrl(string? url, out decimal meters)
    {
        meters = 0m;
        if (!TryParseArMeasurePayload(url, out var payload))
            return false;

        meters = payload.Modo == "altura" && payload.Alto > 0
            ? payload.Alto
            : payload.Largo;
        return meters > 0;
    }

    /// <summary>
    /// Interpreta el protocolo completo del visor AR (distancia, área poligonal m² o altura vertical).
    /// </summary>
    public static bool TryParseArMeasurePayload(string? url, out ArMeasureResult result)
    {
        result = new ArMeasureResult("distancia", 0m, 0m, 0m, 0m, 0m, null, null);
        if (string.IsNullOrWhiteSpace(url) ||
            !url.StartsWith("archispace://medida", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            var uri = new Uri(url);
            var query = uri.Query.TrimStart('?');
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = pair.Split('=', 2);
                if (kv.Length == 2)
                    map[kv[0]] = Uri.UnescapeDataString(kv[1]);
            }

            string modo = map.TryGetValue("modo", out var rawMode) ? rawMode.Trim().ToLowerInvariant() : "distancia";
            if (modo is not ("distancia" or "area" or "altura")) modo = "distancia";

            decimal dist = 0m;
            if (map.TryGetValue("d", out var dStr)) TryParseDistanceToMeters(dStr, out dist);
            else if (map.TryGetValue("valor", out var vStr)) TryParseDistanceToMeters(vStr, out dist);

            decimal width = map.TryGetValue("w", out var wStr) && TryParseDistanceToMeters(wStr, out var parsedW) ? parsedW : 0m;
            decimal height = map.TryGetValue("h", out var hStr) && TryParseDistanceToMeters(hStr, out var parsedH) ? parsedH : 0m;

            decimal area = 0m;
            if (map.TryGetValue("area", out var aStr))
                decimal.TryParse(aStr.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out area);

            decimal perim = 0m;
            if (map.TryGetValue("p", out var pStr))
                decimal.TryParse(pStr.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out perim);

            map.TryGetValue("p1", out var p1);
            map.TryGetValue("p2", out var p2);

            if (dist <= 0 && area <= 0 && height <= 0)
                return false;

            if (dist <= 0 && height > 0) dist = height;

            result = new ArMeasureResult(modo, dist, width, height, area, perim, p1, p2);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool TryParseDistanceToMeters(string? rawDistance, out decimal meters)
    {
        meters = 0m;
        if (string.IsNullOrWhiteSpace(rawDistance)) return false;

        string clean = rawDistance.Replace(",", ".").Trim();
        if (clean.EndsWith("cm", StringComparison.OrdinalIgnoreCase))
        {
            if (decimal.TryParse(clean[..^2].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal cm) && cm > 0)
            {
                meters = cm / 100m;
                return true;
            }
            return false;
        }

        clean = clean.Replace("m", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        if (decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal m) && m > 0)
        {
            meters = m;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Área exacta en m² de un polígono plano XZ mediante la fórmula de Gauss (Shoelace).
    /// </summary>
    public static double CalcularAreaPoligono2D(IReadOnlyList<(double X, double Z)> vertices)
    {
        if (vertices == null || vertices.Count < 3) return 0;
        double sum = 0;
        for (int i = 0; i < vertices.Count; i++)
        {
            var a = vertices[i];
            var b = vertices[(i + 1) % vertices.Count];
            sum += (a.X * b.Z) - (b.X * a.Z);
        }
        return Math.Round(Math.Abs(sum) * 0.5, 4);
    }

    /// <summary>
    /// Recalibra la altura efectiva de cámara a partir de un objeto patrón conocido.
    /// </summary>
    public static double CalcularAlturaCalibrada(double alturaActual, double distanciaMedida, double distanciaReal)
    {
        if (alturaActual <= 0 || distanciaMedida <= 0.01 || distanciaReal <= 0.01)
            return Math.Clamp(alturaActual, 0.25, 3.50);

        double factor = distanciaReal / distanciaMedida;
        return Math.Round(Math.Clamp(alturaActual * factor, 0.25, 3.50), 3);
    }
}
