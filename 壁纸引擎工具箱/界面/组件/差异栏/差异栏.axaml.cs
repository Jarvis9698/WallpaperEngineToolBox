using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using NLog;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.扩展.界面;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 差异栏：差异页的一栏（标题 + 全选 + 合计 / 已选 + 列表）
/// <para>行为：行进入视口才请求缩略图；双击打开该壁纸目录（不存在时给可操作提示）</para>
/// </summary>
public partial class 差异栏 : UserControl
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>缩略图目标宽（行内小图）</summary>
    private const int 缩略图宽 = 96;

    /// <summary>构造：加载 XAML</summary>
    public 差异栏()
    {
        InitializeComponent();
    }

    /// <summary>已挂上隧道事件处理器的行（虚拟化会反复挂载同一元素，避免重复挂）</summary>
    private readonly HashSet<Control> _已挂事件 = new();

    /// <summary>
    /// 行进入视口：请求该行的缩略图（虚拟化反复挂载也不会重复解码，加载器里有缓存），并挂上隧道的指针按下处理器
    /// <para>为什么用隧道：《ListBoxItem》内部会把左键的按下标记为已处理，冒泡处理器收不到（照《壁纸墙》的做法）</para>
    /// </summary>
    private void 当行进入视口(object? 发送者, VisualTreeAttachmentEventArgs 事件参数)
    {
        if (发送者 is not Control 控件 || 控件.DataContext is not 差异栏条目 条目)
            return;

        if (_已挂事件.Add(控件))
            控件.AddHandler(
                InputElement.PointerPressedEvent,
                (Action<object?, PointerPressedEventArgs>)当行按下_隧道,
                RoutingStrategies.Tunnel,
                handledEventsToo: true);

        if (条目.缩略图 is null)
            _ = 取缩略图_异步(条目);
    }

    /// <summary>行离开视口：把登记簿里的元素清掉（虚拟化回收后元素会复用，重新挂载时再登记）</summary>
    private void 当行离开视口(object? 发送者, VisualTreeAttachmentEventArgs 事件参数)
    {
        if (发送者 is Control 控件)
            _已挂事件.Remove(控件);
    }

    /// <summary>
    /// 行按下（隧道）：**右键 = 勾选 / 取消勾选**；左键一律不管（单击留给 ListBox 选择 = 看详情，双击 = 打开目录）
    /// <para>与仓库页卡片的操作逻辑对齐：左键只看、右键才勾</para>
    /// </summary>
    private void 当行按下_隧道(object? 发送者, PointerPressedEventArgs 事件参数)
    {
        if (发送者 is not Control 控件 || 控件.DataContext is not 差异栏条目 条目)
            return;

        if (!事件参数.GetCurrentPoint(控件).Properties.IsRightButtonPressed)
            return;

        条目.是否勾选 = !条目.是否勾选;
        事件参数.Handled = true;
    }

    private static async Task 取缩略图_异步(差异栏条目 条目)
    {
        try
        {
            var 图 = await 缩略图加载器.实例.取缩略图_异步(条目.差异.壁纸, 缩略图宽);
            if (图 is not null)
                条目.缩略图 = 图;
        }
        catch (Exception 异常)
        {
            日志.调试($"差异行取缩略图失败（已忽略）。壁纸<{条目.标识}>，异常信息如下:\n{异常.Message}");
        }
    }

    /// <summary>双击行：打开该壁纸目录（目录不存在时提示）</summary>
    private void 当行双击(object? 发送者, TappedEventArgs 事件参数)
    {
        if (发送者 is not Control 控件 || 控件.DataContext is not 差异栏条目 条目)
            return;

        string 目录 = 条目.差异.壁纸.目录路径;

        try
        {
            if (!Directory.Exists(目录))
            {
                窗口通知.警告_高亮(
                    本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_目录不存在标题),
                    本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_目录不存在内容, 目录));
                return;
            }

            Process.Start(new ProcessStartInfo { FileName = 目录, UseShellExecute = true });
        }
        catch (Exception 异常)
        {
            日志.警告($"打开差异行目录失败（已忽略）。目录<{目录}>，异常信息如下:\n{异常.Message}");
        }
    }
}
