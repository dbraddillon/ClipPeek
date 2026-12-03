# Dev machine setup (for Claude on machine X)

- [ ] .NET 10 SDK
- [ ] `dotnet workload install android` (or `maui-android`)
- [ ] Android SDK and JDK
- [ ] `dotnet build src/ClipPeek/ClipPeek.csproj -c Release`
- [ ] Releases only: get the signing keystore and password from the maintainer, put the keystore at
      `~/.android-keys/clippeek.p12`, then run `pwsh ./release.ps1`

Without the release key, builds are signed with the local debug keystore and can't update an
installed release.
