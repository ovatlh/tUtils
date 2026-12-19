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
    }

    public string? GetSetting(string key) =>
        _connection.Table<Setting>().FirstOrDefault(setting => setting.Key == key)?.Value;

    public void SetSetting(string key, string value) =>
        _connection.InsertOrReplace(new Setting { Key = key, Value = value });

    public RulerCalibration? GetRulerCalibration() =>
        _connection.Table<RulerCalibration>().FirstOrDefault(calibration => calibration.Id == RulerCalibration.DefaultId);

    public void SaveRulerCalibration(RulerCalibration calibration) =>
        _connection.InsertOrReplace(calibration);
}
