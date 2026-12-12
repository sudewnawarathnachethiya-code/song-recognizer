#include "pch.h"
#include "MainWindow.xaml.h"
#include "MousaiServices.h"
#include <cwctype>

using namespace winrt;
using namespace Microsoft::UI::Xaml;
using namespace Microsoft::UI::Xaml::Controls;

namespace winrt::MousaiCpp::implementation
{
    MainWindow::MainWindow()
    {
        InitializeComponent();
        ListenButton().Click({ this, &MainWindow::ListenButton_Click });
        SettingsButton().Click([this](auto&&, auto&&)
        {
            TextBox input; input.Header(box_value(L"AudD API token")); input.PasswordRevealMode(PasswordRevealMode::Peek);
            input.Text(MousaiServices::ApiToken());
            ContentDialog dialog; dialog.XamlRoot(Root().XamlRoot()); dialog.Title(L"Recognition settings");
            dialog.Content(input); dialog.PrimaryButtonText(L"Save"); dialog.CloseButtonText(L"Cancel");
            dialog.PrimaryButtonClick([input](auto&&, auto&&) { MousaiServices::SetApiToken(input.Text().c_str()); });
            dialog.ShowAsync();
        });
        SearchBox().TextChanged([this](auto&&, auto&&) { RenderHistory(); });
        m_songs = MousaiServices::LoadHistoryAsync().get();
        RenderHistory();
    }

    void MainWindow::ListenButton_Click(IInspectable const&, RoutedEventArgs const&) { ListenAsync(); }

    fire_and_forget MainWindow::ListenAsync()
    {
        auto lifetime = get_strong();
        ListenButton().IsEnabled(false); BusyRing().IsActive(true); BusyRing().Visibility(Visibility::Visible);
        StatusText().Text(L"Listening to your microphone for 6 seconds…");
        try
        {
            auto audio = co_await MousaiServices::CaptureMicrophoneAsync();
            StatusText().Text(L"Recognizing the song…");
            auto song = co_await MousaiServices::RecognizeAsync(audio, MousaiServices::ApiToken());
            m_songs.insert(m_songs.begin(), std::move(song));
            co_await MousaiServices::SaveHistoryAsync(m_songs);
            RenderHistory(); StatusText().Text(L"Song identified and added to your history.");
        }
        catch (hresult_error const& error) { StatusText().Text(error.message()); }
        catch (...) { StatusText().Text(L"Recognition could not be completed. Check your microphone and connection."); }
        BusyRing().IsActive(false); BusyRing().Visibility(Visibility::Collapsed); ListenButton().IsEnabled(true);
    }

    void MainWindow::RenderHistory()
    {
        SongList().Items().Clear();
        auto query = std::wstring(SearchBox().Text());
        std::transform(query.begin(), query.end(), query.begin(), towlower);
        for (auto const& song : m_songs)
        {
            auto titleSearch = song.title, artistSearch = song.artist;
            std::transform(titleSearch.begin(), titleSearch.end(), titleSearch.begin(), towlower);
            std::transform(artistSearch.begin(), artistSearch.end(), artistSearch.begin(), towlower);
            if (!query.empty() && titleSearch.find(query) == std::wstring::npos && artistSearch.find(query) == std::wstring::npos) continue;
            Grid card; card.Padding(Thickness{ 12,12,12,12 }); card.ColumnSpacing(12); card.Background(SolidColorBrush(Windows::UI::Color{ 255,25,24,30 }));
            ColumnDefinition artworkColumn; artworkColumn.Width(GridLength{ 52, GridUnitType::Pixel }); card.ColumnDefinitions().Append(artworkColumn);
            ColumnDefinition textColumn; textColumn.Width(GridLength{ 1, GridUnitType::Star }); card.ColumnDefinitions().Append(textColumn);
            Border cover; cover.Width(52); cover.Height(52); cover.CornerRadius(CornerRadius{ 7,7,7,7 }); cover.Background(SolidColorBrush(Windows::UI::Color{ 255,65,42,54 }));
            FontIcon icon; icon.Glyph(L"\uE8D6"); icon.FontSize(20); icon.Foreground(SolidColorBrush(Windows::UI::Color{ 255,220,113,142 })); cover.Child(icon);
            Grid::SetColumn(cover, 0); card.Children().Append(cover);
            StackPanel labels; labels.VerticalAlignment(VerticalAlignment::Center); labels.Spacing(3);
            TextBlock title; title.Text(song.title); title.FontSize(15); title.FontWeight(Windows::UI::Text::FontWeights::SemiBold());
            TextBlock subtitle; subtitle.Text(song.album.empty() ? song.artist : song.artist + L"  •  " + song.album); subtitle.Foreground(SolidColorBrush(Windows::UI::Color{ 255,170,165,174 }));
            labels.Children().Append(title); labels.Children().Append(subtitle); Grid::SetColumn(labels, 1); card.Children().Append(labels);
            SongList().Items().Append(card);
        }
        EmptyState().Visibility(SongList().Items().Size() == 0 ? Visibility::Visible : Visibility::Collapsed);
    }

    void MainWindow::SongList_ItemClick(IInspectable const&, ItemClickEventArgs const&) { }
}
