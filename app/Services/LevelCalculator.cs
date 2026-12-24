using System.Globalization;

namespace app.Services;

/// <summary>Forma en que el dispositivo se apoya sobre la superficie.</summary>
public enum LevelPlacement
{
    /// <summary>La parte trasera del dispositivo descansa sobre la superficie.</summary>
    Back,

    /// <summary>El lado izquierdo del dispositivo descansa sobre la superficie.</summary>
    SideLeft
}

/// <summary>Lectura del nivel: inclinación total y, en la parte trasera, por eje.</summary>
public readonly record struct LevelMeasurement(
    double TotalDegrees,
    double AxisXDegrees,
    double AxisYDegrees);

/// <summary>
/// Cálculos del nivel: obtiene la inclinación respecto a la horizontal según la
/// cara de apoyo y aplica la calibración en grados configurada por el usuario.
/// </summary>
public static class LevelCalculator
{
    /// <summary>
    /// Calcula la lectura del nivel. En la parte trasera devuelve la
    /// inclinación total (0° a 90°) y la de cada eje; en el lado izquierdo
    /// devuelve el ángulo con signo a lo largo del lado del dispositivo
    /// (-90° a 90°), de modo que la burbuja responda en ambos sentidos.
    /// </summary>
    public static bool TryComputeReading(
        float x,
        float y,
        float z,
        LevelPlacement placement,
        out LevelMeasurement reading)
    {
        reading = default;

        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z))
            return false;

        double dx = x;
        double dy = y;
        double dz = z;

        double magnitude = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        if (!double.IsFinite(magnitude) || magnitude < 0.05)
            return false;

        if (placement == LevelPlacement.SideLeft)
        {
            // El lado izquierdo recorre el eje longitudinal del dispositivo
            // (eje Y). Su inclinación respecto a la horizontal es el ángulo
            // entre ese eje y la vertical, con signo según el extremo que sube.
            double ratio = Math.Clamp(dy / magnitude, -1d, 1d);
            double sideAngle = Math.Asin(ratio) * (180.0 / Math.PI);
            reading = new LevelMeasurement(
                Math.Clamp(sideAngle, -90d, 90d),
                0d,
                0d);
            return true;
        }

        // La parte trasera es el plano X-Y; su normal es el eje Z.
        double backPlanar = Math.Sqrt(dx * dx + dy * dy);
        double backTotal = Math.Atan2(backPlanar, Math.Abs(dz)) * (180.0 / Math.PI);
        backTotal = Math.Clamp(backTotal, 0d, 90d);

        double axisX = Math.Atan2(dx, Math.Sqrt(dy * dy + dz * dz)) * (180.0 / Math.PI);
        double axisY = Math.Atan2(dy, Math.Sqrt(dx * dx + dz * dz)) * (180.0 / Math.PI);

        reading = new LevelMeasurement(
            backTotal,
            Math.Clamp(axisX, -90d, 90d),
            Math.Clamp(axisY, -90d, 90d));
        return true;
    }

    /// <summary>
    /// Resta la calibración a la lectura cruda de la parte trasera y mantiene
    /// el resultado en el intervalo 0° a 90°.
    /// </summary>
    public static double ApplyCalibration(double rawDegrees, double calibrationDegrees) =>
        Math.Clamp(rawDegrees - calibrationDegrees, 0d, 90d);

    /// <summary>
    /// Resta la calibración a la lectura con signo del lado izquierdo,
    /// manteniendo el resultado entre -90° y 90°.
    /// </summary>
    public static double ApplySideCalibration(double rawDegrees, double calibrationDegrees) =>
        Math.Clamp(rawDegrees - calibrationDegrees, -90d, 90d);

    /// <summary>
    /// Interpreta un número finito. Acepta el separador decimal de la cultura
    /// actual y también el punto o la coma como separador decimal.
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

        value = parsed;
        return true;
    }
}
