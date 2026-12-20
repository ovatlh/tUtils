using System.Globalization;
using app.Models;

namespace app.Services;

/// <summary>
/// Preferencias compartidas por las luces de emergencia (la duración base de
/// cada paso se ajusta en la pantalla de luces y se guarda en la base local).
/// </summary>
public static class EmergencyLightSettings
{
    public const int MinStepMilliseconds = 50;
    public const int MaxStepMilliseconds = 400;
    public const int DefaultStepMilliseconds = 120;

    public static int LoadStepMilliseconds()
    {
        string? saved = AppServices.Database.GetSetting(SettingsKeys.LightsStepMs);
        return int.TryParse(saved, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            ? Math.Clamp(value, MinStepMilliseconds, MaxStepMilliseconds)
            : DefaultStepMilliseconds;
    }

    public static void SaveStepMilliseconds(int stepMs) =>
        AppServices.Database.SetSetting(
            SettingsKeys.LightsStepMs,
            Math.Clamp(stepMs, MinStepMilliseconds, MaxStepMilliseconds).ToString(CultureInfo.InvariantCulture));
}
