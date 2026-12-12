using Microsoft.UI.Xaml;
using SongRecognizer.Services;
using SongRecognizer.ViewModels;

namespace SongRecognizer;

public partial class App : Application
{
    public static MainWindow? MainWindow { get; private set; }
    public static SettingsService SettingsService { get; } = new();
    public static SongHistoryService HistoryService { get; } = new();
    public static OfflineQueueService OfflineQueueService { get; } = new();
    public static AudioCaptureService AudioCaptureService { get; } = new();
    public static AudDRecognizerService RecognizerService { get; } = new();
    public static AudioPreviewService AudioPreviewService { get; } = new();
    public static MainViewModel MainViewModel { get; private set; } = null!;

    public App()
    {
        this.InitializeComponent();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        await SettingsService.LoadAsync();
        await HistoryService.LoadAsync();
        await OfflineQueueService.LoadAsync();

        MainViewModel = new MainViewModel(
            SettingsService,
            HistoryService,
            OfflineQueueService,
            AudioCaptureService,
            RecognizerService,
            AudioPreviewService);

        MainWindow = new MainWindow();
        MainWindow.Activate();
    }
}
