#include "pch.h"
#include "App.xaml.h"
#include "MainWindow.xaml.h"

using namespace winrt;
using namespace Microsoft::UI::Xaml;

namespace winrt::MousaiCpp::implementation
{
    App::App() { InitializeComponent(); }

    void App::OnLaunched(LaunchActivatedEventArgs const&)
    {
        auto window = make<MainWindow>();
        window.Activate();
    }
}
