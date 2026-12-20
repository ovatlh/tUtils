namespace app.Models;

/// <summary>
/// Un paso de la secuencia de una luz de emergencia.
/// </summary>
/// <param name="Left">Color de la mitad izquierda de la pantalla; <c>null</c> la deja apagada.</param>
/// <param name="Right">Color de la mitad derecha de la pantalla; <c>null</c> la deja apagada.</param>
/// <param name="Units">Duración relativa del paso (se multiplica por la velocidad ajustada por el usuario).</param>
public sealed record EmergencyLightStep(Color? Left, Color? Right, double Units);

/// <summary>
/// Definición de un tipo de luz de emergencia. Los textos se resuelven con las
/// claves <see cref="NameKey"/> y <see cref="DescriptionKey"/> en los archivos .resx.
/// </summary>
public sealed record EmergencyLightPattern(
    string Id,
    string NameKey,
    string DescriptionKey,
    IReadOnlyList<EmergencyLightStep> Steps);
