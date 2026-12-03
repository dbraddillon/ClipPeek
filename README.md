# ClipPeek

A small Android viewer for shared TikTok links. It plays the one video you were sent, in TikTok's
embed player: no account, no feed, no TikTok app.

Not affiliated with or endorsed by TikTok.

## Install

1. Download the APK on your phone and open it. Android will ask you to allow installs from that source.
2. If the TikTok app is installed, uninstall it, or turn off **Open supported links** in its app settings.
   Otherwise Android keeps sending TikTok links to it.
3. Open ClipPeek, tap **Open app settings**, then **Open by default > Add link**, and tick every address.

Then tap any TikTok link. Audio keeps playing if you leave the app or turn the screen off; press back or
swipe the app away to stop it. Requires Android 7 or newer.

## Build

Needs the .NET 10 SDK with the `android` workload, an Android SDK and a JDK.

    dotnet build src/ClipPeek/ClipPeek.csproj -c Release

For an APK signed with your own key, see `release.ps1`.
