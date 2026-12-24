namespace app.Services;

/// <summary>
/// Permite que la pantalla siga la rotación del sensor del dispositivo durante
/// la vista previa a pantalla completa y restaura la orientación normal al salir.
/// En Android solo se activa si el sistema tiene la rotación automática activada;
/// si está desactivada, la vista previa queda fija en la orientación actual.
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
            if (Microsoft.Maui.ApplicationModel.Platform.CurrentActivity is not { } activity)
                return;

            // Respeta la preferencia del sistema: con la rotación automática
            // desactivada la vista previa no debe girar.
            activity.RequestedOrientation = IsSystemAutoRotateEnabled(activity)
                ? Android.Content.PM.ScreenOrientation.FullSensor
                : Android.Content.PM.ScreenOrientation.Locked;
        }
        catch
        {
            // Si la plataforma no permite cambiar la orientación se ignora.
        }
#endif
    }

#if ANDROID
    private static bool IsSystemAutoRotateEnabled(Android.App.Activity activity)
    {
        try
        {
            int value = Android.Provider.Settings.System.GetInt(
                activity.ContentResolver,
                Android.Provider.Settings.System.AccelerometerRotation,
                0);

            return value == 1;
        }
        catch
        {
            // Si no se puede consultar la preferencia, se evita girar la vista previa.
            return false;
        }
    }
#endif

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
