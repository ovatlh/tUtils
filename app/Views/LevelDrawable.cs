using app.Services;
using Microsoft.Maui.Graphics;

namespace app.Views;

/// <summary>
/// Dibuja el nivel según la cara de apoyo:
/// - Parte trasera: un plano con una burbuja que se mueve en dos ejes.
/// - Lado izquierdo: un tubo de burbuja acostado a lo largo del borde izquierdo.
/// </summary>
public sealed class LevelDrawable : IDrawable
{
    private const float MaxErrorDegrees = 15f;

    /// <summary>Cara o modo de apoyo que representa este dibujo.</summary>
    public LevelPlacement Placement { get; set; } = LevelPlacement.Back;

    /// <summary>Inclinación calibrada del eje X (solo parte trasera).</summary>
    public float AxisXDegrees { get; set; }

    /// <summary>Inclinación calibrada del eje Y (solo parte trasera).</summary>
    public float AxisYDegrees { get; set; }

    /// <summary>Diferencia con el ángulo objetivo (usada en el nivel lateral).</summary>
    public float ErrorDegrees { get; set; }

    /// <summary>Margen alrededor del objetivo que se considera nivelado.</summary>
    public float ToleranceDegrees { get; set; } = 0.5f;

    /// <summary>Indica si el nivel está dentro de la tolerancia del objetivo.</summary>
    public bool IsLeveled { get; set; }

    /// <summary>Indica si ya se recibió al menos una lectura del acelerómetro.</summary>
    public bool HasReading { get; set; }

    public static Color GetLeveledColor(ThemeService theme) =>
        theme.IsDark ? Color.FromArgb("#66BB6A") : Color.FromArgb("#2E7D32");

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (dirtyRect.Width <= 0f || dirtyRect.Height <= 0f)
            return;

        ThemeService theme = AppServices.Theme;

