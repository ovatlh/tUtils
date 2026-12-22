using System.Globalization;
using app.Models;
using app.Services;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Devices;

namespace app.Views;

public partial class CustomLightsPage : ContentPage
{
    private const double StepMillisecondsRange =
        GridLightSettings.MaxStepMilliseconds + GridLightSettings.MinStepMilliseconds;

    private double _stepMs = GridLightSettings.DefaultStepMilliseconds;
    private bool _isPreviewing;
    private bool _initializing = true;
    private bool _syncingSpeed;
    private CancellationTokenSource? _cts;
    private BoxView[]? _previewCells;

    public CustomLightsPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;

        LoadSpeed();
        _initializing = false;
        BuildLightsList();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Se reconstruye la lista para reflejar cambios de idioma, tema o luces personalizadas.
        BuildLightsList();
        SetSpeedEntryText(FormatSpeed(_stepMs));
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        GridLightSettings.SaveStepMilliseconds(_stepMs);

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
        _stepMs = GridLightSettings.LoadStepMilliseconds();
        SpeedSlider.Value = SliderFromStepMs(_stepMs);
        SetSpeedEntryText(FormatSpeed(_stepMs));
    }

    // El deslizador crece hacia la derecha (más rápido) mientras el valor
    // mostrado es la duración del paso en milisegundos (menor = más rápido).
    private static double StepMsFromSlider(double sliderValue) =>
        StepMillisecondsRange - Math.Clamp(
            sliderValue,
            GridLightSettings.MinStepMilliseconds,
            GridLightSettings.MaxStepMilliseconds);

    private static double SliderFromStepMs(double stepMs) =>
        StepMillisecondsRange - Math.Clamp(
            stepMs,
            GridLightSettings.MinStepMilliseconds,
            GridLightSettings.MaxStepMilliseconds);

    private static string FormatSpeed(double stepMs) =>
        stepMs.ToString("0.###", CultureInfo.CurrentCulture);

    private void OnSpeedChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_initializing || _syncingSpeed)
            return;

        _stepMs = StepMsFromSlider(e.NewValue);
        SpeedErrorLbl.IsVisible = false;
        SetSpeedEntryText(FormatSpeed(_stepMs));
        GridLightSettings.SaveStepMilliseconds(_stepMs);
    }

    private void OnSpeedEntryTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_initializing || _syncingSpeed)
            return;

        SpeedErrorLbl.IsVisible = false;

        // Mientras se escribe se aplica en cuanto el número es válido; el valor
        // puede quedar fuera del rango del deslizador (mayor o menor).
        if (GridLightSettings.TryParseStepMilliseconds(SpeedEntry.Text, out double value))
        {
            _stepMs = value;
            SyncSliderToSpeed();
            GridLightSettings.SaveStepMilliseconds(_stepMs);
        }
    }

    private void OnSpeedEntryCompleted(object? sender, EventArgs e) => CommitSpeedEntry();

    private void OnSpeedEntryUnfocused(object? sender, FocusEventArgs e) => CommitSpeedEntry();

    private void CommitSpeedEntry()
    {
        if (_initializing || _syncingSpeed)
            return;

        if (GridLightSettings.TryParseStepMilliseconds(SpeedEntry.Text, out double value))
        {
            _stepMs = value;
            SpeedErrorLbl.IsVisible = false;
            SyncSliderToSpeed();
            SetSpeedEntryText(FormatSpeed(_stepMs));
            GridLightSettings.SaveStepMilliseconds(_stepMs);
        }
        else
        {
            SpeedErrorLbl.Text = AppServices.Loc["CustomLights_InvalidSpeed"];
            SpeedErrorLbl.IsVisible = true;
            SetSpeedEntryText(FormatSpeed(_stepMs));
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
        double sliderValue = SliderFromStepMs(_stepMs);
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

    // ------------------------------------------------------------------ lista

    private void BuildLightsList()
    {
        LightsList.Children.Clear();
        CustomLightsList.Children.Clear();

        Color cardBackground = AppServices.Theme.CardBackground;
        Color border = AppServices.Theme.Border;
        Color textSecondary = AppServices.Theme.TextSecondary;

        foreach (GridLightPattern pattern in GridLightCatalog.All)
        {
            var card = BuildLightCard(
                AppServices.Loc[pattern.NameKey],
                AppServices.Loc[pattern.DescriptionKey],
                pattern.Columns,
                pattern.Rows,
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

        foreach (CustomGridLight light in GridLightStore.GetAll())
            CustomLightsList.Children.Add(BuildCustomLightCard(light, cardBackground, border, textSecondary));

        CustomSection.IsVisible = CustomLightsList.Children.Count > 0;
    }

    private static Border BuildLightCard(
        string titleText,
        string descriptionText,
        int columns,
        int rows,
        IReadOnlyList<GridLightStep> steps,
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
        content.Add(BuildSwatch(columns, rows, steps, border), 0, 0);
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

    private Border BuildCustomLightCard(
        CustomGridLight light,
        Color cardBackground,
        Color border,
        Color textSecondary)
    {
        string description = string.Format(
            CultureInfo.CurrentCulture,
            AppServices.Loc["CustomLights_Info"],
            light.Columns,
            light.Rows,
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
        content.Add(BuildSwatch(light.Columns, light.Rows, light.Steps, border), 0, 0);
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
            TextColor = textSecondary,
            LineBreakMode = LineBreakMode.WordWrap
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

    /// <summary>
    /// Muestra una miniatura de la cuadrícula con el primer color visible de
    /// cada celda a lo largo de la secuencia.
    /// </summary>
    private static Border BuildSwatch(
        int columns,
        int rows,
        IReadOnlyList<GridLightStep> steps,
        Color border)
    {
        columns = Math.Clamp(columns, GridLightLimits.MinColumns, GridLightLimits.MaxColumns);
        rows = Math.Clamp(rows, GridLightLimits.MinRows, GridLightLimits.MaxRows);

        var grid = new Grid
        {
            WidthRequest = 44,
            HeightRequest = 34,
            ColumnSpacing = 1,
            RowSpacing = 1
        };

        for (int r = 0; r < rows; r++)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        for (int c = 0; c < columns; c++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        for (int index = 0; index < columns * rows; index++)
        {
            int row = index / columns;
            int column = index % columns;
            grid.Add(new BoxView { Color = FirstVisibleColor(index, steps) }, column, row);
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

    private static Color FirstVisibleColor(int cellIndex, IReadOnlyList<GridLightStep> steps)
    {
        foreach (GridLightStep step in steps)
        {
            if (cellIndex >= step.Cells.Count)
                continue;

            Color color = step.Cells[cellIndex];
            if (color.Alpha > 0 && (color.Red > 0 || color.Green > 0 || color.Blue > 0))
                return color;
        }

        return Colors.Black;
    }

    // ------------------------------------------------------------ vista previa

    private async void OnLightTapped(object? sender, TappedEventArgs e)
    {
        if (_isPreviewing || sender is not Border { BindingContext: GridLightPattern pattern })
            return;

        await StartPreviewAsync(pattern.Columns, pattern.Rows, pattern.Gap, pattern.Steps);
    }

    private async void OnCustomLightTapped(object? sender, TappedEventArgs e)
    {
        if (_isPreviewing || sender is not Border { BindingContext: CustomGridLight light } || light.Steps.Count == 0)
            return;

        await StartPreviewAsync(light.Columns, light.Rows, light.Gap, light.Steps);
    }

    private async void OnAddCustomClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(GridLightEditorPage));

    private async void OnEditCustomLightClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: CustomGridLight light })
            return;

        await Shell.Current.GoToAsync($"{nameof(GridLightEditorPage)}?id={light.Id}");
    }

    private async Task StartPreviewAsync(
        int columns,
        int rows,
        double gap,
        IReadOnlyList<GridLightStep> steps)
    {
        if (steps.Count == 0)
            return;

        // Copia de la secuencia para que un cambio en la lista no afecte la reproducción.
        List<GridLightStep> sequence = steps
            .Select(step => new GridLightStep(step.Cells.ToArray(), step.Units))
            .ToList();

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        CancellationToken token = _cts.Token;

        _isPreviewing = true;

        Shell.SetNavBarIsVisible(this, false);
        KeepScreenOn(true);
        SensorOrientation.Enable();

        BuildPreviewGrid(columns, rows, gap);

        try
        {
            PreviewOverlay.IsVisible = true;

            // La secuencia se repite en bucle hasta que el usuario sale.
            while (!token.IsCancellationRequested)
            {
                foreach (GridLightStep step in sequence)
                {
                    ApplyPreviewStep(step.Cells);

                    int duration = ScaleDuration(_stepMs, step.Units);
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

    private void BuildPreviewGrid(int columns, int rows, double gap)
    {
        columns = Math.Clamp(columns, GridLightLimits.MinColumns, GridLightLimits.MaxColumns);
        rows = Math.Clamp(rows, GridLightLimits.MinRows, GridLightLimits.MaxRows);
        gap = double.IsNaN(gap) || double.IsInfinity(gap)
            ? GridLightLimits.DefaultGap
            : Math.Clamp(gap, GridLightLimits.MinGap, GridLightLimits.MaxGap);

        PreviewGrid.Children.Clear();
        PreviewGrid.RowDefinitions.Clear();
        PreviewGrid.ColumnDefinitions.Clear();
        PreviewGrid.RowSpacing = gap;
        PreviewGrid.ColumnSpacing = gap;

        for (int r = 0; r < rows; r++)
            PreviewGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        for (int c = 0; c < columns; c++)
            PreviewGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        _previewCells = new BoxView[columns * rows];

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                var cell = new BoxView { Color = Colors.Black };
                PreviewGrid.Add(cell, c, r);
                _previewCells[r * columns + c] = cell;
            }
        }
    }

    private void ApplyPreviewStep(IReadOnlyList<Color> cells)
    {
        if (_previewCells is null)
            return;

        for (int i = 0; i < _previewCells.Length; i++)
            _previewCells[i].Color = i < cells.Count ? cells[i] : Colors.Black;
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

        _previewCells = null;
        PreviewGrid.Children.Clear();
        PreviewGrid.RowDefinitions.Clear();
        PreviewGrid.ColumnDefinitions.Clear();
        PreviewOverlay.IsVisible = false;
        Shell.SetNavBarIsVisible(this, true);
        SensorOrientation.Disable();
        KeepScreenOn(false);
    }

    private static int ScaleDuration(double baseStepMs, double units)
    {
        double raw = baseStepMs * units;
        if (double.IsNaN(raw) || double.IsInfinity(raw) || raw >= int.MaxValue)
            return int.MaxValue;
        if (raw <= 1)
            return 1;

        return (int)Math.Round(raw, MidpointRounding.AwayFromZero);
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
