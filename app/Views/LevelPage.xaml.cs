using System.Globalization;
using System.Numerics;
using app.Models;
using app.Services;
using app.Ui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;

namespace app.Views;

/// <summary>
/// Nivel digital: usa el acelerómetro para medir la inclinación de la
/// superficie sobre la que se apoya la parte trasera o el lado izquierdo del
/// dispositivo. Permite fijar un ángulo objetivo, calibrar el desfase en grados
/// y restablecer la calibración a su valor por defecto (0°).
/// </summary>
public partial class LevelPage : ContentPage
{
    private const double Smoothing = 0.25;
    private const double LevelToleranceDegrees = 0.5;
    private const double MinTargetDegrees = 0;
    private const double MaxTargetDegrees = 90;
    private const double MinCalibrationDegrees = -90;
    private const double MaxCalibrationDegrees = 90;

    private readonly LevelDrawable _planeDrawable = new() { Placement = LevelPlacement.Back };
    private readonly LevelDrawable _sideDrawable = new() { Placement = LevelPlacement.SideLeft };

    private LevelPlacement _mode = LevelPlacement.Back;
    private double _targetDegrees;
    private double _calibrationBack;
    private double _calibrationSide;

    private bool _isListening;
    private bool _readingSubscribed;
    private bool _restoringEntries;

    private bool _hasSample;
    private float _smoothX;
    private float _smoothY;
    private float _smoothZ;

    private bool _hasRawAngle;
    private LevelMeasurement _lastMeasurement;

    private double _pageWidth;
    private double _pageHeight;

