using app.Models;
using Microsoft.Maui.Storage;
using SQLite;

namespace app.Services;

/// <summary>
/// Acceso a la base de datos local (SQLite) de la aplicación.
/// </summary>
public sealed class DatabaseService
{
    private const string DatabaseFileName = "tutils.db3";

    private readonly SQLiteConnection _connection;

    public DatabaseService()
    {
        string path = Path.Combine(FileSystem.AppDataDirectory, DatabaseFileName);
        _connection = new SQLiteConnection(path, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create);
        _connection.CreateTable<Setting>();
        _connection.CreateTable<RulerCalibration>();
        _connection.CreateTable<CustomLightRecord>();
        _connection.CreateTable<GridLightRecord>();
        _connection.CreateTable<AgeFavoriteRecord>();
        _connection.CreateTable<StrobeRecord>();
    }

    public string? GetSetting(string key) =>
        _connection.Table<Setting>().FirstOrDefault(setting => setting.Key == key)?.Value;

    public void SetSetting(string key, string value) =>
        _connection.InsertOrReplace(new Setting { Key = key, Value = value });

    public RulerCalibration? GetRulerCalibration() =>
        _connection.Table<RulerCalibration>().FirstOrDefault(calibration => calibration.Id == RulerCalibration.DefaultId);

    public void SaveRulerCalibration(RulerCalibration calibration) =>
        _connection.InsertOrReplace(calibration);

    // ------------------------------------------------------- luces personalizadas

    public List<CustomLightRecord> GetCustomLights() =>
        _connection.Table<CustomLightRecord>().OrderBy(light => light.Id).ToList();

    public CustomLightRecord? GetCustomLight(int id) =>
        _connection.Table<CustomLightRecord>().FirstOrDefault(light => light.Id == id);

    public int SaveCustomLight(CustomLightRecord light)
    {
        if (light.Id == 0)
            _connection.Insert(light);
        else
            _connection.Update(light);

        return light.Id;
    }

    public void DeleteCustomLight(int id) => _connection.Delete<CustomLightRecord>(id);

    // ------------------------------------------- luces personalizadas de cuadrícula

    public List<GridLightRecord> GetCustomGridLights() =>
        _connection.Table<GridLightRecord>().OrderBy(light => light.Id).ToList();

    public GridLightRecord? GetCustomGridLight(int id) =>
        _connection.Table<GridLightRecord>().FirstOrDefault(light => light.Id == id);

    public int SaveCustomGridLight(GridLightRecord light)
    {
        if (light.Id == 0)
            _connection.Insert(light);
        else
            _connection.Update(light);

        return light.Id;
    }

    public void DeleteCustomGridLight(int id) => _connection.Delete<GridLightRecord>(id);

    // ------------------------------------------------------- calculadora de edades

    public List<AgeFavoriteRecord> GetAgeFavorites() =>
        _connection.Table<AgeFavoriteRecord>().OrderBy(favorite => favorite.Id).ToList();

    public int SaveAgeFavorite(AgeFavoriteRecord favorite)
    {
        if (favorite.Id == 0)
            _connection.Insert(favorite);
        else
            _connection.Update(favorite);

        return favorite.Id;
    }

    public void DeleteAgeFavorite(int id) => _connection.Delete<AgeFavoriteRecord>(id);

    // ------------------------------------------------------- estrobos personalizados

    public List<StrobeRecord> GetCustomStrobes() =>
        _connection.Table<StrobeRecord>().OrderBy(strobe => strobe.Id).ToList();

    public StrobeRecord? GetCustomStrobe(int id) =>
        _connection.Table<StrobeRecord>().FirstOrDefault(strobe => strobe.Id == id);

    public int SaveCustomStrobe(StrobeRecord strobe)
    {
        if (strobe.Id == 0)
            _connection.Insert(strobe);
        else
            _connection.Update(strobe);

        return strobe.Id;
    }

    public void DeleteCustomStrobe(int id) => _connection.Delete<StrobeRecord>(id);
}
