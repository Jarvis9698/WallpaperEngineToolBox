using System;
using Avalonia.Logging;
using NLog;
using Logger = NLog.Logger;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 动图日志降噪：静音《Avalonia.Labs.Gif》在合成层的已知异常洪水，其余日志原样透传
/// <para>现象：动图控件每次挂载，合成层会以接近 GIF 帧率的频率连续抛 InvalidGifStreamException（示例图约 12 次/秒、持续约 1 秒后停止）——上游缺陷，见《组件/图文按钮》「已知问题」</para>
/// <para>不静音的话，IDE 会把每条异常连同堆栈写进调试输出，在编辑器里启动直接卡爆；本类累计条数并按 10 秒节流汇总，避免刷屏</para>
/// <para>汇总用**调试**级（不是警告）：壁纸墙这类虚拟化列表会反复挂载卡片、每次挂载都触发一轮上游异常；若记警告，运行日志会长期带噪声、掩盖真正的告警（需要看条数时把日志级别开到调试）</para>
/// </summary>
internal sealed class 动图日志降噪 : ILogSink
{
    private const string 消息特征 = "GifCompositionCustomVisualHandler";
    private const long 汇总间隔毫秒 = 10000;

    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    private readonly ILogSink? _内层;

    private static int 已静音条数;
    private static long 上次汇总时刻;

    public 动图日志降噪(ILogSink? 内层)
    {
        _内层 = 内层;
    }

    /// <summary>是否放行该级别/区域的日志（透传给内层）</summary>
    public bool IsEnabled(LogEventLevel 级别, string 区域) => _内层 == null || _内层.IsEnabled(级别, 区域);

    public void Log(LogEventLevel 级别, string 区域, object? 来源, string 消息模板)
    {
        if (若已知洪水(区域, 消息模板))
            return;

        _内层?.Log(级别, 区域, 来源, 消息模板);
    }

    public void Log(LogEventLevel 级别, string 区域, object? 来源, string 消息模板, params object?[] 属性值)
    {
        if (若已知洪水(区域, 消息模板))
            return;

        _内层?.Log(级别, 区域, 来源, 消息模板, 属性值);
    }

    /// <summary>
    /// 判断是否属于已知的动图异常洪水（是则吞掉并累计，按间隔汇总一条警告）
    /// </summary>
    private bool 若已知洪水(string 区域, string 消息模板)
    {
        if (区域 != "Visual" || !消息模板.Contains(消息特征, StringComparison.Ordinal))
            return false;

        已静音条数++;

        long 现在 = Environment.TickCount64;

        if (上次汇总时刻 == 0 || 现在 - 上次汇总时刻 >= 汇总间隔毫秒)
        {
            上次汇总时刻 = 现在;
            日志.调试($"已静音 {已静音条数} 条动图解码异常（Avalonia.Labs.Gif 上游缺陷，详见《组件/图文按钮》「已知问题」）。");
        }

        return true;
    }
}
