# 壁纸引擎工具箱

> 基于 .NET 10 + Avalonia 的 Wallpaper Engine 壁纸管理工具（旧版 WinForms 版的重写）

## 这是什么

我发现 Steam 会偷偷删掉我珍藏的壁纸。自己备份文件其实不难，难的是壁纸一多，就没法比对出「到底新增了哪些、删掉了哪些」——于是写了这么个小工具箱，帮你把壁纸固定下来、看清哪些变了：

- **浏览与筛选**：订阅 / 本地备份 / 官方备份 / 解包 四个仓库，卡片墙预览、分级筛选、多种排序、勾选批量操作
- **批量操作**：删除（进回收站）、备份、解包（`scene.pkg` → 素材）
- **差异变更**：比对「订阅 + 官方备份」与「本地备份」，列出新增 / 变更 / 已删除，可一键同步或撤销更改
- **设置**：四个目录、语言（简中 / 英 / 日）、主题、加载线程数、Windows 长路径一键开启

## 为什么做这个项目

- 旧版是当年拿来练手学 C# 的 WinForms 版本：能跑、能用，但代码是一坨屎山，懒得重构
- 后来想加的、想修的东西越来越多，与其在旧代码上继续打补丁，不如整个重写
- 于是有了这个版本：.NET 10 + Avalonia 重写，界面、加载、比对、清理全都重新做过
- 旧版（WinForms）仓库归档保留：仍可下载使用，但不再更新、不再修复

## 仓库地址

| 平台 | 地址 |
|---|---|
| Gitee | <https://gitee.com/Jarvis_9698/WallpaperEngineToolbox> |
| GitHub（镜像） | <https://github.com/Jarvis9698/WallpaperEngineToolBox> |

## 技术栈与引用的开源项目

| 项目 | 版本 | 许可 | 用途 |
|---|---|---|---|
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) | 12.1.3 | MIT | 跨平台桌面 UI 框架 |
| [Semi.Avalonia](https://github.com/irihitech/Semi.Avalonia) | 12.1.0.1 | MIT | Semi 设计主题 |
| [Irihi.Ursa](https://github.com/irihitech/Ursa.Avalonia)（+ `Themes.Semi`） | 2.2.0 | MIT | 窗口与控件库（NavMenu、对话框宿主、虚拟化网格等） |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | 8.4.2 | MIT | MVVM 基础设施 |
| [NLog](https://github.com/NLog/NLog)（+ `NLog.OutputDebugString`） | 6.2.1 | BSD-3-Clause | 日志 |
| [Avalonia.Labs](https://github.com/AvaloniaUI/Avalonia.Labs)（Gif） | 12.0.2 | MIT | GIF 预览播放 |
| [RePKG](https://github.com/notscuffed/repkg) | 0.4.0 | MIT | `scene.pkg` 解包 / `.tex` 转图片（**源码接入**，见 `第三方库/RePKG/`） |
| AvaloniaUI.DiagnosticsSupport | 2.2.3 | MIT | 仅 Debug 生效的开发者工具 |

RePKG 的传递依赖（随并入的工程引入）：K4os.Compression.LZ4 1.3.8（MIT）、Newtonsoft.Json 13.0.3（MIT）、SixLabors.ImageSharp 2.1.9（Apache-2.0）、System.Drawing.Common 9.0.0（MIT，仅 Windows）。

**完整第三方声明**：`第三方库/RePKG/LICENSE`、`第三方库/RePKG/THIRD-PARTY-NOTICES.txt`（发布时随包附上）。

> 客户端框架（`0A客户端框架/`）是本项目自用的框架代码，不算第三方依赖；框架自己的说明见 `0A客户端框架/README.md`。

## 关于代码与选型（免责声明）

- **写着玩的**：这不是教学项目，也不是最佳实践示范——能用、自己看得懂就行，别拿它当范本
- **中文编程**：全中文命名（类名 / 方法名 / 变量名 / 注释统统中文）是本项目的既定风格（自用的《绿皮C#编程规范》），纯粹因为我自己读得快、改着顺，不是噱头也不是炫技；不喜欢这种风格的，fork 之后尽管改
- **边学边写**：Avalonia、MVVM、多线程这些是写这个项目时才现学的，很多地方肯定有更正统的写法，看到了欢迎提
- **硬指标只有一条**：构建 0 警告 0 错误、跑起来日志里零 WARN/ERROR；代码优雅度、把性能榨干这些都排在它后面
- **主打一个能用就行**：需求一多，我宁愿重写也不愿慢慢重构（别骂了别骂了）

## 免安装使用

下载 release 压缩包解压即用（Windows x64）。首次运行先在「设置」里把四个目录选好（订阅 / 本地备份 / 官方备份 / 解包），其余页面即可使用。

## 从源码构建

```bash
dotnet restore
dotnet build 壁纸引擎工具箱.csproj
```

- 需要 .NET 10 SDK，Windows 桌面运行
- 日志写在 `bin/Debug/net10.0/日志/`；「构建 0 警告 0 错误 + 运行期零 WARN/ERROR」是本项目的验收标准

## 文档

开发文档在 `项目文档/`（总览、后端设计、数据模型，以及逐篇的页面 / 功能说明）；`memory/FACT.md` 是踩坑清单。

## 反馈

邮箱 <969873274@qq.com>，或直接在仓库提 issue。

有 bug 报我会抽时间修；功能建议也欢迎提，只是人手就我一个，做不做、什么时候做随缘。
