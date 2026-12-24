namespace app;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;
    }

    private async void OnRuleTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.RulePage));

    private async void OnCompassTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.CompassPage));

    private async void OnLevelTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.LevelPage));

    private async void OnConverterTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.UnitConverterPage));

    private async void OnMorseTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.MorsePage));

    private async void OnMorseDecoderTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.MorseDecoderPage));

    private async void OnAgeCalculatorTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.AgeCalculatorPage));

    private async void OnEmergencyLightsTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.EmergencyLightsPage));

    private async void OnStrobeTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.StrobePage));

    private async void OnCustomLightsTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.CustomLightsPage));

    private async void OnRandomNumberTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.RandomNumberPage));

    private async void OnTeamPickerTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.TeamPickerPage));

    private async void OnAspectRatioTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.AspectRatioPage));

    private async void OnAreaCalculatorTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.AreaCalculatorPage));

    private async void OnRuleOfThreeTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.RuleOfThreePage));

    private async void OnQrCodeTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.QrCodePage));

    private async void OnScrollingMessageTapped(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.ScrollingMessagePage));

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(Views.SettingsPage));
}
