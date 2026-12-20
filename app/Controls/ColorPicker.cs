using System.Windows.Input;
using app.Services;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Controls.Shapes;

namespace app.Controls;

/// <summary>
/// Datos del evento <see cref="ColorPicker.SelectedColorChanged"/>.
/// </summary>
public sealed class SelectedColorChangedEventArgs : EventArgs
{
    public SelectedColorChangedEventArgs(Color oldColor, Color newColor)
    {
        OldColor = oldColor;
        NewColor = newColor;
    }

    public Color OldColor { get; }

    public Color NewColor { get; }
}

/// <summary>
/// Selector de color local compatible con la API de <c>CommunityToolkit.Maui.Views.ColorPicker</c>
/// (<see cref="SelectedColor"/>, <see cref="SupportsAlpha"/>, <see cref="Title"/> y
/// <see cref="SelectedColorChanged"/>). Muestra una muestra del color y, al tocarla,
/// abre un selector con un degradado táctil, paleta y deslizadores RGB(A) para elegir cualquier color.
/// </summary>
public class ColorPicker : ContentView
{
    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor),
        typeof(Color),
        typeof(ColorPicker),
        Colors.Black,
        BindingMode.TwoWay,
        propertyChanged: OnSelectedColorPropertyChanged,
        coerceValue: (_, value) => value as Color ?? Colors.Transparent);

    public static readonly BindableProperty SupportsAlphaProperty = BindableProperty.Create(
        nameof(SupportsAlpha),
        typeof(bool),
        typeof(ColorPicker),
        true);

    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title),
        typeof(string),
        typeof(ColorPicker),
        null,
        propertyChanged: OnTitlePropertyChanged);

    public static readonly BindableProperty SelectedColorChangedCommandProperty = BindableProperty.Create(
        nameof(SelectedColorChangedCommand),
        typeof(ICommand),
        typeof(ColorPicker),
        null);

    private readonly Border _swatch;
    private bool _openingPicker;

    public ColorPicker()
    {
        _swatch = new Border
        {
            HeightRequest = 40,
            BackgroundColor = SelectedColor,
            Stroke = AppServices.Theme.Border,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 8 }
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += OnSwatchTapped;
        _swatch.GestureRecognizers.Add(tap);

        Content = _swatch;
        UpdateAccessibility();
    }

    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value ?? Colors.Transparent);
    }

    public bool SupportsAlpha
    {
        get => (bool)GetValue(SupportsAlphaProperty);
        set => SetValue(SupportsAlphaProperty, value);
    }

    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public ICommand? SelectedColorChangedCommand
    {
        get => (ICommand?)GetValue(SelectedColorChangedCommandProperty);
        set => SetValue(SelectedColorChangedCommandProperty, value);
    }

    public event EventHandler<SelectedColorChangedEventArgs>? SelectedColorChanged;

    private static void OnSelectedColorPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not ColorPicker picker)
            return;

        Color oldColor = oldValue as Color ?? Colors.Transparent;
        Color newColor = newValue as Color ?? Colors.Transparent;

        picker._swatch.BackgroundColor = newColor;
        picker.SelectedColorChanged?.Invoke(
            picker,
            new SelectedColorChangedEventArgs(oldColor, newColor));

        if (picker.SelectedColorChangedCommand is { } command && command.CanExecute(newColor))
            command.Execute(newColor);
    }

    private static void OnTitlePropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is ColorPicker picker)
            picker.UpdateAccessibility();
    }

    private void UpdateAccessibility()
    {
        string description = string.IsNullOrWhiteSpace(Title)
            ? AppServices.Loc["Picker_Title"]
            : Title!;
        SemanticProperties.SetDescription(_swatch, description);
    }

    private async void OnSwatchTapped(object? sender, TappedEventArgs e)
    {
        if (_openingPicker)
            return;

        Page? page = FindPage();
        if (page is null)
            return;

        _openingPicker = true;
        bool supportsAlpha = SupportsAlpha;

        try
        {
            var popup = new ColorPickerPopup(
                SelectedColor,
                supportsAlpha,
                Title,
                color => SelectedColor = supportsAlpha
                    ? color
                    : Color.FromRgb(
                        (byte)Math.Round(Math.Clamp(color.Red, 0f, 1f) * 255),
                        (byte)Math.Round(Math.Clamp(color.Green, 0f, 1f) * 255),
                        (byte)Math.Round(Math.Clamp(color.Blue, 0f, 1f) * 255)));
            var options = new PopupOptions
            {
                CanBeDismissedByTappingOutsideOfPopup = true,
                PageOverlayColor = Color.FromArgb("#99000000"),
                Shape = new RoundRectangle { CornerRadius = 14 }
            };

            await page.ShowPopupAsync<Color?>(popup, options, CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // La navegación que mostraba el selector fue cancelada.
        }
        catch
        {
            // Si el selector no se puede mostrar, se mantiene el color actual.
        }
        finally
        {
            _openingPicker = false;
        }
    }

    private Page? FindPage()
    {
        Element? current = this;
        while (current is not null)
        {
            if (current is Page page)
                return page;

            current = current.Parent;
        }

        return Shell.Current?.CurrentPage ?? Application.Current?.Windows.FirstOrDefault()?.Page;
    }
}

