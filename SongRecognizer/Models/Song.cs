using System.Text.Json.Serialization;

namespace SongRecognizer.Models;

public class Song
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string? Album { get; set; }
    public string? ReleaseDate { get; set; }
    public string? SongLink { get; set; }
    public string? AlbumArtUrl { get; set; }
    public string? PreviewUrl { get; set; }
    public string? SpotifyUrl { get; set; }
    public string? AppleMusicUrl { get; set; }
    public DateTimeOffset RecognizedAt { get; set; } = DateTimeOffset.UtcNow;

    [JsonIgnore]
    public string Subtitle => string.IsNullOrWhiteSpace(Album)
        ? Artist
        : $"{Artist} • {Album}";
}
