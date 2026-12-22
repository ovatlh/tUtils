using System.Globalization;
using app.Services;
using Microsoft.Maui.Controls.Shapes;

namespace app.Views;

/// <summary>
/// Selector de números aleatorios en un rango inclusivo. Permite elegir la
/// cantidad de números por generación y si se permiten repeticiones. El
/// historial vive únicamente en memoria mientras el usuario permanece en la
/// vista y se agrega una entrada por cada clic en Generar.
/// </summary>
public partial class RandomNumberPage : ContentPage
{
    private sealed record RandomHistoryEntry(
        int Number,
        long Min,
        long Max,
        bool AllowRepeats,
        IReadOnlyList<long> Numbers);

    private readonly List<RandomHistoryEntry> _history = new();

    private IReadOnlyList<long> _lastResult = Array.Empty<long>();
    private int _generationCounter;

    public RandomNumberPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;

        MinEntry.Text = "1";
        MaxEntry.Text = "100";
        CountEntry.Text = "1";
        RepeatsSwitch.IsToggled = true;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Se reconstruyen las tarjetas dinámicas para reflejar el tema y el idioma actuales.
        ErrorLbl.IsVisible = false;
        RebuildResult();
        RebuildHistory();
    }

    // ---------------------------------------------------------------- entrada

    private void OnInputTextChanged(object? sender, TextChangedEventArgs e) => HideError();

    private void OnRepeatsToggled(object? sender, ToggledEventArgs e) => HideError();

    private void OnMinCompleted(object? sender, EventArgs e) => MaxEntry.Focus();

    private void OnMaxCompleted(object? sender, EventArgs e) => CountEntry.Focus();

    private void OnCountCompleted(object? sender, EventArgs e) => Generate();

    private void HideError()
    {
        if (ErrorLbl is not null)
            ErrorLbl.IsVisible = false;
    }

    private void ShowError(string message)
    {
        ErrorLbl.Text = message;
        ErrorLbl.IsVisible = true;
    }

    private bool TryReadInput(out long min, out long max, out int count)
    {
        min = 0;
        max = 0;
        count = 0;

        LocalizationService loc = AppServices.Loc;

        if (!RandomNumberPicker.TryParseRangeValue(MinEntry.Text, out min) ||
            !RandomNumberPicker.TryParseRangeValue(MaxEntry.Text, out max))
        {
            ShowError(loc["Random_InvalidRange"]);
            return false;
        }

        if (min > max)
        {
            ShowError(loc["Random_MinGreaterThanMax"]);
            return false;
        }

        if (!TryParseCount(CountEntry.Text, out count))
        {
            ShowError(string.Format(
                CultureInfo.CurrentCulture,
                loc["Random_InvalidCount"],
                RandomNumberPicker.MaxCount));
            return false;
        }

        if (!RepeatsSwitch.IsToggled &&
            !RandomNumberPicker.HasEnoughUniqueNumbers(min, max, count))
        {
            ShowError(string.Format(
                CultureInfo.CurrentCulture,
                loc["Random_NotEnoughUnique"],
                RandomNumberPicker.GetRangeSize(min, max)));
            return false;
        }

        return true;
    }

    private static bool TryParseCount(string? text, out int count) =>
        int.TryParse(
            (text ?? string.Empty).Trim(),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out count) &&
        count >= RandomNumberPicker.MinCount &&
        count <= RandomNumberPicker.MaxCount;

    // ------------------------------------------------------------- generación

    private void OnGenerateClicked(object? sender, EventArgs e) => Generate();

    private void Generate()
    {
        if (!TryReadInput(out long min, out long max, out int count))
            return;

        HideError();

        bool allowRepeats = RepeatsSwitch.IsToggled;

        // Cada generación es independiente: la opción de repetir y la validación
        // solo dependen del rango, la cantidad y la opción actuales. El historial
        // únicamente muestra lo que ha salido y no restringe números entre generaciones.
        IReadOnlyList<long> numbers = RandomNumberPicker.Generate(min, max, count, allowRepeats);

        _lastResult = numbers;
        var entry = new RandomHistoryEntry(
            ++_generationCounter,
            min,
            max,
            allowRepeats,
            numbers);
        _history.Insert(0, entry);

        RebuildResult();

        // Solo se agrega la tarjeta nueva al inicio; reconstruir todo el historial
        // haría que el tiempo de generación creciera con la cantidad de entradas.
        AddHistoryCard(entry);
    }

    private void OnClearHistoryClicked(object? sender, EventArgs e)
    {
        _history.Clear();
        _generationCounter = 0;
        RebuildHistory();
    }

    // -------------------------------------------------------------- resultado

    private void RebuildResult()
    {
        ResultNumbers.Children.Clear();

        bool hasResult = _lastResult.Count > 0;
        ResultEmptyLbl.IsVisible = !hasResult;
        ResultNumbers.IsVisible = hasResult;

        foreach (long value in _lastResult)
            ResultNumbers.Children.Add(BuildNumberChip(value, emphasize: true));
    }

    private static Border BuildNumberChip(long value, bool emphasize)
    {
        ThemeService theme = AppServices.Theme;

        return new Border
        {
            Padding = new Thickness(12, 6),
            Margin = new Thickness(0, 0, 8, 8),
            BackgroundColor = theme.SubtleBackground,
            Stroke = theme.Border,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Content = new Label
            {
                Text = value.ToString(CultureInfo.InvariantCulture),
                FontSize = emphasize ? 18 : 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = theme.TextPrimary
            }
        };
    }

    // --------------------------------------------------------------- historial

    private void AddHistoryCard(RandomHistoryEntry entry)
    {
        HistoryEmptyLbl.IsVisible = false;
        ClearHistoryBtn.IsVisible = true;
        HistoryList.Children.Insert(0, BuildHistoryCard(entry));
    }

    private void RebuildHistory()
    {
        HistoryList.Children.Clear();

        bool hasHistory = _history.Count > 0;
        HistoryEmptyLbl.IsVisible = !hasHistory;
        ClearHistoryBtn.IsVisible = hasHistory;

        foreach (RandomHistoryEntry entry in _history)
            HistoryList.Children.Add(BuildHistoryCard(entry));
    }

    private static Border BuildHistoryCard(RandomHistoryEntry entry)
    {
        ThemeService theme = AppServices.Theme;
        LocalizationService loc = AppServices.Loc;

        var numbersLayout = new FlexLayout
        {
            Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
            AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Start,
            AlignContent = Microsoft.Maui.Layouts.FlexAlignContent.Start
        };

        foreach (long value in entry.Numbers)
            numbersLayout.Children.Add(BuildNumberChip(value, emphasize: false));

        string title = string.Format(
            CultureInfo.CurrentCulture,
            loc["Random_HistoryEntryTitle"],
            entry.Number);
        string mode = loc[entry.AllowRepeats ? "Random_RepeatsOn" : "Random_RepeatsOff"];
        string info = string.Format(
            CultureInfo.CurrentCulture,
            loc["Random_HistoryEntryInfo"],
            entry.Min,
            entry.Max,
            mode);

        var content = new VerticalStackLayout { Spacing = 4 };
        content.Add(new Label
        {
            Text = title,
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = theme.TextPrimary
        });
        content.Add(new Label
        {
            Text = info,
            FontSize = 11,
            TextColor = theme.TextSecondary,
            LineBreakMode = LineBreakMode.WordWrap
        });
        content.Add(numbersLayout);

        return new Border
        {
            Padding = new Thickness(12),
            BackgroundColor = theme.CardBackground,
            Stroke = theme.Border,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Content = content
        };
    }

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
