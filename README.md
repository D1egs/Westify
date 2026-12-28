# Westify

[Website](https://d1egs.github.io/Westify/) · [Portable preview](https://github.com/D1egs/Westify/releases/latest)

Extract the entire ZIP on x64 Windows 10 or 11, then open Westify.exe. Keep QueueCore.dll alongside it. The preview is unsigned. Requires .NET Framework 4.8 and Windows media components.

Add files or a music folder. Double-click a title to start a queue based on the visible list. Use the sidebar + to create a named playlist. Right-click a song for playlist, favorite and queue actions. Right-click a playlist to delete it. Ctrl+F focuses filename search. Space toggles playback outside the search field. Mini pins the player above other windows.

Library.cs stores paths, likes, last opened times and playback starts in %LOCALAPPDATA%/Westify/music.db via Windows SQLite. Titles use filenames. Playback uses Windows codecs through WPF MediaPlayer. No account, telemetry or network service is required. Delete the extracted folder to uninstall and remove the database separately to erase history.

## Build and contribute

Use Windows x64, PowerShell 7, .NET Framework 4.8, Blood 0.0.26, LLVM 20 and MSVC desktop build tools with a Windows SDK. Put blood, clang and lld-link on PATH. Run ./build.ps1 at the repo root. This checks and VM-tests core/main.blood, builds the native queue DLL, compiles the WPF host and creates the portable archive. Please include regression tests and playback steps with changes.

Blood handles queue navigation through a C ABI. Player.cs owns Windows audio and interaction, Window.xaml defines the layout. The MIT-licensed [SpotifyWPF theme](https://github.com/Saitama4722/SpotifyWPF/tree/e95b431f62f8caa9c41d3b37759c53673c489fed/MusicPlayer/Assets/Themes) supplies control templates and brushes. See theme/LICENSE. Westify is independent of Spotify. The static Pages site lives in docs.

This is an early local release. Streaming providers, synced lyrics, cloud accounts, social features, AI, plugins, advanced DSP, installer and updates are outside this build.
