using System.Globalization;
using app.Services;
using Microsoft.Maui.Graphics;

namespace app.Views;

/// <summary>Unidad de medida de la regla.</summary>
public enum RulerUnit
{
    Cm,
    Inch
}

/// <summary>
/// Dibuja la regla: banda horizontal en el borde superior, banda vertical en el
/// borde izquierdo, marcas, etiquetas, el cursor de lectura y las guías de calibración.
/// La lectura y la calibración se hacen a lo largo del lado izquierdo (el más largo
/// del dispositivo), midiendo desde el borde superior.
/// Todas las medidas se expresan en DIP (píxeles independientes del dispositivo);
/// la conversión a centímetros reales la aporta <see cref="DipPerCm"/>.
/// </summary>
public sealed class RulerDrawable : IDrawable
{
    /// <summary>Ancho de cada banda de la regla.</summary>
    public const float BandSize = 60f;

    private const float MajorTick = 26f;
    private const float MediumTick = 16f;
    private const float MinorTick = 9f;
    private const float LabelGap = 6f;

    public float DipPerCm { get; set; } = 55f;

    public RulerUnit Unit { get; set; } = RulerUnit.Cm;

    /// <summary>Activa las guías de la referencia de calibración.</summary>
    public bool ShowCalibration { get; set; }

    /// <summary>Valor de la referencia de calibración, en la unidad actual.</summary>
    public float ReferenceValue { get; set; } = 5f;

    /// <summary>
    /// Posición del cursor de lectura vertical en DIP, medida desde el borde
    /// superior (eje vertical, el lado más largo del dispositivo).
    /// </summary>
    public float? CursorDip { get; set; }

    /// <summary>
    /// Posición de la guía horizontal en DIP, medida desde el borde izquierdo
    /// (eje horizontal de la regla superior).
    /// </summary>
    public float? HorizontalCursorDip { get; set; }

    /// <summary>Longitud de una unidad en centímetros.</summary>
    public float CmPerUnit => Unit == RulerUnit.Cm ? 1f : 2.54f;

    public string UnitSymbol =>
        Unit == RulerUnit.Cm ? AppServices.Loc["Unit_Cm"] : AppServices.Loc["Unit_In"];

    public float UnitToCm(float value) => value * CmPerUnit;

    public float CmToUnit(float cm) => Unit == RulerUnit.Cm ? cm : cm / 2.54f;

    /// <summary>Convierte una distancia en DIP a la unidad actual.</summary>
    public float DipToUnit(float dip) => CmToUnit(DipPerCm <= 0 ? 0 : dip / DipPerCm);

    /// <summary>Convierte un valor de la unidad actual a DIP.</summary>
    public float UnitToDip(float value) => UnitToCm(value) * DipPerCm;

    public string Format(float value) =>
        value.ToString("0.00", CultureInfo.CurrentCulture) + " " + UnitSymbol;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (DipPerCm <= 0 || dirtyRect.Width <= 0 || dirtyRect.Height <= 0)
            return;

        ThemeService theme = AppServices.Theme;
        Color majorColor = theme.TextPrimary;
        Color minorColor = theme.IsDark ? Color.FromArgb("#8A8A8A") : Color.FromArgb("#9A9A9A");
        Color labelColor = theme.IsDark ? Color.FromArgb("#D8D8D8") : Color.FromArgb("#4A4A4A");
        Color accent = theme.Accent;

        float width = dirtyRect.Width;
        float height = dirtyRect.Height;

        // Bandas de fondo de la regla.
        canvas.FillColor = theme.Surface;
        canvas.FillRectangle(0, 0, width, BandSize);
        canvas.FillRectangle(0, 0, BandSize, height);

        canvas.StrokeColor = theme.Border;
        canvas.StrokeSize = 1;
        canvas.DrawLine(0, BandSize, width, BandSize);
        canvas.DrawLine(BandSize, 0, BandSize, height);

        // Marcas y etiquetas.
        DrawTicks(canvas, width, majorColor, minorColor, horizontal: true);
        DrawTicks(canvas, height, majorColor, minorColor, horizontal: false);
        DrawLabels(canvas, width, labelColor, horizontal: true);
        DrawLabels(canvas, height, labelColor, horizontal: false);

