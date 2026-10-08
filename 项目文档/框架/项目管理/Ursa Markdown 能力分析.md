# Ursa/Semi Markdown 能力分析

> 用途：评估 Ursa / Semi 的 Markdown 能力（重点是 `MarkdownLine` 控件的成色），并盘点「应用内渲染完整 Markdown」的可选路线，作为《开发计划》§2.5「自研 Markdown 渲染组件」的决策依据。
> 读者：将来接手 §2.5 的开发者 —— **本机不需要检出 Ursa 源码**，要点已摘录在本文。
> 结论先行：`MarkdownLine` 是**正式发布的「单行内联子集」组件**（不是半成品，也不是完整渲染器）；Ursa / Semi 官方**没有**完整 Markdown 能力、也没有任何计划；「组合 Ursa + Semi」拼不出来（两家只有皮肤、没有引擎）；完整渲染现实上只有三条路线（官方 Pro 商业 / 社区包 / 自研），故**暂不自研**，登记 §2.5 待触发。

## 一、调研方式与版本

| 资料 | 位置 / 说明 |
| --- | --- |
| Ursa 包（本项目引用版） | NuGet 缓存 `%USERPROFILE%\.nuget\packages\irihi.ursa\2.2.0\`；另对照 `2.0.0` |
| Ursa 源码 | 上游 <https://github.com/irihitech/Ursa.Avalonia>，提交 `00fef728…`（v2.2.0 对应提交，取自 nuspec） |
| 关键源码 | `src/Ursa/Controls/MarkdownLine/MarkdownLine.cs`（200 行）；主题 `src/Ursa.Themes.Semi/Controls/MarkdownLine.axaml` 与 `Themes/{Shared,Light,Dark}/MarkdownLine.axaml`；演示 `demo/Ursa.Demo/Pages/MarkdownLineDemo/` |
| 线上检索 | 仓库全量 issue / PR / 提交检索、releases、NuGet 元数据、Avalonia 官方文档（2026-10-06） |
| 调研留档 | 拉取的源码与 API JSON 暂存 `E:\DSH\temp\ursa_src\`（非仓库内容，可删） |

## 二、MarkdownLine 控件评估

### 2.1 它是什么

`Ursa.Controls.MarkdownLine : SelectableTextBlock` —— 把 `Markdown` 属性解析成 `Run` 内联元素的文本控件：**天生可选、可复制、默认自动换行**（`TextWrapping` 默认值被覆写为 `Wrap`）。公开 API 仅 3 个样式化属性，任一变化即重新解析：

| 属性 | 说明 |
| --- | --- |
| `Markdown` | 源文本 |
| `CodeBackground` | 行内代码底色（默认 null，主题接 Semi 资源） |
| `CodeFontFamily` | 行内代码字体（默认 `Consolas, Menlo, monospace`） |

### 2.2 支持与不支持（逐条对源码）

| 类别 | 明细 |
| --- | --- |
| ✅ 支持 | 粗体 `**x**` / `__x__`；斜体 `*x*` / `_x_`；删除线 `~~x~~`；行内代码 `` `x` ``（等宽 + 可选底色，代码内不再解析）；以上可嵌套组合 |
| ❌ 不支持 | 链接、图片、标题、列表、引用、代码块（```）、表格、分隔线、转义（`\*`）、CommonMark 边界规则 |

### 2.3 实现与品质判定

**完成品，但刻意窄**。正面证据：XML 注释明确写着 "a limited subset of Markdown"；带 `Design.PreviewWith` 设计期预览；明 / 暗 / 共享三套主题资源 + ControlTheme（选中色、Ibeam 光标、代码底色 / 字体接 Semi 资源）；演示页含基础 / 混合 / 长文本换行 / 自定义底色 / 实时编辑五组示例。

**实现是朴素开关式**：逐字符扫描，用四个布尔状态（bold / italic / strike / code）逐标记翻转 —— 没有「左右侧边界」判定、没有转义。由此的已知误伤：`5 * 3 * 2` 会当斜体开关、`snake_case` 的下划线会把后半句切成斜体、落单的 `*` 斜体到行尾、`~~~` 前两个被吃掉。**受控文案没问题，用户输入会翻车。**

小瑕疵（不影响使用）：明 / 暗文件预置的 `MarkdownLineCodeBackground` 资源没有被控件主题消费（主题实际引用 Semi 侧的 `TextBlockCodeBackground`），像是一次重构留下的线头。

### 2.4 版本与维护

- 2.0.0（2026-04-30）**完全没有** markdown 痕迹（DLL 逐符号检查为 0）；
- **2.2.0（2026-07-31）新增**：PR #1033（2026-07-22 合并，作者 rabbitism），描述仅一句 "to display simple markdown line."；
- 截至调研：主线对控件本体**一字未改**（与 2.2.0 逐字节相同）；发布后无人报 issue、无人提需求。

