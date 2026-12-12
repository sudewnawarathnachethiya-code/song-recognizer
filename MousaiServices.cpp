#include "pch.h"
#include "MousaiServices.h"
#include <winrt/Windows.Security.Credentials.h>
#include <chrono>

using namespace winrt;
using namespace Windows::Foundation;
using namespace Windows::Storage;
using namespace Windows::Storage::Streams;
using namespace Windows::Data::Json;
using namespace Windows::Web::Http;
using namespace Windows::Web::Http::Headers;
using namespace Windows::Media::Capture;
using namespace Windows::Media::MediaProperties;

namespace
{
    std::wstring String(JsonObject const& object, wchar_t const* key)
    {
        if (!object.HasKey(key)) return {};
        auto value = object.GetNamedValue(key);
        return value.ValueType() == JsonValueType::String ? value.GetString().c_str() : L"";
    }

    IAsyncOperation<StorageFile> HistoryFileAsync()
    {
        auto folder = co_await ApplicationData::Current().LocalFolder().CreateFolderAsync(L"Mousai", CreationCollisionOption::OpenIfExists);
        try { co_return co_await folder.GetFileAsync(L"history.json"); }
        catch (...) { co_return co_await folder.CreateFileAsync(L"history.json", CreationCollisionOption::OpenIfExists); }
    }
}

namespace winrt::MousaiCpp::implementation
{
    IAsyncOperation<std::vector<Song>> MousaiServices::LoadHistoryAsync()
    {
        std::vector<Song> songs;
        auto file = co_await HistoryFileAsync();
        auto text = co_await FileIO::ReadTextAsync(file);
        if (text.empty()) co_return songs;
        try
        {
            auto array = JsonArray::Parse(text);
            for (auto const& item : array)
            {
                auto o = item.GetObject(); Song s;
                s.id = String(o, L"id"); s.title = String(o, L"title"); s.artist = String(o, L"artist");
                s.album = String(o, L"album"); s.date = String(o, L"date"); s.link = String(o, L"link");
                s.artwork = String(o, L"artwork"); s.preview = String(o, L"preview"); s.recognizedAt = String(o, L"recognizedAt");
                songs.push_back(std::move(s));
            }
        }
        catch (...) { }
        co_return songs;
    }

    IAsyncAction MousaiServices::SaveHistoryAsync(std::vector<Song> const& songs)
    {
        JsonArray array;
        for (auto const& s : songs)
        {
            JsonObject o;
            o.Insert(L"id", JsonValue::CreateStringValue(s.id)); o.Insert(L"title", JsonValue::CreateStringValue(s.title));
            o.Insert(L"artist", JsonValue::CreateStringValue(s.artist)); o.Insert(L"album", JsonValue::CreateStringValue(s.album));
            o.Insert(L"date", JsonValue::CreateStringValue(s.date)); o.Insert(L"link", JsonValue::CreateStringValue(s.link));
            o.Insert(L"artwork", JsonValue::CreateStringValue(s.artwork)); o.Insert(L"preview", JsonValue::CreateStringValue(s.preview));
            o.Insert(L"recognizedAt", JsonValue::CreateStringValue(s.recognizedAt)); array.Append(o);
        }
        auto file = co_await HistoryFileAsync();
        co_await FileIO::WriteTextAsync(file, array.Stringify());
    }

    IAsyncOperation<std::vector<uint8_t>> MousaiServices::CaptureMicrophoneAsync()
    {
        MediaCapture capture;
        MediaCaptureInitializationSettings settings;
        settings.StreamingCaptureMode(StreamingCaptureMode::Audio);
        co_await capture.InitializeAsync(settings);
        auto stream = InMemoryRandomAccessStream();
        co_await capture.StartRecordToStreamAsync(MediaEncodingProfile::CreateWav(AudioEncodingQuality::Auto), stream);
        co_await resume_after(std::chrono::seconds(6));
        co_await capture.StopRecordAsync();
        stream.Seek(0);
        auto reader = DataReader(stream.GetInputStreamAt(0));
        std::vector<uint8_t> bytes(static_cast<size_t>(stream.Size()));
        co_await reader.LoadAsync(static_cast<uint32_t>(bytes.size()));
        reader.ReadBytes(array_view<uint8_t>(bytes));
        co_return bytes;
    }

    IAsyncOperation<Song> MousaiServices::RecognizeAsync(std::vector<uint8_t> const& wav, std::wstring const& token)
    {
        HttpClient client;
        HttpMultipartFormDataContent form;
        form.Add(HttpStringContent(token.empty() ? L"test" : token), L"api_token");
        form.Add(HttpStringContent(L"apple_music,spotify"), L"return");
        auto buffer = Buffer(static_cast<uint32_t>(wav.size())); buffer.Length(static_cast<uint32_t>(wav.size()));
        DataWriter writer; writer.WriteBytes(wav); buffer = writer.DetachBuffer();
        HttpBufferContent audio(buffer);
        audio.Headers().ContentType().MediaType(L"audio/wav");
        form.Add(audio, L"file", L"recording.wav");
        auto response = co_await client.PostAsync(Uri(L"https://api.audd.io/"), form);
        response.EnsureSuccessStatusCode();
        auto root = JsonObject::Parse(co_await response.Content().ReadAsStringAsync());
        if (String(root, L"status") == L"error")
        {
            JsonObject error{ nullptr };
            if (root.HasKey(L"error") && root.GetNamedValue(L"error").ValueType() == JsonValueType::Object) error = root.GetNamedObject(L"error");
            auto message = error ? String(error, L"error_message") : L"AudD recognition failed.";
            throw hresult_error(E_FAIL, hstring(message));
        }
        if (!root.HasKey(L"result") || root.GetNamedValue(L"result").ValueType() == JsonValueType::Null)
            throw hresult_error(E_FAIL, L"No matches found for this audio clip.");
        auto result = root.GetNamedObject(L"result");
        Song song; song.id = std::to_wstring(std::chrono::system_clock::now().time_since_epoch().count());
        song.title = String(result, L"title"); song.artist = String(result, L"artist"); song.album = String(result, L"album");
        song.date = String(result, L"release_date"); song.link = String(result, L"song_link");
        song.recognizedAt = std::to_wstring(std::chrono::system_clock::now().time_since_epoch().count());
        if (result.HasKey(L"apple_music") && result.GetNamedValue(L"apple_music").ValueType() == JsonValueType::Object)
        {
            auto apple = result.GetNamedObject(L"apple_music");
            if (apple.HasKey(L"artwork")) { auto artwork = apple.GetNamedObject(L"artwork"); song.artwork = String(artwork, L"url"); }
            if (apple.HasKey(L"previews")) { auto previews = apple.GetNamedArray(L"previews"); if (previews.Size()) song.preview = String(previews.GetObjectAt(0), L"url"); }
        }
        co_return song;
    }

    std::wstring MousaiServices::ApiToken()
    {
        auto values = ApplicationData::Current().LocalSettings().Values();
        return values.HasKey(L"AudDToken") ? values.Lookup(L"AudDToken").GetString().c_str() : L"";
    }

    void MousaiServices::SetApiToken(std::wstring const& token)
    {
        ApplicationData::Current().LocalSettings().Values().Insert(L"AudDToken", box_value(hstring(token)));
    }
}