        // Guías de calibración: se miden a lo largo del lado izquierdo, que es
        // el más largo del dispositivo.
        if (ShowCalibration)
        {
            float referenceDip = UnitToDip(ReferenceValue);

            canvas.StrokeColor = accent;
            canvas.StrokeSize = 2;
            canvas.DrawLine(0, 1, width, 1);
            canvas.DrawLine(0, referenceDip, width, referenceDip);

            canvas.FontColor = accent;
            canvas.FontSize = 12;
            string referenceText = Format(ReferenceValue);
            float labelY = referenceDip + 5;
            if (labelY > height - 20)
                labelY = referenceDip - 23;
            canvas.DrawString(referenceText, BandSize + 8, labelY, 120, 18, HorizontalAlignment.Left, VerticalAlignment.Top);
        }

        // Guía vertical de lectura (línea horizontal a lo largo del lado izquierdo).
        if (CursorDip is float cursor)
        {
            canvas.StrokeColor = accent;
            canvas.StrokeSize = 1.5f;
            canvas.DrawLine(0, cursor, width, cursor);

            canvas.FillColor = accent;
            canvas.FillCircle(6f, cursor, 4f);
        }

        // Guía horizontal de lectura (línea vertical a lo largo de la regla superior).
        if (HorizontalCursorDip is float horizontal)
        {
            canvas.StrokeColor = accent;
            canvas.StrokeSize = 1.5f;
            canvas.DrawLine(horizontal, 0, horizontal, height);

            canvas.FillColor = accent;
            canvas.FillCircle(horizontal, 6f, 4f);
        }
    }

    private void DrawTicks(ICanvas canvas, float length, Color majorColor, Color minorColor, bool horizontal)
    {
        int minorsPerUnit = Unit == RulerUnit.Cm ? 10 : 8;
        float minorDip = UnitToDip(1f / minorsPerUnit);
        float mediumDip = UnitToDip(0.5f);

        bool drawMinor = minorDip >= 3f;
        bool drawMedium = mediumDip >= 6f;

        int count = (int)(length / minorDip) + 1;

        for (int i = 0; i <= count; i++)
        {
            float dip = i * minorDip;
            bool isMajor = i % minorsPerUnit == 0;
            bool isMedium = i % (minorsPerUnit / 2) == 0;

            if (isMajor)
            {
                canvas.StrokeColor = majorColor;
                canvas.StrokeSize = 1.6f;
            }
            else if (isMedium)
            {
                if (!drawMedium)
                    continue;
                canvas.StrokeColor = minorColor;
                canvas.StrokeSize = 1.2f;
            }
            else
            {
                if (!drawMinor)
                    continue;
                canvas.StrokeColor = minorColor;
                canvas.StrokeSize = 1f;
            }

            float size = isMajor ? MajorTick : isMedium ? MediumTick : MinorTick;

            if (horizontal)
                canvas.DrawLine(dip, 0, dip, size);
            else
                canvas.DrawLine(0, dip, size, dip);
        }
    }

    private void DrawLabels(ICanvas canvas, float length, Color color, bool horizontal)
    {
        float majorDip = UnitToDip(1f);
        int labelEvery = 1;

        // Etiquetas cada 1, 2, 5, 10... unidades, para que nunca se encimen.
        foreach (int candidate in new[] { 1, 2, 5, 10, 20, 50, 100 })
        {
            labelEvery = candidate;
            if (majorDip * candidate >= 26f)
                break;
        }

        canvas.FontColor = color;
        canvas.FontSize = 11;

        for (int unit = 0; unit * majorDip <= length; unit += labelEvery)
        {
            float dip = unit * majorDip;
            string text = unit.ToString(CultureInfo.CurrentCulture);

            if (horizontal)
                canvas.DrawString(text, dip + 3f, MajorTick + LabelGap, 70, 16, HorizontalAlignment.Left, VerticalAlignment.Top);
            else
                canvas.DrawString(text, MajorTick + LabelGap, dip - 8f, 50, 16, HorizontalAlignment.Left, VerticalAlignment.Center);
        }
    }
}