## 三、官方态度：有没有「完整 Markdown」的说法

**没有。** 全渠道检索结果：

- Ursa / Semi 的 README 均未提及 markdown；Ursa 仓库没有 docs 目录（文档 = 演示程序 + XML 注释）；
- 仓库全部历史里与 markdown 相关的提交仅 2 个：#1033 本体 + 一次演示目录重组（2026-09-04）；
- issue 全检索：唯一相关讨论就是 #1033 自己；另有一条轻痕迹 —— #610（穿梭框请求）评论里维护者 2025-03 提过一句「markdown 的 Image 应该还没写完吧」，但此后没有任何相关落地，无从考证也无后续；
- #610 同时展示了团队对「范围外」需求的标准答复：**「你可以自己实现……欢迎实现成无样式控件提交」** —— DIY 或提 PR，官方不代劳。

结论：哪怕去提需求，大概率也是「自己实现或提 PR」。**不能等官方，也不存在官方推荐。**

## 四、完整 Markdown 的三条现实路线

先拆职责 —— 完整渲染 = ①解析引擎 + ②块级排版 + ③样式皮肤 + ④附件（代码高亮 / 图片 / 链接）。Ursa / Semi 的覆盖情况：

| 要素 | Ursa / Semi |
| --- | --- |
| ① 解析引擎 | ❌ 完全没有 |
| ② 块级排版 | ❌ 没有 |
| ③ 样式皮肤 | ✅ Semi 资源 + Ursa 容器 —— 唯一能贡献的一格 |
| ④ 附件 | ❌ 没有 |

⇒ **「组合 Ursa + Semi 实现完整 md」不成立**：两家只有「皮肤」没有「引擎」；它们只能作为任意方案的样式层参与，`MarkdownLine` 也补不上（连链接都没有）。

| 路线 | 事实 | 适配 Avalonia 12 | 代价 |
| --- | --- | --- | --- |
| **Avalonia 官方** `Avalonia.Controls.Markdown` | AvaloniaUI OÜ 官方出品（NuGet verified）；12.3.0；官方文档原话 "available as part of Avalonia Pro or higher" —— **商业授权，license key 写进 csproj**；基于 FlowDocument / RichTextEditor 模型（文档节点样式、选择、流式更新），配套 `Avalonia.Controls.Markdown.TextMate` 代码高亮 | ✅ 原生 | 付费授权 |
| **社区** `Markdown.Avalonia`（whistyun） | 生态里最流行（Tight 变体 125 万下载 / 主包 71 万）；**包版本停在 11.0.3（Avalonia 11 时代）**，52 个未关 issue，仓库未弃但无新发布；Avalonia 12 需社区 fork（ClassIsland 12.0.0、OneWare 等，用户面小一个量级） | ⚠️ 需 fork，自行验证 | 免费、维护风险自担 |
| **自研** | `Markdig` 管解析（MIT、纯解析无 UI）；块级渲染自写（标题 / 段落 / 列表 / 引用 / 代码块 / 链接，按需再加表格）；皮肤沿用 Semi / Ursa；做成可选扩展 | ✅ 完全可控、风格一致 | 工作量中等偏大 |

## 五、结论与登记

**暂不自研** —— 当前没有应用内渲染完整 Markdown 的场景，行内强调用 `MarkdownLine` 已够；对应《开发计划》§2.5（可选、低优先级）：

- **重启条件**：出现应用内文档渲染需求（帮助页 / 更新日志 / 演示首页 README 预览等）且愿意投入；
- **若启动**：优先自研路线（Markdig + 受控子集 + 可选扩展、不进核心）；备选评估社区 fork。

**现状使用提醒**：`MarkdownLine` 适合受控文案（通知、说明里的强调 / 代码小片段）；因解析无边界规则、无转义，不要喂用户输入，文案里避免数学乘号与下划线标识符。本项目引用 Ursa 2.2.0，控件与主题开箱即用。

## 六、实施避坑（若将来启动 §2.5）

1. **先复核上游**：本文调研于 2026-10-06，届时先看 Ursa / Semi 是否有新动作（特别是「完整渲染」是否终于上车）再看本仓需要；
2. **选包先验证兼容**：社区包 / fork 必须先在本仓的 Avalonia 12.1.3 下实测（渲染、主题融合、选择复制），并确认其版本节奏与许可；
3. **解析与渲染分层**：Markdig 只产 AST，渲染层与主题解耦；块级渲染可复用《可选文本块》《对话框文本块》的选择 / 滚动经验；
4. **保持扩展定位**：不进核心、可整目录删除（模式同「演示」）。
