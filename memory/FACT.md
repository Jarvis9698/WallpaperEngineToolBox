# 项目事实与协作约定

## 一、项目关系

- **老项目（原始版本，只读）**: `D:\@Project\.NET_Framework\WallpaperToolBox` —— **本机（E 盘工作机）未拷贝该源码**，行为参考暂以 `项目文档/项目/旧版文档/` 的 5 篇设计解读为准；拷进来后回填本行路径
  - WinForms + .NET Framework 4.7.2 + SunnyUI，版本 0.5.2.4，**只读不可改动**
  - 设计资料（类图/用例图/时序图）已归档到 `项目文档/项目/旧版文档/`，含 5 篇设计解读
- **老项目拷贝**: `D:\.项目\WallpaperToolBox`（原工作机；另含一次未完成的 Avalonia 11.2 迁移尝试）——本机未就位
- **当前项目**: `E:\.Projects\WallpaperEngineToolBox`（版本 **0.6.0.0**，定义在 `壁纸引擎工具箱.csproj` 的 `AssemblyVersion`/`Version`；2026-10-10 自原工作机 `D:\.项目\壁纸引擎工具箱` 迁到本机 E 盘工作区）
  - 框架基线 **0.1.0.3**（2026-10-09 并入 0.1.0.2、2026-10-12 并入 0.1.0.3《图文按钮》扩展；上游源码按下面规则并入）
  - 仓库路径锁（`核心/系统/仓库路径锁.cs`）：仓库读取/加载期间 `using (仓库路径锁.锁定(枚举_壁纸仓库.X)) { … }`，设置页据此禁用对应行；阶段二的加载器与批量操作都按这个约定接入
  - 开发者文档：`项目文档/项目/开发文档/`（总览 · 页面×4 · 功能×7 · 数据模型 · 后端设计）——**新增或改动页面 / 功能时同步补文档**（用户明确要求，给多开发者多设备协同与长期回归复习用）
  - AI 侦察报告（快照，会随开发过期）：`项目文档/项目/AI入口/`（框架能力地图 / 旧版行为清单 / 项目文档要点）
  - 合成测试数据（仓库外，勿提交）：`E:\.Projects\_testdata\`（四个仓库各一套 + 边角用例：无清单 / 带 BOM / 坏 JSON / 缺 `preview` 字段 / 非 `*_unpack` 目录）；说明与逐项预期见该目录 `README.md`，生成与自校验脚本 `E:\.Projects\_testdata_gen.py`、`E:\.Projects\_testdata_verify.py`。设置页把四个目录分别指到 `_testdata\{订阅,本地备份,官方备份,解包}` 即可实测；预期加载结果：订阅 5 条（跳过 2）、官方备份 3 条、本地备份 3 条、解包 1 条
  - 基于「0A客户端框架」（.NET 10 + Avalonia 12.1.3 + Semi.Avalonia + Ursa + NLog）
  - 工程已改名：`0A客户端框架` → `壁纸引擎工具箱`（框架内层目录仍叫 `0A客户端框架/`，是资源路径的一部分，**不要改**）
  - 远端：Gitee `Jarvis_9698/WallpaperEngineToolbox`，开发在 `开发` 分支
  - 文档布局：`项目文档/框架/`（框架自带，**只读参考**）、`项目文档/项目/`（本项目：项目概述 / 需求分析 / 开发计划 / 数据模型 / 旧版文档）

### 框架增量升级的改名规则（上游 → 本项目）

上游框架里有几处"名字"，并入时必须做同名转换，**逐文件核对后再改**（框架文档只读、不改）：

| 上游写法 | 本项目写法 | 出现位置 |
|---|---|---|
| `namespace _0A客户端框架.…` / `using _0A客户端框架.…` | `_壁纸引擎工具箱.…` | 全部框架源码、测试源码 |
| `..\..\0A客户端框架.csproj` | `..\..\壁纸引擎工具箱.csproj` | 测试工程 csproj |
| `0A客户端框架.slnx` | `壁纸引擎工具箱.slnx` | 注释 |
| `_0A客户端框架演示` | `_壁纸引擎工具箱演示` | 测试源码（演示命名空间） |
| `avares://0A客户端框架/…`（程序集名） | `avares://壁纸引擎工具箱/…` | 资源地址 |
| 内层目录名 `0A客户端框架/` | **保持不变**（资源路径的一部分） | 仓库根目录 |
| `窗口:程序标题` 词条值 | 壁纸引擎工具箱 / Wallpaper Engine Toolbox / … | 本地化文本/表格/窗口.csv |

