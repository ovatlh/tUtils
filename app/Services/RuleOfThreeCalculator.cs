using System.Globalization;

namespace app.Services;

/// <summary>
/// Cálculos de la regla de tres simple: a partir de tres valores conocidos de
/// una proporción (A es a B como C es a X) obtiene el cuarto valor, X = B × C ÷ A.
/// </summary>
public static class RuleOfThreeCalculator
{
    /// <summary>
    /// Interpreta un número finito (positivo, negativo o cero). Acepta el
    /// separador decimal de la cultura actual y también el punto o la coma.
    /// </summary>
    public static bool TryParseNumber(string? raw, out double value)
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

        if (!double.IsFinite(parsed))
            return false;

        value = parsed == 0 ? 0 : parsed;
        return true;
    }

    /// <summary>
    /// Resuelve la proporción A / B = C / X, de modo que X = (B × C) / A.
    /// Devuelve false si A es 0 o si el resultado no es un número finito.
    /// </summary>
    public static bool TrySolve(double a, double b, double c, out double x)
    {
        x = 0;

        if (!double.IsFinite(a) || !double.IsFinite(b) || !double.IsFinite(c) || a == 0)
            return false;

        // Se prueba primero la fórmula directa y, si desborda, se reordena
        // la operación para conservar el resultado cuando sea posible.
        double result = (b * c) / a;

        if (!double.IsFinite(result))
            result = (b / a) * c;

        if (!double.IsFinite(result))
            result = b * (c / a);

        if (!double.IsFinite(result))
            return false;

        x = result == 0 ? 0 : result;
        return true;
    }

    /// <summary>Formatea un número para mostrarlo en el resultado.</summary>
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
