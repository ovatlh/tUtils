using System.Globalization;
using app.Services;

namespace app.Views;

/// <summary>
/// Calculadora de relaciones de aspecto: obtiene la relación simplificada de
/// un ancho y un alto, y calcula un lado a partir del otro manteniendo una
/// relación de aspecto escrita por el usuario.
/// </summary>
public partial class AspectRatioPage : ContentPage
{
    private enum ResizeAnchor
    {
        None,
        Width,
        Height
    }

    private bool _updating;
    private ResizeAnchor _anchor = ResizeAnchor.None;

    public AspectRatioPage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;

        _updating = true;
        RatioWidthEntry.Text = "16";
        RatioHeightEntry.Text = "9";
        _updating = false;

        UpdateRatioSection();
        UpdateResizeSection();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Se recalculan los textos visibles para reflejar el idioma actual.
        UpdateRatioSection();
        UpdateResizeSection();
    }

    // ------------------------------------------------ relación de aspecto

    private void OnSourceInputChanged(object? sender, TextChangedEventArgs e)
    {
        if (_updating)
            return;

        UpdateRatioSection();
    }

    private void UpdateRatioSection()
    {
        LocalizationService loc = AppServices.Loc;

        string widthText = SourceWidthEntry.Text ?? string.Empty;
        string heightText = SourceHeightEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(widthText) || string.IsNullOrWhiteSpace(heightText))
        {
            RatioResultLbl.Text = "—";
            RatioDetailLbl.Text = loc["AspectRatio_RatioEmpty"];
            RatioDetailLbl.IsVisible = true;
            RatioErrorLbl.IsVisible = false;
            return;
        }

        if (!AspectRatioCalculator.TryParsePositiveNumber(widthText, out double width) ||
            !AspectRatioCalculator.TryParsePositiveNumber(heightText, out double height) ||
            !AspectRatioCalculator.TrySimplify(width, height, out AspectRatio ratio))
        {
            RatioResultLbl.Text = "—";
            RatioDetailLbl.IsVisible = false;
            ShowError(RatioErrorLbl, loc["AspectRatio_RatioInvalid"]);
            return;
        }

        RatioResultLbl.Text = string.Format(
            CultureInfo.InvariantCulture,
            "{0}:{1}",
            ratio.Width,
            ratio.Height);

        double decimalRatio = width / height;
        if (double.IsFinite(decimalRatio) && decimalRatio > 0)
        {
            RatioDetailLbl.Text = string.Format(
                CultureInfo.CurrentCulture,
                loc["AspectRatio_DecimalRatio"],
                AspectRatioCalculator.FormatNumber(decimalRatio));
            RatioDetailLbl.IsVisible = true;
        }
        else
        {
            RatioDetailLbl.IsVisible = false;
        }

        RatioErrorLbl.IsVisible = false;
    }

    // ------------------------------------------------ calcular resolución

    private void OnRatioInputChanged(object? sender, TextChangedEventArgs e)
    {
        if (_updating)
            return;

        UpdateResizeSection();
    }

    private void OnResizeWidthTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_updating)
            return;

        _anchor = ResizeAnchor.Width;
        UpdateResizeSection();
    }

    private void OnResizeHeightTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_updating)
            return;

        _anchor = ResizeAnchor.Height;
        UpdateResizeSection();
    }

    private void UpdateResizeSection()
    {
        LocalizationService loc = AppServices.Loc;

        if (!TryReadResizeRatio(out double ratioWidth, out double ratioHeight))
        {
            ResizeResultLbl.Text = "—";
            ResizeEmptyLbl.IsVisible = false;
            ShowError(ResizeErrorLbl, loc["AspectRatio_ResizeRatioInvalid"]);
            return;
        }

        if (_anchor == ResizeAnchor.None)
        {
            ShowResizeEmpty();
            return;
        }

        string anchorText = _anchor == ResizeAnchor.Width
            ? ResizeWidthEntry.Text ?? string.Empty
            : ResizeHeightEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(anchorText))
        {
            ClearOtherResizeSide();
            ShowResizeEmpty();
            return;
        }

        if (!AspectRatioCalculator.TryParsePositiveNumber(anchorText, out double anchorValue))
        {
            ResizeResultLbl.Text = "—";
            ResizeEmptyLbl.IsVisible = false;
            ShowError(ResizeErrorLbl, loc["AspectRatio_ResizeInvalid"]);
            return;
        }

        double width;
        double height;

        if (_anchor == ResizeAnchor.Width)
        {
            if (!AspectRatioCalculator.TryScaleFromWidth(
                    ratioWidth,
                    ratioHeight,
                    anchorValue,
                    out height))
            {
                ShowResizeInvalid();
                return;
            }

            width = anchorValue;
            SetResizeText(ResizeHeightEntry, AspectRatioCalculator.FormatNumber(height));
        }
        else
        {
            if (!AspectRatioCalculator.TryScaleFromHeight(
                    ratioWidth,
                    ratioHeight,
                    anchorValue,
                    out width))
            {
                ShowResizeInvalid();
                return;
            }

            height = anchorValue;
            SetResizeText(ResizeWidthEntry, AspectRatioCalculator.FormatNumber(width));
        }

        ResizeErrorLbl.IsVisible = false;
        ResizeEmptyLbl.IsVisible = false;
        ResizeResultLbl.Text = string.Format(
            CultureInfo.CurrentCulture,
            loc["AspectRatio_ResultFormat"],
            AspectRatioCalculator.FormatNumber(width),
            AspectRatioCalculator.FormatNumber(height));
    }

    private bool TryReadResizeRatio(out double ratioWidth, out double ratioHeight)
    {
        ratioWidth = 0;
        ratioHeight = 0;

        return AspectRatioCalculator.TryParsePositiveNumber(RatioWidthEntry.Text, out ratioWidth) &&
               AspectRatioCalculator.TryParsePositiveNumber(RatioHeightEntry.Text, out ratioHeight);
    }

    private void SetResizeText(Entry entry, string text)
    {
        _updating = true;
        try
        {
            entry.Text = text;
        }
        finally
        {
            _updating = false;
        }
    }

    private void ClearOtherResizeSide()
    {
        if (_anchor == ResizeAnchor.Width)
            SetResizeText(ResizeHeightEntry, string.Empty);
        else if (_anchor == ResizeAnchor.Height)
            SetResizeText(ResizeWidthEntry, string.Empty);
    }

    private void ShowResizeEmpty()
    {
        ResizeResultLbl.Text = "—";
        ResizeErrorLbl.IsVisible = false;
        ResizeEmptyLbl.IsVisible = true;
    }

    private void ShowResizeInvalid()
    {
        ResizeResultLbl.Text = "—";
        ResizeEmptyLbl.IsVisible = false;
        ShowError(ResizeErrorLbl, AppServices.Loc["AspectRatio_ResizeInvalid"]);
    }

    private static void ShowError(Label label, string message)
    {
        label.Text = message;
        label.IsVisible = true;
    }

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
