using System.Collections.ObjectModel;
using System.Globalization;
using app.Models;
using app.Services;

namespace app.Views;

public partial class UnitConverterPage : ContentPage
{
    private readonly ObservableCollection<UnitConversionItem> _conversions = new();
    private string _appliedLanguage = string.Empty;
    private bool _suppressCategoryEvents = true;
    private bool _suppressSourceEvents = true;

    public UnitConverterPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;

        BindableLayout.SetItemsSource(ConversionsList, _conversions);

        RefreshCategoryPicker(0);
        RefreshSourcePicker(CurrentCategory, CurrentCategory.BaseUnitIndex);
        UpdateEmptyHint();
        _appliedLanguage = AppServices.Loc.CurrentLanguage.Code;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        string language = AppServices.Loc.CurrentLanguage.Code;
        if (!string.Equals(language, _appliedLanguage, StringComparison.OrdinalIgnoreCase))
        {
            _appliedLanguage = language;

            int categoryIndex = Math.Max(0, CategoryPicker.SelectedIndex);
            int sourceIndex = Math.Max(0, SourcePicker.SelectedIndex);

            RefreshCategoryPicker(categoryIndex);
            RefreshSourcePicker(CurrentCategory, sourceIndex);

            foreach (UnitConversionItem item in _conversions)
                item.RefreshLocalization(AppServices.Loc);
        }
    }

    private UnitCategory CurrentCategory
    {
        get
        {
            int index = CategoryPicker.SelectedIndex;
            return index >= 0 && index < UnitConversion.Categories.Count
                ? UnitConversion.Categories[index]
                : UnitConversion.Categories[0];
        }
    }

    /// <summary>Unidad en la que se interpreta el número escrito por el usuario.</summary>
    private UnitDefinition CurrentSourceUnit
    {
        get
        {
            UnitCategory category = CurrentCategory;
            int index = SourcePicker.SelectedIndex;
            return index >= 0 && index < category.Units.Count
                ? category.Units[index]
                : category.BaseUnit;
        }
    }

    private void RefreshCategoryPicker(int selectedIndex)
    {
        _suppressCategoryEvents = true;

        IReadOnlyList<UnitCategory> categories = UnitConversion.Categories;
        CategoryPicker.ItemsSource = categories
            .Select(category => category.DisplayName(AppServices.Loc))
            .ToList();
        CategoryPicker.SelectedIndex = Math.Clamp(selectedIndex, 0, categories.Count - 1);

        _suppressCategoryEvents = false;
    }

    private void RefreshSourcePicker(UnitCategory category, int selectedIndex)
    {
        _suppressSourceEvents = true;

        SourcePicker.ItemsSource = category.Units
            .Select(unit => unit.DisplayName(AppServices.Loc))
            .ToList();
        SourcePicker.SelectedIndex = Math.Clamp(selectedIndex, 0, category.Units.Count - 1);

        _suppressSourceEvents = false;
    }

    private void OnCategoryChanged(object? sender, EventArgs e)
    {
        if (_suppressCategoryEvents)
            return;

        // Las unidades dependen de la magnitud; se reinicia la lista y la
        // unidad de origen vuelve a la unidad base de la nueva magnitud.
        _conversions.Clear();
        ErrorLbl.IsVisible = false;
        RefreshSourcePicker(CurrentCategory, CurrentCategory.BaseUnitIndex);
        UpdateEmptyHint();
    }

    private void OnSourceChanged(object? sender, EventArgs e)
    {
        if (_suppressSourceEvents)
            return;

        // Las conversiones ya agregadas se recalculan desde la nueva unidad de origen.
        UnitDefinition sourceUnit = CurrentSourceUnit;
        foreach (UnitConversionItem item in _conversions)
            item.SourceUnit = sourceUnit;
    }

    private void OnNumberChanged(object? sender, TextChangedEventArgs e)
    {
        if (ErrorLbl.IsVisible)
            ErrorLbl.IsVisible = false;

        double? input = TryGetInputValue(out double value) ? value : null;
        foreach (UnitConversionItem item in _conversions)
            item.InputValue = input;
    }

    private void OnAddConversionClicked(object? sender, EventArgs e)
    {
        if (!TryGetInputValue(out double value))
        {
            ErrorLbl.Text = AppServices.Loc["UnitConv_InvalidNumber"];
            ErrorLbl.IsVisible = true;
            return;
        }

        ErrorLbl.IsVisible = false;

        UnitCategory category = CurrentCategory;
        UnitDefinition sourceUnit = CurrentSourceUnit;
        var item = new UnitConversionItem(
            category,
            sourceUnit,
            DefaultTargetIndex(category, sourceUnit),
            AppServices.Loc)
        {
            InputValue = value
        };

        _conversions.Add(item);
        UpdateEmptyHint();
    }

    private void OnRemoveConversionClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: UnitConversionItem item })
            _conversions.Remove(item);

        UpdateEmptyHint();
    }

    private static int DefaultTargetIndex(UnitCategory category, UnitDefinition sourceUnit)
    {
        // Si el origen no es la unidad base, convertir por defecto a la base;
        // si ya es la base, elegir la primera unidad distinta.
        if (!ReferenceEquals(sourceUnit, category.BaseUnit))
            return category.BaseUnitIndex;

        for (int i = 0; i < category.Units.Count; i++)
        {
            if (!ReferenceEquals(category.Units[i], sourceUnit))
                return i;
        }

        return 0;
    }

    private bool TryGetInputValue(out double value)
    {
        value = 0;

        string text = (NumberEntry.Text ?? string.Empty).Trim();
        if (text.Length == 0)
            return false;

        const NumberStyles styles = NumberStyles.Float;
        bool parsed =
            double.TryParse(text, styles, CultureInfo.CurrentCulture, out value) ||
            double.TryParse(text, styles, CultureInfo.InvariantCulture, out value);

        if (!parsed || !double.IsFinite(value))
        {
            value = 0;
            return false;
        }

        return true;
    }

    private void UpdateEmptyHint() => EmptyHintLbl.IsVisible = _conversions.Count == 0;

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
