# Third-party components

The [MIT license](LICENSE) covers this repository's application code and documentation. Third-party components retain their own copyright notices and licenses.

| Component | Use | License / notices |
| --- | --- | --- |
| [Magick.NET](https://github.com/dlemstra/Magick.NET) 15.1.2 | Managed API for image decoding | Apache-2.0; see the bundled notices |
| ImageMagick and its bundled image libraries | Native image decoding, including HEIC / HEIF | Multiple licenses; see the full bundled notices |

The full upstream notices are preserved in [Magick.NET-Notice.txt](src/HeicViewer/ThirdParty/Magick.NET-Notice.txt) and distributed in `ThirdParty/Magick.NET-Notice.txt` beside the app. They include upstream source references and license texts for the libraries included in the native decoder. Updating Magick.NET also requires updating this notice file from the same NuGet package version.

The .NET SDK, Visual Studio build tools, WiX, Inno Setup, and GitHub Actions are build tools with their own licenses. Building the WPF self-contained version also includes the .NET runtime and its accompanying notices. Preserve those files when distributing that version.

No example photos are included in this repository or its release packages. Tests generate their own PNG/JPEG images. Real HEIC testing accepts an optional local photo; do not commit private photos or files without permission to redistribute them.
