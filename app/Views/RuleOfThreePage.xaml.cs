using System.Globalization;
using app.Services;

namespace app.Views;

/// <summary>
/// Calculadora de la regla de tres simple: el usuario escribe tres valores de
/// una proporción (A es a B como C es a X) y se calcula el cuarto valor X.
/// </summary>
public partial class RuleOfThreePage : ContentPage
{
    public RuleOfThreePage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;

        UpdateResult();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Se recalculan los textos visibles para reflejar el idioma actual.
        UpdateResult();
    }

    private void OnInputChanged(object? sender, TextChangedEventArgs e) => UpdateResult();

    private void UpdateResult()
    {
        LocalizationService loc = AppServices.Loc;

        string aText = ValueAEntry.Text ?? string.Empty;
        string bText = ValueBEntry.Text ?? string.Empty;
        string cText = ValueCEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(aText) ||
            string.IsNullOrWhiteSpace(bText) ||
            string.IsNullOrWhiteSpace(cText))
        {
            ResultInlineLbl.Text = "—";
            ResultLbl.Text = "—";
            DetailLbl.IsVisible = false;
            EmptyLbl.IsVisible = true;
            ErrorLbl.IsVisible = false;
            return;
        }

        if (!RuleOfThreeCalculator.TryParseNumber(aText, out double a) ||
            !RuleOfThreeCalculator.TryParseNumber(bText, out double b) ||
            !RuleOfThreeCalculator.TryParseNumber(cText, out double c))
        {
            ShowError(loc["RuleOfThree_Invalid"]);
            return;
        }

        if (a == 0)
        {
            ShowError(loc["RuleOfThree_Zero"]);
            return;
        }

        if (!RuleOfThreeCalculator.TrySolve(a, b, c, out double x))
        {
            ShowError(loc["RuleOfThree_InvalidResult"]);
            return;
        }

        string result = RuleOfThreeCalculator.FormatNumber(x);

        ResultInlineLbl.Text = result;
        ResultLbl.Text = result;
        DetailLbl.Text = string.Format(
            CultureInfo.CurrentCulture,
            loc["RuleOfThree_Expression"],
            RuleOfThreeCalculator.FormatNumber(b),
            RuleOfThreeCalculator.FormatNumber(c),
            RuleOfThreeCalculator.FormatNumber(a));
        DetailLbl.IsVisible = true;
        EmptyLbl.IsVisible = false;
        ErrorLbl.IsVisible = false;
    }

    private void ShowError(string message)
    {
        ResultInlineLbl.Text = "—";
        ResultLbl.Text = "—";
        DetailLbl.IsVisible = false;
        EmptyLbl.IsVisible = false;
        ErrorLbl.Text = message;
        ErrorLbl.IsVisible = true;
    }

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
