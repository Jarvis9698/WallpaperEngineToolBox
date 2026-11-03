# 第三方组件与许可

本项目以 **MIT** 许可发布（原文见 [`LICENSE`](LICENSE)）。下表列出**随程序分发**与**开发期使用**的第三方组件及其许可 —— 升级依赖时请同步本表。

## 一、运行时依赖（随程序分发）

| 组件 | 版本 | 许可 | 说明 |
| --- | --- | --- | --- |
| Avalonia / Avalonia.Desktop / Avalonia.Themes.Fluent / Avalonia.Fonts.Inter / Avalonia.Controls.ColorPicker | 12.1.3 | MIT | UI 框架与配套包 |
| Avalonia.Controls.DataGrid | 12.1.2 | MIT | 数据表格（版本未对齐，见《开发计划》§三） |
| Avalonia.Labs.Gif | 12.0.2 | MIT | GIF 动图解码 |
| Semi.Avalonia | 12.1.0.1 | MIT | Semi 主题 |
| Irihi.Ursa / Irihi.Ursa.Themes.Semi | 2.2.0 | MIT | Ursa 控件与主题（窗口装饰、NavMenu、对话框宿主等） |
| CommunityToolkit.Mvvm | 8.4.2 | MIT | MVVM 基础设施（ObservableObject / RelayCommand） |
| NLog / NLog.OutputDebugString | 6.2.1 | **BSD-3-Clause**（全文见 [`THIRD-PARTY-LICENSES/NLog-BSD-3-Clause.txt`](THIRD-PARTY-LICENSES/NLog-BSD-3-Clause.txt)） | 日志；**分发时须随附该许可文件**（BSD-3-Clause 第 2 条） |

## 二、移植 / 引用片段

| 位置 | 来源 | 许可 | 说明 |
| --- | --- | --- | --- |
| `0A客户端框架/核心/资源字典/主题语言字典_ja.axaml` | Ursa.Avalonia（`src/Ursa.Themes.Semi/Locale/ja-jp.axaml`） | MIT | 17 条日文主题文案为移植，文件头已注明来源；其余 32 条为框架补译 |

> Ursa 的版权声明随其 NuGet 包分发；本表与文件头注记共同满足 MIT 的「保留版权与许可声明」要求。

## 三、开发期工具（不随发布物分发）

| 组件 | 许可 | 说明 |
| --- | --- | --- |
| xunit.v3 / xunit.runner.visualstudio | Apache-2.0 | 测试工程（`工具/0A客户端框架测试`，可整目录删除） |
| Microsoft.NET.Test.Sdk | MIT | 测试运行宿主 |
| Avalonia.Headless / Avalonia.Headless.XUnit | MIT | 无界面测试 |
| AvaloniaUI.DiagnosticsSupport | 以其包内声明为准（nuspec 未标注） | 仅 `Debug` 引用（`IncludeAssets=None` / `PrivateAssets=All`），不进发布物 |

## 四、随附许可全文（随发布物分发）

| 文件 | 覆盖的包 |
| --- | --- |
| [`LICENSE`](LICENSE) | 本项目自身（MIT） |
| [`THIRD-PARTY-LICENSES/Avalonia-MIT.txt`](THIRD-PARTY-LICENSES/Avalonia-MIT.txt) | Avalonia 全家（Base / Desktop / Themes.Fluent / Fonts.Inter / ColorPicker / DataGrid / Labs.Gif / Headless） |
| [`THIRD-PARTY-LICENSES/Semi.Avalonia-MIT.txt`](THIRD-PARTY-LICENSES/Semi.Avalonia-MIT.txt) | Semi.Avalonia |
| [`THIRD-PARTY-LICENSES/Ursa-MIT.txt`](THIRD-PARTY-LICENSES/Ursa-MIT.txt) | Irihi.Ursa / Irihi.Ursa.Themes.Semi |
| [`THIRD-PARTY-LICENSES/CommunityToolkit.Mvvm-MIT.md`](THIRD-PARTY-LICENSES/CommunityToolkit.Mvvm-MIT.md) | CommunityToolkit.Mvvm |
| [`THIRD-PARTY-LICENSES/NLog-BSD-3-Clause.txt`](THIRD-PARTY-LICENSES/NLog-BSD-3-Clause.txt) | NLog / NLog.OutputDebugString |

> - Semi / Ursa / CommunityToolkit 三份是**包内许可原文照搬**（未改写）；
> - Avalonia 与 NLog 的包内不带许可文件，按各包 nuspec 的版权行补全标准许可全文；
> - 构建时这些文件会随程序**输出到运行目录**（见 `0A客户端框架.csproj` 的许可打包项）；打包发布物时把它们一并放进包里即可满足 MIT 与 BSD-3-Clause 的保留要求。

## 五、许可原文

- MIT：<https://opensource.org/license/mit>
- BSD-3-Clause：<https://opensource.org/license/bsd-3-clause>
- Apache-2.0：<https://www.apache.org/licenses/LICENSE-2.0>
