using Microsoft.Maui.Graphics;

namespace app.Controls;

/// <summary>
/// Área de selección de color con un degradado de saturación/brillo y una barra de tonos.
/// Permite tocar o mantener pulsado y arrastrar el dedo para buscar el color deseado.
/// </summary>
internal sealed class GradientColorPickerView : GraphicsView, IDrawable
{
    private const float HueStripHeight = 20f;
    private const float AreaGap = 10f;
    private const float CornerRadius = 8f;
    private const float MarkerRadius = 8f;

    private enum DragArea
    {
        None,
        Field,
        Hue
    }

    private float _hue;        // 0..360
    private float _saturation; // 0..1
    private float _value = 1f; // 0..1
    private DragArea _dragArea;

    public GradientColorPickerView()
    {
        Drawable = this;
        HeightRequest = 156;
        StartInteraction += OnStartInteraction;
        DragInteraction += OnDragInteraction;
        EndInteraction += OnEndInteraction;
        CancelInteraction += OnCancelInteraction;
    }

    public event EventHandler<Color>? ColorChanged;

    /// <summary>
    /// Actualiza el degradado a partir de un color sin disparar <see cref="ColorChanged"/>.
    /// </summary>
    public void SetColor(Color color)
    {
        RgbToHsv(color.Red, color.Green, color.Blue, out float hue, out float saturation, out float value);

        // En colores sin saturación (blanco, negro o grises) se conserva el tono actual.
        if (saturation > 0.0001f)
            _hue = hue;

        _saturation = saturation;
        _value = value;
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        float width = dirtyRect.Width;
        float height = dirtyRect.Height;
        if (width <= 0 || height <= 0)
            return;

        float fieldHeight = GetFieldHeight(height);
        float stripTop = fieldHeight + AreaGap;
        var field = new RectF(0, 0, width, fieldHeight);
        var strip = new RectF(0, stripTop, width, HueStripHeight);
        float fieldRadius = MathF.Min(CornerRadius, MathF.Min(width, fieldHeight) / 2f);
        float stripRadius = MathF.Min(CornerRadius, HueStripHeight / 2f);
        Color border = AppServices.Theme.Border;

        // Campo saturación/brillo para el tono actual.
        var fieldPath = new PathF();
        fieldPath.AppendRoundedRectangle(field, fieldRadius, true);

        canvas.SaveState();
        canvas.ClipPath(fieldPath);

        canvas.FillColor = HsvToColor(_hue, 1f, 1f);
        canvas.FillRectangle(field);

        var whiteToClear = new LinearGradientPaint(
            new[]
            {
                new PaintGradientStop(0f, Colors.White),
                new PaintGradientStop(1f, new Color(1f, 1f, 1f, 0f))
            },
            new Point(0, 0),
            new Point(1, 0));
        canvas.SetFillPaint(whiteToClear, field);
        canvas.FillRectangle(field);

        var clearToBlack = new LinearGradientPaint(
            new[]
            {
                new PaintGradientStop(0f, new Color(0f, 0f, 0f, 0f)),
                new PaintGradientStop(1f, Colors.Black)
            },
            new Point(0, 0),
            new Point(0, 1));
        canvas.SetFillPaint(clearToBlack, field);
        canvas.FillRectangle(field);

        canvas.RestoreState();

        canvas.StrokeColor = border;
        canvas.StrokeSize = 1f;
        canvas.DrawRoundedRectangle(0.5f, 0.5f, width - 1f, fieldHeight - 1f, fieldRadius);

        // Barra de tonos (degradado arcoíris).
        var stripPath = new PathF();
        stripPath.AppendRoundedRectangle(strip, stripRadius, true);

        canvas.SaveState();
        canvas.ClipPath(stripPath);

        var huePaint = new LinearGradientPaint(
            new[]
            {
                new PaintGradientStop(0f / 6f, HsvToColor(0f, 1f, 1f)),
                new PaintGradientStop(1f / 6f, HsvToColor(60f, 1f, 1f)),
                new PaintGradientStop(2f / 6f, HsvToColor(120f, 1f, 1f)),
                new PaintGradientStop(3f / 6f, HsvToColor(180f, 1f, 1f)),
                new PaintGradientStop(4f / 6f, HsvToColor(240f, 1f, 1f)),
                new PaintGradientStop(5f / 6f, HsvToColor(300f, 1f, 1f)),
                new PaintGradientStop(6f / 6f, HsvToColor(0f, 1f, 1f))
            },
            new Point(0, 0),
            new Point(1, 0));
        canvas.SetFillPaint(huePaint, strip);
        canvas.FillRectangle(strip);

        canvas.RestoreState();

        canvas.StrokeColor = border;
        canvas.StrokeSize = 1f;
        canvas.DrawRoundedRectangle(0.5f, stripTop + 0.5f, width - 1f, HueStripHeight - 1f, stripRadius);

        // Marcador del campo (posición saturación/brillo).
        float markerRadius = MathF.Min(MarkerRadius, MathF.Min(width, fieldHeight) / 2f - 1f);
        float markerX = markerRadius + _saturation * Math.Max(0f, width - (markerRadius * 2f));
        float markerY = markerRadius + (1f - _value) * Math.Max(0f, fieldHeight - (markerRadius * 2f));
        canvas.FillColor = Colors.Black;
        canvas.FillCircle(markerX, markerY, markerRadius + 1.5f);
        canvas.FillColor = Colors.White;
        canvas.FillCircle(markerX, markerY, markerRadius);
        canvas.FillColor = HsvToColor(_hue, _saturation, _value);
        canvas.FillCircle(markerX, markerY, Math.Max(0f, markerRadius - 2.5f));

        // Marcador de la barra de tonos.
        float hueMarkerX = (_hue / 360f) * width;
        hueMarkerX = Math.Clamp(hueMarkerX, 3f, Math.Max(3f, width - 3f));
        canvas.FillColor = Colors.Black;
        canvas.FillRectangle(hueMarkerX - 3f, stripTop - 2f, 6f, HueStripHeight + 4f);
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(hueMarkerX - 2f, stripTop - 1f, 4f, HueStripHeight + 2f);
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0)
            return;

