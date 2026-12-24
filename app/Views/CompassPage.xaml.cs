using System.Globalization;
using app.Services;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Devices.Sensors;

namespace app.Views;

public partial class CompassPage : ContentPage
{
    private const double HeadingSmoothing = 0.35;

    private readonly CompassDrawable _drawable = new();

    private bool _isListening;
    private bool _readingSubscribed;
    private bool _displaySubscribed;
    private bool _hasHeading;
    private bool _hasRawHeading;
    private double _lastRawHeading;
    private double _displayHeading;

    public CompassPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;
        CompassView.Drawable = _drawable;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        StartCompass();
    }

    protected override void OnDisappearing()
    {
        StopCompass();
        base.OnDisappearing();
    }

    // -------------------------------------------------------------- sensores

    private void StartCompass()
    {
        if (_isListening)
            return;

        if (!IsCompassSupported())
        {
            ShowUnavailable("Compass_UnavailableTitle", "Compass_Unavailable");
            return;
        }

        try
        {
            Compass.Default.ReadingChanged += OnCompassReadingChanged;
            _readingSubscribed = true;

            if (!Compass.Default.IsMonitoring)
                Compass.Default.Start(SensorSpeed.UI, applyLowPassFilter: true);

            _isListening = true;

            DeviceDisplay.Current.MainDisplayInfoChanged += OnDisplayInfoChanged;
            _displaySubscribed = true;

            ShowCompass();
        }
        catch
        {
            StopCompass();
            ShowUnavailable("Compass_StartErrorTitle", "Compass_StartError");
        }
    }

    private static bool IsCompassSupported()
    {
        try
        {
            // En Android comprueba acelerómetro y magnetómetro; en iOS la
            // disponibilidad del rumbo y en Windows la presencia del sensor.
            return Compass.Default.IsSupported;
        }
        catch
        {
            return false;
        }
    }

    private void StopCompass()
    {
        if (_displaySubscribed)
        {
            try
            {
                DeviceDisplay.Current.MainDisplayInfoChanged -= OnDisplayInfoChanged;
            }
            catch
            {
                // La pantalla ya no está disponible.
            }

            _displaySubscribed = false;
        }

        if (_readingSubscribed)
        {
            try
            {
                Compass.Default.ReadingChanged -= OnCompassReadingChanged;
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
                Compass.Default.Stop();
            }
            catch
            {
                // Detener un sensor ya detenido no debe afectar la navegación.
            }

            _isListening = false;
        }

        _hasHeading = false;
        _hasRawHeading = false;
    }

    private void OnCompassReadingChanged(object? sender, CompassChangedEventArgs e)
    {
        double rawHeading = e.Reading.HeadingMagneticNorth;
        if (double.IsNaN(rawHeading) || double.IsInfinity(rawHeading))
            return;

        _lastRawHeading = rawHeading;
        _hasRawHeading = true;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_isListening)
                ApplyHeading(rawHeading, immediate: false);
        });
    }

    private void OnDisplayInfoChanged(object? sender, DisplayInfoChangedEventArgs e)
    {
        if (!_isListening || !_hasRawHeading)
            return;

        double rawHeading = _lastRawHeading;

        // Al cambiar la orientación de la pantalla hay que recalcular de
        // inmediato: el norte cambia de posición respecto al borde superior.
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_isListening)
                ApplyHeading(rawHeading, immediate: true);
        });
    }

    // -------------------------------------------------------------- dibujado

    private void ApplyHeading(double rawHeading, bool immediate)
    {
        double heading = NormalizeHeading(rawHeading + DisplayRotationDegrees());

        if (!_hasHeading || immediate)
        {
            _displayHeading = heading;
            _hasHeading = true;
        }
        else
        {
            double delta = ShortestAngleDelta(_displayHeading, heading);
            _displayHeading = NormalizeHeading(_displayHeading + (delta * HeadingSmoothing));
        }

        _drawable.HeadingDegrees = (float)_displayHeading;

        double rounded = Math.Round(_displayHeading, MidpointRounding.AwayFromZero) % 360;
        HeadingValueLbl.Text = string.Format(CultureInfo.CurrentCulture, "{0:0}°", rounded);

        CompassView.Invalidate();
    }

    /// <summary>
    /// Grados que hay que sumar al rumbo del sensor para expresarlo respecto
    /// al borde superior de la pantalla cuando el dispositivo gira.
    /// </summary>
    private static double DisplayRotationDegrees()
    {
        try
        {
            return DeviceDisplay.Current.MainDisplayInfo.Rotation switch
            {
                DisplayRotation.Rotation90 => 90d,
                DisplayRotation.Rotation180 => 180d,
                DisplayRotation.Rotation270 => 270d,
                _ => 0d
            };
        }
        catch
        {
            return 0d;
        }
    }

    private static double NormalizeHeading(double degrees)
    {
        if (double.IsNaN(degrees) || double.IsInfinity(degrees))
            return 0d;

        degrees %= 360d;
        return degrees < 0d ? degrees + 360d : degrees;
    }

    private static double ShortestAngleDelta(double from, double to)
    {
        double delta = (to - from + 540d) % 360d - 180d;
        return delta;
    }

    private void ShowCompass()
    {
        UnavailablePanel.IsVisible = false;
        CompassView.IsVisible = true;
        HeadingPanel.IsVisible = true;

        if (!_hasHeading)
        {
            _drawable.HeadingDegrees = 0f;
            HeadingValueLbl.Text = "—";
        }

        CompassView.Invalidate();
    }

    private void ShowUnavailable(string titleKey, string messageKey)
    {
        CompassView.IsVisible = false;
        HeadingPanel.IsVisible = false;

        UnavailableTitleLbl.Text = AppServices.Loc[titleKey];
        UnavailableMessageLbl.Text = AppServices.Loc[messageKey];
        UnavailablePanel.IsVisible = true;
    }

    // --------------------------------------------------------------- opciones

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
