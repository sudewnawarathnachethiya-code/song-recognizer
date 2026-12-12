using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SongRecognizer.Models;
using SongRecognizer.Services;
using SongRecognizer.ViewModels;

namespace SongRecognizer.Views;

public sealed partial class SettingsDialog : ContentDialog
{
    private readonly SettingsService _settingsService;
    private readonly MainViewModel _mainViewModel;

    public SettingsDialog(SettingsService settingsService, MainViewModel mainViewModel)
    {
        this.InitializeComponent();
        _settingsService = settingsService;
        _mainViewModel = mainViewModel;

        TokenBox.Password = _settingsService.Current.AudDApiToken;
        AudioSourceCombo.SelectedIndex = _settingsService.Current.PreferredAudioSource == AudioSourceType.DesktopAudio ? 0 : 1;
    }

    private async void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        _settingsService.Current.AudDApiToken = string.IsNullOrWhiteSpace(TokenBox.Password)
            ? "test"
            : TokenBox.Password.Trim();

        var source = AudioSourceCombo.SelectedIndex == 0
            ? AudioSourceType.DesktopAudio
            : AudioSourceType.Microphone;

        _mainViewModel.SelectedAudioSource = source;
        await _settingsService.SaveAsync();
    }

    private async void ClearHistoryButton_Click(object sender, RoutedEventArgs e)
    {
        await _mainViewModel.ClearHistoryAsync();
        ClearHistoryButton.IsEnabled = false;
        ClearHistoryButton.Content = "History Cleared";
    }
}
