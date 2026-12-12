#pragma once
#include "Song.h"

namespace winrt::MousaiCpp::implementation
{
    struct MousaiServices
    {
        static winrt::Windows::Foundation::IAsyncOperation<std::vector<Song>> LoadHistoryAsync();
        static winrt::Windows::Foundation::IAsyncAction SaveHistoryAsync(std::vector<Song> const& songs);
        static winrt::Windows::Foundation::IAsyncOperation<std::vector<uint8_t>> CaptureMicrophoneAsync();
        static winrt::Windows::Foundation::IAsyncOperation<Song> RecognizeAsync(std::vector<uint8_t> const& wav, std::wstring const& token);
        static std::wstring ApiToken();
        static void SetApiToken(std::wstring const& token);
    };
}
