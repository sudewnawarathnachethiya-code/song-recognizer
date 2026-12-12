using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using SongRecognizer.Models;
using SongRecognizer.Services;

namespace SongRecognizer.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;
    private readonly SongHistoryService _historyService;
    private readonly OfflineQueueService _offlineQueueService;
    private readonly AudioCaptureService _audioCaptureService;
    private readonly AudDRecognizerService _recognizerService;
    private readonly AudioPreviewService _previewService;
    private readonly DispatcherQueue _dispatcherQueue;

    private CancellationTokenSource? _listenCts;

    public ObservableCollection<SongItemViewModel> AllSongs { get; } = new();
    public ObservableCollection<SongItemViewModel> RecentSongs { get; } = new();
    public ObservableCollection<SongItemViewModel> FilteredSongs { get; } = new();

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private bool _isListening;

    [ObservableProperty]
    private bool _isRecognizing;

    [ObservableProperty]
    private bool _isSelectionMode;

    [ObservableProperty]
    private double _audioLevel;

    [ObservableProperty]
    private string _recognizerStatusText = "Listening...";

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private bool _isStatusError;

    [ObservableProperty]
    private int _offlineQueueCount;

    [ObservableProperty]
    private AudioSourceType _selectedAudioSource;

    public bool IsRecognizerOverlayVisible => IsListening || IsRecognizing;
    public bool IsHistoryEmpty => FilteredSongs.Count == 0;
    public bool IsRecentSongsEmpty => RecentSongs.Count == 0;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasOfflineQueue => OfflineQueueCount > 0;
    public string AudioSourceGlyph => SelectedAudioSource == AudioSourceType.DesktopAudio
        ? "\uE977"
        : "\uE720";

    public bool IsDesktopAudioSelected
    {
        get => SelectedAudioSource == AudioSourceType.DesktopAudio;
        set
        {
            if (value) SelectedAudioSource = AudioSourceType.DesktopAudio;
        }
    }

    public bool IsMicrophoneSelected
    {
        get => SelectedAudioSource == AudioSourceType.Microphone;
        set
        {
            if (value) SelectedAudioSource = AudioSourceType.Microphone;
        }
    }

    public MainViewModel(
        SettingsService settingsService,
        SongHistoryService historyService,
        OfflineQueueService offlineQueueService,
        AudioCaptureService audioCaptureService,
        AudDRecognizerService recognizerService,
        AudioPreviewService previewService)
    {
        _settingsService = settingsService;
        _historyService = historyService;
        _offlineQueueService = offlineQueueService;
        _audioCaptureService = audioCaptureService;
        _recognizerService = recognizerService;
        _previewService = previewService;
        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        _selectedAudioSource = _settingsService.Current.PreferredAudioSource;
        _offlineQueueCount = _offlineQueueService.Queue.Count;

        _audioCaptureService.LevelChanged += (_, level) =>
        {
            _dispatcherQueue.TryEnqueue(() => AudioLevel = level);
        };

        _previewService.PlaybackStateChanged += (_, _) =>
        {
            _dispatcherQueue.TryEnqueue(SyncPlaybackState);
        };

        RefreshSongs();
    }

    partial void OnSearchQueryChanged(string value) => RefreshSongs();
    partial void OnStatusMessageChanged(string? value) => OnPropertyChanged(nameof(HasStatusMessage));

    partial void OnIsListeningChanged(bool value) => OnPropertyChanged(nameof(IsRecognizerOverlayVisible));

    partial void OnIsRecognizingChanged(bool value) => OnPropertyChanged(nameof(IsRecognizerOverlayVisible));

    partial void OnOfflineQueueCountChanged(int value) => OnPropertyChanged(nameof(HasOfflineQueue));

    async partial void OnSelectedAudioSourceChanged(AudioSourceType value)
    {
        OnPropertyChanged(nameof(IsDesktopAudioSelected));
        OnPropertyChanged(nameof(IsMicrophoneSelected));
        OnPropertyChanged(nameof(AudioSourceGlyph));
        _settingsService.Current.PreferredAudioSource = value;
        await _settingsService.SaveAsync();
    }

    public void RefreshSongs()
    {
        AllSongs.Clear();
        foreach (var song in _historyService.Songs)
        {
            AllSongs.Add(new SongItemViewModel(song)
            {
                IsPlaying = _previewService.IsPlaying && _previewService.CurrentSongId == song.Id
            });
        }

        RecentSongs.Clear();
        foreach (var song in AllSongs.Take(6))
        {
            RecentSongs.Add(song);
        }

        FilteredSongs.Clear();
        var query = SearchQuery.Trim();
        var items = string.IsNullOrEmpty(query)
            ? AllSongs
            : AllSongs.Where(s =>
                s.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                s.Artist.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (s.Album?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false));

        foreach (var song in items)
        {
            FilteredSongs.Add(song);
        }

        OnPropertyChanged(nameof(IsHistoryEmpty));
        OnPropertyChanged(nameof(IsRecentSongsEmpty));
    }

    [RelayCommand]
    private async Task StartListeningAsync()
    {
        if (IsListening || IsRecognizing) return;

        _previewService.Stop();
        StatusMessage = null;
        IsStatusError = false;
        _listenCts = new CancellationTokenSource();
        byte[]? audioBytes = null;

        try
        {
            IsListening = true;
            RecognizerStatusText = SelectedAudioSource == AudioSourceType.DesktopAudio
                ? "Listening to desktop audio..."
                : "Listening to microphone...";

            audioBytes = await _audioCaptureService.CaptureAsync(
                SelectedAudioSource,
                TimeSpan.FromSeconds(6),
                _listenCts.Token);

            IsListening = false;
            IsRecognizing = true;
            RecognizerStatusText = "Recognizing song...";

            var song = await _recognizerService.RecognizeAsync(
                audioBytes,
                _settingsService.Current.AudDApiToken,
                _listenCts.Token);

            await _historyService.AddSongAsync(song);
            RefreshSongs();
            StatusMessage = $"Identified: {song.Title} by {song.Artist}";
            IsStatusError = false;
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Recognition cancelled.";
            IsStatusError = false;
        }
        catch (RecognitionException ex) when (ex.IsNetworkError && audioBytes is not null)
        {
            await _offlineQueueService.EnqueueAsync(audioBytes);
            OfflineQueueCount = _offlineQueueService.Queue.Count;
            StatusMessage = "Offline — saved recording to queue for later.";
            IsStatusError = false;
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            IsStatusError = true;
        }
        finally
        {
            IsListening = false;
            IsRecognizing = false;
            AudioLevel = 0;
            _listenCts?.Dispose();
            _listenCts = null;
        }
    }

    [RelayCommand]
    private void CancelListening()
    {
        _listenCts?.Cancel();
    }

    [RelayCommand]
    private async Task ProcessOfflineQueueAsync()
    {
        if (_offlineQueueService.Queue.Count == 0) return;

        StatusMessage = null;
        IsStatusError = false;
        int matched = 0;

        foreach (var item in _offlineQueueService.Queue.ToList())
        {
            try
            {
                if (!File.Exists(item.AudioFilePath))
                {
                    await _offlineQueueService.RemoveAsync(item.Id);
                    continue;
                }

                var bytes = await File.ReadAllBytesAsync(item.AudioFilePath);
                var song = await _recognizerService.RecognizeAsync(
                    bytes,
                    _settingsService.Current.AudDApiToken,
                    CancellationToken.None);

                await _historyService.AddSongAsync(song);
                await _offlineQueueService.RemoveAsync(item.Id);
                matched++;
            }
            catch (RecognitionException ex) when (ex.IsNetworkError)
            {
                StatusMessage = "Still offline. Could not process queued recordings.";
                IsStatusError = true;
                break;
            }
            catch
            {
                await _offlineQueueService.RemoveAsync(item.Id);
            }
        }

        OfflineQueueCount = _offlineQueueService.Queue.Count;
        RefreshSongs();

        if (matched > 0)
        {
            StatusMessage = $"Recognized {matched} queued {(matched == 1 ? "song" : "songs")}.";
            IsStatusError = false;
        }
    }

    [RelayCommand]
    private void TogglePreview(SongItemViewModel? item)
    {
        if (item?.PreviewUrl is null) return;
        _previewService.TogglePreview(item.Id, item.PreviewUrl);
    }

    [RelayCommand]
    private void ToggleSelectionMode()
    {
        IsSelectionMode = !IsSelectionMode;
        if (!IsSelectionMode)
        {
            foreach (var song in AllSongs)
            {
                song.IsSelected = false;
            }
        }
    }

    [RelayCommand]
    private async Task DeleteSelectedAsync()
    {
        var ids = AllSongs.Where(s => s.IsSelected).Select(s => s.Id).ToList();
        if (ids.Count == 0) return;

        await _historyService.RemoveSongsAsync(ids);
        IsSelectionMode = false;
        RefreshSongs();
    }

    public async Task ClearHistoryAsync()
    {
        _previewService.Stop();
        await _historyService.ClearAsync();
        RefreshSongs();
    }

    private void SyncPlaybackState()
    {
        foreach (var song in AllSongs)
        {
            song.IsPlaying = _previewService.IsPlaying && _previewService.CurrentSongId == song.Id;
        }
    }
}
