namespace app.Services;

/// <summary>
/// Permite que la pantalla siga la rotación del sensor del dispositivo durante
/// la vista previa a pantalla completa y restaura la orientación normal al salir.
/// En iOS/Windows la rotación ya la controla el sistema con las orientaciones
/// declaradas por la aplicación.
/// </summary>
public static class SensorOrientation
{
    public static void Enable()
    {
#if ANDROID
        try
        {
            if (Microsoft.Maui.ApplicationModel.Platform.CurrentActivity is { } activity)
                activity.RequestedOrientation = Android.Content.PM.ScreenOrientation.FullSensor;
        }
        catch
        {
            // Si la plataforma no permite cambiar la orientación se ignora.
        }
#endif
    }

    public static void Disable()
    {
#if ANDROID
        try
        {
            if (Microsoft.Maui.ApplicationModel.Platform.CurrentActivity is { } activity)
                activity.RequestedOrientation = Android.Content.PM.ScreenOrientation.Unspecified;
        }
        catch
        {
            // Si la plataforma no permite cambiar la orientación se ignora.
        }
#endif
    }
}
