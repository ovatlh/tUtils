using System.Globalization;
using app.Models;
using app.Services;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Devices;

namespace app.Views;

public partial class StrobePage : ContentPage
{
    /// <summary>Rango del deslizador de velocidad (multiplicador). El cuadro de texto acepta cualquier valor mayor que 0.</summary>
    private const double MinSpeed = 0.1d;
    private const double MaxSpeed = 10d;
    private const double DefaultSpeed = 1d;

    private sealed record StrobeChoice(
        string Key,
        string Title,
        string Description,
        IReadOnlyList<StrobeStep> Steps,
        Color Color,
        CustomStrobe? Custom);

    private double _speed = DefaultSpeed;
    private bool _useFlash;
    private bool _isRunning;
    private bool _starting;
    private bool _initializing = true;
    private bool _syncingSpeed;
    private string? _selectedKey;
    private IReadOnlyList<StrobeStep> _selectedSteps = Array.Empty<StrobeStep>();
    private Color _selectedColor = Colors.White;
    private CancellationTokenSource? _cts;

    public StrobePage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;

        LoadPreferences();
        _initializing = false;

        UpdateModeUi();
        RefreshTexts();
        BuildStrobeList();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Se reconstruye la lista para reflejar el idioma, el tema o los estrobos personalizados.
        UpdateModeUi();
        RefreshTexts();
        BuildStrobeList();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        SavePreferences();

