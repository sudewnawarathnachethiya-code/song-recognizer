using System.Text.Json;
using SongRecognizer.Models;

namespace SongRecognizer.Services;

public class SongHistoryService
{
    private readonly string _historyPath;

    public List<Song> Songs { get; private set; } = new();

    public SongHistoryService()
    {
        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SongRecognizer");
        Directory.CreateDirectory(appData);
        _historyPath = Path.Combine(appData, "history.json");
    }

    public async Task LoadAsync()
    {
        if (!File.Exists(_historyPath))
        {
            Songs = new List<Song>();
            return;
        }

        try
        {
            var json = await File.ReadAllTextAsync(_historyPath);
            Songs = JsonSerializer.Deserialize<List<Song>>(json) ?? new List<Song>();
        }
        catch
        {
            Songs = new List<Song>();
        }
    }

    public async Task AddSongAsync(Song song)
    {
        Songs.Insert(0, song);
        await SaveAsync();
    }

    public async Task RemoveSongsAsync(IEnumerable<string> ids)
    {
        var idSet = new HashSet<string>(ids);
        Songs.RemoveAll(s => idSet.Contains(s.Id));
        await SaveAsync();
    }

    public async Task ClearAsync()
    {
        Songs.Clear();
        await SaveAsync();
    }

    private async Task SaveAsync()
    {
        var json = JsonSerializer.Serialize(Songs, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_historyPath, json);
    }
}
