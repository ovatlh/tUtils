using app.Services;

namespace app;

/// <summary>
/// Punto de composición de los servicios de la aplicación.
/// Se inicializa una sola vez, en el constructor de <see cref="App"/>.
/// </summary>
public static class AppServices
{
    /// <summary>Instancia de la aplicación, usada para aplicar el tema.</summary>
    public static Application App { get; private set; } = null!;

    public static DatabaseService Database { get; private set; } = null!;

    public static LocalizationService Loc { get; } = new();

    public static ThemeService Theme { get; } = new();

    private static FlashlightService? _flashlight;

    /// <summary>Flash del dispositivo; se crea la primera vez que se usa.</summary>
    public static FlashlightService Flashlight => _flashlight ??= new FlashlightService();

    public static void Initialize(Application app)
    {
        App = app;
        Database = new DatabaseService();

        // Idioma guardado (o el idioma neutro de la primera ejecución).
        string language = Database.GetSetting(Models.SettingsKeys.Language) ?? LocalizationService.SpanishMexico.Code;
        Loc.SetLanguage(language);

        // Tema guardado; en la primera ejecución se sigue al tema del sistema.
        string? savedTheme = Database.GetSetting(Models.SettingsKeys.Theme);
        ThemeMode theme = savedTheme switch
        {
            "light" => ThemeMode.Light,
            "dark" => ThemeMode.Dark,
            "oled" => ThemeMode.Oled,
            _ => app.RequestedTheme == AppTheme.Light ? ThemeMode.Light : ThemeMode.Dark
        };

        Theme.Apply(app, theme, persist: false);
    }
}
