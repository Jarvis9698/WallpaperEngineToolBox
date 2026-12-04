using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.VisualTree;
using NLog;
using Ursa.Controls;

namespace _壁纸引擎工具箱.核心.界面;

/// <summary>
/// 弹层宿主定位：按宿主标识找到承载弹层的《Ursa.Controls.OverlayDialogHost》
/// <para>用途：把《枚举_阻断范围.范围外》的放行范围设为弹层宿主 —— 遮罩、外壳关闭按钮与弹层内容都在放行区内，
/// 主窗口内容仍被阻断，点遮罩取消（CanLightDismiss）与弹层内交互照常可用</para>
/// <para>查找顺序：先查缓存（宿主要求仍挂在视觉树上），再在候选顶层窗口的视觉树里按宿主标识逐个比对</para>
/// <para>取不到宿主时返回 null 并记警告：调用方按范围外推入时等价于全部阻断，弹层不会因此失去保护</para>
/// </summary>
public static class 弹层宿主定位
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    private static readonly Dictionary<string, OverlayDialogHost> _缓存 = new(StringComparer.Ordinal);

    /// <summary>
    /// 取指定标识的弹层宿主
    /// </summary>
    /// <param name="宿主标识">弹层宿主标识（与 OverlayDialog 弹出时传入的 hostId 一致）</param>
    /// <param name="锚点">查找锚点，通常传弹层所在窗口；为空时遍历应用的全部窗口</param>
    /// <returns>弹层宿主；未找到时返回 null</returns>
    /// <exception cref="ArgumentException">宿主标识为空或空白</exception>
    public static OverlayDialogHost? 取(string 宿主标识, Visual? 锚点 = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(宿主标识);

        if (_缓存.TryGetValue(宿主标识, out OverlayDialogHost? 缓存) && 若已挂载(缓存))
            return 缓存;

        _缓存.Remove(宿主标识);

        foreach (TopLevel 顶层 in 取候选顶层(锚点))
        {
            foreach (Visual 视觉 in 顶层.GetVisualDescendants())
            {
                if (视觉 is not OverlayDialogHost 宿主)
                    continue;

                if (!string.Equals(宿主.HostId, 宿主标识, StringComparison.Ordinal))
                    continue;

                _缓存[宿主标识] = 宿主;
                return 宿主;
            }
        }

        日志.警告($"弹层宿主<{宿主标识}>未找到，本次阻断退化为全部输入。");

        return null;
    }

    /// <summary>
    /// 清空宿主缓存（窗口关闭或卸载时调用，避免持有已销毁的控件）
    /// </summary>
    public static void 清空()
    {
        _缓存.Clear();
    }

    private static bool 若已挂载(OverlayDialogHost 宿主)
    {
        return TopLevel.GetTopLevel(宿主) != null;
    }

    private static IReadOnlyList<TopLevel> 取候选顶层(Visual? 锚点)
    {
        var 结果 = new List<TopLevel>();

        if (锚点 != null)
            加入候选(结果, TopLevel.GetTopLevel(锚点));

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime 桌面)
        {
            foreach (Window 窗口 in 桌面.Windows)
                加入候选(结果, 窗口);
        }

        return 结果;
    }

    private static void 加入候选(List<TopLevel> 结果, TopLevel? 顶层)
    {
        if (顶层 == null || 结果.Contains(顶层))
            return;

        结果.Add(顶层);
    }
}
