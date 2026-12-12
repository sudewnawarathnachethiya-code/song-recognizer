namespace SongRecognizer.Models;

public class AppSettings
{
    public string AudDApiToken { get; set; } = "test";
    public AudioSourceType PreferredAudioSource { get; set; } = AudioSourceType.DesktopAudio;
}
