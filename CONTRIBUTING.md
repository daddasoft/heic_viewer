# Contributing

Bug reports, documentation improvements, and pull requests are welcome. Contributions to the project's code and documentation are made under its [MIT license](LICENSE); retain third-party attribution when adding dependencies or copied material.

## Getting started

Use Windows x64, PowerShell 7, and the .NET 10 or newer SDK. Native AOT publishing also needs the Visual Studio **Desktop development with C++** workload and a Windows SDK. See the [build instructions](README.md#build-from-source).

Fork the repository and create a branch for a focused change. Explain the problem, resulting behavior, and validation in your pull request. A small change does not need a large refactor. Discuss substantial UI changes and new dependencies in an issue first.

## Validation

From the repository root:

```powershell
dotnet run --project tests/HeicViewer.SmokeTests -c Release
dotnet publish src/HeicViewer.Native -c Release -o artifacts/HeicViewer-NativeAOT
pwsh -File scripts/Test-Native.ps1
```

The WPF and native self-tests generate their own test images. To check real HEIC decoding, pass `-HeicPath 'C:\Photos\sample.heic'` to `Test-Native.ps1` and set `HEIC_TEST_IMAGE` for the WPF tests. CI checks decoder availability and generated-image behavior; it does not download a real HEIC fixture.

For UI changes, also manually check a landscape photo, a portrait photo, resizing, keyboard navigation, and a corrupt file. For installer changes, build the MSI and check installation, upgrade, and uninstall in a disposable Windows environment. Never remove installer upgrade identifiers just to make a build pass.

Keep generated binaries, installers, private photos, credentials, and local settings out of commits. Follow `.editorconfig`; preserve upstream third-party notice files. Report security-sensitive issues using [SECURITY.md](SECURITY.md), rather than posting details publicly.
