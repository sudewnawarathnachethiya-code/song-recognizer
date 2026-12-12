# SongRecognizer for Windows

This folder is self-contained and includes the buildable WinUI 3 app, source code, and the original project's GPL-3.0-or-later license.

## Run the working app

Open `SongRecognizer.sln` in Visual Studio and set **SongRecognizer** as the startup project. Build and run with **Debug | x64**. The app targets .NET 9 and WinUI 3. After launch, open Settings and enter an AudD API token from [dashboard.audd.io](https://dashboard.audd.io/). The app stores history and settings under `%LOCALAPPDATA%\SongRecognizer`.

The C# WinUI 3 app includes microphone and desktop loopback capture, AudD recognition, local song history and search, an offline recording queue, preview playback, provider links, and song details. Recognition needs an internet connection and an AudD API token. AudD's public test token allows up to 10 requests per day; a personal token is available from the AudD dashboard.

## Native C++ project

`MousaiCpp.vcxproj` is a separate native C++/WinUI 3 prototype. It includes a WinUI shell, microphone capture, AudD recognition, token settings, search, and JSON history. It does not include all features of the C# app. Building it requires the Visual Studio **Desktop development with C++** workload and a compatible Windows SDK.

## License

The original Mousai project is GPL-3.0-or-later. See `LICENSE.txt` for the license text.
