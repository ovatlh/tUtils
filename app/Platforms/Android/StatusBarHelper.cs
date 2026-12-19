using Android.App;
using Android.Views;
using AndroidColor = Android.Graphics.Color;
using Window = Android.Views.Window;

namespace app.Platforms.Android;

/// <summary>
/// Barra de estado de Android en negro absoluto, con iconos y texto blancos
/// (en tema día y en tema noche).
/// </summary>
internal static class StatusBarHelper
{
    // WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS (API 30) y
    // View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR (API 23). Se limpian para que
    // los iconos queden en blanco sobre el fondo negro.
    const int AppearanceLightStatusBars = 0x08;
    const int FlagLightStatusBar = 0x1000;

    public static void Apply(Activity activity)
    {
        if (activity.Window is not { } window)
            return;

        // SetStatusBarColor está marcado obsoleto desde la API 35, pero sigue siendo
        // el mecanismo válido porque MAUI desactiva el modo edge-to-edge.
#pragma warning disable CS0618, CA1422
        window.SetStatusBarColor(AndroidColor.Black);
#pragma warning restore CS0618, CA1422

        UseWhiteIcons(window);
    }

    static void UseWhiteIcons(Window window)
    {
#pragma warning disable CS0618, CA1422
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            // appearance 0 = iconos claros (blancos) sobre fondo oscuro.
            window.InsetsController?.SetSystemBarsAppearance(0, AppearanceLightStatusBars);
        }
        else if (OperatingSystem.IsAndroidVersionAtLeast(23))
        {
            var decor = window.DecorView;
            int visibility = (int)decor.SystemUiVisibility;
            decor.SystemUiVisibility = (StatusBarVisibility)(visibility & ~FlagLightStatusBar);
        }
#pragma warning restore CS0618, CA1422
    }
}
