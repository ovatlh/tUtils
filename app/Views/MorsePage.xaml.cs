using System.Globalization;
using app.Controls;
using app.Models;
using app.Services;
using Microsoft.Maui.Devices;

namespace app.Views;

public partial class MorsePage : ContentPage
{
    /// <summary>Límites de la duración de un punto, en milisegundos.</summary>
    private const int MinDotMilliseconds = 60;
    private const int MaxDotMilliseconds = 400;
    private const int DefaultDotMilliseconds = 180;
    private const int DotMillisecondsRange = MaxDotMilliseconds + MinDotMilliseconds;

    private static readonly Color[] PresetColors =
    {
        Colors.White,
        Color.FromArgb("#FF3B30"),
        Color.FromArgb("#FF9500"),
        Color.FromArgb("#FFD60A"),
        Color.FromArgb("#34C759"),
        Color.FromArgb("#32ADE6"),
        Color.FromArgb("#0A84FF"),
        Color.FromArgb("#AF52DE")
    };

    private Color _screenColor = Colors.White;
    private ColorPicker? _customColorPicker;
    private int _dotMs = DefaultDotMilliseconds;
    private bool _useFlash;
    private bool _isTransmitting;
    private bool _initializing = true;
    private CancellationTokenSource? _cts;

    public MorsePage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;

        BuildColorPalette();
        BuildCustomColorPicker();
        LoadPreferences();

        _initializing = false;
        SendBtn.Text = AppServices.Loc["Morse_Transmit"];
        UpdateModeUi();
        UpdatePreview();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        SendBtn.Text = AppServices.Loc[_isTransmitting ? "Morse_Stop" : "Morse_Transmit"];
        UpdateModeUi();
        RefreshColorSelection();
        UpdatePreview();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        AppServices.Database.SetSetting(SettingsKeys.MorseColor, ToHex(_screenColor));
        AppServices.Database.SetSetting(SettingsKeys.MorseMode, _useFlash ? "flash" : "screen");
        AppServices.Database.SetSetting(SettingsKeys.MorseDotMs, _dotMs.ToString(CultureInfo.InvariantCulture));

