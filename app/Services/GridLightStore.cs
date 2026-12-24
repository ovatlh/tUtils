using System.Text.Json;
using app.Models;

namespace app.Services;

/// <summary>
/// Acceso de alto nivel a las luces personalizadas de cuadrícula guardadas en la
/// base de datos local. Convierte entre los pasos con colores (<see cref="GridLightStep"/>)
/// y el JSON almacenado en SQLite.
/// </summary>
public static class GridLightStore
{
    private sealed record StoredStep(string[] Colors, double Units);

    public static IReadOnlyList<CustomGridLight> GetAll()
    {
        List<GridLightRecord> records = AppServices.Database.GetCustomGridLights();
        var result = new List<CustomGridLight>(records.Count);

        foreach (GridLightRecord record in records)
            result.Add(ToModel(record));

        return result;
    }

    public static CustomGridLight? Get(int id)
    {
        GridLightRecord? record = AppServices.Database.GetCustomGridLight(id);
        return record is null ? null : ToModel(record);
    }

    public static int Save(CustomGridLight light)
    {
        int columns = Math.Clamp(light.Columns, GridLightLimits.MinColumns, GridLightLimits.MaxColumns);
        int rows = Math.Clamp(light.Rows, GridLightLimits.MinRows, GridLightLimits.MaxRows);
        int cellCount = columns * rows;

        var steps = new List<StoredStep>(light.Steps.Count);
        foreach (GridLightStep step in light.Steps)
        {
            var colors = new string[cellCount];
            for (int i = 0; i < cellCount; i++)
            {
                Color color = i < step.Cells.Count ? step.Cells[i] : Colors.Black;
                colors[i] = ColorHex.ToHex(color);
            }

            steps.Add(new StoredStep(
                colors,
                Math.Clamp(step.Units, GridLightStep.MinUnits, GridLightStep.MaxUnits)));
        }

        var record = new GridLightRecord
        {
            Id = light.Id,
            Name = light.Name.Trim(),
            Columns = columns,
            Rows = rows,
            Gap = Math.Clamp(light.Gap, GridLightLimits.MinGap, GridLightLimits.MaxGap),
            Steps = JsonSerializer.Serialize(steps)
        };

        return AppServices.Database.SaveCustomGridLight(record);
    }

    public static void Delete(int id) => AppServices.Database.DeleteCustomGridLight(id);

    private static CustomGridLight ToModel(GridLightRecord record)
    {
        int columns = Math.Clamp(record.Columns, GridLightLimits.MinColumns, GridLightLimits.MaxColumns);
        int rows = Math.Clamp(record.Rows, GridLightLimits.MinRows, GridLightLimits.MaxRows);
        int cellCount = columns * rows;

        var light = new CustomGridLight
        {
            Id = record.Id,
            Name = record.Name,
            Columns = columns,
            Rows = rows,
            Gap = Math.Clamp(
                double.IsNaN(record.Gap) || double.IsInfinity(record.Gap)
                    ? GridLightLimits.DefaultGap
                    : record.Gap,
                GridLightLimits.MinGap,
                GridLightLimits.MaxGap)
        };

        try
        {
            List<StoredStep>? steps = JsonSerializer.Deserialize<List<StoredStep>>(record.Steps);
            if (steps is null)
                return light;

            foreach (StoredStep step in steps)
            {
                string[] storedColors = step.Colors ?? Array.Empty<string>();
                var cells = new Color[cellCount];
                for (int i = 0; i < cellCount; i++)
                {
                    cells[i] = i < storedColors.Length
                        ? ColorHex.FromHex(storedColors[i]) ?? Colors.Black
                        : Colors.Black;
                }

                light.Steps.Add(new GridLightStep(
                    cells,
                    Math.Clamp(step.Units, GridLightStep.MinUnits, GridLightStep.MaxUnits)));
            }
        }
        catch
        {
            // Si el JSON guardado está dañado se devuelve la luz sin pasos.
            light.Steps.Clear();
        }

        return light;
    }
}
