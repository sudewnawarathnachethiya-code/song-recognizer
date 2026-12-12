#pragma once
#include "MainWindow.xaml.g.h"
#include "MousaiServices.h"

namespace winrt::MousaiCpp::implementation
{
    struct MainWindow : MainWindowT<MainWindow>
    {
        MainWindow();
        void ListenButton_Click(winrt::Windows::Foundation::IInspectable const&, Microsoft::UI::Xaml::RoutedEventArgs const&);
        void SongList_ItemClick(winrt::Windows::Foundation::IInspectable const&, Microsoft::UI::Xaml::Controls::ItemClickEventArgs const&);
    private:
        winrt::fire_and_forget ListenAsync();
        void RenderHistory();
        std::vector<Song> m_songs;
    };
}

namespace winrt::MousaiCpp { struct MainWindow : MainWindowT<MainWindow, implementation::MainWindow> {}; }
