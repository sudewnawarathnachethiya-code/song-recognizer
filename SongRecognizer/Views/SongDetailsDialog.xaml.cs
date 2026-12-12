using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using SongRecognizer.ViewModels;

namespace SongRecognizer.Views;

public sealed partial class SongDetailsDialog : ContentDialog
{
    private readonly SongItemViewModel _song;
    private readonly MainViewModel _mainViewModel;

    public SongDetailsDialog(SongItemViewModel song, MainViewModel mainViewModel)
    {
        this.InitializeComponent();
        _song = song;
        _mainViewModel = mainViewModel;

        TitleText.Text = song.Title;
        ArtistText.Text = song.Artist;
        AlbumText.Text = string.IsNullOrWhiteSpace(song.ReleaseDate)
            ? song.Album ?? string.Empty
            : $"{song.Album} ({song.ReleaseDate})";

        if (!string.IsNullOrWhiteSpace(song.AlbumArtUrl))
        {
            AlbumArtImage.Source = new BitmapImage(new Uri(song.AlbumArtUrl));
        }

        PreviewButton.Visibility = song.HasPreview ? Visibility.Visible : Visibility.Collapsed;

        ConfigureLink(SpotifyLink, song.SpotifyUrl);
        ConfigureLink(AppleMusicLink, song.AppleMusicUrl);
        ConfigureLink(SongLinkButton, song.SongLink);
    }

    private static void ConfigureLink(HyperlinkButton button, string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            button.Visibility = Visibility.Collapsed;
            return;
        }

        button.NavigateUri = new Uri(url);
        button.Visibility = Visibility.Visible;
    }

    private void PreviewButton_Click(object sender, RoutedEventArgs e)
    {
        _mainViewModel.TogglePreviewCommand.Execute(_song);
    }
}
