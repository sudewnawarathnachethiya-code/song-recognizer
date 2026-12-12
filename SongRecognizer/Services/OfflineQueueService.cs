using System.Text.Json;
using SongRecognizer.Models;

namespace SongRecognizer.Services;

public class OfflineQueueService
{
    private readonly string _queueDir;
    private readonly string _queueManifestPath;

    public List<QueuedRecording> Queue { get; private set; } = new();

    public OfflineQueueService()
    {
        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SongRecognizer");
        _queueDir = Path.Combine(appData, "Queue");
        Directory.CreateDirectory(_queueDir);
        _queueManifestPath = Path.Combine(_queueDir, "queue.json");
    }

    public async Task LoadAsync()
    {
        if (!File.Exists(_queueManifestPath))
        {
            Queue = new List<QueuedRecording>();
            return;
        }

        try
        {
            var json = await File.ReadAllTextAsync(_queueManifestPath);
            Queue = JsonSerializer.Deserialize<List<QueuedRecording>>(json) ?? new List<QueuedRecording>();
            Queue.RemoveAll(q => !File.Exists(q.AudioFilePath));
        }
        catch
        {
            Queue = new List<QueuedRecording>();
        }
    }

    public async Task<QueuedRecording> EnqueueAsync(byte[] wavBytes)
    {
        var id = Guid.NewGuid().ToString("N");
        var filePath = Path.Combine(_queueDir, $"{id}.wav");
        await File.WriteAllBytesAsync(filePath, wavBytes);

        var item = new QueuedRecording
        {
            Id = id,
            AudioFilePath = filePath,
            RecordedAt = DateTimeOffset.UtcNow
        };
        Queue.Add(item);
        await SaveAsync();
        return item;
    }

    public async Task RemoveAsync(string id)
    {
        var item = Queue.FirstOrDefault(q => q.Id == id);
        if (item is not null)
        {
            Queue.Remove(item);
            if (File.Exists(item.AudioFilePath))
            {
                try { File.Delete(item.AudioFilePath); } catch { }
            }
            await SaveAsync();
        }
    }

    private async Task SaveAsync()
    {
        var json = JsonSerializer.Serialize(Queue, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_queueManifestPath, json);
    }
}
