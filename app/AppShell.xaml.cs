using app.Views;

namespace app
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Rutas de las pantallas: la navegación con Shell muestra el botón
            // de regresar y permite volver a la pantalla principal.
            Routing.RegisterRoute(nameof(RulePage), typeof(RulePage));
            Routing.RegisterRoute(nameof(MorsePage), typeof(MorsePage));
            Routing.RegisterRoute(nameof(MorseDecoderPage), typeof(MorseDecoderPage));
            Routing.RegisterRoute(nameof(AgeCalculatorPage), typeof(AgeCalculatorPage));
            Routing.RegisterRoute(nameof(UnitConverterPage), typeof(UnitConverterPage));
            Routing.RegisterRoute(nameof(EmergencyLightsPage), typeof(EmergencyLightsPage));
            Routing.RegisterRoute(nameof(CustomLightEditorPage), typeof(CustomLightEditorPage));
            Routing.RegisterRoute(nameof(CustomLightsPage), typeof(CustomLightsPage));
            Routing.RegisterRoute(nameof(GridLightEditorPage), typeof(GridLightEditorPage));
            Routing.RegisterRoute(nameof(StrobePage), typeof(StrobePage));
            Routing.RegisterRoute(nameof(StrobeEditorPage), typeof(StrobeEditorPage));
            Routing.RegisterRoute(nameof(RandomNumberPage), typeof(RandomNumberPage));
            Routing.RegisterRoute(nameof(TeamPickerPage), typeof(TeamPickerPage));
            Routing.RegisterRoute(nameof(AspectRatioPage), typeof(AspectRatioPage));
            Routing.RegisterRoute(nameof(AreaCalculatorPage), typeof(AreaCalculatorPage));
            Routing.RegisterRoute(nameof(RuleOfThreePage), typeof(RuleOfThreePage));
            Routing.RegisterRoute(nameof(QrCodePage), typeof(QrCodePage));
            Routing.RegisterRoute(nameof(CompassPage), typeof(CompassPage));
            Routing.RegisterRoute(nameof(LevelPage), typeof(LevelPage));
            Routing.RegisterRoute(nameof(ScrollingMessagePage), typeof(ScrollingMessagePage));
            Routing.RegisterRoute(nameof(SettingsPage), typeof(SettingsPage));
        }
    }
}
