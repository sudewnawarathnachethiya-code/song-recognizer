using System.Net.Http.Headers;
using System.Text.Json;
using SongRecognizer.Models;

namespace SongRecognizer.Services;

public class RecognitionException : Exception
{
    public bool IsNetworkError { get; }

    public RecognitionException(string message, bool isNetworkError = false) : base(message)
    {
        IsNetworkError = isNetworkError;
    }
}

public class AudDRecognizerService
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(25)
    };

    public async Task<Song> RecognizeAsync(byte[] wavAudio, string apiToken, CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(string.IsNullOrWhiteSpace(apiToken) ? "test" : apiToken.Trim()), "api_token");
        form.Add(new StringContent("apple_music,spotify"), "return");

        var fileContent = new ByteArrayContent(wavAudio);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        form.Add(fileContent, "file", "recording.wav");

        HttpResponseMessage response;
        try
        {
            response = await HttpClient.PostAsync("https://api.audd.io/", form, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new RecognitionException($"Network error: {ex.Message}", isNetworkError: true);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new RecognitionException("Request timed out while contacting AudD.", isNetworkError: true);
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var status = root.TryGetProperty("status", out var statusEl) ? statusEl.GetString() : null;
        if (status == "error")
        {
            var errorCode = root.TryGetProperty("error", out var errEl) && errEl.TryGetProperty("error_code", out var codeEl)
                ? codeEl.GetInt32()
                : 0;
            var errorMsg = root.TryGetProperty("error", out var errObj) && errObj.TryGetProperty("error_message", out var msgEl)
                ? msgEl.GetString()
                : "Unknown AudD error.";

            throw errorCode switch
            {
                901 => new RecognitionException("Token limit reached. Add your AudD API token in Settings."),
                900 => new RecognitionException("Invalid AudD API token given. Check Settings."),
                300 => new RecognitionException("Cannot create fingerprint from audio. Try recording louder or longer."),
                _ => new RecognitionException(errorMsg ?? "AudD recognition failed.")
            };
        }

        if (!root.TryGetProperty("result", out var resultEl) || resultEl.ValueKind == JsonValueKind.Null)
        {
            throw new RecognitionException("No matches found for this audio clip.");
        }

        var title = GetString(resultEl, "title") ?? "Unknown Title";
        var artist = GetString(resultEl, "artist") ?? "Unknown Artist";
        var album = GetString(resultEl, "album");
        var releaseDate = GetString(resultEl, "release_date");
        var songLink = GetString(resultEl, "song_link");

        string? albumArtUrl = null;
        string? previewUrl = null;
        string? appleMusicUrl = null;
        string? spotifyUrl = null;

        if (resultEl.TryGetProperty("apple_music", out var am) && am.ValueKind == JsonValueKind.Object)
        {
            appleMusicUrl = GetString(am, "url");
            if (am.TryGetProperty("artwork", out var art) && art.ValueKind == JsonValueKind.Object)
            {
                var rawUrl = GetString(art, "url");
                if (!string.IsNullOrEmpty(rawUrl))
                {
                    albumArtUrl = rawUrl.Replace("{w}", "300").Replace("{h}", "300");
                }
            }
            if (am.TryGetProperty("previews", out var previews) && previews.ValueKind == JsonValueKind.Array && previews.GetArrayLength() > 0)
            {
                previewUrl = GetString(previews[0], "url");
            }
        }

        if (resultEl.TryGetProperty("spotify", out var sp) && sp.ValueKind == JsonValueKind.Object)
        {
            if (sp.TryGetProperty("external_urls", out var ext) && ext.ValueKind == JsonValueKind.Object)
            {
                spotifyUrl = GetString(ext, "spotify");
            }
            if (string.IsNullOrEmpty(previewUrl))
            {
                previewUrl = GetString(sp, "preview_url");
            }
            if (string.IsNullOrEmpty(albumArtUrl) &&
                sp.TryGetProperty("album", out var spAlbum) &&
                spAlbum.TryGetProperty("images", out var images) &&
                images.ValueKind == JsonValueKind.Array &&
                images.GetArrayLength() > 0)
            {
                albumArtUrl = GetString(images[0], "url");
            }
        }

        return new Song
        {
            Title = title,
            Artist = artist,
            Album = album,
            ReleaseDate = releaseDate,
            SongLink = songLink,
            AlbumArtUrl = albumArtUrl,
            PreviewUrl = previewUrl,
            AppleMusicUrl = appleMusicUrl,
            SpotifyUrl = spotifyUrl,
            RecognizedAt = DateTimeOffset.UtcNow
        };
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String)
        {
            return prop.GetString();
        }
        return null;
    }
}
