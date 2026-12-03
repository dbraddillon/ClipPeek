# Builds a signed release APK.
# Needs CLIPPEEK_KEYSTORE (path to a PKCS12 keystore with key alias "clippeek")
# and CLIPPEEK_KEYSTORE_PASS (its password). Prompts for the password if unset.
$ErrorActionPreference = 'Stop'
if (-not $env:CLIPPEEK_KEYSTORE) { $env:CLIPPEEK_KEYSTORE = Join-Path $HOME '.android-keys/clippeek.p12' }
if (-not (Test-Path $env:CLIPPEEK_KEYSTORE)) { throw "Keystore not found: $env:CLIPPEEK_KEYSTORE" }
if (-not $env:CLIPPEEK_KEYSTORE_PASS) {
    $env:CLIPPEEK_KEYSTORE_PASS = Read-Host 'Keystore password' -MaskInput
}
dotnet build (Join-Path $PSScriptRoot 'src/ClipPeek/ClipPeek.csproj') -c Release `
    -p:AndroidKeyStore=true `
    "-p:AndroidSigningKeyStore=$env:CLIPPEEK_KEYSTORE" `
    -p:AndroidSigningKeyAlias=clippeek `
    -p:AndroidSigningStorePass=env:CLIPPEEK_KEYSTORE_PASS `
    -p:AndroidSigningKeyPass=env:CLIPPEEK_KEYSTORE_PASS
exit $LASTEXITCODE
