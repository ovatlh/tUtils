using SQLite;

namespace app.Models;

/// <summary>
/// Fecha guardada como favorita en la calculadora de edades.
/// La fecha se conserva en UTC para mostrarla en la zona horaria local del dispositivo.
/// </summary>
public sealed class AgeFavorite
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime UtcDate { get; set; }
}

/// <summary>
/// Registro de la tabla SQLite donde se guardan las fechas favoritas.
/// La fecha se almacena como texto ISO 8601 en UTC (termina en Z).
/// </summary>
public sealed class AgeFavoriteRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string DateUtc { get; set; } = string.Empty;
}
