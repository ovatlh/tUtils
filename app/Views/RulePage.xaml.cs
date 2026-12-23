using System.Globalization;
using app.Models;
using app.Services;
using app.Ui;

namespace app.Views;

public partial class RulePage : ContentPage
{
    private const double MinScale = 10;
    private const double MaxScale = 400;
    private const float FallbackViewHeight = 844f;

    private readonly RulerDrawable _drawable = new();

    private bool _loaded;
    private bool _isCalibrating;
    private bool _guidesLocked;
    private bool _syncingEntries;
    private double _savedDipPerCm;

    private sealed record ReferenceOption(float Value, string Text);

    public RulePage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;
        RulerView.Drawable = _drawable;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (!_loaded)
        {
            _loaded = true;
            LoadCalibration();
        }

        RefreshChoiceButtons();
        RefreshReadout();
        RefreshLockState();

        if (_isCalibrating)
            UpdateScaleInfo();

        RulerView.Invalidate();
    }

    // ---------------------------------------------------------------- carga

    private void LoadCalibration()
    {
        RulerCalibration? calibration = AppServices.Database.GetRulerCalibration();

        _savedDipPerCm = calibration is { DipPerCm: > 0 }
            ? calibration.DipPerCm
            : DefaultDipPerCm();

        string? unit = AppServices.Database.GetSetting(SettingsKeys.RulerUnit);
        _drawable.DipPerCm = (float)_savedDipPerCm;
        _drawable.Unit = unit == "in" ? RulerUnit.Inch : RulerUnit.Cm;
        _drawable.ReferenceValue = DefaultReferenceValue();
        _drawable.CursorDip = null;
        _drawable.HorizontalCursorDip = null;
        _drawable.ShowCalibration = false;

        _isCalibrating = false;
        _guidesLocked = false;
        CalibPanel.IsVisible = false;
        BottomBar.IsVisible = true;
    }

    /// <summary>
    /// Valor inicial aproximado de DIP por centímetro, usado cuando aún no hay
    /// calibración guardada (el usuario puede afinarlo después).
    /// </summary>
    private static double DefaultDipPerCm()
    {
#if ANDROID
        try
        {
            var metrics = Android.App.Application.Context.Resources!.DisplayMetrics!;
            if (metrics.Density > 0 && metrics.Xdpi > 0)
                return metrics.Xdpi / (2.54 * metrics.Density);
        }
        catch
        {
            // Si el sistema no informa la densidad física se usa el valor por defecto.
        }
        return 63;
#elif IOS || MACCATALYST
        return 55;
#elif WINDOWS
        return 37.8;
#else
        return 55;
#endif
    }

    private float ViewHeight => RulerView.Height > 1 ? (float)RulerView.Height : FallbackViewHeight;

    private float ViewWidth => RulerView.Width > 1 ? (float)RulerView.Width : 0f;

    /// <summary>Mayor referencia (en la unidad actual) que cabe a lo largo de la pantalla.</summary>
    private float DefaultReferenceValue()
    {
        float[] candidates = _drawable.Unit == RulerUnit.Cm
            ? new[] { 1f, 2f, 5f, 10f }
            : new[] { 1f, 2f, 3f, 4f };

        float usable = Math.Max(0f, ViewHeight - 40f);

        for (int i = candidates.Length - 1; i >= 0; i--)
        {
            if (_drawable.UnitToDip(candidates[i]) <= usable)
                return candidates[i];
        }

        return candidates[0];
    }

    // ------------------------------------------------------------ lectura

    private void OnRulerPointerPressed(object? sender, PointerEventArgs e) => UpdateCursor(e);

    private void OnRulerPointerMoved(object? sender, PointerEventArgs e) => UpdateCursor(e);

    private void UpdateCursor(PointerEventArgs e)
    {
        if (_guidesLocked)
            return;

        var position = e.GetPosition(RulerView);
        if (position is null)
            return;

        float y = (float)Math.Clamp(position.Value.Y, 0f, ViewHeight);
        float x = (float)position.Value.X;
        if (ViewWidth > 0f)
            x = Math.Clamp(x, 0f, ViewWidth);

        if (_drawable.CursorDip is float currentY &&
            Math.Abs(currentY - y) < 0.5f &&
            _drawable.HorizontalCursorDip is float currentX &&
            Math.Abs(currentX - x) < 0.5f)
        {
            return;
        }

        _drawable.CursorDip = y;
        _drawable.HorizontalCursorDip = x;
        RefreshReadout();
        RulerView.Invalidate();
    }

    private void RefreshReadout()
    {
        _syncingEntries = true;
        try
        {
            VerticalEntry.Text = _drawable.CursorDip is float vertical
                ? FormatEntryValue(vertical)
                : string.Empty;

            HorizontalEntry.Text = _drawable.HorizontalCursorDip is float horizontal
                ? FormatEntryValue(horizontal)
                : string.Empty;
        }
        finally
        {
            _syncingEntries = false;
        }
    }

    private string FormatEntryValue(float dip) =>
        _drawable.DipToUnit(dip).ToString("0.###", CultureInfo.CurrentCulture);

    private void OnVerticalMeasureChanged(object? sender, TextChangedEventArgs e) =>
        ApplyEntryMeasure(VerticalEntry, isVertical: true);

    private void OnHorizontalMeasureChanged(object? sender, TextChangedEventArgs e) =>
        ApplyEntryMeasure(HorizontalEntry, isVertical: false);

    private void ApplyEntryMeasure(Entry entry, bool isVertical)
    {
        if (_syncingEntries || _guidesLocked)
            return;

        string text = (entry.Text ?? string.Empty).Trim();

        if (text.Length == 0)
        {
            if (isVertical)
                _drawable.CursorDip = null;
            else
                _drawable.HorizontalCursorDip = null;

            RulerView.Invalidate();
            return;
        }

        if (!TryParseMeasure(text, out double value))
            return;

        double dip = value * _drawable.CmPerUnit * _drawable.DipPerCm;
        float limit = isVertical ? ViewHeight : ViewWidth;

        if (limit > 0f)
            dip = Math.Clamp(dip, 0d, limit);
        else if (dip < 0d)
            dip = 0d;

        if (!double.IsFinite(dip))
            return;

        float position = (float)dip;

        if (isVertical)
        {
            if (_drawable.CursorDip is float current && Math.Abs(current - position) < 0.0001f)
                return;
            _drawable.CursorDip = position;
        }
        else
        {
            if (_drawable.HorizontalCursorDip is float current && Math.Abs(current - position) < 0.0001f)
                return;
            _drawable.HorizontalCursorDip = position;
        }

        RulerView.Invalidate();
    }

    private static bool TryParseMeasure(string? raw, out double value)
    {
        value = 0;

        string text = (raw ?? string.Empty).Trim();
        if (text.Length == 0)
            return false;

        const NumberStyles styles = NumberStyles.Float;

        if (!double.TryParse(text, styles, CultureInfo.CurrentCulture, out double parsed) &&
            !double.TryParse(text.Replace(',', '.'), styles, CultureInfo.InvariantCulture, out parsed))
        {
            return false;
        }

        if (!double.IsFinite(parsed))
            return false;

        value = parsed;
        return true;
    }

    private void RefreshChoiceButtons()
    {
        ChoiceButton.SetSelected(CmBtn, _drawable.Unit == RulerUnit.Cm);
        ChoiceButton.SetSelected(InBtn, _drawable.Unit == RulerUnit.Inch);

        string unit = _drawable.UnitSymbol;
        VerticalUnitLbl.Text = unit;
        HorizontalUnitLbl.Text = unit;
    }

    // --------------------------------------------------------------- bloqueo

    private void OnLockClicked(object? sender, EventArgs e)
    {
        _guidesLocked = !_guidesLocked;

        if (_guidesLocked)
        {
            VerticalEntry.Unfocus();
            HorizontalEntry.Unfocus();
        }

        RefreshLockState();
    }

    private void RefreshLockState()
    {
        LocalizationService loc = AppServices.Loc;

        LockBtn.Text = _guidesLocked ? loc["Rule_UnlockGuides"] : loc["Rule_LockGuides"];
        ChoiceButton.SetSelected(LockBtn, _guidesLocked);

        VerticalEntry.IsEnabled = !_guidesLocked;
        HorizontalEntry.IsEnabled = !_guidesLocked;
        VerticalEntry.Opacity = _guidesLocked ? 0.6 : 1;
        HorizontalEntry.Opacity = _guidesLocked ? 0.6 : 1;
    }

    // ------------------------------------------------------------- unidades

    private void OnCmClicked(object? sender, EventArgs e) => SetUnit(RulerUnit.Cm);

    private void OnInClicked(object? sender, EventArgs e) => SetUnit(RulerUnit.Inch);

    private void SetUnit(RulerUnit unit)
    {
        if (_drawable.Unit == unit)
            return;

        _drawable.Unit = unit;
        AppServices.Database.SetSetting(SettingsKeys.RulerUnit, unit == RulerUnit.Inch ? "in" : "cm");
        _drawable.ReferenceValue = DefaultReferenceValue();

        RefreshChoiceButtons();
        RefreshReadout();

        if (_isCalibrating)
        {
            BuildReferenceButtons();
            UpdateScaleInfo();
        }

        RulerView.Invalidate();
    }

    // --------------------------------------------------------- calibración

    private void OnCalibrateClicked(object? sender, EventArgs e)
    {
        _isCalibrating = true;
        _drawable.ShowCalibration = true;
        _drawable.ReferenceValue = DefaultReferenceValue();

        BottomBar.IsVisible = false;
        CalibPanel.IsVisible = true;

        BuildReferenceButtons();
        UpdateSliderRange();
        UpdateScaleInfo();
        RulerView.Invalidate();
    }

    private void OnCancelCalibration(object? sender, EventArgs e)
    {
        _drawable.DipPerCm = (float)_savedDipPerCm;
        CloseCalibration();
    }

    private async void OnSaveCalibration(object? sender, EventArgs e)
    {
        _savedDipPerCm = _drawable.DipPerCm;

        AppServices.Database.SaveRulerCalibration(new RulerCalibration
        {
            Id = RulerCalibration.DefaultId,
            DipPerCm = _savedDipPerCm,
            UpdatedAt = DateTime.UtcNow
        });

        CloseCalibration();
        await ShowStatusAsync(AppServices.Loc["Rule_Saved"]);
    }

    private void OnResetClicked(object? sender, EventArgs e) => ApplyScale(DefaultDipPerCm());

    private void CloseCalibration()
    {
        _isCalibrating = false;
        _drawable.ShowCalibration = false;

        CalibPanel.IsVisible = false;
        BottomBar.IsVisible = true;

        RefreshChoiceButtons();
        RefreshReadout();
        RefreshLockState();
        RulerView.Invalidate();
    }

    private void BuildReferenceButtons()
    {
        ReferenceRow.Children.Clear();

        float[] values = _drawable.Unit == RulerUnit.Cm
            ? new[] { 1f, 2f, 5f, 10f }
            : new[] { 1f, 2f, 3f, 4f };

        foreach (float value in values)
        {
            var option = new ReferenceOption(
                value,
                value.ToString(CultureInfo.CurrentCulture) + " " + _drawable.UnitSymbol);

            var button = new Button
            {
                Text = option.Text,
                BindingContext = option,
                FontSize = 13,
                Padding = new Thickness(10, 6),
                MinimumHeightRequest = 36,
                Margin = new Thickness(0, 0, 6, 0)
            };

            button.Clicked += OnReferenceClicked;
            ReferenceRow.Children.Add(button);
        }

        RefreshReferenceButtons();
    }

    private void RefreshReferenceButtons()
    {
        foreach (IView child in ReferenceRow.Children)
        {
            if (child is Button button && button.BindingContext is ReferenceOption option)
                ChoiceButton.SetSelected(button, Math.Abs(option.Value - _drawable.ReferenceValue) < 0.001f);
        }
    }

    private void OnReferenceClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: ReferenceOption option })
            return;

        _drawable.ReferenceValue = option.Value;
        RefreshReferenceButtons();
        RulerView.Invalidate();
    }

    private void OnScaleSliderChanged(object? sender, ValueChangedEventArgs e)
    {
        ExpandSliderRange(e.NewValue);
        ApplyScale(e.NewValue, updateSlider: false);
    }

    private void OnMinusClicked(object? sender, EventArgs e) => ApplyScale(ScaleSlider.Value - 0.1);

    private void OnPlusClicked(object? sender, EventArgs e) => ApplyScale(ScaleSlider.Value + 0.1);

    private void ApplyScale(double value, bool updateSlider = true)
    {
        value = Math.Clamp(value, MinScale, MaxScale);

        if (updateSlider)
        {
            // Amplía el rango si hace falta para poder mostrar el valor pedido.
            if (value < ScaleSlider.Minimum)
                ScaleSlider.Minimum = Math.Max(MinScale, value);
            else if (value > ScaleSlider.Maximum)
                ScaleSlider.Maximum = Math.Min(MaxScale, value);

            if (Math.Abs(ScaleSlider.Value - value) > 0.0001)
            {
                // Dispara ValueChanged, que vuelve a llamar a ApplyScale sin actualizar el slider.
                ScaleSlider.Value = value;
                return;
            }
        }

        _drawable.DipPerCm = (float)value;
        UpdateScaleInfo();
        RefreshReadout();
        RulerView.Invalidate();
    }

    /// <summary>Amplía el rango del deslizador cuando el usuario llega a un extremo.</summary>
    private void ExpandSliderRange(double value)
    {
        if (value >= ScaleSlider.Maximum * 0.95 && ScaleSlider.Maximum < MaxScale)
        {
            ScaleSlider.Maximum = Math.Min(MaxScale, ScaleSlider.Maximum * 2);
        }
        else if (value <= ScaleSlider.Minimum + (ScaleSlider.Maximum - ScaleSlider.Minimum) * 0.05
                 && ScaleSlider.Minimum > MinScale)
        {
            ScaleSlider.Minimum = Math.Max(MinScale, ScaleSlider.Minimum / 2);
        }
    }

    /// <summary>Centra el rango del deslizador alrededor del valor actual.</summary>
    private void UpdateSliderRange()
    {
        double current = _drawable.DipPerCm;
        double minimum = Math.Max(MinScale, Math.Round(current / 2, 1));
        double maximum = Math.Min(MaxScale, Math.Round(current * 2, 1));

        if (maximum - minimum < 1)
        {
            minimum = MinScale;
            maximum = MaxScale;
        }

        // Ampliar primero para poder colocar el valor sin recortes y luego estrechar.
        ScaleSlider.Minimum = Math.Min(ScaleSlider.Minimum, minimum);
        ScaleSlider.Maximum = Math.Max(ScaleSlider.Maximum, maximum);
        ScaleSlider.Value = Math.Clamp(current, ScaleSlider.Minimum, ScaleSlider.Maximum);
        ScaleSlider.Minimum = minimum;
        ScaleSlider.Maximum = maximum;
    }

    private void UpdateScaleInfo()
    {
        if (_drawable.DipPerCm <= 0)
            return;

        var loc = AppServices.Loc;
        float dipPerUnit = _drawable.DipPerCm * _drawable.CmPerUnit;
        float screenLength = _drawable.CmToUnit(ViewHeight / _drawable.DipPerCm);
        string unit = _drawable.UnitSymbol;

        ScaleInfoLbl.Text =
            loc["Rule_Scale"] + ": " + dipPerUnit.ToString("0.0", CultureInfo.CurrentCulture) + " dip/" + unit +
            "   ·   " + loc["Rule_ScreenLength"] + ": " + screenLength.ToString("0.00", CultureInfo.CurrentCulture) + " " + unit;
    }

    private async Task ShowStatusAsync(string message)
    {
        StatusLbl.Text = message;
        StatusLbl.IsVisible = true;

        await Task.Delay(1800);

        StatusLbl.IsVisible = false;
    }

    // ------------------------------------------------------------ opciones

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
