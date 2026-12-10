namespace ArchiSpace3D.Helpers;

/// <summary>
/// Reglas puras de validación y cálculos arquitectónicos reutilizables y verificables por pruebas unitarias.
/// </summary>
public static class ValidacionArchie
{
    public static bool EsEmailValido(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        string trimmed = email.Trim();
        int at = trimmed.IndexOf('@');
        int dot = trimmed.LastIndexOf('.');
        return at > 0 && dot > at + 1 && dot < trimmed.Length - 1 && !trimmed.Contains(' ');
    }

    public static bool EsContrasenaValida(string? password) =>
        !string.IsNullOrWhiteSpace(password) && password.Trim().Length >= 6;

    public static bool EsJsonPlanoValido(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return false;
        string trimmed = raw.Trim();
        return trimmed.StartsWith("{") &&
               trimmed != "{}" &&
               (trimmed.Contains("points") || trimmed.Contains("modules") || trimmed.Contains("walls"));
    }

    public static double CalcularDistancia2D(double x1, double y1, double x2, double y2) =>
        Math.Sqrt(Math.Pow(x2 - x1, 2) + Math.Pow(y2 - y1, 2));

    public static decimal CalcularAreaRectangulo(decimal largo, decimal ancho) =>
        largo > 0 && ancho > 0 ? Math.Round(largo * ancho, 2) : 0m;

    public static string FormatearResumenActividad(
        int numMediciones,
        int numSugerencias,
        int numAprobadas,
        bool estiloArquitecto)
    {
        if (numMediciones == 0 && numSugerencias == 0)
            return estiloArquitecto ? "Sin mediciones ni sugerencias registradas" : "Sin actividad técnica aún";

        var partes = new List<string>();
        if (numMediciones > 0)
            partes.Add($"{numMediciones} {(numMediciones == 1 ? "medición" : "mediciones")}");
        if (numSugerencias > 0)
            partes.Add($"{numSugerencias} {(numSugerencias == 1 ? "sugerencia" : "sugerencias")}");
        if (numAprobadas > 0)
            partes.Add($"{numAprobadas} {(numAprobadas == 1 ? "aprobada" : "aprobadas")}");

        return string.Join(" · ", partes);
    }
}
