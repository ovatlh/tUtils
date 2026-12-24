using app.Models;
using app.Services;
using Microsoft.Maui.Graphics;

namespace app.Views;

/// <summary>
/// Dibuja la guía visual de la figura seleccionada en la calculadora de áreas.
/// El dibujo se crea en un espacio fijo y se escala para caber en el control.
/// </summary>
public sealed class AreaFigureDrawable : IDrawable
{
    private const float DesignWidth = 340f;
    private const float DesignHeight = 220f;

    public AreaFigure? Figure { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        AreaFigure? figure = Figure;
        if (figure is null || dirtyRect.Width <= 0 || dirtyRect.Height <= 0)
            return;

        ThemeService theme = AppServices.Theme;

        var symbols = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (AreaParameter parameter in figure.Parameters)
            symbols[parameter.Id] = parameter.Symbol;

        var context = new AreaDiagramContext(
            Primary: theme.TextPrimary,
            Secondary: theme.TextSecondary,
            Fill: theme.Accent.WithAlpha(0.12f),
            Symbols: symbols);

        float scale = MathF.Min(
            (dirtyRect.Width - 8f) / DesignWidth,
            (dirtyRect.Height - 8f) / DesignHeight);
        if (scale <= 0f)
            return;

        float offsetX = dirtyRect.Left + (dirtyRect.Width - DesignWidth * scale) / 2f;
        float offsetY = dirtyRect.Top + (dirtyRect.Height - DesignHeight * scale) / 2f;

        canvas.SaveState();
        canvas.Translate(offsetX, offsetY);
        canvas.Scale(scale, scale);
        figure.Draw(canvas, new RectF(0f, 0f, DesignWidth, DesignHeight), context);
        canvas.RestoreState();
    }
}