> 升级步骤（已验证一次）：① 读上游 `项目文档/发布文档/<新版>/发布说明.md` 了解增量；② 用"归一化改名再比对"剔掉改名噪声，得到真实的新增/改动清单；③ 新增文件按规则转换后拷入；④ 改动文件逐个看 diff，区分"上游改动"与"我们的本地改动"——只取上游部分；⑤ `项目文档/框架/` 整目录用上游 `项目文档/`（+ `AI文档/`）替换；⑥ 构建 + 跑应用看日志 + 跑 `工具/0A客户端框架测试`（21 用例）。
>
> **比对基线（只读）**：`E:\.Projects\0AClientFramework`（独立 git 仓库，远端 `gitee.com/Jarvis_9698/0-aclient-framework`；**该仓由另外的 AI 维护——本项目助手不拉取、不切分支、不改其工作区**，只按需读取）。0.1.0.2 的末态提交是 `8c10f62`（tag `v0.1.0.2`；`开发` / `master` 均含，另含「界面预热」等中间提交）；0.1.0.3 的末态提交是 `ccb088c`（tag `v0.1.0.3`，含功能提交 `c2b35fd`《图文按钮》扩展——状态合一/分离、横排多段文本、勾选指示器可换）。E 机的上游仓在 `E:\.Projects\0AClientFramework`，D 机的同仓副本在 `D:\Desktop\0A客户端框架`。比对流程：`git -C E:\.Projects\0AClientFramework log --all --oneline -1` 取最新提交 → `git archive <提交> | tar -x` 导出 → 归一化替换后 `diff -rq`。归一化替换：`_0A客户端框架`→`_壁纸引擎工具箱`、`avares://0A客户端框架/`→`avares://壁纸引擎工具箱/`、`0AProjectIcon`→`应用图标`。
>
> **本地对框架的全部改动只有 4 个文件**（2026-10-10 与上游 `8c10f62` 逐一比对确认，升级时按此保留）：
>
> | 文件 | 本地改动 |
> |---|---|
> | `核心/通用/全局变量.cs` | `进程标识` / `产品名` → `壁纸引擎工具箱` |
> | `核心/界面/窗口/主窗口视图模型.cs` | 接入点 `演示接入.获取演示根视图模型()` → `new 工具箱根视图模型()`（含 using `_壁纸引擎工具箱.界面`） |
> | `核心/界面/任务栏图标/任务栏图标.cs` | 托盘图标资源 `0AProjectIcon_256.ico` → `应用图标.ico` |
| `核心/通用/动图日志降噪.cs` | 汇总日志由**警告**降为**调试**（图文按钮 + 虚拟化墙会反复触发上游动图洪水，记警告会长期污染运行日志） |
>

## 二、外部环境事实（Wallpaper Engine）

