using Windows.Media.Core;
using Windows.Media.Playback;

namespace SongRecognizer.Services;

public class AudioPreviewService : IDisposable
{
    private readonly MediaPlayer _player = new();

    public string? CurrentSongId { get; private set; }
    public bool IsPlaying { get; private set; }

    public event EventHandler? PlaybackStateChanged;

    public AudioPreviewService()
    {
        _player.MediaEnded += (_, _) =>
        {
            IsPlaying = false;
            CurrentSongId = null;
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    public void TogglePreview(string songId, string previewUrl)
    {
        if (CurrentSongId == songId && IsPlaying)
        {
            Stop();
            return;
        }

        _player.Source = MediaSource.CreateFromUri(new Uri(previewUrl));
        _player.Play();
        CurrentSongId = songId;
        IsPlaying = true;
        PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Stop()
    {
        _player.Pause();
        IsPlaying = false;
        CurrentSongId = null;
        PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _player.Dispose();
    }
}
