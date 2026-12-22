using app.Models;
using app.Services;
using app.Ui;

namespace app.Views;

public partial class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;
        BuildLanguageButtons();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        RefreshSelection();
    }

    private void OnDayClicked(object? sender, EventArgs e) => ApplyTheme(ThemeMode.Light);

    private void OnNightClicked(object? sender, EventArgs e) => ApplyTheme(ThemeMode.Dark);

    private void OnOledClicked(object? sender, EventArgs e) => ApplyTheme(ThemeMode.Oled);

    private void ApplyTheme(ThemeMode theme)
    {
        AppServices.Theme.Apply(AppServices.App, theme);
        RefreshSelection();
    }

    private void OnLanguageClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: LanguageInfo language })
            return;

        if (AppServices.Loc.SetLanguage(language.Code))
            AppServices.Database.SetSetting(SettingsKeys.Language, language.Code);

        RefreshSelection();
    }

    /// <summary>
    /// Crea un botón por cada idioma de <see cref="LocalizationService.Languages"/>,
    /// de modo que agregar un idioma nuevo no requiere cambiar esta pantalla.
    /// </summary>
    private void BuildLanguageButtons()
    {
        foreach (LanguageInfo language in AppServices.Loc.Languages)
        {
            var button = new Button
            {
                Text = language.Name,
                BindingContext = language,
                FontSize = 14,
                Padding = new Thickness(14, 8),
                Margin = new Thickness(0, 0, 8, 8)
            };

            button.Clicked += OnLanguageClicked;
            LanguageFlex.Children.Add(button);
        }
    }

    private void RefreshSelection()
    {
        ChoiceButton.SetSelected(DayBtn, AppServices.Theme.Mode == ThemeMode.Light);
        ChoiceButton.SetSelected(NightBtn, AppServices.Theme.Mode == ThemeMode.Dark);
        ChoiceButton.SetSelected(OledBtn, AppServices.Theme.Mode == ThemeMode.Oled);

        string current = AppServices.Loc.CurrentLanguage.Code;

        foreach (IView child in LanguageFlex.Children)
        {
            if (child is Button button)
            {
                bool selected = button.BindingContext is LanguageInfo language &&
                                string.Equals(language.Code, current, StringComparison.OrdinalIgnoreCase);
                ChoiceButton.SetSelected(button, selected);
            }
        }
    }
}
