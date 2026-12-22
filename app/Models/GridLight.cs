using SQLite;

namespace app.Models;

/// <summary>
/// Límites compartidos para el tamaño y la separación de una cuadrícula de luz.
/// </summary>
public static class GridLightLimits
{
    public const int MinColumns = 1;
    public const int MaxColumns = 8;
    public const int MinRows = 1;
    public const int MaxRows = 8;
    public const double MinGap = 0;
    public const double MaxGap = 200;
    public const double DefaultGap = 8;
}

/// <summary>
/// Un paso de la secuencia de una luz personalizada de cuadrícula.
/// </summary>
/// <param name="Cells">
/// Color de cada celda en este paso, en orden por filas (de izquierda a derecha
/// y de arriba hacia abajo). Debe tener <c>columnas × filas</c> elementos.
/// </param>
/// <param name="Units">Duración relativa del paso respecto al tiempo base ajustado por el usuario.</param>
public sealed record GridLightStep(IReadOnlyList<Color> Cells, double Units)
{
    public const double MinUnits = 0.1;
    public const double MaxUnits = 5.0;
    public const double DefaultUnits = 1.0;
    public const double UnitsIncrement = 0.1;
}

/// <summary>
/// Definición de una luz personalizada predefinida (por ejemplo, el semáforo).
/// Los textos se resuelven con las claves <see cref="NameKey"/> y
/// <see cref="DescriptionKey"/> en los archivos .resx.
/// </summary>
public sealed record GridLightPattern(
    string Id,
    string NameKey,
    string DescriptionKey,
    int Columns,
    int Rows,
    double Gap,
    IReadOnlyList<GridLightStep> Steps);

/// <summary>
/// Luz personalizada creada por el usuario: tamaño de la cuadrícula, separación
/// entre celdas y secuencia de pasos con el color de cada celda.
/// </summary>
public sealed class CustomGridLight
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Columns { get; set; } = GridLightLimits.MinColumns;

    public int Rows { get; set; } = GridLightLimits.MinRows;

    public double Gap { get; set; } = GridLightLimits.DefaultGap;

    public List<GridLightStep> Steps { get; set; } = new();
}

/// <summary>
/// Registro de la tabla SQLite donde se guardan las luces personalizadas de
/// cuadrícula. Los pasos se serializan como JSON.
/// </summary>
public sealed class GridLightRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Columns { get; set; } = GridLightLimits.MinColumns;

    public int Rows { get; set; } = GridLightLimits.MinRows;

    public double Gap { get; set; } = GridLightLimits.DefaultGap;

    public string Steps { get; set; } = "[]";
}
