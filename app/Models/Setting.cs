using SQLite;

namespace app.Models;

/// <summary>
/// Par clave/valor usado para guardar las preferencias de la aplicación
/// (tema, idioma, unidad de la regla, etc.).
/// </summary>
[Table("settings")]
public sealed class Setting
{
    [PrimaryKey]
    [MaxLength(64)]
    public string Key { get; set; } = string.Empty;

    [MaxLength(256)]
    public string Value { get; set; } = string.Empty;
}
