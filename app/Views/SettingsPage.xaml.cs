using app.Models;
using app.Services;
using app.Ui;
using CommunityToolkit.Maui.Storage;
using Microsoft.Maui.Storage;

namespace app.Views;

public partial class SettingsPage : ContentPage
{
    private bool _busy;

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

    // ------------------------------------------------ copia de seguridad de la BD

    private async void OnExportClicked(object? sender, EventArgs e)
    {
        if (_busy)
            return;

        LocalizationService loc = AppServices.Loc;
        SetBusy(true);

        try
        {
            await using var snapshot = new MemoryStream();
            AppServices.Database.WriteSnapshot(snapshot);
            snapshot.Position = 0;

            string fileName = $"tutils-backup-{DateTime.Now:yyyyMMdd-HHmmss}.db3";
            FileSaverResult result = await FileSaver.Default.SaveAsync(
                fileName,
                snapshot,
                CancellationToken.None);

            if (!result.IsSuccessful)
            {
                if (result.Exception is not null and not OperationCanceledException)
                {
                    await DisplayAlertAsync(
                        loc["Settings_ExportErrorTitle"],
                        loc["Settings_ExportError"],
                        loc["Common_Accept"]);
                }

                return;
            }

            await DisplayAlertAsync(
                loc["Settings_ExportSuccessTitle"],
                loc["Settings_ExportSuccess"],
                loc["Common_Accept"]);
        }
        catch (Exception)
        {
            await DisplayAlertAsync(
                loc["Settings_ExportErrorTitle"],
                loc["Settings_ExportError"],
                loc["Common_Accept"]);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void OnImportClicked(object? sender, EventArgs e)
    {
        if (_busy)
            return;

        LocalizationService loc = AppServices.Loc;

        FileResult? file;
        try
        {
            file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = loc["Settings_ImportPickerTitle"]
            });
        }
        catch (Exception)
        {
            await DisplayAlertAsync(
                loc["Settings_ImportErrorTitle"],
                loc["Settings_ImportError"],
                loc["Common_Accept"]);
            return;
        }

        if (file is null)
            return;

        bool confirmed = await DisplayAlertAsync(
            loc["Settings_ImportConfirmTitle"],
            loc["Settings_ImportConfirmMessage"],
            loc["Settings_ImportConfirmAccept"],
            loc["Common_Cancel"]);

        if (!confirmed)
            return;

        SetBusy(true);

        try
        {
            await using Stream source = await file.OpenReadAsync();
            AppServices.Database.ReplaceWith(source);
            ApplyImportedSettings();

            await DisplayAlertAsync(
                loc["Settings_ImportSuccessTitle"],
                loc["Settings_ImportSuccess"],
                loc["Common_Accept"]);
        }
        catch (InvalidDataException)
        {
            await DisplayAlertAsync(
                loc["Settings_ImportInvalidTitle"],
                loc["Settings_ImportInvalid"],
                loc["Common_Accept"]);
        }
        catch (Exception)
        {
            await DisplayAlertAsync(
                loc["Settings_ImportErrorTitle"],
                loc["Settings_ImportError"],
                loc["Common_Accept"]);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        ExportBtn.IsEnabled = !busy;
        ImportBtn.IsEnabled = !busy;
    }

    /// <summary>
    /// Aplica el idioma y el tema guardados en la base de datos importada para
    /// que la interfaz refleje de inmediato la copia restaurada.
    /// </summary>
    private void ApplyImportedSettings()
    {
        string language = AppServices.Database.GetSetting(SettingsKeys.Language)
                          ?? LocalizationService.SpanishMexico.Code;
        AppServices.Loc.SetLanguage(language);

        string? savedTheme = AppServices.Database.GetSetting(SettingsKeys.Theme);
        ThemeMode theme = savedTheme switch
        {
            "light" => ThemeMode.Light,
            "dark" => ThemeMode.Dark,
            "oled" => ThemeMode.Oled,
            _ => AppServices.Theme.Mode
        };

        AppServices.Theme.Apply(AppServices.App, theme, persist: false);
        RefreshSelection();
    }

    private async void OnWebsiteTapped(object? sender, TappedEventArgs e) =>
        await OpenUrlAsync("https://ovatlh.github.io/");

    private async void OnRepositoryTapped(object? sender, TappedEventArgs e) =>
        await OpenUrlAsync("https://github.com/ovatlh/tUtils");

    private async Task OpenUrlAsync(string url)
    {
        try
        {
            await Launcher.Default.OpenAsync(new Uri(url));
        }
        catch (Exception)
        {
            // Si no hay una aplicación para abrir enlaces, no se interrumpe la pantalla.
        }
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
