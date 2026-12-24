using System.Text.Json;
using app.Models;

namespace app.Services;

/// <summary>
/// Acceso de alto nivel a los estrobos personalizados guardados en la base de
/// datos local. Convierte entre los pasos (<see cref="StrobeStep"/>) y el JSON
/// almacenado en SQLite.
/// </summary>
public static class CustomStrobeStore
{
    private sealed record StoredStep(bool IsOn, int DurationMs);

    public static IReadOnlyList<CustomStrobe> GetAll()
    {
        List<StrobeRecord> records = AppServices.Database.GetCustomStrobes();
        var result = new List<CustomStrobe>(records.Count);

        foreach (StrobeRecord record in records)
            result.Add(ToModel(record));

        return result;
    }

    public static CustomStrobe? Get(int id)
    {
        StrobeRecord? record = AppServices.Database.GetCustomStrobe(id);
        return record is null ? null : ToModel(record);
    }

    public static int Save(CustomStrobe strobe)
    {
        var steps = new List<StoredStep>(strobe.Steps.Count);
        foreach (StrobeStep step in strobe.Steps)
        {
            steps.Add(new StoredStep(
                step.IsOn,
                Math.Clamp(step.DurationMs, StrobeStep.MinDurationMs, StrobeStep.MaxDurationMs)));
        }

        var record = new StrobeRecord
        {
            Id = strobe.Id,
            Name = strobe.Name.Trim(),
            Color = ColorHex.ToHex(strobe.Color),
            Steps = JsonSerializer.Serialize(steps)
        };

        return AppServices.Database.SaveCustomStrobe(record);
    }

    public static void Delete(int id) => AppServices.Database.DeleteCustomStrobe(id);

    private static CustomStrobe ToModel(StrobeRecord record)
    {
        var strobe = new CustomStrobe
        {
            Id = record.Id,
            Name = record.Name,
            Color = ColorHex.FromHex(record.Color) ?? Colors.White
        };

        try
        {
            List<StoredStep>? steps = JsonSerializer.Deserialize<List<StoredStep>>(record.Steps);
            if (steps is null)
                return strobe;

            foreach (StoredStep step in steps)
            {
                strobe.Steps.Add(new StrobeStep(
                    step.IsOn,
                    Math.Clamp(step.DurationMs, StrobeStep.MinDurationMs, StrobeStep.MaxDurationMs)));
            }
        }
        catch
        {
            // Si el JSON guardado está dañado se devuelve el estrobo sin pasos.
            strobe.Steps.Clear();
        }

        return strobe;
    }
}
