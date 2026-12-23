using System.Globalization;
using app.Models;
using app.Services;
using app.Ui;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;

namespace app.Views;

/// <summary>
/// Calculadora de áreas: permite elegir una figura geométrica, escribir sus
/// medidas y obtiene el área (o la superficie total en figuras en 3D). Las
/// figuras provienen de <see cref="AreaFigureCatalog"/>, que también aporta el
/// dibujo de guía con el símbolo de cada medida.
/// </summary>
public partial class AreaCalculatorPage : ContentPage
{
    private readonly AreaFigureDrawable _drawable = new();
    private readonly List<InputControl> _inputs = new();

    private AreaFigure? _selectedFigure;
    private bool _restoring;

    private sealed record InputControl(AreaParameter Parameter, Entry Entry);

    public AreaCalculatorPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;
        DiagramView.Drawable = _drawable;

        BuildFigureButtons();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Se reconstruyen los controles para reflejar temas e idioma actuales.
        BuildFigureButtons();

        if (_selectedFigure is null)
        {
            FormSection.IsVisible = false;
            SelectHintLbl.IsVisible = true;
            return;
        }

        Dictionary<string, string> values = CaptureInputValues();

        FormSection.IsVisible = true;
        SelectHintLbl.IsVisible = false;
        _drawable.Figure = _selectedFigure;

