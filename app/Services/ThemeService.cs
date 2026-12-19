namespace app.Services;

/// <summary>
/// Tema de la aplicación (día/noche) y paleta de colores derivada de él.
/// </summary>
public sealed class ThemeService
{
    public bool IsDark { get; private set; }

    public event EventHandler? ThemeChanged;

    /// <summary>
    /// Aplica el tema y, opcionalmente, lo guarda en la base de datos local.
    /// </summary>
    public void Apply(Application app, AppTheme theme, bool persist = true)
    {
        IsDark = theme == AppTheme.Dark;
        app.UserAppTheme = theme;

        if (persist)
            AppServices.Database.SetSetting(Models.SettingsKeys.Theme, IsDark ? "dark" : "light");

        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    // Paleta plana usada por los controles y por el dibujo de la regla.
    public Color Accent => IsDark ? Color.FromArgb("#AC99EA") : Color.FromArgb("#512BD4");
    public Color Surface => IsDark ? Color.FromArgb("#262626") : Color.FromArgb("#F7F7F7");
    public Color Border => IsDark ? Color.FromArgb("#383838") : Color.FromArgb("#E2E2E2");
    public Color TextPrimary => IsDark ? Colors.White : Color.FromArgb("#212121");
    public Color TextSecondary => IsDark ? Color.FromArgb("#B3B3B3") : Color.FromArgb("#6E6E6E");
}
