using Android.App;
using Android.Content.PM;
using Android.OS;
using app.Platforms.Android;

namespace app
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            StatusBarHelper.Apply(this);
        }

        protected override void OnResume()
        {
            base.OnResume();
            StatusBarHelper.Apply(this);
        }
    }
}
