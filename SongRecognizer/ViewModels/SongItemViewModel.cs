using CommunityToolkit.Mvvm.ComponentModel;
using SongRecognizer.Models;

namespace SongRecognizer.ViewModels;

public partial class SongItemViewModel : ObservableObject
{
    public Song Model { get; }

    [ObservableProperty]
    private bool _isPlaying;

    [ObservableProperty]
    private bool _isSelected;

    public string Id => Model.Id;
    public string Title => Model.Title;
    public string Artist => Model.Artist;
    public string Subtitle => Model.Subtitle;
    public string? Album => Model.Album;
    public string? ReleaseDate => Model.ReleaseDate;
    public string? AlbumArtUrl => Model.AlbumArtUrl;
    public string? PreviewUrl => Model.PreviewUrl;
    public string? SongLink => Model.SongLink;
    public string? SpotifyUrl => Model.SpotifyUrl;
    public string? AppleMusicUrl => Model.AppleMusicUrl;
    public bool HasPreview => !string.IsNullOrWhiteSpace(Model.PreviewUrl);

    public string PlayGlyph => IsPlaying ? "\uE769" : "\uE768";

    partial void OnIsPlayingChanged(bool value)
    {
        OnPropertyChanged(nameof(PlayGlyph));
    }

    public SongItemViewModel(Song model)
    {
        Model = model;
    }
}
