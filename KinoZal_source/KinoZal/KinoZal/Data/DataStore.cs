using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using KinoZal.Models;

namespace KinoZal.Data;

/// <summary>Корневой объект, который целиком сохраняется в файл JSON.</summary>
public class CinemaData
{
    public List<User> Users { get; set; } = new();
    public List<Movie> Movies { get; set; } = new();
    public List<Hall> Halls { get; set; } = new();
    public List<Session> Sessions { get; set; } = new();
    public List<Ticket> Tickets { get; set; } = new();
}

/// <summary>
/// Хранилище данных приложения. Загружает и сохраняет CinemaData в файл
/// %AppData%\KinoZal\cinema_data.json. Запись выполняется через временный файл,
/// чтобы при сбое во время сохранения не потерять данные.
/// </summary>
public class DataStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _path;

    public CinemaData Data { get; private set; } = new();

    public string FilePath => _path;

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "KinoZal", "cinema_data.json");

    public DataStore(string path)
    {
        _path = path;
    }

    public void Load()
    {
        if (File.Exists(_path))
        {
            try
            {
                string json = File.ReadAllText(_path, Encoding.UTF8);
                Data = JsonSerializer.Deserialize<CinemaData>(json, Options) ?? new CinemaData();
                return;
            }
            catch (JsonException)
            {
                // Файл повреждён: сохраняем копию для анализа и создаём данные заново.
                File.Copy(_path, _path + ".bak", true);
            }
        }

        Data = SeedData.Create(DateTime.Today);
        Save();
    }

    public void Save()
    {
        string? dir = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        string tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(Data, Options), Encoding.UTF8);
        File.Move(tmp, _path, true);
    }

    public Movie? GetMovie(int id) => Data.Movies.FirstOrDefault(m => m.Id == id);

    public Hall? GetHall(int id) => Data.Halls.FirstOrDefault(h => h.Id == id);

    public Session? GetSession(int id) => Data.Sessions.FirstOrDefault(s => s.Id == id);

    public User? GetUser(int id) => Data.Users.FirstOrDefault(u => u.Id == id);

    public int NextUserId() => Data.Users.Count == 0 ? 1 : Data.Users.Max(u => u.Id) + 1;

    public int NextMovieId() => Data.Movies.Count == 0 ? 1 : Data.Movies.Max(m => m.Id) + 1;

    public int NextSessionId() => Data.Sessions.Count == 0 ? 1 : Data.Sessions.Max(s => s.Id) + 1;

    public int NextTicketId() => Data.Tickets.Count == 0 ? 1 : Data.Tickets.Max(t => t.Id) + 1;
}
