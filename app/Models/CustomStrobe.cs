using SQLite;

namespace app.Models;

/// <summary>
/// Estrobo creado por el usuario. Se compone de un nombre y una secuencia de
/// pasos con estado (encendido/apagado) y duración en milisegundos.
/// </summary>
public sealed class CustomStrobe
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public Color Color { get; set; } = Colors.White;

    public List<StrobeStep> Steps { get; set; } = new();
}

/// <summary>
/// Registro de la tabla SQLite donde se guardan los estrobos personalizados.
/// Los pasos se serializan como JSON.
/// </summary>
public sealed class StrobeRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = "#FFFFFF";

    public string Steps { get; set; } = "[]";
}
