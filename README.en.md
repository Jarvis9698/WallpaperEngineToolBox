# Wallpaper Engine Toolbox

> A Wallpaper Engine library manager built on .NET 10 + Avalonia (a rewrite of the old WinForms version)

## What it does

I found out the hard way that Steam quietly deletes wallpapers I had collected. Backing the files up is easy enough — the hard part is telling, once the library grows, *what was added and what got removed*. So I wrote this little toolbox, which pins your library down and shows you what changed:

- **Browse & filter**: four repositories (subscribed / local backup / official backup / unpacked) with a card wall, content-rating filters, sorting and multi-select
- **Bulk actions**: delete (to the Recycle Bin), back up, unpack (`scene.pkg` → assets)
- **Diff & changes**: compares subscribed + official backups against the local backup and lists added / changed / removed items, with one-click sync or rollback
- **Settings**: four folders, language (Chinese / English / Japanese), theme, loading threads, one-click Windows long-path enablement

## Why this project exists

- The old version was a WinForms app I wrote to teach myself C#: it worked and it was usable, but the code is a mountain of spaghetti I could not be bothered to refactor
- As the list of things to add and fix kept growing, rewriting the whole thing became cheaper than patching the old code
- So here it is: a .NET 10 + Avalonia rewrite — UI, loading, diffing and cleanup all rebuilt
- The old (WinForms) repository stays archived: still downloadable, but no longer updated or fixed

## Repository

| Platform | URL |
|---|---|
| Gitee | <https://gitee.com/Jarvis_9698/WallpaperEngineToolbox> |
| GitHub (mirror) | <https://github.com/Jarvis9698/WallpaperEngineToolBox> |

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

## About the code and the stack (disclaimer)

- **Written for fun**: this is neither a tutorial project nor a reference implementation — it works and I can read it, so it ships. Please don't hold it up as a model
- **Chinese-language programming**: every identifier (types, methods, variables, even comments) is Chinese, by design (my own "green-skin C#" style guide). Purely because I read and edit it faster that way — not a gimmick, not showing off. Fork it and rename everything to English if you prefer
- **Learning as I go**: Avalonia, MVVM and threading are things I picked up while building this, so plenty of it surely has more orthodox forms — corrections are welcome
- **One hard rule**: 0 warnings / 0 errors on build, and zero WARN/ERROR in the runtime log. Code elegance and squeezed-out performance rank below that
- **"Good enough to use" is the goal**: once the feature requests pile up I would rather rewrite the whole thing than refactor slowly (please don't yell at me)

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

Bugs get fixed when I find the time; feature suggestions are welcome too, though I am the only pair of hands here — whether and when they happen is anyone's guess.
