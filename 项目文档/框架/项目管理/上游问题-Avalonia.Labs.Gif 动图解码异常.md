# 上游问题：Avalonia.Labs.Gif 动图解码异常

## 摘要

`GifImage`（`Avalonia.Labs.Gif` 12.0.2）在**控件每次挂载**时，合成层连续抛 `InvalidGifStreamException: Not a GIF stream`（频率≈GIF 帧率、约 1 秒后停止），（动图本身**能正常播放**，异常只是随之而来的噪声）。异常全程发生在库内部（`GifCompositionCustomVisualHandler.OnMessage` → `GifInstance` → `GifDecoder`）。

## 优先级：不是必须优化项

- **脱离 IDE 运行（bin 直启 / Release / 双击 exe）没有可感知问题**：异常照样被抛出，但**没有监听者**，只是被丢弃；界面与滚动性能正常（实测帧间隔峰值 47ms、无卡顿）；
- **只有 IDE（附加调试输出监听）会卡**：每条异常带完整堆栈写进调试输出，短时间内上千行 → 编辑器里启动/滚动直接卡爆；
- 结论：**性能上不必优化**；本项按「上游修复后顺手摘掉临时缓解」处理，不进可动工作项。

## 环境

| 项 | 值 |
| --- | --- |
| Avalonia | 12.1.3（net10.0 / Windows 11） |
| Avalonia.Labs.Gif | 12.0.2 |
| 素材 | 144×144、12 帧、每圈 0.96 秒的合法 GIF89a（`资源/示例图/动图示例.gif`，12.5KB；文件头、可回绕均已验证） |

## 复现与实测数据

演示页《图文按钮》页顶有一张动图示例卡（`动图="{Binding 共享动图}"`）：

| 场景 | 异常条数 |
| --- | --- |
| 进入该页首 1 秒 | 30 条（之后 7 秒静默） |
| 逐段滚动到带动图的卡片 | 每段 24~28 条 |
| 把该卡片的动图去掉（其余不变） | 0 |
| 独立窗口里单放 `GifImage`（三种源各试） | 0 |
| 多张卡共享一个源 / 每卡独立源 | 0 |

另（重要的验证经验）：用 `RenderTargetBitmap.Render` 或窗口截图比对**看不到动图变化**——合成层（composition custom visual）的帧不会被这类截图捕获，会被误判成「静止首帧」；改用**屏幕级**连拍（同区域三次，像素各不相同）即可确认动图在播。2026-10-07 实测：示例动图在屏幕上正常播放。

## 已排除（都不是原因）

1. 素材本身：GIF89a、144×144、12 帧、可回绕；
2. 流类型：`AssetLoader.Open` 返回的 `SlicedStream` 可 seek，回绕后重读正常；
3. 源实现：库的 `GifStreamSource.FromUriString` / `FromStream(内存副本)` 与本项目的《动图文件源》在独立窗口里均 0 异常；
4. 源共享：多卡共享一个源实例与每卡独立实例，均 0 异常；
5. 我们侧的虚拟化/模板：去掉动图后异常归零，说明触发点是**动图挂载**本身，而非列表虚拟化。

→ 只在「页面 / 控件模板里的挂载时机」触发，指向库侧合成处理器（`GifCompositionCustomVisualHandler`）的缺陷。

## 我们的临时处置（可随时摘除）

| 位置 | 处置 |
| --- | --- |
| `核心/通用/动图日志降噪.cs` + `程序.cs` | 包在 Avalonia 的 Trace 接收器外层，只静音这一类洪水、按 10 秒节流汇总一条；**其余 Avalonia 日志照常透传**（验证：包住计数接收器后，进页 3.5 秒与滚动 10 段的透传条数均为 0） |
| 演示壁纸墙 | 已恢复（每 37 张一张），靠《动图日志降噪》静音；墙面仍随滚动反复实现/回收、等于反复触发上游缺陷 |
| `扩展/界面/组件/图文按钮/动图文件源.cs` | 新增可安全共享的源（每次取流重新打开），供将来恢复动图时使用 |