- 主进程名随系统位数变化：**64 位系统是 `wallpaper64`，32 位是 `wallpaper32`**（旧版只认 wallpaper32，所以在 64 位机器上识别失败）；另有 `wallpaperservice32` 服务进程（会话 0，非管理员读不到路径）
- Steam 应用标识 **431960**；官方备份目录 = `安装目录\projects\backup`（安装目录里就是 myprojects / defaultprojects / backup）
- 不依赖进程定位安装目录的办法：`HKCU\Software\Valve\Steam` 的 `SteamPath` 拿到 Steam 目录 → 读 `steamapps\libraryfolders.vdf` 里所有 `"path"`（值里的 `\\` 要还原成 `\`）→ 每库里看 `appmanifest_431960.acf` 的 `installdir`（缺省 `wallpaper_engine`）→ `steamapps\common\<installdir>`
- 静态指针（实测可用，不依赖任何进程）：`HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 431960` 的 `InstallLocation`（本机只在 **64 位注册表视图**里）；`HKLM\SYSTEM\CurrentControlSet\Services\Wallpaper Engine Service` 的 `ImagePath` = `"C:\WINDOWS\SysWOW64\wallpaperservice32.exe" -p "…\wallpaper_engine\wallpaper64.exe"` —— 服务程序所在目录是系统目录（32 位机器拷到 SysWOW64、64 位机器在 system32），**不能取它所在目录**，要解析 `-p` 后的引号片段
- 定位链路（`壁纸引擎工具箱/核心/工具/壁纸引擎定位.cs`）：记忆（设置里已配的备份目录反推）→ Steam 卸载项 → 服务命令行 → Steam 库清单 → 运行进程，**按开销从低到高、命中即停**；每个候选都要过校验（目录存在 + 含 `wallpaper64.exe` / `wallpaper32.exe` / `bin\wallpaperui.exe` 之一），不合格自动降级，命中时记 INFO 日志（含来源名）
- **本机（E 盘工作机，2026-10-10 实测）**：Steam 在 `D:\Steam`（`libraryfolders.vdf` 里两个库：`D:\Steam`、`E:\SteamLibrary`），WE 装在第二库 `E:\SteamLibrary\steamapps\common\wallpaper_engine`；卸载项 `InstallLocation` 与服务 `ImagePath` 的 `-p` 均指向它
- **订阅壁纸的真实存放处是 Steam 工坊内容目录**：`<Steam 库>\steamapps\workshop\content\431960`；`projects\myprojects` 是「我的项目」（自建项目），两者都可能为空——`壁纸引擎定位.定位订阅壁纸目录()` **只认工坊内容目录**（2026-10-10 用户决策：识别不到宁可空着，绝不回落到 myprojects）
- 本机 `projects\myprojects` 与 `projects\backup` **都是空的**；工坊内容目录有 **408 项 / 14 GB**（实测读取 403 条、跳过 5、83 ms、零告警） —— 阶段二/三的功能实测前需先放入测试数据（拷几个真实壁纸目录进去即可）

## 三、参考源码（按需查阅）

| 用途 | 路径 |
|---|---|
| Ursa 控件实现与官方 demo | `C:\Users\AZIT1\Desktop\Ursa.Avalonia-main`（本机就位） |
| Semi 主题令牌与控件样式 | **本机未就位**（只有官方 Demo 产物 `C:\Users\AZIT1\Desktop\Semi.Avalonia.Demo.Desktop.win-x64`）；需要时补源码 |
| 老项目行为与素材 | **本机未就位**（原 `D:\@Project\.NET_Framework\WallpaperToolBox`，只读） |
| 上游框架源码（增量升级比对用） | `E:\.Projects\0AClientFramework`（E 机）/ `D:\Desktop\0A客户端框架`（D 机），基线 0.1.0.3，独立 git 仓库—— **由另外的 AI 维护，本项目助手只读**：不拉取、不切分支、不动它的工作区 |
| 绿皮框架（Unity 源项目：本地化 / 管理器出处） | `E:\.Projects\WaghFramework`—— 同样归另外的 AI 维护，只读参考 |

## 四、协作约定

1. **git 提交与推送由助手自行完成**，不必每次询问（提交信息用中文、写清做了什么与验证结果）
2. 框架自带文档只读，不改；确需改框架代码时，改动要小、要记进提交信息
3. 完成后必须验证：`dotnet build` 0 警告 0 错误 + 运行日志零告警；涉及界面时附渲染验证
4. 临时诊断代码用完必须清理，并在提交前做残留检查
5. **工作范围只限本项目与 Ursa 源码**：上游框架（`0AClientFramework`）、绿皮框架（`WaghFramework`）等其他项目由另外的 AI 负责，本项目助手只读不写（不拉取、不提交、不切分支、不改其文件）；本项目内部的 git 操作照常自行完成并推送

## 五、开发提示（踩过的坑）

1. **Visual Studio 会抢文件**：`devenv.exe` 打开着同一文件时，可能用编辑器里的旧缓冲回写覆盖磁盘改动。长时间改动同一文件前，建议确认 VS 里没有打开它
2. **窗口截图不可靠**：窗口被遮挡或部分在屏幕外时，`PrintWindow` / 屏幕截图会返回**旧缓存**（表现为"改了没生效"的假象）。可靠做法：让应用自己用 `RenderTargetBitmap.Render(顶层)` 导出渲染图（临时加代码、看完即删）
3. **模拟点击要先激活窗口**：第一次点击可能被窗口激活吃掉，验证交互时连点 2~4 次或先激活
4. **导表校验会拦构建**：改 `本地化文本/表格/*.csv` 后列数/引号不对会让构建失败，报错在导表工具输出里（含行号）
5. **内容自适应宽度 + 运行时改文案 = 会被裁切**：文本宽度由自身测量决定时，切语言后父级不重排子树会沿用旧宽度（曾出现 "Settings" 显示成 "Sett"）。写法：用 `Grid("Auto,*")` + 内容区 `Stretch`，让文本宽度由父级推导
6. **构建 .slnx 时可能撞导表**：导表工具被并行构建占用会报 `CS2012`；单构建主工程或重试即可
7. **构建输出在仓库根**：工程文件在仓库根，可执行文件与日志在 `bin/Debug/net10.0/`（`日志/` 为当天日志）。验证脚本放 `E:\.Projects\_temp\wt_verify.sh`：ASCII 路径，避免 bash 命令行里的中文路径被截断后报"目录不存在"的假象
8. **Avalonia 12 拖放 API 与旧版不同**：`DragEventArgs.Data` / `IDataObject` 已换成 `DataTransfer`（`IDataTransfer`）；取拖入文件用 `事件参数.DataTransfer.TryGetFiles()`（`Avalonia.Input` 的扩展方法，返回 `IStorageItem[]`），再用 `Avalonia.Platform.Storage` 的 `TryGetLocalPath()` 取本地路径；挂事件用 `DragDrop.SetAllowDrop(控件, true)` + `DragDrop.AddDropHandler(控件, 处理器)`（`DragDrop` 的**静态方法**，不是扩展方法）
9. **程序化写文件时小心反斜杠被吃掉**：用模板字符串往源码里写 Windows 路径，单个 `\` 会被当转义吃掉（曾把 `@"Software\Valve\Steam"` 写成 `@"SoftwareValveSteam"`，注册表读取静默失败、自动识别直接返回"未找到"）。写完立刻回读源码确认转义
10. **截图验证要先切页签**：`TabControl` 未选中的页签不参与渲染，验证第二个面板时临时加 `SelectedIndex="1"`，看完连同临时截图代码一起 `git checkout` 还原
11. **框架《图文按钮》的模板无条件挂 GifImage**：虚拟化墙体反复挂载/回收卡片会反复触发 Avalonia.Labs.Gif 的上游解码异常洪水。壁纸墙仍用《图文按钮》（框架的选择模式 + 勾选角标，2026-10-10 用户决策），代价是洪水；已把框架《动图日志降噪》的**汇总降为调试级**（框架内最小改动，理由写在类注释里），运行日志保持干净
12. **程序化改表格时小心转义**：往 `本地化文本/表格/*.csv` 批量追加行时，换行若写成**字面**的 `\n`（两个字符）会把多行并成一行，导表报「第 N 行有 29 列，表头为 5 列」；写**真换行**、改完跑一次 `dotnet build` 让导表校验兜住（本轮 2-7 就踩过一次，见提交 aec23c4 前后）
13. **Shell 的解析名要求规范路径**：设置里存正斜杠 / 混合分隔符时，目录读取、缩略图、打开目录都正常，但 `IFileOperation.PerformOperations` 会直接以 E_INVALIDARG（Value does not fall within the expected range）失败。`文件工具.删除单项` 已用 `Path.GetFullPath` 归一化（2026-10-10，3-3 测试暴露）
14. **验证动图（GIF）必须真机屏幕抓拍**：被别的窗口遮住时，窗口的渲染循环不推进——离屏 `RenderTargetBitmap` 连拍出的帧完全一致，会把"其实在播"误判成"没动"（2026-10-10 踩到）。做法：应用侧把 `Window.Position` + `ClientSize` 写成 ASCII 文件（`rect.txt`），脚本先 `SetForegroundWindow`/让窗口置顶，再 `Graphics.CopyFromScreen` 连抓两帧比对哈希；构建输出也放到 ASCII 目录（`D:\.temp\build_out`）避免脚本里出现中文路径
15. **PowerShell 5.1 按 ANSI 读 .ps1**：脚本里写中文路径会变乱码（表现为 `Start-Process` 找不到 exe、抓拍存到乱码文件名、`Get-FileHash` 报路径不存在）。脚本内只用 ASCII 路径；要访问中文名文件就用通配符取（`Get-ChildItem 'D:\.temp\build_out\*.exe'`）
16. **RenderTargetBitmap 截不到 Ursa 弹窗的稳定帧**：覆盖式对话框（Ursa OverlayDialog）的入场动画在离屏渲染里会停在中间帧（面板空、按钮露在框外）；要看对话框真实长相，用真机屏幕抓拍（`GetWindowRect` + `PIL.ImageGrab`，抓前先激活窗口）——2026-10-10 核 3-3 确认框时验证
17. **Ursa 的 `NavMenu.CanToggle` 在 Header 里的按钮上不生效**：它把切换挂在 `PointerPressed` 上（`input.AddHandler(PointerPressedEvent, OnElementToggle)`），但放在 `NavMenu.Header` `ContentPresenter` 里的按钮实测收不到（真实鼠标点击只触发 `Click`，NavMenu 的 `IsHorizontalCollapsed` 不动）。改用视图代码后置处理 `Click` 显式翻转（2026-10-10 卡片/导航那轮踩到）
18. **本地设置写盘不是串行的**：框架 `工具.写入Json文件_异步` 是「写同目录临时文件 + `File.Move` 原子替换」，两次保存重叠时后完成的那次可能把**旧值**盖回去（表现为"改了但下次启动还是旧状态"）。改动频繁的字段要把保存用 `SemaphoreSlim` 串行化（`工具箱根视图模型.保存收纳状态_异步` 是样板）
19. **Avalonia XAML 编译有增量缓存**：删掉代码后置里的某个事件处理器后，普通增量构建仍报 0 错误，只有 `dotnet build -t:Rebuild` 才会重新解析并报 `AVLN3000: Unable to find suitable setter or adder for property Click`。改 XAML/处理器后要跑一次 Rebuild 才能确信（2026-10-10 踩到两次假绿）
20. **离屏自渲染里 GIF 卡的缩略图可能空白**：动图卡的 `GifImage` 首帧在离屏渲染里可能还没解出来（同第 14 条同源），别当成加载失败；要看动图效果用真机屏幕抓拍

21. **Ursa 的 `Classes="enable_animation"` 会把导航整栏上下推**：它的 `NavMenuSizeAnimations` 用 `SizeAnimationHelper` 同时动画 NavMenu 的 **Width 和 Height**；动画期间 Height 被设成「内容高度」（约 346），而 NavMenu 本来被父级拉伸到窗口高度（约 750），于是整栏在父级里被重新摆放（实测 `Bounds.Y` 从 4.8 一路飘到 393.6）。加上两态期望高度本来就不同（收纳态 Ursa 给图标加 `0,8` 边距，条目 40 → 52，六条目差 72px），观感就是"内容上下窜"。改法：去掉该类，自己在 NavMenu 上挂 `DoubleTransition Property="Width"`（0.3s CubicEaseInOut），并在 `NavMenu.Styles` 里把 `Border#PART_Border` 高度钉成 40、去掉收纳态图标的 `0,8` 边距，做到两态条目等高（2026-10-10 踩到并修复）
22. **快速连拍屏幕会把界面拍成"残影"**：连续 `CopyFromScreen` 抓同一窗口时，抓到的可能是合成器里过期的帧（表现为条目高亮框宽出一大截、图标错位），而应用自渲染的同一时刻画面是正常的。判断界面问题优先用应用侧 `RenderTargetBitmap` 渲染图 + 几何数据（`Bounds`/`DesiredSize`）核对，屏幕抓拍只用于确认"动图/动画是否在动"

23. **切页卡顿的真凶是"页面视图重建 + 卡片重新物化"**：外壳内容区用 `ContentControl` 绑视图模型时，切页会销毁并重建页面视图；《壁纸墙》每次进入还会 `重建条目()`（新对象）→ 虚拟化网格重新物化约 50 张卡片控件（Debug 实测 71~78ms，挂调试器放大成几秒）。修法：① 外壳改成 Panel + 视图缓存（切页只切 `IsVisible`）；② `重建条目()` 先比对条件与加载器的《数据版本》，没变直接返回。另外 **`Children.Add` 之后不能立刻到视觉树里找页面组件**（模板还没应用，`GetVisualDescendants()` 找不到），首次显示通知要 `Dispatcher.Post(..., DispatcherPriority.Loaded)` 推迟（2026-10-10 修）
24. **页面组件别用 `Loaded` / `Unloaded` 当进入 / 离开**：视图被外壳缓存后它们只在第一次来一次。项目里用《接口_页面生命周期》（`当页面显示_异步` / `当页面隐藏`），由外壳在切页时对页面视图的视觉树找实现者逐个通知

25. **配色只用 Semi 的通用色键，别写死色号**：`SemiColorFill0/1/2`、`SemiColorText0..3`、`SemiColorBackground0..4`、`SemiColorBorder`、`SemiColorPrimary` 等在明/暗主题各有一套定义（明：`SemiColorFill1` = `SemiGrey8`@9%；暗：白@16%），换主题会动态跟随；写死 `#1AFFFFFF` 这类颜色在明色主题下会"没有效果"（白叠白）。另外：**自建 `SolidColorBrush` 里的 `{DynamicResource 调色板色}` 解析不到主题变体**（固定成默认变体 = 明色的值），要换色直接引用语义色键（`{DynamicResource SemiColorText3}`）而不是拼一个画刷（2026-10-10 踩到）
26. **《图文按钮》选中底色的两个做法**：控件默认是"选中颜色 + 强制 12% 透明度"，因此 blue/深灰这类差异只能到 12% 强度；想自己定强度就 `选中颜色="{x:Null}"`（控件不画底），再用组件样式 `扩展|图文按钮:checked` 上色（伪类由控件 `:checked` 提供，2026-10-10 用这个做法把卡片勾选底换成中性灰）

27. **别用 `cmd start` 去启动一个可能不存在的 exe**：验证脚本里 `cmd //c start "" D:\.temp\构建输出\壁纸引擎工具箱.exe`，如果当时还没构建好（或刚 `rm -rf` 过输出目录），系统会弹「Windows cannot find …」**模态框**，它不会自动消失、会一直挂在用户桌面上（2026-10-11 用户反馈"你工作时总弹这个"）。规矩：`start` 之前先 `[ -f 路径 ] || { echo "[guard] …"; exit 1; }`；`D:\.temp\*.sh` 已统一补上守卫

28. **《选项下拉框》的《选中值》是按值匹配，不是按实例**：它拿《选中值》去和每项的《值对象》比；绑成「可选项实例」（旧自研控件的用法）会匹配不上 → 下拉显示为空（值其实是有的）。绑定时给**值本身**（枚举 / 可空布尔 / 数值），选项表用《可选项<T>》承载标题即可（2026-10-11 设置页迁移踩到）

29. **Ursa 的 `OverlayDialogHost` 同名只认先注册的那一个——同一页里多个页面/组件共用 HostId 会串台**：宿主在**挂上视觉树时**按 `HostId` 注册进一张静态表（`OverlayDialogManager`），注册用 `TryAdd`，后注册的同名宿主被直接丢掉；`GetHost(id)` 只按 id 找（不给 hash 时忽略窗口）。所以只要两个宿主同时挂在树里且 id 相同，弹框**全都会跑到最先建好的那个宿主里**。后果：订阅页能弹进度框、别的页看不到自己的（2026-10-11 用户反馈）。本项目的外壳缓存页面视图、切页只切 `IsVisible`（不卸载），四张墙于是同时挂在树里 → 必须**每个页面一个 HostId**（`壁纸墙内容层级_<仓库名>`，由视图模型提供、代码里写到宿主上）。同理：组件级遮罩永远别用固定标识。附带两条：① 宿主标识要在**挂树之前**写好（注册只在挂树那一刻发生，之后改属性不会重新注册）；② 没有宿主的 `ShowCustom` 找不到宿主时在 Debug 下会 `Debug.Assert` 断言，Release 静默失败（弹不出来又不报错）

30. **bash 的变量名不能是中文**：`设置文件="$LOCALAPPDATA/…"` 这种写法会被当成「要执行的命令」，报 `No such file or directory` 而赋值静默失效（后面用 `$设置文件` 全是空值，备份逻辑直接跳过且不报错）。中文可以出现在路径、字符串、注释里，**变量名一律用 ASCII**（2026-10-11 写验证脚本时踩到，备份没做成，差点漏检设置文件）

31. **提权执行（UAC）的三个坑**：① `ProcessStartInfo.Verb = "runas"` **只在 `UseShellExecute = true` 时生效**，否则被静默忽略——看着像成功其实没提权；② 用户在授权窗口点「否」不是抛异常而是 `Win32Exception`，`NativeErrorCode = 1223`（ERROR_CANCELLED），要单独认出来提示「已取消、没改动」，别报「失败」；③ `Process.Start` 可能返回 `null`，要判空。提权路径没法自动化验证（授权窗口必须真人点），所以命令通道留了个 `提权: false` 的口子：拿真实命令**非提权**跑一次，能验证「进程起得来、退出码读得到、失败判得出」且**不动系统**（2026-10-11 长路径一键开启）

32. **「延后统计」这类后台补算的三个坑**（2026-10-11 目录大小移出加载主流程时全踩了一遍）：① 等待标志要在**加载一开始**就置假——只在「清空」里置真会在「清空 → 重新加载」之间留一个假的真值，等待方立刻放行、拿到一堆 0；② 最后一条算完要**先置真再触发完成事件**，否则订阅者看到的是「进度满了但还没完成」，永远等不到；③ 列表重建用「条件没变就跳过」做优化时，必须把**补算状态**算进条件（按大小排序时 `若统计完成` 变了就得重排），不然重排被跳过、顺序停在一堆 0 上。另外：等待路径要同时等「加载结束」和「补算结束」，取消 / 失败 / 无数据这三条路也要置真，别把等待方挂死

33. **比对控件颜色必须在「可用态」下比**：Semi 按钮的 `:disabled` 样式直接改 **ContentPresenter** 的前景色（灰），会把 Button 上的本地值/类样式盖掉——按钮禁用时比色只会得到「都没变色」的假结论（2026-10-11 给删除按钮加 `Classes="Warning"` 时踩到：先造出可用态，才量到橙 `#ae43`）。另：`Classes="Warning"`（Semi 的 `^.Warning…` 选择器）在本项目主题链里**是生效的**，但不写类、直接给 `Foreground="{DynamicResource SemiColorWarning}"` 更直白，也不用赌上游类名；同理 `Classes="accent"` 在本项目里没有任何主题定义它（别照抄），要强调色就直接引语义色键

34. **Ursa 的 `VirtualizingUniformGrid` 列数一变就全量回收**：`OnColumnsChanged()` 里 `RecycleAllElements` + `InvalidateMeasure`，已物化的卡片（约 50 张）全部丢回池子再重物化 —— 实测一次 ~150~300ms 的 UI 线程停顿。**所以绝不能在连续尺寸变化（动画 / 拖窗口）里改 `Columns`**：先记最新宽度、停稳（250ms 静默）再算一次；但**首次布局要立刻算**（否则先按默认 4 列排一遍再跳，看得见闪）。2026-10-11 修「导航收纳卡顿」就是这个坑：一次收纳跳 2 次列数 = 动画被打断两次

35. **《DispatcherTimer》别用来做「等界面停稳」这类定时**：它跑在界面线程的队列里，页面一忙（GIF 解码、卡片重物化、缩略图）就被整体压后——实测 `Background`（默认）会被饿到「好几秒」、`Normal` / `Render` 也还晚 ~270ms（同一时刻线程池计时器误差只有几毫秒）。需要「到点就落地」的场合：**线程池计时器（`System.Threading.Timer` / `Task.Delay`）计时 → `Dispatcher.UIThread.Post(动作, DispatcherPriority.Send)` 投回界面线程**（Send 直接进即时队列，不排在渲染/布局后面）。2026-10-11 修「收纳动画后列数几秒才刷新」就是换掉了 DispatcherTimer。另外：**「把贵的活摊成小批」不一定更好**——把「重排后补挂动图源」改成每 60ms 挂 4 张，结果一次大停顿变成 10+ 次 50~100ms 的小停顿，长尾反而更长（已回退）；**真正有效的是少干活**：落地前把虚拟化网格的 `CacheLength` 压到 0（少物化视口外那半屏），实测落地冻结 −35%

36. **《接口_页面生命周期》要由「页面视图」实现，再转发给视图模型**：外壳 `切换页面()` 只在页面视图的**视觉树**里找实现者（`GetVisualDescendants().OfType<接口_页面生命周期>()` 加上视图自身），**完全不看 `DataContext`**。接口只实现在视图模型上时，`当页面显示_异步()` 永远没人调用 —— 表现是「页面能打开、布局正常、日志干净，就是进去不加载 / 不扫描 / 不比对」。样板是 `差异变更视图` 与 `目录清理视图`：视图实现接口，方法里 `模型 is { } m ? m.当页面显示_异步() : Task.CompletedTask`（2026-10-12 目录清理页踩到：排查半天才发现页面根本没扫描）

37. **扫描结果里的「状态字段」是快照，筛选时要按当前状态重算**：目录清理的《无用目录候选.若在白名单》是扫描那一刻算出来的，页面 `应用筛选` 直接用它就会出现「刚点完保留，那一项还稳稳留在列里」。做法：重算一遍再筛 —— `候选 with { 若在白名单 = 清理白名单.若已保留(项.仓库, 项.名称) }`（record 的 `with` 就是干这个）。同批踩到的另一个坑：`appworkshop_<id>.acf` 的位置随 Steam 版本而变，别写死「订阅目录的同级」，要**从订阅目录向上逐级找**（本机真身在 `...\steamapps\workshop\`，订阅目录在 `...\workshop\content\431960`，按同级找的路径永远读不到，日志里只有一行「没找到清单」）

38. **框架增量升级时资源 URI 要按项目布局改写**：上游的 avares://0A客户端框架/<子路径> 在本项目里是 avares://壁纸引擎工具箱/0A客户端框架/<子路径> —— 框架源码放在项目根的 0A客户端框架/ 下，资源路径是**外层项目名 + 框架目录名**两层，只把 avares://0A客户端框架/ 换成 avares://壁纸引擎工具箱/ 会漏掉后半段。2026-10-12 并入《图文按钮》扩展时踩到：新测试里写成 avares://壁纸引擎工具箱/核心/资源字典/核心资源字典.axaml 直接报「No precompiled XAML found」，改成 avares://壁纸引擎工具箱/0A客户端框架/核心/资源字典/核心资源字典.axaml 才对（对照《应用.axaml》里的相对写法 Source="/0A客户端框架/核心/资源字典/核心资源字典.axaml" 最稳）

39. **《图文按钮》的《勾选指示器》只在「勾选态」可见（框架语义 = 角标，不是常显勾选位）**：0.1.0.3 的控件里 `可见 = 显示勾选角标 && 取勾选态()`（分离模式下 = 是否勾选），框架自己的测试也断言「未勾选时外指示器 IsVisible = False」。所以想给行做一个**永远看得见、可由用户点选**的勾选位（差异页那种），要把 CheckBox 放在**行体外面**、由使用方自己管状态（`勾选触发="无"`）；指示器位置 / 内容那套留给「勾上才显形的角标」场景（壁纸墙卡片就是它）。2026-10-12 切差异行时踩到

40. **先弹遮罩、再干重活：开启加载之后要 await 一帧再开始**：浮层「挂进视觉树」≠「画到屏幕上」—— 绘制要等下一次布局 / 渲染，而紧接着若在**界面线程**上干重活（枚举目录、灌数据、重建几百张卡片），那一帧会被一直往后压：用户看到的是「先卡一下、进度条才冒出来、冒出来就完了」，观感等于假死（2026-10-12 用户反馈「重新读取卡在进度条之前」）。做法：开启加载框后 await 界面绘制.等一帧_异步()（往 DispatcherPriority.Background 投空任务 —— 它排在「渲染」那一档任务之后；每轮带 250ms 超时兜底），收遮罩放到**重建列表之后**。配套：凡是「开遮罩前就在界面线程上跑的重活」都要先搬走 —— 例如加载器的目录枚举（本地备份 532 次文件系统调用）从调用方线程搬进 Task.Run。实测（枚举里注入 1ms/目录 模拟 IDE 慢速 IO）：修复前遮罩 **8187ms** 才完成布局、界面线程冻 **8172ms**；修复后 **31ms** 完成布局、最大停顿 **31ms**、无 >50ms 停顿

41. **界面线程只做界面的事（用户 2026-10-12 定的规矩）**：判据是「一次可感停顿 ≈ >50ms」，而且**慢设备会放大几倍**，所以「本机测着不卡」不算过关。规矩：① 跟「往屏幕上摆东西」无关的活一律 Task.Run；② **循环里做 IO**（按目录数 / 文件数 / 条目数）= 一律后台，**单次 stat** 可以留界面线程；③ CPU 也算花时间（JSON / 正则 / 递归统计 / 几百个对象构造）；④ 界面线程只做集合写入、属性通知、控件物化与布局、对话框调用；⑤ 大列表重建 = 后台建行对象 + 界面线程**一次集合替换**（别逐条 Add）；⑥ 干重活前先 await 界面绘制.等一帧_异步() 把遮罩画出来。**验证手法（停顿巡检）**：每 20ms 往 DispatcherPriority.Render 投一个空任务、量「投递→执行」的延迟，取一段流程里的最大值。2026-10-12 巡检：订阅页（398 条）125~141ms（= 虚拟化面板物化 ~48 张卡片，只能界面线程做）、本地备份 62~78ms、差异变更 31ms、目录清理 0~32ms、设置页 62~78ms、自动识别 0ms（定位链已搬后台）。另：全项目没有 .Result / .Wait() / GetAwaiter().GetResult() / Thread.Sleep 这类同步等待；逐处清单见《开发文档/功能/界面线程纪律》

42. **Semi 的标签（TagLabel）怎么用**：不是独立控件 —— 给 `Label` 挂标签主题即可：`<Label Theme="{DynamicResource TagLabel}" Classes="Solid Blue">文本</Label>`。三个变体：**默认 = Light**（浅底 + 彩色字）、`Ghost`（描边 + 透明底）、`Solid`（纯色填充，用户 2026-10-12 选的就是这个）；颜色类可叠：Red / Pink / Purple / Violet / Indigo / Blue / LightBlue / Cyan / Teal / Green / LightGreen / Lime / Yellow / Amber / Orange / Grey / White（另有 `Colorful` 系列渐变、`Large` / `Circle` 修饰、`Colorful Gradient Solid` 等组合）。**主题键在 `{DynamicResource}` / `{StaticResource}` 下都取得到**（Semi 12.1.0.1 实测：壁纸信息面板与差异页信息列都在用）；顺手记一条使用惯例：**数据型标签不写标题字**（写「壁纸类型：Web」不如直接一个 Web 标签）。另：`type` 字段真实数据大小写混着（web / Web / WEB / sCeNe），展示统一走 `壁纸.类型显示文本`（首字母大写）

43. **自己打开的文件流要把共享方式给足（ReadWrite + Delete）**：`File.OpenRead` 只共享「读」——别的进程（以及**我们自己**）就写不进去、改不了名、删不掉。对**长期持有**的流（动图解码器一直拿着卡片的 preview.gif 播）后果很直接：重新解包同一张 → `File.Copy` 覆盖 preview.gif 抛 IOException **0x80070020**；删除这张壁纸 → Shell 拒绝回收 **0x80270028**（2026-10-12 用户实测，两个症状同一个病根）。规矩：凡是打开**别人的**文件（缩略图 / 动图 / 复制 / 临时读），一律 `new FileStream(路径, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)`；短时读写也照此办（代价就是别人能在你读的时候改它，本来就该由业务自己容错）。A/B 实测：`FileShare.Read` 持有中覆盖 → 0x80070020 ✗；`ReadWrite+Delete` 持有中覆盖 / 改名 → 都放行 ✓
