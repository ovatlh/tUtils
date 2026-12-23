using Microsoft.Maui.Graphics;

namespace app.Models;

/// <summary>Medida de entrada de una figura geométrica.</summary>
/// <param name="Id">Identificador interno de la medida.</param>
/// <param name="LabelKey">Clave de localización del nombre de la medida.</param>
/// <param name="Symbol">Letra o símbolo que se muestra en el dibujo de guía.</param>
public sealed record AreaParameter(string Id, string LabelKey, string Symbol);

/// <summary>
/// Figura disponible en la calculadora de áreas. Cada figura declara sus
/// medidas, la fórmula que se muestra, cómo se calcula su área y cómo se dibuja
/// la guía visual. Las figuras en 3D pueden declarar además su volumen. Para
/// agregar otra figura basta con añadir una entrada al catálogo
/// (<see cref="app.Services.AreaFigureCatalog"/>) y sus textos.
/// </summary>
public sealed record AreaFigure(
    string Id,
    string NameKey,
    string Formula,
    IReadOnlyList<AreaParameter> Parameters,
    Func<IReadOnlyDictionary<string, double>, double> Calculate,
    Action<ICanvas, RectF, AreaDiagramContext> Draw,
    Func<IReadOnlyDictionary<string, double>, string?>? Validate = null,
    string? VolumeFormula = null,
    Func<IReadOnlyDictionary<string, double>, double>? CalculateVolume = null)
{
    public bool HasVolume => CalculateVolume is not null;
}

/// <summary>Colores y símbolos que usa el dibujo de una figura.</summary>
public sealed record AreaDiagramContext(
    Color Primary,
    Color Secondary,
    Color Fill,
    IReadOnlyDictionary<string, string> Symbols);
