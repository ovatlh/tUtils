using SQLite;

namespace app.Models;

/// <summary>
/// Luz de emergencia creada por el usuario. Se compone de un nombre y una
/// secuencia de pasos (cada paso tiene color superior, color inferior y duración).
/// </summary>
public sealed class CustomLight
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public List<EmergencyLightStep> Steps { get; set; } = new();
}

/// <summary>
/// Registro de la tabla SQLite donde se guardan las luces personalizadas.
/// Los pasos se serializan como JSON para mantener el formato simple y extensible.
/// </summary>
public sealed class CustomLightRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Steps { get; set; } = "[]";
}
