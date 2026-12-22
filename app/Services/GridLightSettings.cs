using System.Globalization;
using app.Models;

namespace app.Services;

/// <summary>
/// Preferencias de las luces personalizadas de cuadrícula (duración base de cada
/// paso, ajustada en la pantalla de luces y guardada en la base local).
/// </summary>
public static class GridLightSettings
{
    public const double MinStepMilliseconds = 50;
    public const double MaxStepMilliseconds = 600;
    public const double DefaultStepMilliseconds = 200;

    public static double LoadStepMilliseconds()
    {
        string? saved = AppServices.Database.GetSetting(SettingsKeys.CustomLightsStepMs);
        return TryParseStepMilliseconds(saved, out double value)
            ? value
            : DefaultStepMilliseconds;
    }

    public static void SaveStepMilliseconds(double stepMs)
    {
        if (double.IsNaN(stepMs) || double.IsInfinity(stepMs) || stepMs <= 0)
            stepMs = DefaultStepMilliseconds;

        AppServices.Database.SetSetting(
            SettingsKeys.CustomLightsStepMs,
            stepMs.ToString("R", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Acepta cualquier número positivo, aunque esté fuera del rango del
    /// deslizador (por ejemplo, 10 ms o 1000 ms).
    /// </summary>
    public static bool TryParseStepMilliseconds(string? raw, out double stepMs)
    {
        stepMs = 0;

        if (string.IsNullOrWhiteSpace(raw))
            return false;

        string text = raw.Trim();
        const NumberStyles styles = NumberStyles.Float;

        if (!double.TryParse(text, styles, CultureInfo.CurrentCulture, out double parsed) &&
            !double.TryParse(text.Replace(',', '.'), styles, CultureInfo.InvariantCulture, out parsed))
            return false;

        if (double.IsNaN(parsed) || double.IsInfinity(parsed) || parsed <= 0)
            return false;

        stepMs = parsed;
        return true;
    }
}