    public LevelPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;
        LevelView.Drawable = _planeDrawable;
        SideLevelView.Drawable = _sideDrawable;
        SizeChanged += OnPageSizeChanged;
    }

    private void OnPageSizeChanged(object? sender, EventArgs e)
    {
        if (Math.Abs(Width - _pageWidth) < 0.5 &&
            Math.Abs(Height - _pageHeight) < 0.5)
        {
            return;
        }

        _pageWidth = Width;
        _pageHeight = Height;
        ApplyModeLayout();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        LoadSettings();
        RefreshModeUi();
        LoadEntries();
        UpdateDisplay();
        StartLevel();
    }

    protected override void OnDisappearing()
    {
        StopLevel();
        base.OnDisappearing();
    }

    // -------------------------------------------------------------- ajustes

    private double CurrentCalibration =>
        _mode == LevelPlacement.SideLeft ? _calibrationSide : _calibrationBack;

    private void LoadSettings()
    {
        string? savedMode = AppServices.Database.GetSetting(SettingsKeys.LevelMode);
        _mode = string.Equals(savedMode, "side", StringComparison.Ordinal)
            ? LevelPlacement.SideLeft
            : LevelPlacement.Back;

        _targetDegrees = ReadSetting(
            SettingsKeys.LevelTarget,
            0d,
            MinTargetDegrees,
            MaxTargetDegrees);

        _calibrationBack = ReadSetting(
            SettingsKeys.LevelCalibrationBack,
            0d,
            MinCalibrationDegrees,
            MaxCalibrationDegrees);

        _calibrationSide = ReadSetting(
            SettingsKeys.LevelCalibrationSide,
            0d,
            MinCalibrationDegrees,
            MaxCalibrationDegrees);
    }

    private static double ReadSetting(string key, double fallback, double min, double max)
    {
        string? raw = AppServices.Database.GetSetting(key);
        return LevelCalculator.TryParseNumber(raw, out double value) &&
               value >= min &&
               value <= max
            ? value
            : fallback;
    }

    private void SaveSetting(string key, double value) =>
        AppServices.Database.SetSetting(
            key,
            value.ToString("0.###", CultureInfo.InvariantCulture));

    private void LoadEntries()
    {
        _restoringEntries = true;
        try
        {
            TargetEntry.Text = _targetDegrees.ToString("0.###", CultureInfo.CurrentCulture);
            CalibrationEntry.Text = CurrentCalibration.ToString("0.###", CultureInfo.CurrentCulture);
        }
        finally
        {
            _restoringEntries = false;
        }

        ErrorLbl.IsVisible = false;
    }

    private void RefreshModeUi()
    {
        LocalizationService loc = AppServices.Loc;
        ModeHintLbl.Text = loc[_mode == LevelPlacement.SideLeft
            ? "Level_ModeHintSide"
            : "Level_ModeHintBack"];

        ChoiceButton.SetSelected(BackModeBtn, _mode == LevelPlacement.Back);
        ChoiceButton.SetSelected(SideModeBtn, _mode == LevelPlacement.SideLeft);
        ApplyModeLayout();
    }

    private void ApplyModeLayout()
    {
        bool side = _mode == LevelPlacement.SideLeft;
        bool showSideRail = side && LevelContent.IsVisible;

        PlaneSection.IsVisible = !side;
        SideLevelView.IsVisible = showSideRail;

        if (showSideRail)
        {
            // La interfaz se muestra en horizontal con el nivel a lo largo del
            // borde inferior. Solo se gira la vista, sin cambiar la orientación
            // de la pantalla.
            SideLevelView.HorizontalOptions = LayoutOptions.Fill;
            SideLevelView.VerticalOptions = LayoutOptions.End;
            SideLevelView.WidthRequest = -1;
            SideLevelView.HeightRequest = 68;
            ContentLayout.Padding = new Thickness(24, 20, 24, 88);

            if (_pageWidth > 0 && _pageHeight > 0 && _pageHeight > _pageWidth)
            {
                // Pantalla en vertical: se acuesta la interfaz 90°.
                RootLayout.AnchorX = 0.5;
                RootLayout.AnchorY = 0.5;
                RootLayout.HorizontalOptions = LayoutOptions.Start;
                RootLayout.VerticalOptions = LayoutOptions.Start;
                RootLayout.WidthRequest = _pageHeight;
                RootLayout.HeightRequest = _pageWidth;
                RootLayout.Rotation = 90;
                RootLayout.TranslationX = (_pageWidth - _pageHeight) / 2d;
                RootLayout.TranslationY = (_pageHeight - _pageWidth) / 2d;
            }
            else
            {
                // La pantalla ya está en horizontal: no hace falta girar la vista.
                ResetLayoutTransform();
            }
        }
        else
        {
            SideLevelView.HorizontalOptions = LayoutOptions.Start;
            SideLevelView.VerticalOptions = LayoutOptions.Fill;
            SideLevelView.WidthRequest = 68;
            SideLevelView.HeightRequest = -1;
            ContentLayout.Padding = new Thickness(20, 24, 20, 24);
            ResetLayoutTransform();
        }
    }

    private void ResetLayoutTransform()
    {
        RootLayout.Rotation = 0;
        RootLayout.TranslationX = 0;
        RootLayout.TranslationY = 0;
        RootLayout.WidthRequest = -1;
        RootLayout.HeightRequest = -1;
        RootLayout.HorizontalOptions = LayoutOptions.Fill;
        RootLayout.VerticalOptions = LayoutOptions.Fill;
    }

    private void SetMode(LevelPlacement mode)
    {
        if (_mode == mode)
            return;

        _mode = mode;
        AppServices.Database.SetSetting(
            SettingsKeys.LevelMode,
            mode == LevelPlacement.SideLeft ? "side" : "back");

        // La lectura anterior corresponde a la otra cara de apoyo.
        _hasRawAngle = false;
        _hasSample = false;

        RefreshModeUi();

        _restoringEntries = true;
        try
        {
            CalibrationEntry.Text = CurrentCalibration.ToString("0.###", CultureInfo.CurrentCulture);
        }
        finally
        {
            _restoringEntries = false;
        }

        ErrorLbl.IsVisible = false;
        UpdateDisplay();
    }

    private void OnBackModeClicked(object? sender, EventArgs e) =>
        SetMode(LevelPlacement.Back);

    private void OnSideModeClicked(object? sender, EventArgs e) =>
        SetMode(LevelPlacement.SideLeft);

    // -------------------------------------------------------------- entradas

    private void OnTargetTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_restoringEntries)
            return;

        string text = (e.NewTextValue ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            ErrorLbl.IsVisible = false;
            return;
        }

        if (!LevelCalculator.TryParseNumber(text, out double value) ||
            value < MinTargetDegrees ||
            value > MaxTargetDegrees)
        {
            ShowError(AppServices.Loc["Level_InvalidTarget"]);
            return;
        }

        _targetDegrees = value;
        SaveSetting(SettingsKeys.LevelTarget, value);
        ErrorLbl.IsVisible = false;
        UpdateDisplay();
    }

    private void OnCalibrationTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_restoringEntries)
            return;

        string text = (e.NewTextValue ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            ErrorLbl.IsVisible = false;
            return;
        }

        if (!LevelCalculator.TryParseNumber(text, out double value) ||
            value < MinCalibrationDegrees ||
            value > MaxCalibrationDegrees)
        {
            ShowError(AppServices.Loc["Level_InvalidCalibration"]);
            return;
        }

        SetCurrentCalibration(value);
        ErrorLbl.IsVisible = false;
        UpdateDisplay();
    }

    private void SetCurrentCalibration(double value)
    {
        value = Math.Clamp(value, MinCalibrationDegrees, MaxCalibrationDegrees);

        string key;
        if (_mode == LevelPlacement.SideLeft)
        {
            _calibrationSide = value;
            key = SettingsKeys.LevelCalibrationSide;
        }
        else
        {
            _calibrationBack = value;
            key = SettingsKeys.LevelCalibrationBack;
        }

        SaveSetting(key, value);
    }

    private void OnCalibrateZeroClicked(object? sender, EventArgs e)
    {
        if (!_hasRawAngle)
            return;

        double calibration = Math.Round(
            _lastMeasurement.TotalDegrees,
            1,
            MidpointRounding.AwayFromZero);
        SetCurrentCalibration(calibration);
        SetCalibrationEntry(calibration);
        ErrorLbl.IsVisible = false;
        UpdateDisplay();
    }

    private void OnResetCalibrationClicked(object? sender, EventArgs e)
    {
        SetCurrentCalibration(0d);
        SetCalibrationEntry(0d);
        ErrorLbl.IsVisible = false;
        UpdateDisplay();
    }

    private void SetCalibrationEntry(double value)
    {
        _restoringEntries = true;
        try
        {
            CalibrationEntry.Text = value.ToString("0.###", CultureInfo.CurrentCulture);
        }
        finally
        {
            _restoringEntries = false;
        }
    }

    private void ShowError(string message)
    {
        ErrorLbl.Text = message;
        ErrorLbl.IsVisible = true;
    }

    // -------------------------------------------------------------- sensores

    private void StartLevel()
    {
        if (_isListening)
            return;

        if (!IsAccelerometerSupported())
        {
            ShowUnavailable("Level_UnavailableTitle", "Level_Unavailable");
            return;
        }

        try
        {
            Accelerometer.Default.ReadingChanged += OnAccelerometerReadingChanged;
            _readingSubscribed = true;

            if (!Accelerometer.Default.IsMonitoring)
                Accelerometer.Default.Start(SensorSpeed.UI);

            _isListening = true;
            _hasSample = false;
            _hasRawAngle = false;

            ShowLevel();
        }
        catch
        {
            StopLevel();
            ShowUnavailable("Level_StartErrorTitle", "Level_StartError");
        }
    }

    private static bool IsAccelerometerSupported()
    {
        try
        {
            return Accelerometer.Default.IsSupported;
        }
        catch
        {
            return false;
        }
    }

    private void StopLevel()
    {
        if (_readingSubscribed)
        {
            try
            {
                Accelerometer.Default.ReadingChanged -= OnAccelerometerReadingChanged;
            }
            catch
            {
                // El sensor ya no está disponible.
            }

            _readingSubscribed = false;
        }

        if (_isListening)
        {
            try
            {
                Accelerometer.Default.Stop();
            }
            catch
            {
                // Detener un sensor ya detenido no debe afectar la navegación.
            }

            _isListening = false;
        }

        _hasSample = false;
        _hasRawAngle = false;
    }

    private void OnAccelerometerReadingChanged(object? sender, AccelerometerChangedEventArgs e)
    {
        Vector3 acceleration = e.Reading.Acceleration;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_isListening)
                ApplyAcceleration(acceleration);
        });
    }

    private void ApplyAcceleration(Vector3 acceleration)
    {
        float x = (float)acceleration.X;
        float y = (float)acceleration.Y;
        float z = (float)acceleration.Z;

        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z))
            return;

        if (!_hasSample)
        {
            _smoothX = x;
            _smoothY = y;
            _smoothZ = z;
            _hasSample = true;
        }
        else
        {
            _smoothX += (float)((x - _smoothX) * Smoothing);
            _smoothY += (float)((y - _smoothY) * Smoothing);
            _smoothZ += (float)((z - _smoothZ) * Smoothing);
        }

        if (!LevelCalculator.TryComputeReading(
                _smoothX,
                _smoothY,
                _smoothZ,
                _mode,
                out LevelMeasurement measurement))
        {
            return;
        }

        _lastMeasurement = measurement;
        _hasRawAngle = true;
        UpdateDisplay();
    }

    // -------------------------------------------------------------- dibujado

    private void UpdateDisplay()
    {
        LocalizationService loc = AppServices.Loc;
        ThemeService theme = AppServices.Theme;

        if (!_hasRawAngle)
        {
            foreach (LevelDrawable drawable in new[] { _planeDrawable, _sideDrawable })
            {
                drawable.HasReading = false;
                drawable.IsLeveled = false;
                drawable.AxisXDegrees = 0f;
                drawable.AxisYDegrees = 0f;
                drawable.ErrorDegrees = 0f;
                drawable.ToleranceDegrees = (float)LevelToleranceDegrees;
            }

            AngleValueLbl.Text = "—";
            AxisXValueLbl.Text = "—";
            AxisYValueLbl.Text = "—";
            StatusLbl.Text = loc["Level_Waiting"];
            StatusLbl.TextColor = theme.TextSecondary;
            TargetSummaryLbl.Text = string.Format(
                CultureInfo.CurrentCulture,
                loc["Level_TargetSummary"],
                FormatAngle(_targetDegrees),
                "—");
            LevelView.Invalidate();
            SideLevelView.Invalidate();
            return;
        }

        double displayed;
        double axisX = 0d;
        double axisY = 0d;

        if (_mode == LevelPlacement.SideLeft)
        {
            displayed = LevelCalculator.ApplySideCalibration(
                _lastMeasurement.TotalDegrees,
                CurrentCalibration);
        }
        else
        {
            displayed = LevelCalculator.ApplyCalibration(
                _lastMeasurement.TotalDegrees,
                CurrentCalibration);
            double ratio = _lastMeasurement.TotalDegrees > 1e-6
                ? displayed / _lastMeasurement.TotalDegrees
                : 0d;
            axisX = _lastMeasurement.AxisXDegrees * ratio;
            axisY = _lastMeasurement.AxisYDegrees * ratio;
        }

        double error = displayed - _targetDegrees;
        bool leveled = Math.Abs(error) <= LevelToleranceDegrees;

        foreach (LevelDrawable drawable in new[] { _planeDrawable, _sideDrawable })
        {
            drawable.HasReading = true;
            drawable.IsLeveled = leveled;
            drawable.ToleranceDegrees = (float)LevelToleranceDegrees;
        }

        _planeDrawable.AxisXDegrees = (float)axisX;
        _planeDrawable.AxisYDegrees = (float)axisY;
        _sideDrawable.ErrorDegrees = (float)error;

        AngleValueLbl.Text = FormatAngle(displayed);
        AxisXValueLbl.Text = FormatAngle(axisX, withSign: true);
        AxisYValueLbl.Text = FormatAngle(axisY, withSign: true);
        StatusLbl.Text = loc[leveled ? "Level_StatusLevel" : "Level_StatusNotLevel"];
        StatusLbl.TextColor = leveled
            ? LevelDrawable.GetLeveledColor(theme)
            : theme.TextSecondary;

        TargetSummaryLbl.Text = string.Format(
            CultureInfo.CurrentCulture,
            loc["Level_TargetSummary"],
            FormatAngle(_targetDegrees),
            FormatAngle(error, withSign: true));

        LevelView.Invalidate();
        SideLevelView.Invalidate();
    }

    private static string FormatAngle(double degrees, bool withSign = false)
    {
        double rounded = Math.Round(degrees, 1, MidpointRounding.AwayFromZero);
        if (Math.Abs(rounded) < 0.05)
            rounded = 0d;

        string text = rounded.ToString("0.0", CultureInfo.CurrentCulture);
        if (withSign && rounded > 0d)
            text = "+" + text;

        return text + "°";
    }

    private void ShowLevel()
    {
        UnavailablePanel.IsVisible = false;
        LevelContent.IsVisible = true;
        RefreshModeUi();
        UpdateDisplay();
    }

    private void ShowUnavailable(string titleKey, string messageKey)
    {
        LevelContent.IsVisible = false;
        RefreshModeUi();

        UnavailableTitleLbl.Text = AppServices.Loc[titleKey];
        UnavailableMessageLbl.Text = AppServices.Loc[messageKey];
        UnavailablePanel.IsVisible = true;
    }

    // --------------------------------------------------------------- opciones

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