/// <summary>
/// Selector de color que se muestra como ventana emergente sobre la página actual.
/// </summary>
internal sealed class ColorPickerPopup : Popup<Color?>
{
    private static readonly Color[] Presets =
    {
        Colors.White,
        Colors.Gray,
        Colors.Black,
        Colors.Red,
        Colors.Lime,
        Colors.Blue,
        Colors.Yellow,
        Colors.Magenta,
        Colors.Cyan,
        Colors.Purple,
        Colors.Pink,
        Colors.Orange,
        Colors.Brown,
        Color.FromArgb("#FF2D2D"),
        Color.FromArgb("#D32F2F"),
        Color.FromArgb("#FF7A00"),
        Color.FromArgb("#FFB000"),
        Color.FromArgb("#FFE600"),
        Color.FromArgb("#34C759"),
        Color.FromArgb("#00BFA5"),
        Color.FromArgb("#00E5FF"),
        Color.FromArgb("#1E6BFF"),
        Color.FromArgb("#3F51B5"),
        Color.FromArgb("#AF52DE"),
        Color.FromArgb("#FF2D95"),
        Color.FromArgb("#FF69B4"),
        Color.FromArgb("#8D6E63")
    };

    private readonly Border _previewBorder;
    private readonly Label _hexLbl;
    private readonly GradientColorPickerView _gradientView;
    private readonly Slider _redSlider;
    private readonly Slider _greenSlider;
    private readonly Slider _blueSlider;
    private readonly Slider? _alphaSlider;
    private readonly Label _redValueLbl;
    private readonly Label _greenValueLbl;
    private readonly Label _blueValueLbl;
    private readonly Label? _alphaValueLbl;
    private readonly List<(Button Button, Color Color)> _paletteButtons = new();
    private readonly bool _supportsAlpha;
    private readonly Action<Color> _onColorAccepted;
    private readonly Color _accent;
    private readonly Color _border;

    private Color _color;
    private bool _syncingSliders;

    public ColorPickerPopup(
        Color initial,
        bool supportsAlpha,
        string? title,
        Action<Color> onColorAccepted)
    {
        _supportsAlpha = supportsAlpha;
        _onColorAccepted = onColorAccepted;
        var theme = AppServices.Theme;
        var loc = AppServices.Loc;
        Color textPrimary = theme.TextPrimary;
        _accent = theme.Accent;
        _border = theme.Border;

        _color = supportsAlpha
            ? initial
            : Color.FromRgb(
                (byte)Math.Round(Math.Clamp(initial.Red, 0f, 1f) * 255),
                (byte)Math.Round(Math.Clamp(initial.Green, 0f, 1f) * 255),
                (byte)Math.Round(Math.Clamp(initial.Blue, 0f, 1f) * 255));

        Padding = 12;
        Margin = 12;
        BackgroundColor = theme.IsDark ? Color.FromArgb("#262626") : Colors.White;
        HorizontalOptions = LayoutOptions.Center;
        VerticalOptions = LayoutOptions.Center;
        CanBeDismissedByTappingOutsideOfPopup = true;

        var root = new VerticalStackLayout
        {
            Spacing = 10,
            WidthRequest = 290
        };

        root.Children.Add(new Label
        {
            Text = string.IsNullOrWhiteSpace(title) ? loc["Picker_Title"] : title,
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            TextColor = textPrimary
        });

        _previewBorder = new Border
        {
            HeightRequest = 48,
            Stroke = _border,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 8 }
        };
        _hexLbl = new Label
        {
            FontSize = 13,
            VerticalOptions = LayoutOptions.Center,
            TextColor = textPrimary
        };

