using System.Globalization;
using app.Models;
using app.Services;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Devices;

namespace app.Views;

public partial class EmergencyLightsPage : ContentPage
{
    private const int StepMillisecondsRange =
        EmergencyLightSettings.MaxStepMilliseconds + EmergencyLightSettings.MinStepMilliseconds;

    private int _stepMs = EmergencyLightSettings.DefaultStepMilliseconds;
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

        // Se reconstruye la lista para reflejar cambios de idioma, tema o luces personalizadas.
        BuildLightsList();
        UpdateSpeedUi();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        EmergencyLightSettings.SaveStepMilliseconds(_stepMs);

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
        _stepMs = EmergencyLightSettings.LoadStepMilliseconds();
        SpeedSlider.Value = SliderFromStepMs(_stepMs);
    }

    // El deslizador crece hacia la derecha (más rápido) mientras el valor
    // mostrado es la duración del paso en milisegundos (menor = más rápido).
    private static int StepMsFromSlider(double sliderValue) =>
        StepMillisecondsRange - (int)Math.Round(Math.Clamp(
            sliderValue,
            EmergencyLightSettings.MinStepMilliseconds,
            EmergencyLightSettings.MaxStepMilliseconds));

    private static double SliderFromStepMs(int stepMs) =>
        StepMillisecondsRange - Math.Clamp(
            stepMs,
            EmergencyLightSettings.MinStepMilliseconds,
            EmergencyLightSettings.MaxStepMilliseconds);

    private void OnSpeedChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_initializing)
            return;

        _stepMs = StepMsFromSlider(e.NewValue);
        UpdateSpeedUi();
        EmergencyLightSettings.SaveStepMilliseconds(_stepMs);
    }

    private void UpdateSpeedUi() =>
        SpeedValueLbl.Text = _stepMs.ToString(CultureInfo.CurrentCulture) + " ms";

    // ------------------------------------------------------------------ lista

    private void BuildLightsList()
    {
        LightsList.Children.Clear();
        CustomLightsList.Children.Clear();

        Color cardBackground = AppServices.Theme.IsDark ? Color.FromArgb("#262626") : Colors.White;
        Color border = AppServices.Theme.Border;
        Color textSecondary = AppServices.Theme.TextSecondary;

        foreach (EmergencyLightPattern pattern in EmergencyLightCatalog.All)
        {
            var card = BuildLightCard(
                AppServices.Loc[pattern.NameKey],
                AppServices.Loc[pattern.DescriptionKey],
                pattern.Steps,
                cardBackground,
                border,
                textSecondary,
                pattern);

            var tap = new TapGestureRecognizer();
            tap.Tapped += OnLightTapped;
            card.GestureRecognizers.Add(tap);

            LightsList.Children.Add(card);
        }

        foreach (CustomLight light in CustomLightStore.GetAll())
            CustomLightsList.Children.Add(BuildCustomLightCard(light, cardBackground, border, textSecondary));

        CustomSection.IsVisible = CustomLightsList.Children.Count > 0;
    }

    private static Border BuildLightCard(
        string titleText,
        string descriptionText,
        IReadOnlyList<EmergencyLightStep> steps,
        Color cardBackground,
        Color border,
        Color textSecondary,
        object bindingContext)
    {
        var textStack = BuildCardText(titleText, descriptionText, textSecondary);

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
        content.Add(BuildSwatch(steps, border), 0, 0);
        content.Add(textStack, 1, 0);
        content.Add(chevron, 2, 0);

        return new Border
        {
            Padding = new Thickness(14),
            BackgroundColor = cardBackground,
            Stroke = border,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = content,
            BindingContext = bindingContext
        };
    }

    private Border BuildCustomLightCard(CustomLight light, Color cardBackground, Color border, Color textSecondary)
    {
        string description = string.Format(
            CultureInfo.CurrentCulture,
            AppServices.Loc["Lights_StepsCount"],
            light.Steps.Count);

        var textStack = BuildCardText(light.Name, description, textSecondary);

        var editButton = new Button
        {
            Text = AppServices.Loc["Common_Edit"],
            FontSize = 12,
            Padding = new Thickness(10, 0),
            MinimumHeightRequest = 36,
            HeightRequest = 36,
            MinimumWidthRequest = 44,
            BackgroundColor = Colors.Transparent,
            TextColor = AppServices.Theme.Accent,
            BorderColor = border,
            BorderWidth = 1,
            CornerRadius = 8,
            VerticalOptions = LayoutOptions.Center,
            BindingContext = light
        };
        editButton.Clicked += OnEditCustomLightClicked;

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
        content.Add(BuildSwatch(light.Steps, border), 0, 0);
        content.Add(textStack, 1, 0);
        content.Add(editButton, 2, 0);

        var card = new Border
        {
            Padding = new Thickness(14),
            BackgroundColor = cardBackground,
            Stroke = border,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = content,
            BindingContext = light
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += OnCustomLightTapped;
        card.GestureRecognizers.Add(tap);

        return card;
    }

    private static VerticalStackLayout BuildCardText(string titleText, string descriptionText, Color textSecondary)
    {
        var title = new Label
        {
            Text = titleText,
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            LineBreakMode = LineBreakMode.TailTruncation
        };

        var description = new Label
        {
            Text = descriptionText,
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
        return textStack;
    }

    /// <summary>Muestra los colores principales de la luz como una pequeña muestra (arriba/abajo).</summary>
    private static Border BuildSwatch(IReadOnlyList<EmergencyLightStep> steps, Color border)
    {
        Color top = steps.Select(step => step.Top).FirstOrDefault(color => color is not null) ?? Colors.Black;
        Color bottom = steps.Select(step => step.Bottom).FirstOrDefault(color => color is not null) ?? Colors.Black;

        var swatch = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Star)
            },
            WidthRequest = 44,
            HeightRequest = 28
        };
        swatch.Add(new BoxView { Color = top }, 0, 0);
        swatch.Add(new BoxView { Color = bottom }, 0, 1);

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

        await StartPreviewAsync(pattern.Steps);
    }

    private async void OnCustomLightTapped(object? sender, TappedEventArgs e)
    {
        if (_isPreviewing || sender is not Border { BindingContext: CustomLight light } || light.Steps.Count == 0)
            return;

        await StartPreviewAsync(light.Steps);
    }

    private async void OnAddCustomClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(CustomLightEditorPage));

    private async void OnEditCustomLightClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: CustomLight light })
            return;

        await Shell.Current.GoToAsync($"{nameof(CustomLightEditorPage)}?id={light.Id}");
    }

    private async Task StartPreviewAsync(IReadOnlyList<EmergencyLightStep> steps)
    {
        if (steps.Count == 0)
            return;

        // Copia de la secuencia para que un cambio en la lista no afecte la reproducción.
        List<EmergencyLightStep> sequence = steps.ToList();

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        CancellationToken token = _cts.Token;

        _isPreviewing = true;

        Shell.SetNavBarIsVisible(this, false);
        KeepScreenOn(true);
        SensorOrientation.Disable();

        SetLights(null, null);
        PreviewOverlay.IsVisible = true;

        try
        {
            // La secuencia se repite en bucle hasta que el usuario sale.
            while (!token.IsCancellationRequested)
            {
                foreach (EmergencyLightStep step in sequence)
                {
                    SetLights(step.Top, step.Bottom);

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

    private void SetLights(Color? top, Color? bottom)
    {
        TopLight.BackgroundColor = top ?? Colors.Black;
        BottomLight.BackgroundColor = bottom ?? Colors.Black;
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
        SensorOrientation.Disable();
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
