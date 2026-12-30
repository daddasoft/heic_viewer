# HEIC Viewer

[![Windows CI](https://github.com/daddasoft/heic_viewer/actions/workflows/ci.yml/badge.svg)](https://github.com/daddasoft/heic_viewer/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

A Windows desktop photo viewer for HEIC and HEIF images, with previous/next navigation through the same folder. Built-in image decoding comes from [Magick.NET](https://github.com/dlemstra/Magick.NET); no separate Windows HEIF codec is required.

## Download and use

Get the Windows x64 MSI or portable ZIP from [GitHub Releases](https://github.com/daddasoft/heic_viewer/releases). These releases contain the Native AOT version and do not require a .NET installation.

- **MSI:** double-click to install for your current Windows user. It adds a Start menu shortcut and can be removed through Windows Settings.
- **Portable ZIP:** extract the whole archive, open the `HEIC-Viewer` folder, and run `HeicViewer.Native.exe`. Keep the decoder DLL and notices beside it.

Open a photo or folder, or drag it into the window. Use the buttons or arrow keys to browse. Files are sorted naturally (`photo2` before `photo10`), navigation stops at the first/last image, and subfolders are not included. The app does not modify your photos.

Supported formats: **HEIC, HEIF, JPG, JPEG, PNG, WEBP, AVIF, BMP, TIFF, TIF, GIF**. Multi-frame files, including GIF, display a single primary/first frame.

| Action | Control |
| --- | --- |
| Open image | Ctrl+O |
| Previous / next | Left / Right, Page Up / Page Down |
| Zoom | + / −, Ctrl+mouse wheel |
| Fit to window | 0 |
| Fullscreen / leave fullscreen | F11 / Escape |
| Pan a zoomed image (native version) | Drag the image |
| Browse photos (native version) | Mouse wheel |

## Two app versions

| Project | UI | Publishing |
| --- | --- | --- |
| `src/HeicViewer.Native` | Win32 and GDI | Native AOT; used for GitHub Releases |
| `src/HeicViewer` | WPF | Standard .NET; can be self-contained |

WPF does not support Native AOT. The native version uses a separate Windows UI and shares folder discovery and sorting code with the WPF viewer. Both use the same decoder dependency. Windows x64 is the build target; no native ARM64 or Linux/macOS packages are provided.

## Build from source

Use Windows x64, PowerShell 7, and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) or newer. Native AOT also needs Visual Studio's **Desktop development with C++** workload and a Windows SDK.

```powershell
git clone https://github.com/daddasoft/heic_viewer.git
cd heic_viewer
dotnet publish src/HeicViewer.Native -c Release -o artifacts/HeicViewer-NativeAOT
```

Run `artifacts/HeicViewer-NativeAOT/HeicViewer.Native.exe`. Publish output includes the native decoder DLL, MIT license, dependency summary, and third-party notices. Keep them together. You can pass an image or folder path as the first command-line argument.

To build a portable ZIP from that output:

```powershell
pwsh -File scripts/Package-Portable.ps1 -Version 1.0.0
```

The archive is created in `artifacts/release/` and excludes debug symbols and self-test logs.

For the WPF version:

```powershell
dotnet run --project src/HeicViewer
# Or publish a self-contained build:
dotnet publish src/HeicViewer -c Release -r win-x64 --self-contained true -o artifacts/HeicViewer
```

## Tests

```powershell
dotnet run --project tests/HeicViewer.SmokeTests -c Release
pwsh -File scripts/Test-Native.ps1
```

Publish the native app before running its tests. The test script checks that the executable is native, runs the hidden self-tests, enforces a timeout, and reports failures. The suites cover folder filtering, natural sorting, navigation boundaries, corrupt-file recovery, rapid navigation, decoder availability, and rendering. Native tests also check zoom and fit.

For real HEIC decoding, supply a local photo:

```powershell
pwsh -File scripts/Test-Native.ps1 -HeicPath 'C:\Photos\sample.heic'
$env:HEIC_TEST_IMAGE = 'C:\Photos\sample.heic'
dotnet run --project tests/HeicViewer.SmokeTests -c Release
```

CI generates its own PNG/JPEG fixtures and does not download real HEIC photos. Keep private test images out of Git.

## Build an installer

### WiX 3 MSI

Install WiX Toolset 3.14.1, then rebuild and package the app:

```powershell
pwsh -File scripts/Build-Msi.ps1 -Version 1.0.0
```

To package an already published app:

```powershell
pwsh -File scripts/Build-Msi.ps1 -SkipPublish -PublishDirectory artifacts/HeicViewer-NativeAOT -Version 1.0.0
```

The output is `artifacts/installer/HeicViewer-1.0.0-x64.msi`. The script discovers WiX 3 through PATH, the `WIX` environment variable, or its standard installation folder. Use `-WixBinPath 'C:\Tools\WiX3\bin'` for a custom location. Without `-PublishDirectory`, `-SkipPublish` uses `artifacts/HeicViewer-NativeAOT-Portable` for compatibility with earlier local builds.

The MSI installs to `%LOCALAPPDATA%\Programs\HEIC Viewer`, creates a Start menu shortcut, and registers an uninstaller. It does not change your default image app. Keep its `UpgradeCode` and component GUIDs unchanged between releases. A higher version upgrades the existing installation; an older version or a separately built package with the same version is blocked.

The installer displays the project's MIT license before the installation-folder page and requires acceptance to continue. Its publisher is **Daddasoft**, and the license credits **Hicham Dadda (Daddasoft) and contributors**. Third-party libraries keep their separate licenses and notices.

`LICENSE` is the authoritative license text. Each MSI build regenerates `installer/License.rtf` from it using `scripts/Update-InstallerLicense.ps1`, then embeds that RTF in the WiX license dialog. To regenerate the installer copy separately:

```powershell
pwsh -File scripts/Update-InstallerLicense.ps1
```

GitHub release automation builds this same WiX MSI and includes the plaintext license beside the application.

## Automated builds and releases

[Windows CI](.github/workflows/ci.yml) builds and tests WPF and Native AOT on pushes to `main` and pull requests, and uploads a portable build as an Actions artifact.

[Release Native AOT](.github/workflows/release.yml) runs when a `vMAJOR.MINOR.BUILD` tag is pushed. It tests both versions, publishes Native AOT, creates a portable ZIP and WiX MSI from the tested executable, generates `SHA256SUMS.txt`, then creates a GitHub Release with those assets and generated notes. The version is taken from the tag. No personal access token or signing secret is required; publishing uses GitHub's workflow token. Build jobs have read-only repository access; only the release publishing job has write access.

After the changes on `main` pass CI:

```powershell
git pull --ff-only
git tag -a v1.0.1 -m 'Release v1.0.1'
git push origin v1.0.1
```

Use three numeric version components. MSI limits major/minor to 255 and build to 65535. Tagging a release publishes it automatically after successful build and tests; do not move published tags. Retrying the same workflow replaces that release's assets. Release binaries are currently unsigned.

For downloaded assets, compare a file's hash with the release's checksum list:

```powershell
Get-FileHash .\HeicViewer-1.0.0-x64.msi -Algorithm SHA256
```

## Contributing and support

Read [CONTRIBUTING.md](CONTRIBUTING.md) for development and validation guidance. Use [issues](https://github.com/daddasoft/heic_viewer/issues) for bugs and feature ideas, follow the [code of conduct](CODE_OF_CONDUCT.md), and use [SECURITY.md](SECURITY.md) for security-sensitive reports.

## License

Application code and documentation are licensed under [MIT](LICENSE). Bundled image libraries retain their own licenses; see [THIRD_PARTY.md](THIRD_PARTY.md) and the full [upstream notices](src/HeicViewer/ThirdParty/Magick.NET-Notice.txt).
