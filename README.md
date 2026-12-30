# HEIC Viewer

A Windows desktop photo viewer with built-in HEIC decoding through [Magick.NET](https://github.com/dlemstra/Magick.NET). No separate Windows HEIF codec is needed.

## Native AOT version

`src/HeicViewer.Native` is a separate native Windows UI, published with .NET Native AOT. The original WPF UI remains in `src/HeicViewer`; WPF does not support Native AOT.

The native version supports opening images and folders, drag and drop, natural folder sorting, previous/next navigation, zoom, dragging to pan a zoomed image, and fullscreen. Its Windows UI uses Win32 and GDI directly, and does not require .NET or a JIT compiler on the target computer. Mouse wheel navigates photos; Ctrl+wheel zooms.

Build on Windows x64 with the .NET 10 or newer SDK, Visual Studio C++ desktop build tools, and a Windows SDK:

```powershell
dotnet publish src/HeicViewer.Native -c Release -o artifacts/HeicViewer-NativeAOT
```

Run `artifacts/HeicViewer-NativeAOT/HeicViewer.Native.exe`. Keep `Magick.Native-Q8-x64.dll` and the `ThirdParty` notices folder beside it. The image decoder remains a separate native DLL.

The native executable has a hidden self-test mode that writes `self-test-result.txt` beside the executable and exits with code 0 on success:

```powershell
$test = Start-Process artifacts/HeicViewer-NativeAOT/HeicViewer.Native.exe -ArgumentList '--self-test', 'C:\Photos\sample.heic' -WindowStyle Hidden -Wait -PassThru
Get-Content artifacts/HeicViewer-NativeAOT/self-test-result.txt
$test.ExitCode
```

The image argument is optional. Supply a HEIC photo to verify real HEIC decoding in the compiled native binary in addition to navigation, damaged-file recovery, zoom, and GDI painting.

Open an image or folder, or drag it into the window. The viewer lists supported images in that folder in natural filename order (photo2 before photo10). Navigation stops at the first and last image. Subfolders are not included. Images are never modified. GIF and other multi-frame formats show the first frame.

## Windows installer

### WiX 3 MSI (recommended if WiX is already installed)

From the repository root, use your existing WiX 3 installation to package the portable Native AOT build:

```powershell
pwsh -File scripts/Build-Msi.ps1 -SkipPublish
```

This creates `artifacts/installer/HeicViewer-1.0.0-x64.msi`. Double-click it to install. It installs for the current user in `%LOCALAPPDATA%\Programs\HEIC Viewer`, adds a Start menu shortcut and an entry in Windows Settings for uninstalling, and keeps the image decoder and third-party notices with the app. It does not change the default image app.

To rebuild the app and package a new version:

```powershell
pwsh -File scripts/Build-Msi.ps1 -Version 1.0.1
```

The script locates WiX 3 through PATH, the `WIX` environment variable, or its standard installation folder. For a custom location, add `-WixBinPath 'C:\Tools\WiX3\bin'`. MSI versions use three numbers: major/minor up to 255 and build up to 65535. Keep the `UpgradeCode` and component GUIDs in `installer/HeicViewer.wxs` unchanged across releases. Newer versions upgrade the existing MSI installation; older versions are blocked. The MSI and the optional Inno Setup installer are separate installer formats; use one format consistently for releases.

### Optional Inno Setup EXE

An [Inno Setup](https://jrsoftware.org/inno-setup/downloads) script is also available. Install its compiler once:

```powershell
winget install --id JRSoftware.InnoSetup.7 -e -s winget -i
```

From the repository root, package the existing portable build:

```powershell
pwsh -File scripts/Build-Installer.ps1 -SkipPublish
```

Or rebuild Native AOT and package a new version:

```powershell
pwsh -File scripts/Build-Installer.ps1 -Version 1.0.1
```

The output is `artifacts/installer/HeicViewer-Setup-1.0.0-x64.exe` (or the version you specify). The build script also accepts `-CompilerPath` if Inno Setup is installed in a custom location. Inno Setup 6.3+ is also supported.

The installer includes the app, native image decoder, and third-party notices. It installs for the current user in `%LOCALAPPDATA%\Programs\HEIC Viewer`, creates a Start menu shortcut, offers an optional desktop shortcut, and registers an uninstaller in Windows Settings. It requires no administrator rights and does not change your default image app. Keep the `AppId` in `installer/HeicViewer.iss` unchanged across releases so future installers update the same installation.

## Run

Windows x64 with the .NET 10 SDK:

```powershell
dotnet run --project src/HeicViewer
```

You can also pass an image or folder path as the first command-line argument, including through Windows **Open with**.

## Portable build

```powershell
dotnet publish src/HeicViewer -c Release -r win-x64 --self-contained true -o artifacts/HeicViewer
```

Run `artifacts/HeicViewer/HeicViewer.exe`. Keep the entire published folder together. This self-contained build does not require .NET to be installed.

## Controls

| Action | Shortcut |
| --- | --- |
| Open image | Ctrl+O |
| Previous / next | Left / Right or Page Up / Page Down |
| Zoom | + / − or Ctrl+mouse wheel |
| Fit to window | 0 |
| Fullscreen | F11 |
| Leave fullscreen | Escape |

Supported: HEIC, HEIF, JPG, JPEG, PNG, WEBP, AVIF, BMP, TIFF, TIF, GIF.

## Verification

```powershell
dotnet run --project tests/HeicViewer.SmokeTests -c Release
```

This exercises decoding, natural sorting, folder filtering, navigation boundaries, recovery after a damaged image, and rapid navigation. Set `HEIC_TEST_IMAGE` to a local HEIC file to also verify real HEIC decoding.
