using System.Globalization;
using app.Models;

namespace app.Services;

/// <summary>
/// Acceso de alto nivel a las fechas favoritas guardadas en la base de datos
/// local. Las fechas se guardan en UTC (0) y se convierten a la zona horaria
/// del dispositivo cuando se muestran.
/// </summary>
public static class AgeFavoriteStore
{
    public static IReadOnlyList<AgeFavorite> GetAll()
    {
        List<AgeFavoriteRecord> records = AppServices.Database.GetAgeFavorites();
        var result = new List<AgeFavorite>(records.Count);

        foreach (AgeFavoriteRecord record in records)
        {
            if (!DateTime.TryParse(
                    record.DateUtc,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out DateTime parsed))
            {
                continue;
            }

            DateTime utc = DateTime.SpecifyKind(parsed.ToUniversalTime(), DateTimeKind.Utc);
            result.Add(new AgeFavorite
            {
                Id = record.Id,
                Name = record.Name,
                UtcDate = utc
            });
        }

        return result;
    }

    public static AgeFavorite Add(string name, DateTime utcDate)
    {
        DateTime utc = DateTime.SpecifyKind(utcDate.ToUniversalTime(), DateTimeKind.Utc);
        var record = new AgeFavoriteRecord
        {
            Name = name.Trim(),
            DateUtc = utc.ToString("O", CultureInfo.InvariantCulture)
        };

        int id = AppServices.Database.SaveAgeFavorite(record);

        return new AgeFavorite
        {
            Id = id,
            Name = record.Name,
            UtcDate = utc
        };
    }

    public static AgeFavorite Update(int id, string name, DateTime utcDate)
    {
        DateTime utc = DateTime.SpecifyKind(utcDate.ToUniversalTime(), DateTimeKind.Utc);
        var record = new AgeFavoriteRecord
        {
            Id = id,
            Name = name.Trim(),
            DateUtc = utc.ToString("O", CultureInfo.InvariantCulture)
        };

        AppServices.Database.SaveAgeFavorite(record);

        return new AgeFavorite
        {
            Id = id,
            Name = record.Name,
            UtcDate = utc
        };
    }

    public static void Delete(int id) => AppServices.Database.DeleteAgeFavorite(id);
}
