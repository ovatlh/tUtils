using System.Diagnostics;
using System.Globalization;
using System.Text;
using app.Controls;
using app.Models;
using app.Services;
using app.Ui;
using Microsoft.Maui.Devices;

namespace app.Views;

public partial class ScrollingMessagePage : ContentPage
{
    private const double MinSpeed = 40d;
    private const double MaxSpeed = 500d;
    private const double DefaultSpeed = 150d;
    private const int FrameDelayMilliseconds = 16;
    private const int HintVisibleMilliseconds = 4000;

    private enum MessageFont
    {
        Consolas,
        SegoeUi,
        LedBoard
    }

    private enum ScrollDirection
    {
        LeftToRight,
        RightToLeft,
        TopToBottom,
        BottomToTop
    }

    private MessageFont _font = MessageFont.LedBoard;
    private ScrollDirection _direction = ScrollDirection.RightToLeft;
    private double _speed = DefaultSpeed;
    private Color _backgroundColor = Colors.Black;
    private Color _textColor = Colors.White;

    private ColorPicker? _backgroundPicker;
    private ColorPicker? _textPicker;

    private bool _initializing = true;
    private bool _syncingSpeed;
    private bool _isTransmitting;
    private CancellationTokenSource? _cts;

    // Estado del letrero a pantalla completa.
    private string _marqueeText = string.Empty;
    private double _viewportWidth;
    private double _viewportHeight;
    private double _contentWidth;
    private double _contentHeight;
    private double _scrollPosition;

    public ScrollingMessagePage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;

        LoadPreferences();
        BuildColorPickers();
        _initializing = false;

        RefreshTexts();
        RefreshFontSelection();
        RefreshDirectionSelection();
        UpdateStartButton();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // La rotación queda deshabilitada en esta pantalla: el usuario elige la dirección.
        ScreenOrientationLock.Lock();

