namespace app.Models;

/// <summary>
/// Un paso de la secuencia de un estrobo: el estado (encendido o apagado) y
/// cuánto dura ese estado en milisegundos.
/// </summary>
public sealed record StrobeStep(bool IsOn, int DurationMs)
{
    /// <summary>Duración mínima permitida para un paso, en milisegundos.</summary>
    public const int MinDurationMs = 10;

    /// <summary>Duración máxima permitida para un paso, en milisegundos.</summary>
    public const int MaxDurationMs = 60000;

    /// <summary>Duración predeterminada para un paso nuevo, en milisegundos.</summary>
    public const int DefaultDurationMs = 100;
}

/// <summary>
/// Definición de un estrobo predefinido. Los textos se resuelven con las claves
/// <see cref="NameKey"/> y <see cref="DescriptionKey"/> en los archivos .resx.
/// </summary>
public sealed record StrobePattern(
    string Id,
    string NameKey,
    string DescriptionKey,
    IReadOnlyList<StrobeStep> Steps);