        var previewRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 12
        };
        previewRow.Add(_previewBorder, 0, 0);
        previewRow.Add(_hexLbl, 1, 0);
        root.Children.Add(previewRow);

        _gradientView = new GradientColorPickerView();
        _gradientView.SetColor(_color);
        _gradientView.ColorChanged += OnGradientColorChanged;
        root.Children.Add(_gradientView);

        var palette = new FlexLayout
        {
            Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
            AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Start
        };

        foreach (Color preset in Presets)
        {
            Color presetColor = preset;
            var button = new Button
            {
                BackgroundColor = presetColor,
                BorderColor = _border,
                BorderWidth = 1,
                CornerRadius = 8,
                Padding = 0,
                WidthRequest = 32,
                HeightRequest = 32,
                MinimumWidthRequest = 32,
                MinimumHeightRequest = 32,
                Margin = new Thickness(0, 0, 4, 4)
            };
            button.Clicked += (_, _) => ApplyPaletteColor(presetColor);
            palette.Children.Add(button);
            _paletteButtons.Add((button, presetColor));
        }

        root.Children.Add(palette);

        var sliders = new VerticalStackLayout { Spacing = 2 };

        (Grid redRow, Slider redSlider, Label redValue) = CreateSliderRow(
            "R", 0, 255, Math.Round(_color.Red * 255), textPrimary);
        _redSlider = redSlider;
        _redValueLbl = redValue;
        _redSlider.ValueChanged += OnSliderValueChanged;
        sliders.Children.Add(redRow);

        (Grid greenRow, Slider greenSlider, Label greenValue) = CreateSliderRow(
            "G", 0, 255, Math.Round(_color.Green * 255), textPrimary);
        _greenSlider = greenSlider;
        _greenValueLbl = greenValue;
        _greenSlider.ValueChanged += OnSliderValueChanged;
        sliders.Children.Add(greenRow);

        (Grid blueRow, Slider blueSlider, Label blueValue) = CreateSliderRow(
            "B", 0, 255, Math.Round(_color.Blue * 255), textPrimary);
        _blueSlider = blueSlider;
        _blueValueLbl = blueValue;
        _blueSlider.ValueChanged += OnSliderValueChanged;
        sliders.Children.Add(blueRow);

        if (_supportsAlpha)
        {
            (Grid alphaRow, Slider alphaSlider, Label alphaValue) = CreateSliderRow(
                "A", 0, 255, Math.Round(_color.Alpha * 255), textPrimary);
            _alphaSlider = alphaSlider;
            _alphaValueLbl = alphaValue;
            _alphaSlider.ValueChanged += OnSliderValueChanged;
            sliders.Children.Add(alphaRow);
        }

        root.Children.Add(sliders);

        var cancelButton = new Button
        {
            Text = loc["Common_Cancel"],
            BackgroundColor = Colors.Transparent,
            TextColor = textPrimary,
            BorderColor = _border,
            BorderWidth = 1,
            HeightRequest = 40
        };
        cancelButton.Clicked += async (_, _) => await CloseAsync(null, CancellationToken.None);

        var acceptButton = new Button
        {
            Text = loc["Common_Accept"],
            BackgroundColor = _accent,
            TextColor = Colors.White,
            HeightRequest = 40
        };
        acceptButton.Clicked += async (_, _) =>
        {
            _onColorAccepted(_color);
            await CloseAsync(_color, CancellationToken.None);
        };

        var actionRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 10
        };
        actionRow.Add(cancelButton, 0, 0);
        actionRow.Add(acceptButton, 1, 0);
        root.Children.Add(actionRow);

        Content = root;
        UpdatePickerUi();
    }

    private static (Grid Row, Slider Slider, Label ValueLabel) CreateSliderRow(
        string channel,
        double minimum,
        double maximum,
        double value,
        Color textColor)
    {
        var slider = new Slider
        {
            Minimum = minimum,
            Maximum = maximum,
            Value = Math.Clamp(value, minimum, maximum),
            HeightRequest = 32,
            MinimumHeightRequest = 32,
            VerticalOptions = LayoutOptions.Center
        };
        var valueLabel = new Label
        {
            FontSize = 12,
            HorizontalTextAlignment = TextAlignment.End,
            VerticalOptions = LayoutOptions.Center,
            TextColor = textColor
        };

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 8
        };
        row.Add(new Label
        {
            Text = channel,
            FontSize = 12,
            WidthRequest = 14,
            VerticalOptions = LayoutOptions.Center,
            TextColor = textColor
        }, 0, 0);
        row.Add(slider, 1, 0);
        row.Add(valueLabel, 2, 0);

        return (row, slider, valueLabel);
    }

    private void ApplyPaletteColor(Color color)
    {
        byte alpha = _supportsAlpha ? ToByte(_color.Alpha) : (byte)255;
        _color = new Color(color.Red, color.Green, color.Blue, alpha / 255f);

        _syncingSliders = true;
        _redSlider.Value = Math.Round(color.Red * 255);
        _greenSlider.Value = Math.Round(color.Green * 255);
        _blueSlider.Value = Math.Round(color.Blue * 255);
        _syncingSliders = false;

        _gradientView.SetColor(color);
        UpdatePickerUi();
    }

    private void OnGradientColorChanged(object? sender, Color color)
    {
        float alpha = _supportsAlpha ? _color.Alpha : 1f;
        _color = new Color(color.Red, color.Green, color.Blue, alpha);

        _syncingSliders = true;
        _redSlider.Value = Math.Round(color.Red * 255);
        _greenSlider.Value = Math.Round(color.Green * 255);
        _blueSlider.Value = Math.Round(color.Blue * 255);
        _syncingSliders = false;

        UpdatePickerUi();
    }

    private void OnSliderValueChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_syncingSliders)
            return;

        byte red = ToByte(Math.Clamp(_redSlider.Value, 0, 255) / 255d);
        byte green = ToByte(Math.Clamp(_greenSlider.Value, 0, 255) / 255d);
        byte blue = ToByte(Math.Clamp(_blueSlider.Value, 0, 255) / 255d);
        byte alpha = _supportsAlpha && _alphaSlider is not null
            ? ToByte(Math.Clamp(_alphaSlider.Value, 0, 255) / 255d)
            : (byte)255;

        _color = new Color(red / 255f, green / 255f, blue / 255f, alpha / 255f);
        _gradientView.SetColor(_color);
        UpdatePickerUi();
    }

    private void UpdatePickerUi()
    {
        _previewBorder.BackgroundColor = _color;
        _hexLbl.Text = ColorHex.ToHex(_color);

        _redValueLbl.Text = ToByte(Math.Clamp(_redSlider.Value, 0, 255) / 255d)
            .ToString(System.Globalization.CultureInfo.CurrentCulture);
        _greenValueLbl.Text = ToByte(Math.Clamp(_greenSlider.Value, 0, 255) / 255d)
            .ToString(System.Globalization.CultureInfo.CurrentCulture);
        _blueValueLbl.Text = ToByte(Math.Clamp(_blueSlider.Value, 0, 255) / 255d)
            .ToString(System.Globalization.CultureInfo.CurrentCulture);

        if (_alphaValueLbl is not null && _alphaSlider is not null)
        {
            _alphaValueLbl.Text = ToByte(Math.Clamp(_alphaSlider.Value, 0, 255) / 255d)
                .ToString(System.Globalization.CultureInfo.CurrentCulture);
        }

        string currentHex = ColorHex.ToHex(_color);
        foreach ((Button button, Color preset) in _paletteButtons)
        {
            bool selected = string.Equals(
                ColorHex.ToHex(preset),
                currentHex,
                StringComparison.OrdinalIgnoreCase);
            button.BorderColor = selected ? _accent : _border;
            button.BorderWidth = selected ? 3 : 1;
        }
    }

    private static byte ToByte(double value) =>
        (byte)Math.Round(Math.Clamp(value, 0d, 1d) * 255d);
}
