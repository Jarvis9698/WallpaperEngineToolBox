# Wallpaper Engine Toolbox

> A Wallpaper Engine library manager built on .NET 10 + Avalonia (a rewrite of the old WinForms version)

## What it does

Steam sometimes removes subscribed wallpapers without asking. This toolbox pins your library down and shows you what changed:

- **Browse & filter**: four repositories (subscribed / local backup / official backup / unpacked) with a card wall, content-rating filters, sorting and multi-select
- **Bulk actions**: delete (to the Recycle Bin), back up, unpack (`scene.pkg` → assets)
- **Diff & changes**: compares subscribed + official backups against the local backup and lists added / changed / removed items, with one-click sync or rollback
- **Settings**: four folders, language (Chinese / English / Japanese), theme, loading threads, one-click Windows long-path enablement

## Repository

| Version | URL |
|---|---|
| **Current (this repository)** | <https://gitee.com/Jarvis_9698/WallpaperEngineToolbox> · <https://github.com/Jarvis9698/WallpaperEngineToolBox> (mirror) |
| Old version (WinForms, reference only) | <https://github.com/Jarvis9698/WallpaperToolBox> · <https://gitee.com/Jarvis_9698/wallpaperToolBox> |

## Tech stack & open source used

| Project | Version | License | Purpose |
|---|---|---|---|
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) | 12.1.3 | MIT | Cross-platform desktop UI framework |
| [Semi.Avalonia](https://github.com/irihitech/Semi.Avalonia) | 12.1.0.1 | MIT | Semi design theme |
| [Irihi.Ursa](https://github.com/irihitech/Ursa.Avalonia) (+ `Themes.Semi`) | 2.2.0 | MIT | Windows and controls (NavMenu, overlay dialog host, virtualizing grid, ...) |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | 8.4.2 | MIT | MVVM infrastructure |
| [NLog](https://github.com/NLog/NLog) (+ `NLog.OutputDebugString`) | 6.2.1 | BSD-3-Clause | Logging |
| [Avalonia.Labs](https://github.com/AvaloniaUI/Avalonia.Labs) (Gif) | 12.0.2 | MIT | GIF preview playback |
| [RePKG](https://github.com/notscuffed/repkg) | 0.4.0 | MIT | `scene.pkg` unpacking / `.tex` to image (**vendored source**, see `第三方库/RePKG/`) |
| AvaloniaUI.DiagnosticsSupport | 2.2.3 | MIT | Developer tools (Debug builds only) |

Transitive dependencies of RePKG (pulled in by the vendored projects): K4os.Compression.LZ4 1.3.8 (MIT), Newtonsoft.Json 13.0.3 (MIT), SixLabors.ImageSharp 2.1.9 (Apache-2.0), System.Drawing.Common 9.0.0 (MIT, Windows only).

**Full third-party notices**: `第三方库/RePKG/LICENSE` and `第三方库/RePKG/THIRD-PARTY-NOTICES.txt` (shipped with releases).

> The client framework under `0A客户端框架/` is this project's own framework code, not a third-party dependency. Its own README lives at `0A客户端框架/README.md`.

## Portable usage

Download the release archive and unpack it (Windows x64). On first run, configure the four folders in Settings (subscribed / local backup / official backup / unpacked) and the rest of the app is ready to go.

## Build from source

```bash
dotnet restore
dotnet build 壁纸引擎工具箱.csproj
```

- Requires the .NET 10 SDK; runs on Windows desktop
- Logs go to `bin/Debug/net10.0/日志/`; "0 warnings / 0 errors on build, zero WARN/ERROR at runtime" is this project's acceptance rule

## Documentation

Development docs live in `项目文档/` (overview, back-end design, data model, plus per-page and per-feature notes); `memory/FACT.md` is the pitfall list (Chinese).

## Feedback

Email <969873274@qq.com>, or open an issue in the repository.