        RefreshTexts();
        RefreshFontSelection();
        RefreshDirectionSelection();
        UpdateStartButton();
    }

    protected override void OnDisappearing()
    {
        ScreenOrientationLock.Unlock();
        base.OnDisappearing();

        SavePreferences();

        if (_isTransmitting)
            StopTransmission();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_isTransmitting)
        {
            StopTransmission();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private void RefreshTexts()
    {
        ConsolasFontBtn.Text = AppServices.Loc["Scrolling_FontConsolas"];
        SegoeUiFontBtn.Text = AppServices.Loc["Scrolling_FontSegoeUi"];
        LedBoardFontBtn.Text = AppServices.Loc["Scrolling_FontLedBoard"];

        LeftToRightBtn.Text = AppServices.Loc["Scrolling_DirectionLeftToRight"];
        RightToLeftBtn.Text = AppServices.Loc["Scrolling_DirectionRightToLeft"];
        TopToBottomBtn.Text = AppServices.Loc["Scrolling_DirectionTopToBottom"];
        BottomToTopBtn.Text = AppServices.Loc["Scrolling_DirectionBottomToTop"];

        StartBtn.Text = AppServices.Loc["Scrolling_Start"];

        if (_backgroundPicker is not null)
            _backgroundPicker.Title = AppServices.Loc["Scrolling_BackgroundColor"];
        if (_textPicker is not null)
            _textPicker.Title = AppServices.Loc["Scrolling_TextColor"];
    }

    // ----------------------------------------------------------- preferencias

    private void LoadPreferences()
    {
        _font = ParseFont(AppServices.Database.GetSetting(SettingsKeys.ScrollingMessageFont));
        _speed = ParseSavedSpeed(AppServices.Database.GetSetting(SettingsKeys.ScrollingMessageSpeed));
        _backgroundColor = ColorHex.FromHex(
            AppServices.Database.GetSetting(SettingsKeys.ScrollingMessageBackgroundColor)) ?? Colors.Black;
        _textColor = ColorHex.FromHex(
            AppServices.Database.GetSetting(SettingsKeys.ScrollingMessageTextColor)) ?? Colors.White;
        _direction = ParseDirection(AppServices.Database.GetSetting(SettingsKeys.ScrollingMessageDirection));

        SpeedSlider.Value = Math.Clamp(_speed, MinSpeed, MaxSpeed);
        SetSpeedEntryText(FormatSpeed(_speed));
    }

    private void SavePreferences()
    {
        AppServices.Database.SetSetting(SettingsKeys.ScrollingMessageFont, FontToKey(_font));
        AppServices.Database.SetSetting(
            SettingsKeys.ScrollingMessageSpeed,
            _speed.ToString("R", CultureInfo.InvariantCulture));
        AppServices.Database.SetSetting(
            SettingsKeys.ScrollingMessageBackgroundColor,
            ColorHex.ToHex(_backgroundColor));
        AppServices.Database.SetSetting(
            SettingsKeys.ScrollingMessageTextColor,
            ColorHex.ToHex(_textColor));
        AppServices.Database.SetSetting(SettingsKeys.ScrollingMessageDirection, DirectionToKey(_direction));
    }

    private static MessageFont ParseFont(string? value) => value switch
    {
        "consolas" => MessageFont.Consolas,
        "segoeui" => MessageFont.SegoeUi,
        _ => MessageFont.LedBoard
    };

    private static string FontToKey(MessageFont font) => font switch
    {
        MessageFont.Consolas => "consolas",
        MessageFont.SegoeUi => "segoeui",
        _ => "ledboard"
    };

    private static ScrollDirection ParseDirection(string? value) => value switch
    {
        "ltr" => ScrollDirection.LeftToRight,
        "ttb" => ScrollDirection.TopToBottom,
        "btt" => ScrollDirection.BottomToTop,
        _ => ScrollDirection.RightToLeft
    };

    private static string DirectionToKey(ScrollDirection direction) => direction switch
    {
        ScrollDirection.LeftToRight => "ltr",
        ScrollDirection.TopToBottom => "ttb",
        ScrollDirection.BottomToTop => "btt",
        _ => "rtl"
    };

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
        speed.ToString("0.######", CultureInfo.CurrentCulture);

    /// <summary>
    /// Familia tipográfica nativa equivalente a cada opción. Las fuentes Pixel
    /// (Press Start 2P) y LED board (Doto Bold) vienen incluidas en la aplicación;
    /// Consolas y Segoe UI usan la fuente del sistema en Windows y su equivalente
    /// en las demás plataformas.
    /// </summary>
    private static string ResolveFontFamily(MessageFont font)
    {
        DevicePlatform platform = DeviceInfo.Platform;

        return font switch
        {
            MessageFont.LedBoard => "LedBoardFont",
            MessageFont.Consolas => platform == DevicePlatform.WinUI ? "Consolas"
                : platform == DevicePlatform.Android ? "monospace"
                : platform == DevicePlatform.iOS ? "Courier New"
                : "Menlo",
            _ => platform == DevicePlatform.WinUI ? "Segoe UI"
                : platform == DevicePlatform.Android ? "sans-serif"
                : "Helvetica Neue"
        };
    }

    // --------------------------------------------------------------- fuente

    private void OnFontClicked(object? sender, EventArgs e)
    {
        if (_initializing || _isTransmitting)
            return;

        MessageFont font = ReferenceEquals(sender, ConsolasFontBtn) ? MessageFont.Consolas
            : ReferenceEquals(sender, SegoeUiFontBtn) ? MessageFont.SegoeUi
            : ReferenceEquals(sender, LedBoardFontBtn) ? MessageFont.LedBoard
            : MessageFont.LedBoard;

        if (font == _font)
            return;

        _font = font;
        RefreshFontSelection();
        SavePreferences();
    }

    private void RefreshFontSelection()
    {
        ChoiceButton.SetSelected(ConsolasFontBtn, _font == MessageFont.Consolas);
        ChoiceButton.SetSelected(SegoeUiFontBtn, _font == MessageFont.SegoeUi);
        ChoiceButton.SetSelected(LedBoardFontBtn, _font == MessageFont.LedBoard);
    }

    // --------------------------------------------------------------- colores

    private void BuildColorPickers()
    {
        _backgroundPicker = new ColorPicker
        {
            SupportsAlpha = false,
            Title = AppServices.Loc["Scrolling_BackgroundColor"],
            SelectedColor = _backgroundColor
        };
        _backgroundPicker.SelectedColorChanged += OnBackgroundColorChanged;
        BackgroundColorPickerHost.Children.Add(_backgroundPicker);

        _textPicker = new ColorPicker
        {
            SupportsAlpha = false,
            Title = AppServices.Loc["Scrolling_TextColor"],
            SelectedColor = _textColor
        };
        _textPicker.SelectedColorChanged += OnTextColorChanged;
        TextColorPickerHost.Children.Add(_textPicker);
    }

    private void OnBackgroundColorChanged(object? sender, SelectedColorChangedEventArgs e)
    {
        if (_initializing || _isTransmitting)
            return;

        _backgroundColor = e.NewColor;
        SavePreferences();
    }

    private void OnTextColorChanged(object? sender, SelectedColorChangedEventArgs e)
    {
        if (_initializing || _isTransmitting)
            return;

        _textColor = e.NewColor;
        SavePreferences();
    }

    // ------------------------------------------------------------- velocidad

    private void OnSpeedChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_initializing || _syncingSpeed || _isTransmitting)
            return;

        _speed = Math.Clamp(e.NewValue, MinSpeed, MaxSpeed);
        SpeedErrorLbl.IsVisible = false;
        SetSpeedEntryText(FormatSpeed(_speed));
        SavePreferences();
    }

    private void OnSpeedEntryTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_initializing || _syncingSpeed || _isTransmitting)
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
        if (_initializing || _isTransmitting)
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
            SpeedErrorLbl.Text = AppServices.Loc["Scrolling_InvalidSpeed"];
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

    // -------------------------------------------------------------- dirección

    private void OnDirectionClicked(object? sender, EventArgs e)
    {
        if (_initializing || _isTransmitting)
            return;

        ScrollDirection direction =
            ReferenceEquals(sender, LeftToRightBtn) ? ScrollDirection.LeftToRight
            : ReferenceEquals(sender, RightToLeftBtn) ? ScrollDirection.RightToLeft
            : ReferenceEquals(sender, TopToBottomBtn) ? ScrollDirection.TopToBottom
            : ScrollDirection.BottomToTop;

        if (direction == _direction)
            return;

        _direction = direction;
        RefreshDirectionSelection();
        SavePreferences();
    }

    private void RefreshDirectionSelection()
    {
        ChoiceButton.SetSelected(LeftToRightBtn, _direction == ScrollDirection.LeftToRight);
        ChoiceButton.SetSelected(RightToLeftBtn, _direction == ScrollDirection.RightToLeft);
        ChoiceButton.SetSelected(TopToBottomBtn, _direction == ScrollDirection.TopToBottom);
        ChoiceButton.SetSelected(BottomToTopBtn, _direction == ScrollDirection.BottomToTop);
    }

    private static bool IsVertical(ScrollDirection direction) =>
        direction is ScrollDirection.TopToBottom or ScrollDirection.BottomToTop;

    // --------------------------------------------------------------- mensaje

    private void OnMessageChanged(object? sender, TextChangedEventArgs e)
    {
        StatusLbl.IsVisible = false;
        UpdateStartButton();
    }

    private void UpdateStartButton() =>
        StartBtn.IsEnabled = _isTransmitting || NormalizeMessage(MessageEditor.Text).Length > 0;

    /// <summary>
    /// Une saltos de línea y espacios repetidos para mostrar el mensaje en una
    /// sola línea, también cuando se gira para las direcciones verticales.
    /// </summary>
    private static string NormalizeMessage(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var builder = new StringBuilder(raw.Length);
        bool pendingSpace = false;

        foreach (char character in raw)
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

    // ------------------------------------------------------------ transmisión

    private async void OnStartClicked(object? sender, EventArgs e)
    {
        if (_isTransmitting)
            return;

        CommitSpeedEntry();
        if (SpeedErrorLbl.IsVisible)
        {
            SpeedEntry.Focus();
            return;
        }

        await StartTransmissionAsync();
    }

    private async Task StartTransmissionAsync()
    {
        string text = NormalizeMessage(MessageEditor.Text);
        if (text.Length == 0)
        {
            await ShowStatusAsync(AppServices.Loc["Scrolling_Empty"]);
            return;
        }

        SavePreferences();

        _marqueeText = text;
        _viewportWidth = 0;
        _viewportHeight = 0;
        _contentWidth = 0;
        _contentHeight = 0;
        _scrollPosition = 0;

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        CancellationToken token = _cts.Token;

        _isTransmitting = true;
        StatusLbl.IsVisible = false;
        SpeedErrorLbl.IsVisible = false;
        SetControlsEnabled(false);

        MarqueeLabel.Text = text;
        MarqueeLabel.TranslationX = 0;
        MarqueeLabel.TranslationY = 0;

        MessageOverlay.BackgroundColor = _backgroundColor;
        MarqueeLabel.TextColor = _textColor;
        OverlayHintLbl.TextColor = GetHintColor(_backgroundColor);
        OverlayHintLbl.IsVisible = true;

        Shell.SetNavBarIsVisible(this, false);
        MessageOverlay.IsVisible = true;
        KeepScreenOn(true);

        try
        {
            // Espera a que la capa ocupe toda la pantalla antes de calcular el tamaño del texto.
            await Task.Delay(60, token);
            UpdateMarqueeLayout(resetPosition: true);
            _ = HideOverlayHintAsync(token);

            var stopwatch = Stopwatch.StartNew();
            double lastSeconds = 0;

            while (!token.IsCancellationRequested)
            {
                await Task.Delay(FrameDelayMilliseconds, token);

                double now = stopwatch.Elapsed.TotalSeconds;
                double delta = Math.Min(now - lastSeconds, 0.1);
                lastSeconds = now;

                if (delta <= 0)
                    continue;

                if (_viewportWidth <= 0 || _viewportHeight <= 0 || _contentWidth <= 0 || _contentHeight <= 0)
                    UpdateMarqueeLayout(resetPosition: true);

                AdvanceMarquee(_speed * delta);
            }
        }
        catch (OperationCanceledException)
        {
            // El usuario detuvo la transmisión.
        }
        catch
        {
            // Cualquier fallo no debe dejar la pantalla completa activa.
        }
        finally
        {
            FinishTransmission();
        }
    }

    private void AdvanceMarquee(double distance)
    {
        switch (_direction)
        {
            case ScrollDirection.LeftToRight:
                _scrollPosition += distance;
                if (_scrollPosition >= _viewportWidth)
                    _scrollPosition = -_contentWidth;
                MarqueeLabel.TranslationX = _scrollPosition;
                break;

            case ScrollDirection.TopToBottom:
                _scrollPosition += distance;
                if (_scrollPosition >= _viewportHeight)
                    _scrollPosition = -_contentHeight;
                MarqueeLabel.TranslationY = _scrollPosition + (_contentHeight / 2d);
                break;

            case ScrollDirection.BottomToTop:
                _scrollPosition -= distance;
                if (_scrollPosition <= -_contentHeight)
                    _scrollPosition = _viewportHeight;
                MarqueeLabel.TranslationY = _scrollPosition + (_contentHeight / 2d);
                break;

            default: // Derecha a izquierda
                _scrollPosition -= distance;
                if (_scrollPosition <= -_contentWidth)
                    _scrollPosition = _viewportWidth;
                MarqueeLabel.TranslationX = _scrollPosition;
                break;
        }
    }

    private void SetControlsEnabled(bool enabled)
    {
        MessageEditor.IsEnabled = enabled;
        SpeedEntry.IsEnabled = enabled;
        SpeedSlider.IsEnabled = enabled;
        ConsolasFontBtn.IsEnabled = enabled;
        SegoeUiFontBtn.IsEnabled = enabled;
        LedBoardFontBtn.IsEnabled = enabled;
        LeftToRightBtn.IsEnabled = enabled;
        RightToLeftBtn.IsEnabled = enabled;
        TopToBottomBtn.IsEnabled = enabled;
        BottomToTopBtn.IsEnabled = enabled;

        if (_backgroundPicker is not null)
            _backgroundPicker.IsEnabled = enabled;
        if (_textPicker is not null)
            _textPicker.IsEnabled = enabled;

        StartBtn.IsEnabled = enabled && NormalizeMessage(MessageEditor.Text).Length > 0;
    }

    // ------------------------------------------------------------ maquetación

    private void OnOverlaySizeChanged(object? sender, EventArgs e)
    {
        if (!_isTransmitting || _marqueeText.Length == 0)
            return;

        if (MessageOverlay.Width <= 0 || MessageOverlay.Height <= 0)
            return;

        UpdateMarqueeLayout(resetPosition: true);
    }

    private void UpdateMarqueeLayout(bool resetPosition)
    {
        double width = MessageOverlay.Width > 0 ? MessageOverlay.Width : Width;
        double height = MessageOverlay.Height > 0 ? MessageOverlay.Height : Height;

        if (double.IsNaN(width) || width <= 0)
            width = 360;
        if (double.IsNaN(height) || height <= 0)
            height = 640;

        _viewportWidth = width;
        _viewportHeight = height;

        bool vertical = IsVertical(_direction);

        MarqueeLabel.AnchorX = 0.5;
        MarqueeLabel.AnchorY = 0.5;
        MarqueeLabel.FontFamily = ResolveFontFamily(_font);
        MarqueeLabel.FontAttributes = _font is MessageFont.LedBoard
            ? FontAttributes.None
            : FontAttributes.Bold;
        MarqueeLabel.Text = _marqueeText;
        // El texto siempre es una sola línea horizontal. En las direcciones
        // verticales es el texto el que gira 90° para recorrer la pantalla.
        MarqueeLabel.LineBreakMode = LineBreakMode.NoWrap;
        MarqueeLabel.HorizontalTextAlignment = TextAlignment.Start;
        MarqueeLabel.WidthRequest = -1;
        MarqueeLabel.HeightRequest = -1;
        // Ambas direcciones verticales comparten la misma orientación del
        // texto; la dirección solo cambia el sentido del desplazamiento.
        MarqueeLabel.Rotation = vertical ? 90d : 0d;

        // El tamaño de fuente ocupa toda la dimensión transversal: la altura
        // de la pantalla en horizontal y la anchura en vertical (tras girar).
        double fontSize = vertical ? width : height;
        MarqueeLabel.FontSize = fontSize;

        double textWidth;
        double textHeight;
        try
        {
            var measured = MarqueeLabel.Measure(double.PositiveInfinity, double.PositiveInfinity);
            textWidth = measured.Width;
            textHeight = measured.Height;
        }
        catch
        {
            textWidth = 0;
            textHeight = 0;
        }

        if (double.IsNaN(textWidth) || double.IsInfinity(textWidth) || textWidth <= 0)
            textWidth = EstimateTextWidth(_marqueeText, fontSize);
        if (double.IsNaN(textHeight) || double.IsInfinity(textHeight) || textHeight <= 0)
            textHeight = fontSize * 1.3;

        double labelWidth = textWidth + Math.Max(8, fontSize * 0.1);

        if (vertical)
        {
            double labelHeight = textHeight + Math.Max(8, fontSize * 0.1);
            // Tras girar 90° sobre el centro, la anchura visible es la altura
            // de línea y la longitud visible es labelWidth.
            _contentWidth = labelHeight;
            _contentHeight = labelWidth;

            MarqueeLabel.WidthRequest = labelWidth;
            MarqueeLabel.HeightRequest = labelHeight;
            // El centro de rotación queda centrado horizontalmente en la
            // pantalla; TranslationY desplaza el texto en vertical.
            AbsoluteLayout.SetLayoutBounds(
                MarqueeLabel,
                new Rect((width / 2d) - (labelWidth / 2d), -labelHeight / 2d, labelWidth, labelHeight));
        }
        else
        {
            // En horizontal el texto va en una sola línea con letra grande,
            // proporcional a la altura para que se lea a distancia.
            _contentWidth = labelWidth;
            _contentHeight = height;

            double labelHeight = Math.Max(height, textHeight);
            MarqueeLabel.WidthRequest = labelWidth;
            MarqueeLabel.HeightRequest = labelHeight;
            AbsoluteLayout.SetLayoutBounds(
                MarqueeLabel,
                new Rect(0, (height - labelHeight) / 2d, labelWidth, labelHeight));
        }

        if (resetPosition)
        {
            switch (_direction)
            {
                case ScrollDirection.LeftToRight:
                    MarqueeLabel.TranslationY = 0;
                    _scrollPosition = -_contentWidth;
                    MarqueeLabel.TranslationX = _scrollPosition;
                    break;

                case ScrollDirection.TopToBottom:
                    MarqueeLabel.TranslationX = 0;
                    _scrollPosition = -_contentHeight;
                    MarqueeLabel.TranslationY = _scrollPosition + (_contentHeight / 2d);
                    break;

                case ScrollDirection.BottomToTop:
                    MarqueeLabel.TranslationX = 0;
                    _scrollPosition = _viewportHeight;
                    MarqueeLabel.TranslationY = _scrollPosition + (_contentHeight / 2d);
                    break;

                default: // Derecha a izquierda
                    MarqueeLabel.TranslationY = 0;
                    _scrollPosition = _viewportWidth;
                    MarqueeLabel.TranslationX = _scrollPosition;
                    break;
            }
        }
    }

    private static double EstimateTextWidth(string text, double fontSize)
    {
        double averageWidthFactor = 0.6;
        return Math.Max(1, text.Length) * fontSize * averageWidthFactor;
    }

    private static Color GetHintColor(Color background)
    {
        double luminance = (0.299 * background.Red) + (0.587 * background.Green) + (0.114 * background.Blue);
        return luminance > 0.55 ? Color.FromArgb("#595959") : Color.FromArgb("#B3B3B3");
    }

    private async Task HideOverlayHintAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(HintVisibleMilliseconds, token);
            if (!token.IsCancellationRequested)
                OverlayHintLbl.IsVisible = false;
        }
        catch (OperationCanceledException)
        {
            // La transmisión terminó antes de ocultar la pista.
        }
    }

    // --------------------------------------------------------------- detener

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

    private void FinishTransmission()
    {
        _cts?.Dispose();
        _cts = null;
        _isTransmitting = false;

        MessageOverlay.IsVisible = false;
        MarqueeLabel.TranslationX = 0;
        MarqueeLabel.TranslationY = 0;
        OverlayHintLbl.IsVisible = true;
        Shell.SetNavBarIsVisible(this, true);
        KeepScreenOn(false);

        SetControlsEnabled(true);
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
