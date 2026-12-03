# ClipPeek

Android app that opens a shared TikTok link and plays that one video in TikTok's embed player
(`/player/v1/<id>`). No login, no TikTok app, no feed. Sideload only.

Plain .NET for Android (not MAUI): one Activity, one WebView.

- Build: `dotnet build src/ClipPeek/ClipPeek.csproj -c Release`
- APK: `src/ClipPeek/bin/Release/net10.0-android/app.clippeek-Signed.apk`
- Link handling: `src/ClipPeek/TikTokLink.cs`; UI: `src/ClipPeek/MainActivity.cs`
- Signed release APK: `pwsh ./release.ps1`
