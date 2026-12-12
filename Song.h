#pragma once
#include <string>

namespace winrt::MousaiCpp::implementation
{
    struct Song
    {
        std::wstring id;
        std::wstring title;
        std::wstring artist;
        std::wstring album;
        std::wstring date;
        std::wstring link;
        std::wstring artwork;
        std::wstring preview;
        std::wstring recognizedAt;
    };
}
