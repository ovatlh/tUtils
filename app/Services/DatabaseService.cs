using System.Text;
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

    private static readonly byte[] SqliteHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");

    private readonly string _databasePath;
    private SQLiteConnection _connection;

    public DatabaseService()
    {
        _databasePath = Path.Combine(FileSystem.AppDataDirectory, DatabaseFileName);
        _connection = OpenConnection();
    }

    private SQLiteConnection OpenConnection()
    {
        var connection = new SQLiteConnection(_databasePath, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create);
        try
        {
            connection.CreateTable<Setting>();
            connection.CreateTable<RulerCalibration>();
            connection.CreateTable<CustomLightRecord>();
            connection.CreateTable<GridLightRecord>();
            connection.CreateTable<AgeFavoriteRecord>();
            connection.CreateTable<StrobeRecord>();
            return connection;
        }
        catch
        {
            connection.Close();
            throw;
        }
    }

    // ------------------------------------------------------ copia de seguridad

    /// <summary>
    /// Escribe una copia consistente de la base de datos actual en el flujo
    /// indicado. La conexión se cierra temporalmente para volcar todos los
    /// cambios pendientes antes de leer el archivo.
    /// </summary>
    public void WriteSnapshot(Stream destination)
    {
        ArgumentNullException.ThrowIfNull(destination);

        _connection.Close();
        try
        {
            using var source = new FileStream(_databasePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            source.CopyTo(destination);
        }
        finally
        {
            _connection = OpenConnection();
        }
    }

    /// <summary>
    /// Reemplaza la base de datos local por el contenido del flujo indicado.
    /// El archivo se valida antes de tocar la base de datos actual; si algo
    /// falla durante el reemplazo se intenta restaurar la copia anterior.
    /// </summary>
    /// <exception cref="InvalidDataException">
    /// El archivo no es una base de datos SQLite válida de tUtils.
    /// </exception>
    public void ReplaceWith(Stream source)
    {
        ArgumentNullException.ThrowIfNull(source);

        string directory = Path.GetDirectoryName(_databasePath)!;
        string stagingPath = Path.Combine(directory, "tutils.import.tmp");
        string backupPath = Path.Combine(directory, "tutils.rollback.tmp");

        DeleteIfExists(stagingPath);
        DeleteIfExists(backupPath);

        bool connectionClosed = false;
        bool originalMoved = false;

        try
        {
            using (var staging = new FileStream(
                       stagingPath,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None))
            {
                source.CopyTo(staging);
            }

            ValidateDatabaseFile(stagingPath);

            _connection.Close();
            connectionClosed = true;

            // Los archivos auxiliares del SQLite pertenecen a la base anterior;
            // si se dejan, podrían aplicarse sobre el archivo importado.
            DeleteSidecars(_databasePath);

            File.Move(_databasePath, backupPath);
            originalMoved = true;
            File.Move(stagingPath, _databasePath);

            _connection = OpenConnection();

            connectionClosed = false;
            originalMoved = false;
            DeleteIfExists(backupPath);
        }
        catch
        {
            if (connectionClosed)
            {
                try
                {
                    _connection.Close();
                }
                catch
                {
                    // La conexión ya puede estar cerrada.
                }

                if (originalMoved && File.Exists(backupPath))
                {
                    DeleteIfExists(_databasePath);
                    DeleteSidecars(_databasePath);
                    try
                    {
                        File.Move(backupPath, _databasePath);
                    }
                    catch
                    {
                        // Si la restauración falla se conserva la copia de seguridad.
                    }
                }

                try
                {
                    _connection = OpenConnection();
                }
                catch
                {
                    // La excepción original es la que se informa al usuario.
                }
            }

            throw;
        }
        finally
        {
            DeleteIfExists(stagingPath);
        }
    }

    private static void ValidateDatabaseFile(string path)
    {
        Span<byte> header = stackalloc byte[16];
        using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            int read = 0;
            while (read < header.Length)
            {
                int chunk = file.Read(header[read..]);
                if (chunk == 0)
                    break;
                read += chunk;
            }

            if (read != header.Length || !header.SequenceEqual(SqliteHeader))
                throw new InvalidDataException("El archivo no es una base de datos SQLite válida.");
        }

        try
        {
            using var test = new SQLiteConnection(path, SQLiteOpenFlags.ReadOnly);

            string? integrity = test.ExecuteScalar<string>("PRAGMA integrity_check;");
            if (!string.Equals(integrity, "ok", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("La base de datos está dañada.");

            int hasSettings = test.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'settings';");
            if (hasSettings != 1)
                throw new InvalidDataException("El archivo no contiene la estructura de datos de tUtils.");
        }
        catch (SQLiteException ex)
        {
            throw new InvalidDataException("El archivo no es una base de datos válida de tUtils.", ex);
        }
    }

    private static void DeleteSidecars(string databasePath)
    {
        DeleteIfExists(databasePath + "-wal");
        DeleteIfExists(databasePath + "-shm");
        DeleteIfExists(databasePath + "-journal");
    }

    private static void DeleteIfExists(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // La limpieza es best-effort.
        }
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
