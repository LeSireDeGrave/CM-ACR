# Third-party notices

## Runtime packages

The V1.0.0 application publish includes these direct NuGet packages:

- Avalonia 12.2.2, Avalonia.Desktop 12.2.2, Avalonia.Themes.Fluent 12.2.2 and Avalonia.Fonts.Inter 12.2.2 — MIT License.
- SharpCompress 0.50.12 — MIT License.

The resolved transitive packages include Avalonia platform packages, SkiaSharp 3.119.4, HarfBuzzSharp 8.3.1.3 and MicroCom.Runtime 0.11.7. Their published package metadata identifies MIT licensing. Package sources and licenses: [Avalonia](https://github.com/AvaloniaUI/Avalonia), [SharpCompress](https://github.com/adamhathcock/sharpcompress), [SkiaSharp](https://github.com/mono/SkiaSharp), [HarfBuzzSharp](https://github.com/mono/SkiaSharp) and [MicroCom.Runtime](https://github.com/AvaloniaUI/MicroCom).

## Installer compiler and language files

The reproducible installer script uses Inno Setup 6.7.4. The installed `LICENSE.TXT` permits use, including commercial applications, and redistribution subject to its four conditions: retain notices in source, retain notices and website addresses in binaries, do not misrepresent origin, and mark modified versions. The vendor asks commercial users to purchase a commercial license, regardless of version; the compiler used here reports “Non-commercial use only” because no commercial key was installed. CM-ACR is distributed free and open source. The compiler is a build-time tool and is not included in the CM-ACR source tree or installer. See the [vendor's commercial-license request](https://jrsoftware.org/inno-setup/documentation/topic_purchase.htm) and the [commercial license terms](https://jrsoftware.org/inno-setup/purchase/terms).

The Simplified Chinese installer messages are the official Inno Setup translation maintained by Zhenghan Yang (Kira), included from Inno Setup's source distribution with the original attribution preserved in `installer/languages/ChineseSimplified.isl`.

## Artwork

CM-ACR embeds the image and icon files under `assets/`. The project owner confirmed that these resources may be redistributed with CM-ACR. Their individual source/license records are not included here; the project MIT license does not automatically cover those files. See [artwork provenance](artwork-provenance.md).
