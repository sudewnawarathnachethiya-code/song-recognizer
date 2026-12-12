#pragma once
#include "App.xaml.g.h"

namespace winrt::MousaiCpp::implementation
{
    struct App : AppT<App>
    {
        App();
        void OnLaunched(Microsoft::UI::Xaml::LaunchActivatedEventArgs const&);
    };
}

namespace winrt::MousaiCpp { struct App : AppT<App, implementation::App> {}; }