## 上游 issue 稿（可直接粘贴）

**Repo**：https://github.com/AvaloniaUI/Avalonia.Labs （Issues）

**Title**：`GifImage: InvalidGifStreamException burst from GifCompositionCustomVisualHandler each time the control is attached (GIF never animates)`

**Body**：

```markdown
## Environment
- Avalonia 12.1.3, net10.0, Windows 11
- Avalonia.Labs.Gif 12.0.2
- Asset: a valid GIF89a, 144x144, 12 frames, 0.96 s per loop (12.5 KB)

## Symptom
`GifImage` renders the first frame but never animates. Every time the control is attached to the visual tree
(opening a page, being realized by a virtualizing panel), the composition handler throws a burst of exceptions:

    [Visual]Exception in GifCompositionCustomVisualHandler.OnMessage
    'Avalonia.Labs.Gif.Decoding.InvalidGifStreamException: Not a GIF stream.
       at Avalonia.Labs.Gif.Decoding.GifDecoder.ProcessHeaderData() ... line 455
       at Avalonia.Labs.Gif.Decoding.GifDecoder..ctor(Stream fileStream, CancellationToken currentCtsToken) ... line 71
       at Avalonia.Labs.Gif.GifInstance..ctor(Stream currentStream) ... line 45
       at Avalonia.Labs.Gif.GifCompositionCustomVisualHandler.OnMessage(Object message) ... line 35

Burst size matches the GIF frame rate (~12/s here) and stops after ~1 s; the image stays frozen afterwards.
With a debug listener attached (running from an IDE) the output is flooded with full stack traces, which makes the
app feel like it hangs; when launched from bin (no listener) nothing is visible and the app performs normally.

## Measurements
- First second after opening the page containing one animated GifImage: 30 exceptions, then silence for 7 s.
- Scrolling to regions with animated cards: 24-28 exceptions per step.
- Removing the GIF binding from that card: 0 exceptions.
- A standalone Window with a single GifImage (same asset): 0 exceptions, and the GIF animates correctly.
- 3 GifImages in one window, sharing a single GifStreamSource: 0 exceptions.
- 3 GifImages in one window, each with its own source: 0 exceptions.

## Already ruled out
- The asset is valid and seekable (AssetLoader.Open returns a seekable stream; rewinding and re-reading works).
- GifStreamSource.FromUriString, GifStreamSource.FromStream(new MemoryStream(...)) and a custom IGifSource that opens a
  fresh stream on every GetStream() behave identically (all 0 exceptions outside the page context).
- Sharing one source instance between several GifImages is not the trigger (0 exceptions in a standalone window).
- Not caused by virtualization/templates in the host app: removing the GIF visuals removes the exceptions.

## Expected
Either the GIF animates normally, or the handler fails gracefully (no per-frame exception storm).

## Notes
All frames of the stack trace are inside the library, and the failure depends on the attach timing in the host page
(reproducible in a page/control-template context, not in a plain Window), so it looks like the composition handler
reuses a stream that has already been consumed (or not rewound) when it (re)creates GifInstance.

Happy to provide a minimal repro project if useful.
```

## 提交状态

- [ ] 已提交到 AvaloniaUI/Avalonia.Labs —— 提交后把链接回填到本行
- [ ] 上游修复后：删掉《动图日志降噪》、演示墙保持「每 37 张一张」的动图，并复测「进页 3 秒异常应为 0」

## 相关文件

- 组件与用法：`项目文档/开发文档/组件/图文按钮.md`（「动图（GIF）」「批量场景」「已知问题」）
- 缓解实现：`0A客户端框架/核心/通用/动图日志降噪.cs`、`程序.cs`
- 动图源：`0A客户端框架/扩展/界面/组件/图文按钮/动图文件源.cs`
- 演示页：`0A客户端框架演示/页面/图文按钮视图.axaml`（页顶示例动图卡）
