namespace app.Services;

/// <summary>Modos de tema disponibles en la aplicación.</summary>
public enum ThemeMode
{
    Light,
    Dark,
    Oled
}

/// <summary>
/// Tema de la aplicación (día/noche/OLED) y paleta de colores derivada de él.
/// </summary>
public sealed class ThemeService
{
    public ThemeMode Mode { get; private set; }

    public bool IsDark => Mode != ThemeMode.Light;

    public bool IsOled => Mode == ThemeMode.Oled;

    public event EventHandler? ThemeChanged;

    /// <summary>
    /// Aplica el tema y, opcionalmente, lo guarda en la base de datos local.
    /// </summary>
    public void Apply(Application app, ThemeMode mode, bool persist = true)
    {
        Mode = mode;
        app.UserAppTheme = IsDark ? AppTheme.Dark : AppTheme.Light;
        ApplyResources(app);

        if (persist)
        {
            string value = Mode switch
            {
                ThemeMode.Light => "light",
                ThemeMode.Dark => "dark",
                ThemeMode.Oled => "oled",
                _ => "dark"
            };
            AppServices.Database.SetSetting(Models.SettingsKeys.Theme, value);
        }

        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    // Paleta plana usada por los controles y por el dibujo de la regla.
    public Color Accent => IsDark ? Color.FromArgb("#ACACAC") : Color.FromArgb("#404040");

    public Color Surface => IsOled
        ? Colors.Black
        : IsDark ? Color.FromArgb("#262626") : Color.FromArgb("#F7F7F7");

    public Color Border => IsDark ? Color.FromArgb("#383838") : Color.FromArgb("#E2E2E2");

    public Color TextPrimary => IsDark ? Colors.White : Color.FromArgb("#212121");

    public Color TextSecondary => IsDark ? Color.FromArgb("#B3B3B3") : Color.FromArgb("#6E6E6E");

    // Fondos por modo. En OLED todos los fondos son negro puro para aprovechar
    // el apagado de píxeles de los paneles OLED/AMOLED.
    public Color PageBackground => IsOled
        ? Colors.Black
        : IsDark ? Color.FromArgb("#1F1F1F") : Colors.White;

    public Color CardBackground => IsOled
        ? Colors.Black
        : IsDark ? Color.FromArgb("#262626") : Colors.White;

    public Color SubtleBackground => IsOled
        ? Colors.Black
        : IsDark ? Color.FromArgb("#1F1F1F") : Color.FromArgb("#F7F7F7");

    public Color BarBackground => IsOled
        ? Color.FromArgb("#F2000000")
        : IsDark ? Color.FromArgb("#F21F1F1F") : Color.FromArgb("#F2FFFFFF");

    public Color PanelBackground => IsOled
        ? Color.FromArgb("#FA000000")
        : IsDark ? Color.FromArgb("#FA262626") : Color.FromArgb("#FAFFFFFF");

    public Color FooterBackground => IsOled
        ? Colors.Black
        : IsDark ? Color.FromArgb("#1F1F1F") : Colors.White;

    public Color InputBackground => IsOled
        ? Colors.Black
        : IsDark ? Color.FromArgb("#1F1F1F") : Colors.White;

    private void ApplyResources(Application app)
    {
        ResourceDictionary resources = app.Resources;
        resources["PageBackgroundColor"] = PageBackground;
        resources["ShellBackgroundColor"] = PageBackground;
        resources["CardBackgroundColor"] = CardBackground;
        resources["SubtleBackgroundColor"] = SubtleBackground;
        resources["BarBackgroundColor"] = BarBackground;
        resources["PanelBackgroundColor"] = PanelBackground;
        resources["FooterBackgroundColor"] = FooterBackground;
        resources["InputBackgroundColor"] = InputBackground;
    }
}
