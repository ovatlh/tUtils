using System.Globalization;
using app.Models;
using app.Services;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Devices;

namespace app.Views;

public partial class EmergencyLightsPage : ContentPage
{
    /// <summary>Límites de la duración base de un paso, en milisegundos.</summary>
    private const int MinStepMilliseconds = 50;
    private const int MaxStepMilliseconds = 400;
    private const int DefaultStepMilliseconds = 120;
    private const int StepMillisecondsRange = MaxStepMilliseconds + MinStepMilliseconds;

    private int _stepMs = DefaultStepMilliseconds;
    private bool _isPreviewing;
    private bool _initializing = true;
    private CancellationTokenSource? _cts;

    public EmergencyLightsPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;

        LoadSpeed();
        _initializing = false;
        UpdateSpeedUi();
        BuildLightsList();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Se reconstruye la lista para reflejar cambios de idioma o tema.
        BuildLightsList();
        UpdateSpeedUi();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        AppServices.Database.SetSetting(SettingsKeys.LightsStepMs, _stepMs.ToString(CultureInfo.InvariantCulture));

        if (_isPreviewing)
            StopPreview();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_isPreviewing)
        {
            StopPreview();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    // -------------------------------------------------------------- velocidad

    private void LoadSpeed()
    {
        string? saved = AppServices.Database.GetSetting(SettingsKeys.LightsStepMs);
        _stepMs = int.TryParse(saved, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            ? Math.Clamp(value, MinStepMilliseconds, MaxStepMilliseconds)
            : DefaultStepMilliseconds;

        SpeedSlider.Value = SliderFromStepMs(_stepMs);
    }

    // El deslizador crece hacia la derecha (más rápido) mientras el valor
    // mostrado es la duración del paso en milisegundos (menor = más rápido).
    private static int StepMsFromSlider(double sliderValue) =>
        StepMillisecondsRange - (int)Math.Round(Math.Clamp(sliderValue, MinStepMilliseconds, MaxStepMilliseconds));

    private static double SliderFromStepMs(int stepMs) =>
        StepMillisecondsRange - Math.Clamp(stepMs, MinStepMilliseconds, MaxStepMilliseconds);

    private void OnSpeedChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_initializing)
            return;

        _stepMs = StepMsFromSlider(e.NewValue);
        UpdateSpeedUi();
        AppServices.Database.SetSetting(SettingsKeys.LightsStepMs, _stepMs.ToString(CultureInfo.InvariantCulture));
    }

    private void UpdateSpeedUi() =>
        SpeedValueLbl.Text = _stepMs.ToString(CultureInfo.CurrentCulture) + " ms";

    // ------------------------------------------------------------------ lista

    private void BuildLightsList()
    {
        LightsList.Children.Clear();

        Color cardBackground = AppServices.Theme.IsDark ? Color.FromArgb("#262626") : Colors.White;
        Color border = AppServices.Theme.Border;
        Color textSecondary = AppServices.Theme.TextSecondary;

        foreach (EmergencyLightPattern pattern in EmergencyLightCatalog.All)
        {
            var title = new Label
            {
                Text = AppServices.Loc[pattern.NameKey],
                FontSize = 16,
                FontAttributes = FontAttributes.Bold
            };

            var description = new Label
            {
                Text = AppServices.Loc[pattern.DescriptionKey],
                FontSize = 12,
                TextColor = textSecondary
            };

            var textStack = new VerticalStackLayout
            {
                Spacing = 2,
                VerticalOptions = LayoutOptions.Center
            };
            textStack.Children.Add(title);
            textStack.Children.Add(description);

            var chevron = new Label
            {
                Text = "›",
                FontSize = 22,
                TextColor = textSecondary,
                VerticalOptions = LayoutOptions.Center
            };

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
            content.Add(BuildSwatch(pattern, border), 0, 0);
            content.Add(textStack, 1, 0);
            content.Add(chevron, 2, 0);

            var card = new Border
            {
                Padding = new Thickness(14),
                BackgroundColor = cardBackground,
                Stroke = border,
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = content,
                BindingContext = pattern
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += OnLightTapped;
            card.GestureRecognizers.Add(tap);

            LightsList.Children.Add(card);
        }
    }

    /// <summary>Muestra los colores principales de la luz como una pequeña muestra.</summary>
    private static Border BuildSwatch(EmergencyLightPattern pattern, Color border)
    {
        Color left = pattern.Steps.Select(step => step.Left).FirstOrDefault(color => color is not null) ?? Colors.Black;
        Color right = pattern.Steps.Select(step => step.Right).FirstOrDefault(color => color is not null) ?? Colors.Black;

        var swatch = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            WidthRequest = 44,
            HeightRequest = 28
        };
        swatch.Add(new BoxView { Color = left }, 0, 0);
        swatch.Add(new BoxView { Color = right }, 1, 0);

        return new Border
        {
            Padding = 0,
            Stroke = border,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Content = swatch,
            VerticalOptions = LayoutOptions.Center
        };
    }

    // ------------------------------------------------------------ vista previa

    private async void OnLightTapped(object? sender, TappedEventArgs e)
    {
        if (_isPreviewing || sender is not Border { BindingContext: EmergencyLightPattern pattern })
            return;

        await StartPreviewAsync(pattern);
    }

    private async Task StartPreviewAsync(EmergencyLightPattern pattern)
    {
        if (pattern.Steps.Count == 0)
            return;

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        CancellationToken token = _cts.Token;

        _isPreviewing = true;

        Shell.SetNavBarIsVisible(this, false);
        KeepScreenOn(true);

        SetLights(null, null);
        PreviewOverlay.IsVisible = true;

        try
        {
            // La secuencia se repite en bucle hasta que el usuario sale.
            while (!token.IsCancellationRequested)
            {
                foreach (EmergencyLightStep step in pattern.Steps)
                {
                    SetLights(step.Left, step.Right);

                    int duration = Math.Max(1, (int)Math.Round(_stepMs * step.Units, MidpointRounding.AwayFromZero));
                    await Task.Delay(duration, token);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // El usuario salió de la vista previa.
        }
        catch
        {
            // Cualquier fallo no debe dejar la vista previa encendida.
        }
        finally
        {
            FinishPreview();
        }
    }

    private void SetLights(Color? left, Color? right)
    {
        LeftLight.BackgroundColor = left ?? Colors.Black;
        RightLight.BackgroundColor = right ?? Colors.Black;
    }

    private void StopPreview()
    {
        try
        {
            _cts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // La vista previa ya terminó.
        }
    }

    private void FinishPreview()
    {
        _cts?.Dispose();
        _cts = null;
        _isPreviewing = false;

        SetLights(null, null);
        PreviewOverlay.IsVisible = false;
        Shell.SetNavBarIsVisible(this, true);
        KeepScreenOn(false);
    }

    private void OnOverlayTapped(object? sender, TappedEventArgs e)
    {
        if (_isPreviewing)
            StopPreview();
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

    // --------------------------------------------------------------- opciones

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
