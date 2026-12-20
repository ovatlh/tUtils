namespace app.Models;

/// <summary>
/// Un paso de la secuencia de una luz de emergencia.
/// </summary>
/// <param name="Top">Color de la mitad superior de la pantalla; <c>null</c> la deja apagada.</param>
/// <param name="Bottom">Color de la mitad inferior de la pantalla; <c>null</c> la deja apagada.</param>
/// <param name="Units">Duración relativa del paso (se multiplica por la velocidad ajustada por el usuario).</param>
public sealed record EmergencyLightStep(Color? Top, Color? Bottom, double Units)
{
    /// <summary>Duración relativa mínima permitida para un paso editable.</summary>
    public const double MinUnits = 0.1;
    /// <summary>Duración relativa máxima permitida para un paso editable.</summary>
    public const double MaxUnits = 5.0;
    /// <summary>Duración relativa predeterminada para un paso nuevo.</summary>
    public const double DefaultUnits = 1.0;
    /// <summary>Incremento de la duración relativa al editar un paso.</summary>
    public const double UnitsIncrement = 0.1;
}

/// <summary>
/// Definición de un tipo de luz de emergencia. Los textos se resuelven con las
/// claves <see cref="NameKey"/> y <see cref="DescriptionKey"/> en los archivos .resx.
/// </summary>
public sealed record EmergencyLightPattern(
    string Id,
    string NameKey,
    string DescriptionKey,
    IReadOnlyList<EmergencyLightStep> Steps);
