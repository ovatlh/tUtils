using System.Text.Json;
using app.Models;

namespace app.Services;

/// <summary>
/// Acceso de alto nivel a las luces personalizadas guardadas en la base de datos
/// local. Convierte entre los pasos con colores (<see cref="EmergencyLightStep"/>)
/// y el JSON almacenado en SQLite.
/// </summary>
public static class CustomLightStore
{
    private sealed record StoredStep(string? Top, string? Bottom, double Units);

    public static IReadOnlyList<CustomLight> GetAll()
    {
        List<CustomLightRecord> records = AppServices.Database.GetCustomLights();
        var result = new List<CustomLight>(records.Count);

        foreach (CustomLightRecord record in records)
            result.Add(ToModel(record));

        return result;
    }

    public static CustomLight? Get(int id)
    {
        CustomLightRecord? record = AppServices.Database.GetCustomLight(id);
        return record is null ? null : ToModel(record);
    }

    public static int Save(CustomLight light)
    {
        var steps = new List<StoredStep>(light.Steps.Count);
        foreach (EmergencyLightStep step in light.Steps)
        {
            steps.Add(new StoredStep(
                step.Top is null ? null : ColorHex.ToHex(step.Top),
                step.Bottom is null ? null : ColorHex.ToHex(step.Bottom),
                Math.Clamp(step.Units, EmergencyLightStep.MinUnits, EmergencyLightStep.MaxUnits)));
        }

        var record = new CustomLightRecord
        {
            Id = light.Id,
            Name = light.Name.Trim(),
            Steps = JsonSerializer.Serialize(steps)
        };

        return AppServices.Database.SaveCustomLight(record);
    }

    public static void Delete(int id) => AppServices.Database.DeleteCustomLight(id);

    private static CustomLight ToModel(CustomLightRecord record)
    {
        var light = new CustomLight
        {
            Id = record.Id,
            Name = record.Name
        };

        try
        {
            List<StoredStep>? steps = JsonSerializer.Deserialize<List<StoredStep>>(record.Steps);
            if (steps is null)
                return light;

            foreach (StoredStep step in steps)
            {
                light.Steps.Add(new EmergencyLightStep(
                    ColorHex.FromHex(step.Top),
                    ColorHex.FromHex(step.Bottom),
                    Math.Clamp(step.Units, EmergencyLightStep.MinUnits, EmergencyLightStep.MaxUnits)));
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