        ApplySelectedFigureTexts(_selectedFigure);
        BuildInputs(_selectedFigure, values);
        UpdateResult();
        DiagramView.Invalidate();
    }

    private void ApplySelectedFigureTexts(AreaFigure figure)
    {
        FigureTitleLbl.Text = AppServices.Loc[figure.NameKey];
        FormulaLbl.Text = figure.Formula;
        VolumeCard.IsVisible = figure.HasVolume;
        VolumeFormulaLbl.Text = figure.VolumeFormula ?? string.Empty;
        VolumeResultLbl.Text = "—";
    }

    // -------------------------------------------------------- selección figura

    private void BuildFigureButtons()
    {
        FiguresFlex.Children.Clear();
        LocalizationService loc = AppServices.Loc;

        foreach (AreaFigure figure in AreaFigureCatalog.All)
        {
            var button = new Button
            {
                Text = loc[figure.NameKey],
                BindingContext = figure,
                FontSize = 13,
                Padding = new Thickness(8, 10),
                MinimumHeightRequest = 44,
                BackgroundColor = Colors.Transparent,
                BorderWidth = 1,
                CornerRadius = 8
            };

            button.Clicked += OnFigureClicked;
            FlexLayout.SetBasis(button, new FlexBasis(0.48f, true));
            button.Margin = new Thickness(0, 0, 0, 8);
            FiguresFlex.Children.Add(button);
        }

        RefreshFigureSelection();
    }

    private void OnFigureClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: AreaFigure figure })
            return;

        if (ReferenceEquals(_selectedFigure, figure))
            return;

        _selectedFigure = figure;
        _drawable.Figure = figure;

        FormSection.IsVisible = true;
        SelectHintLbl.IsVisible = false;

        ApplySelectedFigureTexts(figure);

        BuildInputs(figure, existingValues: null);
        RefreshFigureSelection();
        UpdateResult();
        DiagramView.Invalidate();

        Dispatcher.Dispatch(async () =>
        {
            try
            {
                await PageScroll.ScrollToAsync(FormSection, ScrollToPosition.Start, true);
            }
            catch (Exception)
            {
                // Si la vista todavía no está montada, se omite el desplazamiento.
            }
        });
    }

    private void RefreshFigureSelection()
    {
        foreach (IView child in FiguresFlex.Children)
        {
            if (child is Button button && button.BindingContext is AreaFigure figure)
                ChoiceButton.SetSelected(button, ReferenceEquals(figure, _selectedFigure));
        }
    }

    // ------------------------------------------------------------- formulario

    private Dictionary<string, string> CaptureInputValues()
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (InputControl input in _inputs)
            values[input.Parameter.Id] = input.Entry.Text ?? string.Empty;

        return values;
    }

    private void BuildInputs(AreaFigure figure, IReadOnlyDictionary<string, string>? existingValues)
    {
        _restoring = true;
        try
        {
            InputsGrid.Children.Clear();
            InputsGrid.RowDefinitions.Clear();
            _inputs.Clear();

            int count = figure.Parameters.Count;
            int rows = (count + 1) / 2;

            for (int row = 0; row < rows; row++)
                InputsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            bool spanLast = count % 2 == 1;
            ThemeService theme = AppServices.Theme;
            LocalizationService loc = AppServices.Loc;

            for (int index = 0; index < count; index++)
            {
                AreaParameter parameter = figure.Parameters[index];

                var label = new Label
                {
                    Text = string.Format(
                        CultureInfo.CurrentCulture,
                        "{0} ({1})",
                        loc[parameter.LabelKey],
                        parameter.Symbol),
                    FontSize = 12,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = theme.TextSecondary,
                    LineBreakMode = LineBreakMode.WordWrap
                };

                var entry = new Entry
                {
                    Keyboard = Keyboard.Text,
                    IsSpellCheckEnabled = false,
                    IsTextPredictionEnabled = false,
                    FontSize = 16,
                    HorizontalTextAlignment = TextAlignment.End,
                    Placeholder = "0",
                    ReturnType = index == count - 1 ? ReturnType.Done : ReturnType.Next
                };

                if (existingValues is not null &&
                    existingValues.TryGetValue(parameter.Id, out string? value))
                {
                    entry.Text = value;
                }

                entry.TextChanged += OnInputChanged;

                var border = new Border
                {
                    Padding = new Thickness(8, 0),
                    BackgroundColor = theme.InputBackground,
                    Stroke = theme.Border,
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = 10 },
                    Content = entry
                };

                var field = new VerticalStackLayout { Spacing = 4 };
                field.Add(label);
                field.Add(border);

                Grid.SetRow(field, index / 2);
                Grid.SetColumn(field, index % 2);

                if (spanLast && index == count - 1)
                    Grid.SetColumnSpan(field, 2);

                InputsGrid.Children.Add(field);
                _inputs.Add(new InputControl(parameter, entry));
            }
        }
        finally
        {
            _restoring = false;
        }
    }

    private void OnInputChanged(object? sender, TextChangedEventArgs e)
    {
        if (_restoring)
            return;

        UpdateResult();
    }

    // ---------------------------------------------------------------- cálculo

    private void UpdateResult()
    {
        LocalizationService loc = AppServices.Loc;

        if (_selectedFigure is null)
            return;

        foreach (InputControl input in _inputs)
        {
            if (string.IsNullOrWhiteSpace(input.Entry.Text))
            {
                ShowEmpty();
                return;
            }
        }

        var values = new Dictionary<string, double>(StringComparer.Ordinal);

        foreach (InputControl input in _inputs)
        {
            if (!AreaCalculator.TryParsePositiveNumber(input.Entry.Text, out double value))
            {
                ShowError(loc["Area_InvalidInput"]);
                return;
            }

            values[input.Parameter.Id] = value;
        }

        string? validationKey = _selectedFigure.Validate?.Invoke(values);
        if (validationKey is not null)
        {
            ShowError(loc[validationKey]);
            return;
        }

        double result;

        try
        {
            result = _selectedFigure.Calculate(values);
        }
        catch (Exception)
        {
            ShowError(loc["Area_InvalidResult"]);
            return;
        }

        if (!double.IsFinite(result) || result < 0)
        {
            ShowError(loc["Area_InvalidResult"]);
            return;
        }

        double? volume = null;

        if (_selectedFigure.CalculateVolume is not null)
        {
            try
            {
                volume = _selectedFigure.CalculateVolume(values);
            }
            catch (Exception)
            {
                ShowError(loc["Area_InvalidResult"]);
                return;
            }

            if (!double.IsFinite(volume.Value) || volume.Value < 0)
            {
                ShowError(loc["Area_InvalidResult"]);
                return;
            }
        }

        ResultLbl.Text = string.Format(
            CultureInfo.CurrentCulture,
            loc["Area_ResultFormat"],
            AreaCalculator.FormatNumber(result),
            loc["Area_UnitSquare"]);

        VolumeResultLbl.Text = volume is double volumeValue
            ? string.Format(
                CultureInfo.CurrentCulture,
                loc["Area_ResultFormat"],
                AreaCalculator.FormatNumber(volumeValue),
                loc["Area_VolumeUnitCube"])
            : "—";

        EmptyLbl.IsVisible = false;
        ErrorLbl.IsVisible = false;
    }

    private void ShowEmpty()
    {
        ResultLbl.Text = "—";
        VolumeResultLbl.Text = "—";
        EmptyLbl.IsVisible = true;
        ErrorLbl.IsVisible = false;
    }

    private void ShowError(string message)
    {
        ResultLbl.Text = "—";
        VolumeResultLbl.Text = "—";
        EmptyLbl.IsVisible = false;
        ErrorLbl.Text = message;
        ErrorLbl.IsVisible = true;
    }

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
