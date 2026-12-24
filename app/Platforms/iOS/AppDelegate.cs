using Foundation;
using UIKit;

namespace app
{
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate
    {
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        // MAUI implementa IUIApplicationDelegate (no hereda de UIApplicationDelegate),
        // por eso se exporta el selector directamente en lugar de usar override.
        [Export("application:supportedInterfaceOrientationsForWindow:")]
        public UIInterfaceOrientationMask GetSupportedInterfaceOrientations(
            UIApplication application,
            UIWindow forWindow) =>
            global::app.Services.ScreenOrientationLock.AllowedOrientations;
    }
}