        if (_isTransmitting)
            StopTransmission();
    }

    // ------------------------------------------------------------ preferencias

    private void LoadPreferences()
    {
        _screenColor = ParseColor(
            AppServices.Database.GetSetting(SettingsKeys.MorseColor),
            Colors.White);

        RedSlider.Value = Math.Round(_screenColor.Red * 255);
        GreenSlider.Value = Math.Round(_screenColor.Green * 255);
        BlueSlider.Value = Math.Round(_screenColor.Blue * 255);
        UpdateColorUi();

        _dotMs = LoadDotMs();
        SpeedSlider.Value = SliderFromDotMs(_dotMs);
        UpdateSpeedUi();

        string? mode = AppServices.Database.GetSetting(SettingsKeys.MorseMode);
        _useFlash = mode == "flash" && AppServices.Flashlight.IsSupported;
        FlashSwitch.IsToggled = _useFlash;
    }

    private static int LoadDotMs()
    {
        string? saved = AppServices.Database.GetSetting(SettingsKeys.MorseDotMs);
        return int.TryParse(saved, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            ? Math.Clamp(value, MinDotMilliseconds, MaxDotMilliseconds)
            : DefaultDotMilliseconds;
    }

    // -------------------------------------------------------------- velocidad

    // El deslizador crece hacia la derecha (más rápido) mientras el valor
    // mostrado es la duración del punto en milisegundos (menor = más rápido).
    private static int DotMsFromSlider(double sliderValue) =>
        DotMillisecondsRange - (int)Math.Round(Math.Clamp(sliderValue, MinDotMilliseconds, MaxDotMilliseconds));

    private static double SliderFromDotMs(int dotMs) =>
        DotMillisecondsRange - Math.Clamp(dotMs, MinDotMilliseconds, MaxDotMilliseconds);

    private void OnSpeedChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_initializing)
            return;

        _dotMs = DotMsFromSlider(e.NewValue);
        UpdateSpeedUi();
    }

    private void UpdateSpeedUi() =>
        SpeedValueLbl.Text = _dotMs.ToString(CultureInfo.CurrentCulture) + " ms";

    // ---------------------------------------------------------------- mensaje

    private void OnMessageChanged(object? sender, TextChangedEventArgs e) => UpdatePreview();

    private void UpdatePreview()
    {
        string encoded = MorseCode.Encode(MessageEditor.Text);
        PreviewLbl.Text = encoded.Length > 0 ? encoded : "—";
        SendBtn.IsEnabled = _isTransmitting || encoded.Length > 0;
    }

    // ------------------------------------------------------------ modo flash

    private void OnFlashToggled(object? sender, ToggledEventArgs e)
    {
        if (_initializing || _isTransmitting)
            return;

        _useFlash = e.Value && AppServices.Flashlight.IsSupported;

        if (_useFlash != e.Value)
        {
            _initializing = true;
            FlashSwitch.IsToggled = _useFlash;
            _initializing = false;
        }

        AppServices.Database.SetSetting(SettingsKeys.MorseMode, _useFlash ? "flash" : "screen");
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

        FlashSwitch.IsEnabled = supported && !_isTransmitting;
        FlashStatusLbl.IsVisible = !supported;
        if (!supported)
            FlashStatusLbl.Text = AppServices.Loc["Morse_FlashUnavailable"];

        ColorSection.IsVisible = !_useFlash;

        if (_customColorPicker is not null)
            _customColorPicker.IsEnabled = !_isTransmitting;
    }

    // ----------------------------------------------------------- color pantalla

    private void BuildColorPalette()
    {
        foreach (Color color in PresetColors)
        {
            var button = new Button
            {
                BackgroundColor = color,
                BorderColor = AppServices.Theme.Border,
                BorderWidth = 1,
                CornerRadius = 8,
                Padding = 0,
                WidthRequest = 40,
                HeightRequest = 40,
                MinimumWidthRequest = 40,
                MinimumHeightRequest = 40,
                Margin = new Thickness(0, 0, 8, 8),
                BindingContext = color
            };

            button.Clicked += OnColorChipClicked;
            ColorPalette.Children.Add(button);
        }
    }

    private void BuildCustomColorPicker()
    {
        _customColorPicker = new ColorPicker
        {
            SupportsAlpha = false,
            Title = AppServices.Loc["Morse_CustomColor"]
        };
        _customColorPicker.SelectedColorChanged += OnCustomColorChanged;
        CustomColorPickerHost.Children.Add(_customColorPicker);
    }

    private void OnCustomColorChanged(object? sender, SelectedColorChangedEventArgs e)
    {
        if (_initializing || _isTransmitting)
            return;

        Color color = e.NewColor;
        _screenColor = color;

        _initializing = true;
        RedSlider.Value = Math.Round(color.Red * 255);
        GreenSlider.Value = Math.Round(color.Green * 255);
        BlueSlider.Value = Math.Round(color.Blue * 255);
        _initializing = false;

        UpdateColorUi();
        AppServices.Database.SetSetting(SettingsKeys.MorseColor, ToHex(_screenColor));
    }

    private void OnColorChipClicked(object? sender, EventArgs e)
    {
        if (_isTransmitting || sender is not Button { BindingContext: Color color })
            return;

        _screenColor = color;

        _initializing = true;
        RedSlider.Value = Math.Round(color.Red * 255);
        GreenSlider.Value = Math.Round(color.Green * 255);
        BlueSlider.Value = Math.Round(color.Blue * 255);
        _initializing = false;

        UpdateColorUi();
        AppServices.Database.SetSetting(SettingsKeys.MorseColor, ToHex(_screenColor));
    }

    private void OnRgbChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_initializing || _isTransmitting)
            return;

        _screenColor = Color.FromRgb(
            (byte)Math.Round(Math.Clamp(RedSlider.Value, 0, 255)),
            (byte)Math.Round(Math.Clamp(GreenSlider.Value, 0, 255)),
            (byte)Math.Round(Math.Clamp(BlueSlider.Value, 0, 255)));

        UpdateColorUi();
    }

    private void UpdateColorUi()
    {
        if (_customColorPicker is not null &&
            !string.Equals(ToHex(_customColorPicker.SelectedColor), ToHex(_screenColor), StringComparison.OrdinalIgnoreCase))
        {
            bool wasInitializing = _initializing;
            _initializing = true;
            _customColorPicker.SelectedColor = _screenColor;
            _initializing = wasInitializing;
        }

        RedValueLbl.Text = ((int)Math.Round(RedSlider.Value)).ToString(CultureInfo.CurrentCulture);
        GreenValueLbl.Text = ((int)Math.Round(GreenSlider.Value)).ToString(CultureInfo.CurrentCulture);
        BlueValueLbl.Text = ((int)Math.Round(BlueSlider.Value)).ToString(CultureInfo.CurrentCulture);

        RefreshColorSelection();
    }

    private void RefreshColorSelection()
    {
        string current = ToHex(_screenColor);

        foreach (IView child in ColorPalette.Children)
        {
            if (child is Button button && button.BindingContext is Color preset)
            {
                bool selected = string.Equals(ToHex(preset), current, StringComparison.OrdinalIgnoreCase);
                button.BorderColor = selected ? AppServices.Theme.Accent : AppServices.Theme.Border;
                button.BorderWidth = selected ? 3 : 1;
            }
        }
    }

    private static Color ParseColor(string? value, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
            return fallback;

        try
        {
            return Color.FromArgb(value);
        }
        catch
        {
            return fallback;
        }
    }

    private static string ToHex(Color color)
    {
        byte red = (byte)Math.Round(Math.Clamp(color.Red, 0f, 1f) * 255);
        byte green = (byte)Math.Round(Math.Clamp(color.Green, 0f, 1f) * 255);
        byte blue = (byte)Math.Round(Math.Clamp(color.Blue, 0f, 1f) * 255);
        return $"#{red:X2}{green:X2}{blue:X2}";
    }

    // ------------------------------------------------------------ transmisión

    private async void OnSendClicked(object? sender, EventArgs e)
    {
        if (_isTransmitting)
        {
            StopTransmission();
            return;
        }

        await StartTransmissionAsync();
    }

    private async Task StartTransmissionAsync()
    {
        string text = MessageEditor.Text ?? string.Empty;
        IReadOnlyList<MorseSignal> signals = MorseCode.BuildSignals(text);

        if (signals.Count == 0)
        {
            await ShowStatusAsync(AppServices.Loc["Morse_Empty"]);
            return;
        }

        if (_useFlash)
        {
            bool flashOn = await AppServices.Flashlight.SetOnAsync(true);
            if (!flashOn)
            {
                _useFlash = false;
                _initializing = true;
                FlashSwitch.IsToggled = false;
                _initializing = false;
                AppServices.Database.SetSetting(SettingsKeys.MorseMode, "screen");
                UpdateModeUi();
                await ShowStatusAsync(AppServices.Loc["Morse_FlashError"]);
                return;
            }
        }

        AppServices.Database.SetSetting(SettingsKeys.MorseColor, ToHex(_screenColor));
        AppServices.Database.SetSetting(SettingsKeys.MorseDotMs, _dotMs.ToString(CultureInfo.InvariantCulture));

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        CancellationToken token = _cts.Token;

        _isTransmitting = true;
        StatusLbl.IsVisible = false;
        SendBtn.Text = AppServices.Loc["Morse_Stop"];
        MessageEditor.IsEnabled = false;
        FlashSwitch.IsEnabled = false;
        UpdateModeUi();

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
            // Repite el mensaje en bucle hasta que el usuario lo detenga.
            while (!token.IsCancellationRequested)
            {
                foreach (MorseSignal signal in signals)
                {
                    await SetSignalAsync(signal.IsOn);

                    TimeSpan duration = TimeSpan.FromMilliseconds((double)_dotMs * signal.Units);
                    await Task.Delay(duration, token);
                }

                // Pausa entre una repetición y la siguiente (separación de palabra).
                await SetSignalAsync(false);
                await Task.Delay(TimeSpan.FromMilliseconds((double)_dotMs * 7), token);
            }
        }
        catch (OperationCanceledException)
        {
            // El usuario detuvo la transmisión.
        }
        catch
        {
            // Cualquier fallo no debe dejar el flash encendido.
        }
        finally
        {
            await FinishTransmissionAsync();
        }
    }

    private async Task SetSignalAsync(bool on)
    {
        if (_useFlash)
        {
            await AppServices.Flashlight.SetOnAsync(on);
            return;
        }

        ScreenOverlay.BackgroundColor = on ? _screenColor : Colors.Black;
        OverlayHintLbl.IsVisible = !on;
    }

    private void StopTransmission()
    {
        try
        {
            _cts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // La transmisión ya terminó.
        }
    }

    private async Task FinishTransmissionAsync()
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

        if (!_useFlash)
        {
            ScreenOverlay.BackgroundColor = Colors.Black;
            ScreenOverlay.IsVisible = false;
            OverlayHintLbl.IsVisible = true;
            Shell.SetNavBarIsVisible(this, true);
        }

        KeepScreenOn(false);

        _cts?.Dispose();
        _cts = null;
        _isTransmitting = false;

        MessageEditor.IsEnabled = true;
        SendBtn.Text = AppServices.Loc["Morse_Transmit"];
        UpdateModeUi();
        UpdatePreview();
    }

    private void OnOverlayTapped(object? sender, TappedEventArgs e)
    {
        if (_isTransmitting)
            StopTransmission();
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

        if (!_isTransmitting)
            StatusLbl.IsVisible = false;
    }

    // --------------------------------------------------------------- opciones

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
