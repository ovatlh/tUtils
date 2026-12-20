using app.Services;
using Microsoft.Maui.Graphics;

namespace app.Views;

/// <summary>
/// Dibuja una brújula digital: un limbo con marcas y puntos cardinales que gira
/// en sentido contrario al rumbo del dispositivo, de modo que la flecha roja
/// central siempre señale el norte magnético.
/// </summary>
public sealed class CompassDrawable : IDrawable
{
    private static readonly Color NorthRed = Color.FromArgb("#E53935");

    /// <summary>Rumbo actual del dispositivo, en grados (0 = norte, sentido horario).</summary>
    public float HeadingDegrees { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        float width = dirtyRect.Width;
        float height = dirtyRect.Height;
        if (width <= 0 || height <= 0)
            return;

        ThemeService theme = AppServices.Theme;
        float radius = MathF.Min(width, height) * 0.44f;
        if (radius <= 4f)
            return;

        Color dialBackground = theme.IsDark ? Color.FromArgb("#262626") : Colors.White;
        Color border = theme.Border;
        Color textPrimary = theme.TextPrimary;
        Color textSecondary = theme.TextSecondary;

        canvas.SaveState();
        canvas.Translate(dirtyRect.Center.X, dirtyRect.Center.Y);

        // Fondo y borde del limbo (no dependen del rumbo).
        canvas.FillColor = dialBackground;
        canvas.FillCircle(0, 0, radius);

        canvas.StrokeColor = border;
        canvas.StrokeSize = 1.5f;
        canvas.DrawEllipse(-radius, -radius, radius * 2f, radius * 2f);

        // Aro interior que separa las marcas de los puntos cardinales.
        canvas.StrokeColor = border;
        canvas.StrokeSize = 1f;
        float innerRing = radius * 0.63f;
        canvas.DrawEllipse(-innerRing, -innerRing, innerRing * 2f, innerRing * 2f);

        // El limbo, sus marcas y la flecha giran con el rumbo invertido para
        // mantener el norte en su posición real.
        canvas.SaveState();
        canvas.Rotate(-HeadingDegrees);

        DrawTicks(canvas, radius, textPrimary, textSecondary);
        DrawCardinals(canvas, radius, textPrimary, textSecondary);
        DrawNorthArrow(canvas, radius);

        canvas.RestoreState();

        // Eje central fijo.
        float hub = radius * 0.075f;
        canvas.FillColor = dialBackground;
        canvas.FillCircle(0, 0, hub);

        canvas.StrokeColor = border;
        canvas.StrokeSize = 1.5f;
        canvas.DrawEllipse(-hub, -hub, hub * 2f, hub * 2f);

        canvas.FillColor = NorthRed;
        canvas.FillCircle(0, 0, hub * 0.36f);

        canvas.RestoreState();
    }

    private static void DrawTicks(ICanvas canvas, float radius, Color primary, Color secondary)
    {
        for (int angle = 0; angle < 360; angle += 5)
        {
            bool isNorth = angle == 0;
            bool isCardinal = angle % 90 == 0;
            bool isMajor = angle % 30 == 0;
            bool isMedium = angle % 10 == 0;

            float outer = radius * 0.94f;
            float inner = isCardinal
                ? radius * 0.83f
                : isMajor
                    ? radius * 0.86f
                    : isMedium
                        ? radius * 0.895f
                        : radius * 0.92f;

            canvas.StrokeColor = isNorth ? NorthRed : isCardinal ? primary : secondary;
            canvas.StrokeSize = isCardinal ? 2.2f : isMajor ? 1.6f : 1f;

            float radians = angle * MathF.PI / 180f;
            float sin = MathF.Sin(radians);
            float cos = MathF.Cos(radians);
            canvas.DrawLine(sin * inner, -cos * inner, sin * outer, -cos * outer);
        }
    }

    private static void DrawCardinals(ICanvas canvas, float radius, Color primary, Color secondary)
    {
        string[] labels =
        {
            AppServices.Loc["Compass_CardinalN"],
            AppServices.Loc["Compass_CardinalE"],
            AppServices.Loc["Compass_CardinalS"],
            AppServices.Loc["Compass_CardinalW"]
        };

        float labelRadius = radius * 0.76f;
        float fontSize = Math.Clamp(radius * 0.19f, 16f, 42f);
        float box = fontSize * 1.7f;
        canvas.FontSize = fontSize;

        for (int index = 0; index < labels.Length; index++)
        {
            float radians = index * 90f * MathF.PI / 180f;
            float x = MathF.Sin(radians) * labelRadius;
            float y = -MathF.Cos(radians) * labelRadius;

            canvas.FontColor = index == 0 ? NorthRed : index == 2 ? primary : secondary;
            canvas.DrawString(
                labels[index],
                x - (box / 2f),
                y - (box / 2f),
                box,
                box,
                HorizontalAlignment.Center,
                VerticalAlignment.Center);
        }
    }

    private static void DrawNorthArrow(ICanvas canvas, float radius)
    {
        float shaftHalf = radius * 0.055f;
        float tailY = radius * 0.24f;
        float neckY = -radius * 0.34f;
        float headHalf = radius * 0.17f;
        float tipY = -radius * 0.58f;

        var arrow = new PathF();
        arrow.MoveTo(-shaftHalf, tailY);
        arrow.LineTo(shaftHalf, tailY);
        arrow.LineTo(shaftHalf, neckY);
        arrow.LineTo(headHalf, neckY);
        arrow.LineTo(0f, tipY);
        arrow.LineTo(-headHalf, neckY);
        arrow.LineTo(-shaftHalf, neckY);
        arrow.Close();

        canvas.FillColor = NorthRed;
        canvas.FillPath(arrow);
    }
}
