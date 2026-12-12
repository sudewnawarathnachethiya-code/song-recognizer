using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SongRecognizer.ViewModels;

namespace SongRecognizer.Views;

public sealed partial class HistoryPage : Page
{
    public MainViewModel ViewModel => App.MainViewModel;

    public HistoryPage()
    {
        this.InitializeComponent();
        DataContext = ViewModel;
    }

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
        if (sender is Button button && button.Tag is SongItemViewModel song)
        {
            ViewModel.TogglePreviewCommand.Execute(song);
        }
    }
}
