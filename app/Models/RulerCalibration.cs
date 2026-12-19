using SQLite;

namespace app.Models;

/// <summary>
/// Calibración de la regla: cuántos píxeles independientes del dispositivo (DIP)
/// corresponden a un centímetro real. Se guarda en la base de datos local para
/// que el usuario no tenga que volver a calibrar.
/// </summary>
[Table("ruler_calibration")]
public sealed class RulerCalibration
{
    public const int DefaultId = 1;

    [PrimaryKey]
    public int Id { get; set; } = DefaultId;

    /// <summary>DIP por centímetro real.</summary>
    public double DipPerCm { get; set; }

    public DateTime UpdatedAt { get; set; }
}