        PointF point = e.Touches[0];
        _dragArea = HitTest(point);
        if (_dragArea == DragArea.None)
            return;

        UpdateFromPoint(point);
    }

    private void OnDragInteraction(object? sender, TouchEventArgs e)
    {
        if (_dragArea == DragArea.None || e.Touches.Length == 0)
            return;

        UpdateFromPoint(e.Touches[0]);
    }

    private void OnEndInteraction(object? sender, TouchEventArgs e)
    {
        if (_dragArea == DragArea.None)
            return;

        if (e.Touches.Length > 0)
            UpdateFromPoint(e.Touches[0]);

        _dragArea = DragArea.None;
    }

    private void OnCancelInteraction(object? sender, EventArgs e)
    {
        _dragArea = DragArea.None;
    }

    private DragArea HitTest(PointF point)
    {
        float fieldHeight = GetFieldHeight((float)Height);
        return point.Y < fieldHeight + (AreaGap / 2f)
            ? DragArea.Field
            : DragArea.Hue;
    }

    private void UpdateFromPoint(PointF point)
    {
        float width = (float)Width;
        float height = (float)Height;
        if (width <= 0 || height <= 0)
            return;

        float fieldHeight = GetFieldHeight(height);

        if (_dragArea == DragArea.Field)
        {
            _saturation = Math.Clamp(point.X / width, 0f, 1f);
            _value = 1f - Math.Clamp(point.Y / fieldHeight, 0f, 1f);
        }
        else if (_dragArea == DragArea.Hue)
        {
            float clamped = Math.Clamp(point.X / width, 0f, 1f);
            _hue = clamped >= 1f ? 0f : clamped * 360f;
        }

        Invalidate();
        ColorChanged?.Invoke(this, HsvToColor(_hue, _saturation, _value));
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        Invalidate();
    }

    private static float GetFieldHeight(float totalHeight) =>
        Math.Max(1f, totalHeight - HueStripHeight - AreaGap);

    private static Color HsvToColor(float hue, float saturation, float value)
    {
        hue = ((hue % 360f) + 360f) % 360f;
        saturation = Math.Clamp(saturation, 0f, 1f);
        value = Math.Clamp(value, 0f, 1f);

        float chroma = value * saturation;
        float section = hue / 60f;
        float secondary = chroma * (1f - MathF.Abs((section % 2f) - 1f));
        float match = value - chroma;

        float red;
        float green;
        float blue;
        switch ((int)MathF.Floor(section) % 6)
        {
            case 0:
                red = chroma;
                green = secondary;
                blue = 0f;
                break;
            case 1:
                red = secondary;
                green = chroma;
                blue = 0f;
                break;
            case 2:
                red = 0f;
                green = chroma;
                blue = secondary;
                break;
            case 3:
                red = 0f;
                green = secondary;
                blue = chroma;
                break;
            case 4:
                red = secondary;
                green = 0f;
                blue = chroma;
                break;
            default:
                red = chroma;
                green = 0f;
                blue = secondary;
                break;
        }

        return new Color(red + match, green + match, blue + match, 1f);
    }

    private static void RgbToHsv(
        float red,
        float green,
        float blue,
        out float hue,
        out float saturation,
        out float value)
    {
        red = Math.Clamp(red, 0f, 1f);
        green = Math.Clamp(green, 0f, 1f);
        blue = Math.Clamp(blue, 0f, 1f);

        float max = MathF.Max(red, MathF.Max(green, blue));
        float min = MathF.Min(red, MathF.Min(green, blue));
        float delta = max - min;

        value = max;
        saturation = max <= 0f ? 0f : delta / max;

        if (delta <= 0f)
        {
            hue = 0f;
            return;
        }

        if (max == red)
            hue = 60f * (((green - blue) / delta) % 6f);
        else if (max == green)
            hue = 60f * (((blue - red) / delta) + 2f);
        else
            hue = 60f * (((red - green) / delta) + 4f);

        if (hue < 0f)
            hue += 360f;
    }
}
