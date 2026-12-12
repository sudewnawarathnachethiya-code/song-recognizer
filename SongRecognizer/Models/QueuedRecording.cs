namespace SongRecognizer.Models;

public class QueuedRecording
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string AudioFilePath { get; set; } = string.Empty;
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
}
