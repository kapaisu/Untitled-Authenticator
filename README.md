![Untited Authenticator](docs/banner.png)

A local, encrypted TOTP two-factor authentication app for Windows.
Native WPF, no accounts, no cloud, no telemetry.

## Features

- RFC 6238 TOTP with SHA-1, SHA-256, and SHA-512
- RFC 4226 HOTP (used internally)
- 6, 7, or 8 digit codes
- Paste an `otpauth://` URI to auto-fill service, account, algorithm, digits, and period
- Manual entry defaults to SHA-1 / 6 digits / 30 seconds (what most services use)
- Live search across service and account names, `Ctrl+K` to focus
- Dynamic sidebar filters per service, with counts
- Copy-to-clipboard button on every card
- Custom title bar with native snap and resize behavior

## Data protection

- Vault stored at `%APPDATA%\UntitedAuthenticator\vault.dat`
- Encrypted with Windows DPAPI (CurrentUser scope), only your Windows user can decrypt it
- Written atomically (temp file plus rename) so a crash cannot corrupt it
- Every mutation writes a timestamped backup to `%APPDATA%\UntitedAuthenticator\backups\`, the last five are kept
- Passphrase-protected export and import from the Settings menu, portable across machines
  - AES-GCM with a random nonce
  - Key derived with PBKDF2-SHA256, 210,000 iterations, 16 byte salt

## Requirements

- Windows 10 version 1809 or later, or Windows 11
- .NET 10 SDK to build from source
- Inno Setup 6 to build the installer (optional)

## Build

```powershell
dotnet build
dotnet test
dotnet run --project src/UntitedAuthenticator.App
```

Tests are xUnit, covering RFC 4226, RFC 6238, RFC 4648, the `otpauth://` parser, and the encrypted backup layer.

## Publish a single-file exe

```powershell
dotnet publish src/UntitedAuthenticator.App -c Release -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```

Produces `publish/UntitedAuthenticator.exe`, a self-contained ~140 MB binary that runs on any x64 Windows machine without a .NET install.

## Build the installer

Requires Inno Setup 6 at its default location.

```powershell
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\UntitedAuthenticator.iss
```

Outputs `dist\UntitedAuthenticator-1.0.0-Setup.exe`, roughly 45 MB (LZMA2 compressed).

The installer:
- Installs to `%ProgramFiles%\Untited Authenticator` or the per-user Programs folder
- Adds a Start Menu shortcut, optional Desktop and startup shortcuts
- Registers with Add or Remove Programs
- Preserves the vault at `%APPDATA%\UntitedAuthenticator` on uninstall by default

## Regenerate the icon and banner

```powershell
cd tools/IconGen
dotnet run -- ../../src/UntitedAuthenticator.App/Assets
dotnet run -- ../../docs
```

## Project layout

```
src/
  UntitedAuthenticator.App/    WPF app, all UI and services
  UntitedAuthenticator.Tests/  xUnit test suite
tools/
  IconGen/                     Renders icon and banner PNGs plus multi-size ICO
installer/
  UntitedAuthenticator.iss     Inno Setup script
docs/
  banner.png                   README assets
```

## Security notes

- The vault is bound to your Windows user profile through DPAPI. Reinstalling Windows or moving to a different user account will make it undecryptable. Export a passphrase-protected backup before either.
- If a service reports "invalid code", check that your system clock is correct. TOTP will fail if the local clock drifts more than about thirty seconds. The Security dialog shows the current UTC time for a quick comparison.

## License

MIT.
