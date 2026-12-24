using System.Globalization;

namespace app.Services;

/// <summary>
/// Utilidades comunes de la calculadora de áreas: lectura de medidas positivas
/// y formato de los resultados.
/// </summary>
public static class AreaCalculator
{
    /// <summary>
    /// Interpreta un número positivo finito. Acepta el separador decimal de la
    /// cultura actual y también el punto o la coma como separador decimal.
    /// </summary>
    public static bool TryParsePositiveNumber(string? raw, out double value)
    {
        value = 0;

        string text = (raw ?? string.Empty).Trim();
        if (text.Length == 0)
            return false;

        const NumberStyles styles = NumberStyles.Float;

        if (!double.TryParse(text, styles, CultureInfo.CurrentCulture, out double parsed) &&
            !double.TryParse(text.Replace(',', '.'), styles, CultureInfo.InvariantCulture, out parsed))
        {
            return false;
        }

        if (!double.IsFinite(parsed) || parsed <= 0)
            return false;

        value = parsed;
        return true;
    }

    /// <summary>Formatea un resultado para mostrarlo en pantalla.</summary>
    public static string FormatNumber(double value)
    {
        if (!double.IsFinite(value))
            return string.Empty;

        double absolute = Math.Abs(value);
        if (absolute >= 1e12 || absolute < 1e-6)
            return value.ToString("G6", CultureInfo.InvariantCulture);

        return value.ToString("0.######", CultureInfo.InvariantCulture);
    }
}
