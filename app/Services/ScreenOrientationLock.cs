#if IOS
using UIKit;
#endif

namespace app.Services;

/// <summary>
/// Deshabilita la rotación de la pantalla mientras una vista lo solicite (por
/// ejemplo, el mensaje deslizante, donde el usuario elige la dirección).
/// En Android fija la orientación actual y la restaura al salir; en iOS la
/// orientación permitida se consulta desde <c>AppDelegate</c>.
/// </summary>
public static class ScreenOrientationLock
{
    public static bool IsLocked { get; private set; }

#if IOS
    private static UIInterfaceOrientationMask _lockedMask = UIInterfaceOrientationMask.Portrait;

    public static UIInterfaceOrientationMask AllowedOrientations =>
        IsLocked
            ? _lockedMask
            : UIDevice.CurrentDevice.UserInterfaceIdiom == UIUserInterfaceIdiom.Pad
                ? UIInterfaceOrientationMask.All
                : UIInterfaceOrientationMask.AllButUpsideDown;
#endif

    public static void Lock()
    {
        IsLocked = true;

#if ANDROID
        try
        {
            if (Microsoft.Maui.ApplicationModel.Platform.CurrentActivity is { } activity)
                activity.RequestedOrientation = Android.Content.PM.ScreenOrientation.Locked;
        }
        catch
        {
            // Si la plataforma no permite cambiar la orientación se ignora.
        }
#elif IOS
        _lockedMask = CurrentInterfaceOrientationMask();
        RefreshSupportedOrientations();
#endif
    }

    public static void Unlock()
    {
        IsLocked = false;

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
#elif IOS
        RefreshSupportedOrientations();
#endif
    }

#if IOS
    private static UIInterfaceOrientationMask CurrentInterfaceOrientationMask()
    {
        try
        {
            foreach (UIScene scene in UIApplication.SharedApplication.ConnectedScenes)
            {
                if (scene is not UIWindowScene windowScene)
                    continue;

                foreach (UIWindow window in windowScene.Windows)
                {
                    if (!window.IsKeyWindow)
                        continue;

                    return GetInterfaceOrientation(windowScene) switch
                    {
                        UIInterfaceOrientation.LandscapeLeft => UIInterfaceOrientationMask.LandscapeLeft,
                        UIInterfaceOrientation.LandscapeRight => UIInterfaceOrientationMask.LandscapeRight,
                        UIInterfaceOrientation.PortraitUpsideDown => UIInterfaceOrientationMask.PortraitUpsideDown,
                        _ => UIInterfaceOrientationMask.Portrait
                    };
                }
            }
        }
        catch
        {
            // Si no se puede consultar la orientación actual se usa vertical.
        }

        return UIInterfaceOrientationMask.Portrait;
    }

    private static UIInterfaceOrientation GetInterfaceOrientation(UIWindowScene windowScene)
    {
        if (OperatingSystem.IsIOSVersionAtLeast(26))
            return windowScene.EffectiveGeometry.InterfaceOrientation;

#pragma warning disable CA1422 // InterfaceOrientation está obsoleto desde iOS 26.
        return windowScene.InterfaceOrientation;
#pragma warning restore CA1422
    }

    private static void RefreshSupportedOrientations()
    {
        try
        {
            if (!OperatingSystem.IsIOSVersionAtLeast(16))
                return;

            foreach (UIScene scene in UIApplication.SharedApplication.ConnectedScenes)
            {
                if (scene is not UIWindowScene windowScene)
                    continue;

                foreach (UIWindow window in windowScene.Windows)
                    window.RootViewController?.SetNeedsUpdateOfSupportedInterfaceOrientations();
            }
        }
        catch
        {
            // La actualización de la orientación es solo una preferencia del sistema.
        }
    }
#endif
}