        if (_isRunning)
            StopStrobe();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_isRunning)
        {
            StopStrobe();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private void RefreshTexts()
    {
        StartBtn.Text = AppServices.Loc[_isRunning ? "Strobe_Stop" : "Strobe_Start"];
        StartBtn.IsEnabled = _isRunning || _selectedSteps.Count > 0;

        if (!AppServices.Flashlight.IsSupported)
            FlashStatusLbl.Text = AppServices.Loc["Strobe_FlashUnavailable"];
    }

    // ----------------------------------------------------------- preferencias

    private void LoadPreferences()
    {
        _speed = ParseSavedSpeed(AppServices.Database.GetSetting(SettingsKeys.StrobeSpeed));
        SpeedSlider.Value = Math.Clamp(_speed, MinSpeed, MaxSpeed);
        SetSpeedEntryText(FormatSpeed(_speed));

        string? mode = AppServices.Database.GetSetting(SettingsKeys.StrobeMode);
        _useFlash = mode == "flash" && AppServices.Flashlight.IsSupported;
        FlashSwitch.IsToggled = _useFlash;
    }

    private void SavePreferences()
    {
        AppServices.Database.SetSetting(
            SettingsKeys.StrobeSpeed,
            _speed.ToString("R", CultureInfo.InvariantCulture));
        AppServices.Database.SetSetting(SettingsKeys.StrobeMode, _useFlash ? "flash" : "screen");
    }

    private static double ParseSavedSpeed(string? value) =>
        TryParseSpeed(value, out double speed) ? speed : DefaultSpeed;

    /// <summary>
    /// Convierte el texto escrito por el usuario en una velocidad válida
    /// (cualquier número mayor que cero, esté o no dentro del rango del deslizador).
    /// </summary>
    private static bool TryParseSpeed(string? raw, out double speed)
    {
        speed = 0;

        if (string.IsNullOrWhiteSpace(raw))
            return false;

        string text = raw.Trim();
        const NumberStyles styles = NumberStyles.Float;

        if (!double.TryParse(text, styles, CultureInfo.CurrentCulture, out double parsed) &&
            !double.TryParse(text.Replace(',', '.'), styles, CultureInfo.InvariantCulture, out parsed))
            return false;

        if (double.IsNaN(parsed) || double.IsInfinity(parsed) || parsed <= 0)
            return false;

        speed = parsed;
        return true;
    }

    private static string FormatSpeed(double speed) =>
        speed.ToString("0.###", CultureInfo.CurrentCulture);

    // -------------------------------------------------------------- velocidad

    private void OnSpeedChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_initializing || _syncingSpeed || _isRunning)
            return;

        _speed = Math.Clamp(e.NewValue, MinSpeed, MaxSpeed);
        SpeedErrorLbl.IsVisible = false;
        SetSpeedEntryText(FormatSpeed(_speed));
        SavePreferences();
    }

    private void OnSpeedEntryTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_initializing || _syncingSpeed || _isRunning)
            return;

        SpeedErrorLbl.IsVisible = false;

        // Mientras se escribe se aplica en cuanto el número es válido; el valor
        // puede quedar fuera del rango del deslizador (mayor o menor).
        if (TryParseSpeed(SpeedEntry.Text, out double value))
        {
            _speed = value;
            SyncSliderToSpeed();
            SavePreferences();
        }
    }

    private void OnSpeedEntryCompleted(object? sender, EventArgs e) => CommitSpeedEntry();

    private void OnSpeedEntryUnfocused(object? sender, FocusEventArgs e) => CommitSpeedEntry();

    private void CommitSpeedEntry()
    {
        if (_initializing || _syncingSpeed || _isRunning)
            return;

        if (TryParseSpeed(SpeedEntry.Text, out double value))
        {
            _speed = value;
            SpeedErrorLbl.IsVisible = false;
            SyncSliderToSpeed();
            SetSpeedEntryText(FormatSpeed(_speed));
            SavePreferences();
        }
        else
        {
            SpeedErrorLbl.Text = AppServices.Loc["Strobe_InvalidSpeed"];
            SpeedErrorLbl.IsVisible = true;
            SetSpeedEntryText(FormatSpeed(_speed));
        }
    }

    private void SetSpeedEntryText(string text)
    {
        bool previous = _syncingSpeed;
        _syncingSpeed = true;
        try
        {
            if (!string.Equals(SpeedEntry.Text, text, StringComparison.Ordinal))
                SpeedEntry.Text = text;
        }
        finally
        {
            _syncingSpeed = previous;
        }
    }

    private void SyncSliderToSpeed()
    {
        double sliderValue = Math.Clamp(_speed, MinSpeed, MaxSpeed);
        if (Math.Abs(SpeedSlider.Value - sliderValue) < 0.0001)
            return;

        bool previous = _syncingSpeed;
        _syncingSpeed = true;
        try
        {
            SpeedSlider.Value = sliderValue;
        }
        finally
        {
            _syncingSpeed = previous;
        }
    }

    // ------------------------------------------------------------ modo flash

    private void OnFlashToggled(object? sender, ToggledEventArgs e)
    {
        if (_initializing || _isRunning)
            return;

        _useFlash = e.Value && AppServices.Flashlight.IsSupported;

        if (_useFlash != e.Value)
        {
            _initializing = true;
            FlashSwitch.IsToggled = _useFlash;
            _initializing = false;
        }

        SavePreferences();
        UpdateModeUi();
    }

    private void UpdateModeUi()
    {
        bool supported = AppServices.Flashlight.IsSupported;

        if (!supported)
            _useFlash = false;

        if (!supported && FlashSwitch.IsToggled)
        {
            bool wasInitializing = _initializing;
            _initializing = true;
            FlashSwitch.IsToggled = false;
            _initializing = wasInitializing;
        }

        FlashSwitch.IsEnabled = supported && !_isRunning;
        FlashStatusLbl.IsVisible = !supported;
        if (!supported)
            FlashStatusLbl.Text = AppServices.Loc["Strobe_FlashUnavailable"];
    }

    // ------------------------------------------------------------------ lista

    private void BuildStrobeList()
    {
        StrobeList.Children.Clear();
        CustomStrobesList.Children.Clear();

        LocalizationService loc = AppServices.Loc;
        var items = new List<StrobeChoice>();

        foreach (StrobePattern pattern in StrobeCatalog.All)
        {
            items.Add(new StrobeChoice(
                $"builtin:{pattern.Id}",
                loc[pattern.NameKey],
                loc[pattern.DescriptionKey],
                pattern.Steps,
                Colors.White,
                null));
        }

        foreach (CustomStrobe strobe in CustomStrobeStore.GetAll())
        {
            items.Add(new StrobeChoice(
                $"custom:{strobe.Id}",
                strobe.Name,
                string.Format(CultureInfo.CurrentCulture, loc["Strobe_StepsCount"], strobe.Steps.Count),
                strobe.Steps,
                strobe.Color,
                strobe));
        }

        StrobeChoice? selected = items.FirstOrDefault(item => item.Key == _selectedKey)
            ?? items.FirstOrDefault();
        _selectedKey = selected?.Key;
        _selectedSteps = selected?.Steps ?? Array.Empty<StrobeStep>();
        _selectedColor = selected?.Color ?? Colors.White;

        Color cardBackground = AppServices.Theme.CardBackground;
        Color border = AppServices.Theme.Border;
        Color textSecondary = AppServices.Theme.TextSecondary;

        foreach (StrobeChoice item in items)
        {
            Border card = BuildStrobeCard(item, cardBackground, border, textSecondary);
            if (item.Custom is null)
                StrobeList.Children.Add(card);
            else
                CustomStrobesList.Children.Add(card);
        }

        CustomSection.IsVisible = CustomStrobesList.Children.Count > 0;
        RefreshTexts();
    }

    private Border BuildStrobeCard(
        StrobeChoice item,
        Color cardBackground,
        Color border,
        Color textSecondary)
    {
        bool isSelected = string.Equals(item.Key, _selectedKey, StringComparison.Ordinal);
        Color accent = AppServices.Theme.Accent;

        var textStack = new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center
        };
        textStack.Children.Add(new Label
        {
            Text = item.Title,
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            LineBreakMode = LineBreakMode.TailTruncation
        });
        textStack.Children.Add(new Label
        {
            Text = item.Description,
            FontSize = 12,
            TextColor = textSecondary,
            LineBreakMode = LineBreakMode.WordWrap
        });

        var content = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 12
        };
        content.Add(BuildSwatch(item.Steps, item.Color, border), 0, 0);
        content.Add(textStack, 1, 0);

        var indicator = new Label
        {
            Text = isSelected ? "●" : "○",
            FontSize = 16,
            TextColor = isSelected ? accent : textSecondary,
            VerticalOptions = LayoutOptions.Center
        };

        if (item.Custom is not null)
        {
            var editButton = new Button
            {
                Text = AppServices.Loc["Common_Edit"],
                FontSize = 12,
                Padding = new Thickness(10, 0),
                MinimumHeightRequest = 36,
                HeightRequest = 36,
                MinimumWidthRequest = 44,
                BackgroundColor = Colors.Transparent,
                TextColor = accent,
                BorderColor = border,
                BorderWidth = 1,
                CornerRadius = 8,
                VerticalOptions = LayoutOptions.Center,
                BindingContext = item.Custom
            };
            editButton.Clicked += OnEditCustomStrobeClicked;

            var right = new HorizontalStackLayout
            {
                Spacing = 8,
                VerticalOptions = LayoutOptions.Center
            };
            right.Children.Add(editButton);
            right.Children.Add(indicator);
            content.Add(right, 2, 0);
        }
        else
        {
            content.Add(indicator, 2, 0);
        }

        var card = new Border
        {
            Padding = new Thickness(14),
            BackgroundColor = cardBackground,
            Stroke = isSelected ? accent : border,
            StrokeThickness = isSelected ? 2 : 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = content,
            BindingContext = item
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += OnStrobeCardTapped;
        card.GestureRecognizers.Add(tap);

        return card;
    }

    /// <summary>Pequeña muestra de la secuencia con el color del estrobo (encendido) y oscuro (apagado).</summary>
    private static Border BuildSwatch(IReadOnlyList<StrobeStep> steps, Color onColor, Color border)
    {
        int displayCount = steps.Count == 0 ? 1 : steps.Count < 4 ? 4 : Math.Min(steps.Count, 6);

        var grid = new Grid
        {
            WidthRequest = 44,
            HeightRequest = 28
        };

        for (int i = 0; i < displayCount; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            StrobeStep step = steps.Count > 0
                ? steps[i % steps.Count]
                : new StrobeStep(false, StrobeStep.DefaultDurationMs);

            grid.Add(new BoxView
            {
                Color = step.IsOn ? onColor : Color.FromArgb("#2A2A2A")
            }, i, 0);
        }

        return new Border
        {
            Padding = 0,
            BackgroundColor = Colors.Black,
            Stroke = border,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Content = grid,
            VerticalOptions = LayoutOptions.Center
        };
    }

    private void OnStrobeCardTapped(object? sender, TappedEventArgs e)
    {
        if (_isRunning || sender is not Border { BindingContext: StrobeChoice item })
            return;

        if (string.Equals(_selectedKey, item.Key, StringComparison.Ordinal))
            return;

        _selectedKey = item.Key;
        _selectedSteps = item.Steps;
        _selectedColor = item.Color;
        BuildStrobeList();
    }

    private async void OnAddCustomClicked(object? sender, EventArgs e)
    {
        if (_isRunning)
            return;

        await Shell.Current.GoToAsync(nameof(StrobeEditorPage));
    }

    private async void OnEditCustomStrobeClicked(object? sender, EventArgs e)
    {
        if (_isRunning || sender is not Button { BindingContext: CustomStrobe strobe })
            return;

        await Shell.Current.GoToAsync($"{nameof(StrobeEditorPage)}?id={strobe.Id}");
    }

    // --------------------------------------------------------------- iniciar

    private async void OnStartClicked(object? sender, EventArgs e)
    {
        if (_isRunning)
        {
            StopStrobe();
            return;
        }

        if (_starting)
            return;

        CommitSpeedEntry();
        if (SpeedErrorLbl.IsVisible)
        {
            SpeedEntry.Focus();
            return;
        }

        _starting = true;
        try
        {
            await StartStrobeAsync();
        }
        finally
        {
            _starting = false;
        }
    }

    private async Task StartStrobeAsync()
    {
        List<StrobeStep> sequence = _selectedSteps.ToList();
        if (sequence.Count == 0)
            return;

        if (_useFlash)
        {
            bool flashOn = await AppServices.Flashlight.SetOnAsync(true);
            if (!flashOn)
            {
                _useFlash = false;
                _initializing = true;
                FlashSwitch.IsToggled = false;
                _initializing = false;
                SavePreferences();
                UpdateModeUi();
                await ShowStatusAsync(AppServices.Loc["Strobe_FlashError"]);
                return;
            }
        }

        SavePreferences();

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        CancellationToken token = _cts.Token;

        _isRunning = true;
        StatusLbl.IsVisible = false;
        SpeedErrorLbl.IsVisible = false;
        UpdateControls();

        if (!_useFlash)
        {
            Shell.SetNavBarIsVisible(this, false);
            OverlayHintLbl.IsVisible = true;
            ScreenOverlay.BackgroundColor = Colors.Black;
            ScreenOverlay.IsVisible = true;
        }

        KeepScreenOn(true);

        try
        {
            // Repite la secuencia en bucle hasta que el usuario la detenga.
            while (!token.IsCancellationRequested)
            {
                foreach (StrobeStep step in sequence)
                {
                    token.ThrowIfCancellationRequested();

                    await SetSignalAsync(step.IsOn);

                    int duration = ScaleDuration(step.DurationMs, _speed);
                    await Task.Delay(duration, token);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // El usuario detuvo el estrobo.
        }
        catch
        {
            // Cualquier fallo no debe dejar la luz encendida.
        }
        finally
        {
            await FinishStrobeAsync();
        }
    }

    private async Task SetSignalAsync(bool on)
    {
        if (_useFlash)
        {
            await AppServices.Flashlight.SetOnAsync(on);
            return;
        }

        ScreenOverlay.BackgroundColor = on ? _selectedColor : Colors.Black;
        OverlayHintLbl.IsVisible = !on;
    }

    private static int ScaleDuration(int durationMs, double speed)
    {
        if (double.IsNaN(speed) || double.IsInfinity(speed) || speed <= 0)
            return durationMs;

        double scaled = durationMs / speed;
        if (double.IsNaN(scaled) || scaled >= int.MaxValue)
            return int.MaxValue;
        if (scaled <= 1)
            return 1;

        return (int)Math.Round(scaled, MidpointRounding.AwayFromZero);
    }

    private void StopStrobe()
    {
        try
        {
            _cts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // El estrobo ya terminó.
        }
    }

    private async Task FinishStrobeAsync()
    {
        if (_useFlash)
        {
            try
            {
                await AppServices.Flashlight.SetOnAsync(false);
            }
            catch
            {
                // Se ignora: la linterna se apaga igualmente al cerrar la app.
            }
        }
        else
        {
            ScreenOverlay.BackgroundColor = Colors.Black;
            ScreenOverlay.IsVisible = false;
            OverlayHintLbl.IsVisible = true;
            Shell.SetNavBarIsVisible(this, true);
        }

        KeepScreenOn(false);

        _cts?.Dispose();
        _cts = null;
        _isRunning = false;

        UpdateModeUi();
        UpdateControls();
    }

    private void UpdateControls()
    {
        bool idle = !_isRunning;

        SpeedEntry.IsEnabled = idle;
        SpeedSlider.IsEnabled = idle;
        AddCustomBtn.IsEnabled = idle;
        FlashSwitch.IsEnabled = AppServices.Flashlight.IsSupported && idle;

        RefreshTexts();
    }

    private void OnOverlayTapped(object? sender, TappedEventArgs e)
    {
        if (_isRunning)
            StopStrobe();
    }

    private static void KeepScreenOn(bool keepOn)
    {
        try
        {
            DeviceDisplay.Current.KeepScreenOn = keepOn;
        }
        catch
        {
            // En algunas plataformas no se puede controlar el tiempo de pantalla.
        }
    }

    private async Task ShowStatusAsync(string message)
    {
        StatusLbl.Text = message;
        StatusLbl.IsVisible = true;

        await Task.Delay(2200);

        if (!_isRunning)
            StatusLbl.IsVisible = false;
    }

    // --------------------------------------------------------------- opciones

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
