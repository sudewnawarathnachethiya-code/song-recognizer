using System.ComponentModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SongRecognizer.ViewModels;

namespace SongRecognizer.Views;

public sealed partial class MainPage : Page
{
    private readonly DispatcherQueueTimer _waveformTimer;
    private double _waveformPhase;

    public MainViewModel ViewModel => App.MainViewModel;

    public MainPage()
    {
        this.InitializeComponent();
        DataContext = ViewModel;

        _waveformTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        _waveformTimer.Interval = TimeSpan.FromMilliseconds(42);
        _waveformTimer.IsRepeating = true;
        _waveformTimer.Tick += WaveformTimer_Tick;

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        Loaded += MainPage_Loaded;
        Unloaded += MainPage_Unloaded;
    }

    private void MainPage_Loaded(object sender, RoutedEventArgs e)
    {
        if (ViewModel.IsRecognizerOverlayVisible)
        {
            _waveformTimer.Start();
        }
    }

    private void MainPage_Unloaded(object sender, RoutedEventArgs e)
    {
        _waveformTimer.Stop();
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainViewModel.IsRecognizerOverlayVisible)) return;

        if (ViewModel.IsRecognizerOverlayVisible)
        {
            _waveformPhase = 0;
            UpdateWaveform();
            _waveformTimer.Start();
        }
        else
        {
            _waveformTimer.Stop();
        }
    }

    private void WaveformTimer_Tick(DispatcherQueueTimer sender, object args)
    {
        UpdateWaveform();
    }

    private void UpdateWaveform()
    {
        _waveformPhase += 0.32;
        var inputLevel = ViewModel.IsListening ? Math.Clamp(ViewModel.AudioLevel, 0, 1) : 0.55;
        var activity = 0.28 + inputLevel * 0.72;

        for (var i = 0; i < WaveformBars.Children.Count; i++)
        {
            if (WaveformBars.Children[i] is not FrameworkElement bar) continue;

            var wave = (Math.Sin(_waveformPhase - i * 0.62) + 1) / 2;
            var detail = (Math.Sin(_waveformPhase * 1.7 - i * 0.91) + 1) / 2;
            var shape = 0.18 + wave * 0.68 + detail * 0.14;
            bar.Height = 9 + shape * (16 + activity * 34);
        }
    }

    public InfoBarSeverity GetInfoBarSeverity(bool isError)
        => isError ? InfoBarSeverity.Error : InfoBarSeverity.Success;

    private async void SongsListView_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not SongItemViewModel song) return;

        if (ViewModel.IsSelectionMode)
        {
            song.IsSelected = !song.IsSelected;
            return;
        }

        var dialog = new SongDetailsDialog(song, ViewModel)
        {
            XamlRoot = this.XamlRoot
        };
        await dialog.ShowAsync();
    }

    private void PreviewButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SongItemViewModel song)
        {
            ViewModel.TogglePreviewCommand.Execute(song);
        }
    }
}
