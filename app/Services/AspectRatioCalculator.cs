using System.Globalization;
using System.Numerics;

namespace app.Services;

/// <summary>Relación de aspecto simplificada como dos términos enteros.</summary>
public readonly record struct AspectRatio(BigInteger Width, BigInteger Height);

/// <summary>
/// Cálculos de relaciones de aspecto: reducción de un ancho y alto a su
/// relación simplificada y escalado de un lado a partir del otro manteniendo
/// una relación de aspecto dada.
/// </summary>
public static class AspectRatioCalculator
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

    /// <summary>
    /// Reduce un ancho y un alto positivos a su relación de aspecto simplificada.
    /// Por ejemplo, 1920 × 1080 se convierte en 16:9.
    /// </summary>
    public static bool TrySimplify(double width, double height, out AspectRatio ratio)
    {
        ratio = default;

        if (!IsPositiveFinite(width) || !IsPositiveFinite(height))
            return false;

        // Los valores enteros dentro del rango de long se reducen con el máximo
        // común divisor para conservar la relación exacta.
        if (IsInteger(width) && IsInteger(height) &&
            width < (double)long.MaxValue && height < (double)long.MaxValue)
        {
            long w = (long)Math.Round(width);
            long h = (long)Math.Round(height);
            long gcd = GreatestCommonDivisor(w, h);
            ratio = new AspectRatio(w / gcd, h / gcd);
            return true;
        }

        double value = width / height;
        if (!double.IsFinite(value) || value <= 0)
            return false;

        (BigInteger numerator, BigInteger denominator) = ToFraction(value);
        ratio = new AspectRatio(numerator, denominator);
        return true;
    }

    /// <summary>
    /// Calcula el alto correspondiente a un ancho dado manteniendo la relación
    /// de aspecto indicada (ancho : alto).
    /// </summary>
    public static bool TryScaleFromWidth(
        double ratioWidth,
        double ratioHeight,
        double width,
        out double height)
    {
        height = 0;

        if (!IsPositiveFinite(ratioWidth) ||
            !IsPositiveFinite(ratioHeight) ||
            !IsPositiveFinite(width))
        {
            return false;
        }

        double value = (width / ratioWidth) * ratioHeight;
        if (!IsPositiveFinite(value))
            return false;

        height = value;
        return true;
    }

    /// <summary>
    /// Calcula el ancho correspondiente a un alto dado manteniendo la relación
    /// de aspecto indicada (ancho : alto).
    /// </summary>
    public static bool TryScaleFromHeight(
        double ratioWidth,
        double ratioHeight,
        double height,
        out double width)
    {
        width = 0;

        if (!IsPositiveFinite(ratioWidth) ||
            !IsPositiveFinite(ratioHeight) ||
            !IsPositiveFinite(height))
        {
            return false;
        }

        double value = (height / ratioHeight) * ratioWidth;
        if (!IsPositiveFinite(value))
            return false;

        width = value;
        return true;
    }

    /// <summary>Formatea un número positivo para mostrarlo en un campo de texto.</summary>
    public static string FormatNumber(double value)
    {
        if (!double.IsFinite(value))
            return string.Empty;

        double absolute = Math.Abs(value);
        if (absolute >= 1e12 || absolute < 1e-6)
            return value.ToString("G6", CultureInfo.InvariantCulture);

        return value.ToString("0.######", CultureInfo.InvariantCulture);
    }

    private static bool IsPositiveFinite(double value) =>
        double.IsFinite(value) && value > 0;

    private static bool IsInteger(double value) =>
        value == Math.Truncate(value);

    private static long GreatestCommonDivisor(long a, long b)
    {
        while (b != 0)
        {
            long remainder = a % b;
            a = b;
            b = remainder;
        }

        return a;
    }

    /// <summary>
    /// Convierte un número real positivo en una fracción mediante fracciones
    /// continuas, limitando el denominador para evitar valores desmesurados.
    /// </summary>
    private static (BigInteger Numerator, BigInteger Denominator) ToFraction(double value)
    {
        const long maxDenominator = 1_000_000;

        BigInteger previousNumerator = 0;
        BigInteger currentNumerator = 1;
        BigInteger previousDenominator = 1;
        BigInteger currentDenominator = 0;

        double x = value;

        for (int i = 0; i < 64; i++)
        {
            double floor = Math.Floor(x);
            BigInteger coefficient = new(floor);

            BigInteger nextNumerator = coefficient * currentNumerator + previousNumerator;
            BigInteger nextDenominator = coefficient * currentDenominator + previousDenominator;

            if (nextDenominator > maxDenominator && i > 0)
                break;

            previousNumerator = currentNumerator;
            currentNumerator = nextNumerator;
            previousDenominator = currentDenominator;
            currentDenominator = nextDenominator;

            double fraction = x - floor;
            if (fraction <= 1e-12)
                break;

            double next = 1.0 / fraction;
            if (!double.IsFinite(next) || next > 1e18)
                break;

            x = next;
        }

        if (currentDenominator.IsZero)
            return (BigInteger.One, BigInteger.One);

        return (currentNumerator, currentDenominator);
    }
}