        canvas.SaveState();
        try
        {
            if (Placement == LevelPlacement.SideLeft)
                DrawVerticalVial(canvas, dirtyRect, theme);
            else
                DrawPlane(canvas, dirtyRect, theme);
        }
        finally
        {
            canvas.RestoreState();
        }
    }

    // ----------------------------------------------------------- parte trasera

    private void DrawPlane(ICanvas canvas, RectF dirtyRect, ThemeService theme)
    {
        float width = dirtyRect.Width;
        float height = dirtyRect.Height;
        float side = MathF.Min(width * 0.74f, height * 0.88f);
        if (side < 40f)
            return;

        float centerX = dirtyRect.Center.X;
        float centerY = dirtyRect.Center.Y;
        float halfSide = side / 2f;

        var plane = new RectF(centerX - halfSide, centerY - halfSide, side, side);
        float cornerRadius = side * 0.12f;

        canvas.FillColor = theme.SubtleBackground;
        canvas.FillRoundedRectangle(plane, cornerRadius);

        canvas.StrokeColor = theme.Border;
        canvas.StrokeSize = 1.5f;
        canvas.DrawRoundedRectangle(plane, cornerRadius);

        // Cuadrícula tenue para reforzar la vista de plano.
        canvas.SaveState();
        var clipPath = new PathF();
        clipPath.AppendRoundedRectangle(plane, cornerRadius);
        canvas.ClipPath(clipPath);

        canvas.StrokeColor = theme.Border.WithAlpha(0.55f);
        canvas.StrokeSize = 1f;
        int divisions = 4;
        for (int index = 1; index < divisions; index++)
        {
            float offset = (index * side) / divisions;
            float x = plane.Left + offset;
            float y = plane.Top + offset;
            canvas.DrawLine(x, plane.Top, x, plane.Bottom);
            canvas.DrawLine(plane.Left, y, plane.Right, y);
        }

        // Ejes centrales del plano.
        canvas.StrokeColor = theme.Border;
        canvas.StrokeSize = 1.2f;
        canvas.DrawLine(centerX, plane.Top + (side * 0.08f), centerX, plane.Bottom - (side * 0.08f));
        canvas.DrawLine(plane.Left + (side * 0.08f), centerY, plane.Right - (side * 0.08f), centerY);

        canvas.RestoreState();

        // Aros concéntricos del nivel de burbuja.
        float outerRing = side * 0.34f;
        float innerRing = side * 0.17f;
        canvas.StrokeColor = theme.Border;
        canvas.StrokeSize = 1.2f;
        canvas.DrawEllipse(centerX - outerRing, centerY - outerRing, outerRing * 2f, outerRing * 2f);
        canvas.DrawEllipse(centerX - innerRing, centerY - innerRing, innerRing * 2f, innerRing * 2f);

        // Marca central del objetivo.
        float centerMark = side * 0.025f;
        canvas.StrokeColor = theme.Accent;
        canvas.StrokeSize = 1.8f;
        canvas.DrawLine(centerX - centerMark, centerY, centerX + centerMark, centerY);
        canvas.DrawLine(centerX, centerY - centerMark, centerX, centerY + centerMark);

        // Letras de los ejes en las esquinas del plano.
        float fontSize = Math.Clamp(side * 0.065f, 10f, 14f);
        canvas.FontSize = fontSize;
        canvas.FontColor = theme.TextSecondary;
        DrawAxisLetter(canvas, "X", plane.Right - (side * 0.11f), plane.Bottom - (side * 0.10f), fontSize);
        DrawAxisLetter(canvas, "Y", plane.Left + (side * 0.11f), plane.Top + (side * 0.10f), fontSize);

        float bubbleRadius = MathF.Max(8f, side * 0.065f);
        float travel = MathF.Max(0f, outerRing - bubbleRadius);
        float normalizedX = 0f;
        float normalizedY = 0f;

        if (HasReading)
        {
            float axisX = AxisXDegrees;
            float axisY = AxisYDegrees;
            float magnitude = MathF.Sqrt((axisX * axisX) + (axisY * axisY));
            if (magnitude > MaxErrorDegrees)
            {
                float scale = MaxErrorDegrees / magnitude;
                axisX *= scale;
                axisY *= scale;
            }

            normalizedX = Math.Clamp(axisX / MaxErrorDegrees, -1f, 1f);
            normalizedY = Math.Clamp(axisY / MaxErrorDegrees, -1f, 1f);
        }

        float bubbleX = centerX + (normalizedX * travel);
        // El eje Y crece hacia la parte superior de la pantalla; el lienzo crece hacia abajo.
        float bubbleY = centerY - (normalizedY * travel);

        Color bubbleColor = !HasReading
            ? theme.Border
            : IsLeveled
                ? GetLeveledColor(theme)
                : theme.Accent;

        canvas.FillColor = bubbleColor;
        canvas.FillCircle(bubbleX, bubbleY, bubbleRadius);

        canvas.FillColor = Colors.White.WithAlpha(0.35f);
        canvas.FillCircle(
            bubbleX - (bubbleRadius * 0.3f),
            bubbleY - (bubbleRadius * 0.3f),
            bubbleRadius * 0.22f);
    }

    private static void DrawAxisLetter(ICanvas canvas, string text, float x, float y, float fontSize)
    {
        float box = fontSize * 1.6f;
        canvas.DrawString(
            text,
            x - (box / 2f),
            y - (box / 2f),
            box,
            box,
            HorizontalAlignment.Center,
            VerticalAlignment.Center);
    }

    // ---------------------------------------------------------- lado izquierdo

    private void DrawVerticalVial(ICanvas canvas, RectF dirtyRect, ThemeService theme)
    {
        if (dirtyRect.Width >= dirtyRect.Height)
        {
            // Nivel acostado a lo largo del borde inferior de la interfaz horizontal.
            float margin = MathF.Min(40f, dirtyRect.Width * 0.06f);
            float tubeWidth = MathF.Max(80f, dirtyRect.Width - (margin * 2f));
            float tubeHeight = Math.Clamp(dirtyRect.Height * 0.58f, 28f, 46f);

            canvas.Translate(dirtyRect.Center.X, dirtyRect.Center.Y);
            DrawVial(canvas, tubeWidth, tubeHeight, theme);
            return;
        }

        float verticalMargin = MathF.Min(56f, dirtyRect.Height * 0.12f);
        float verticalTubeWidth = MathF.Max(80f, dirtyRect.Height - (verticalMargin * 2f));
        float verticalTubeHeight = Math.Clamp(dirtyRect.Width * 0.58f, 28f, 46f);

        // Respaldo vertical: el tubo se dibuja horizontal y se gira 90°.
        canvas.Translate(dirtyRect.Center.X, dirtyRect.Center.Y);
        canvas.Rotate(90f);

        DrawVial(canvas, verticalTubeWidth, verticalTubeHeight, theme);
    }

    private void DrawVial(ICanvas canvas, float tubeWidth, float tubeHeight, ThemeService theme)
    {
        float cornerRadius = tubeHeight * 0.5f;
        var tube = new RectF(
            -(tubeWidth / 2f),
            -(tubeHeight / 2f),
            tubeWidth,
            tubeHeight);

        canvas.FillColor = theme.SubtleBackground;
        canvas.FillRoundedRectangle(tube, cornerRadius);

        canvas.StrokeColor = theme.Border;
        canvas.StrokeSize = 1.5f;
        canvas.DrawRoundedRectangle(tube, cornerRadius);

        float inset = 7f;
        float innerLeft = tube.Left + inset;
        float innerRight = tube.Right - inset;
        float innerTop = tube.Top + inset;
        float innerHeight = tube.Height - (inset * 2f);
        float halfSpan = MathF.Max(1f, (innerRight - innerLeft) / 2f);

        // Franja de tolerancia alrededor del objetivo.
        float bandHalf = MathF.Max(
            1.5f,
            Math.Clamp(ToleranceDegrees / MaxErrorDegrees, 0f, 1f) * halfSpan);
        canvas.FillColor = GetLeveledColor(theme).WithAlpha(0.18f);
        canvas.FillRoundedRectangle(
            new RectF(-bandHalf, innerTop, bandHalf * 2f, innerHeight),
            innerHeight / 2f);

        // Marcas cada 1° de error y marcas mayores cada 5°.
        for (int degrees = -(int)MaxErrorDegrees; degrees <= (int)MaxErrorDegrees; degrees++)
        {
            float x = (degrees / MaxErrorDegrees) * halfSpan;
            bool isCenter = degrees == 0;
            bool isMajor = degrees % 5 == 0;
            float tickHalf = isCenter
                ? innerHeight * 0.24f
                : isMajor
                    ? innerHeight * 0.18f
                    : innerHeight * 0.09f;

            canvas.StrokeColor = isCenter ? theme.Accent : theme.Border;
            canvas.StrokeSize = isCenter ? 2f : isMajor ? 1.3f : 0.8f;
            canvas.DrawLine(x, -tickHalf, x, tickHalf);
        }

        // Burbuja: centrada cuando la diferencia con el objetivo es cero.
        // Un error positivo la desplaza hacia la parte superior de la pantalla.
        float bubbleRadius = tubeHeight * 0.25f;
        float travel = MathF.Max(0f, halfSpan - bubbleRadius);
        float normalized = HasReading
            ? Math.Clamp(-ErrorDegrees / MaxErrorDegrees, -1f, 1f)
            : 0f;
        float bubbleX = normalized * travel;

        Color bubbleColor = !HasReading
            ? theme.Border
            : IsLeveled
                ? GetLeveledColor(theme)
                : theme.Accent;

        canvas.FillColor = bubbleColor;
        canvas.FillCircle(bubbleX, 0f, bubbleRadius);

        canvas.FillColor = Colors.White.WithAlpha(0.35f);
        canvas.FillCircle(
            bubbleX - (bubbleRadius * 0.3f),
            -(bubbleRadius * 0.3f),
            bubbleRadius * 0.22f);
    }
}
