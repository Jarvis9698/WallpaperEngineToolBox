using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using NLog;
using _壁纸引擎工具箱.核心;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 壁纸墙：工具条 + 卡片墙 + 详情面板（四个仓库管理页共用的一套组件）
/// <para>交互：**左键单击查看**（选中到详情面板，并撤销《图文按钮》选择模式的勾选切换）、**右键勾选**（Shift 范围勾选 / Ctrl 范围取消）、
/// **双击打开壁纸目录**；卡片进入视口才请求缩略图，进入页面时由《壁纸墙视图模型》预热首屏</para>
/// </summary>
public partial class 壁纸墙 : UserControl, 接口_页面生命周期
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>已挂上隧道事件处理器的卡片（虚拟化会反复挂载同一元素，避免重复挂）</summary>
    private readonly HashSet<Control> _已挂事件 = new();

    /// <summary>构造：加载 XAML</summary>
    public 壁纸墙()
    {
        InitializeComponent();
    }

    /// <summary>底部工具条上的《页面操作》插槽：各管理页把「删除 / 解包 / 添加到官方备份…」按钮注入这里（照旧版同一条工具条）</summary>
    public static readonly StyledProperty<object?> 底部操作Property =
        AvaloniaProperty.Register<壁纸墙, object?>(nameof(底部操作));

    private 壁纸墙视图模型? 模型 => DataContext as 壁纸墙视图模型;

    /// <summary>底部工具条的操作按钮内容（由管理页注入；内容自己的 DataContext 由页面指定）</summary>
    public object? 底部操作
    {
        get => GetValue(底部操作Property);
        set => SetValue(底部操作Property, value);
    }

    /// <summary>卡片格宽（与 XAML 里的 ItemWidth 保持一致）</summary>
    private const double 卡片宽 = 122;

    /// <summary>墙尺寸变化：按可用宽度算列数（列数必须是正数，Ursa 网格会校验）</summary>
    private void 当墙尺寸变化(object? 发送者, SizeChangedEventArgs 事件参数)
    {
        if (模型 is not { } 视图模型)
            return;

        double 可用宽 = 事件参数.NewSize.Width - 12;
        视图模型.列数 = Math.Max(1, (int)(可用宽 / 卡片宽));
    }

    /// <summary>页面被显示：确保加载并重建（幂等）</summary>
    public Task 当页面显示_异步() => 模型 is { } 视图模型 ? 视图模型.进入页面_异步() : Task.CompletedTask;

    /// <summary>页面被隐藏：停掉预热与预览图请求</summary>
    public void 当页面隐藏() => 模型?.离开页面();

    /// <summary>
    /// 卡片进入视口：请求缩略图、预热相邻若干张；并给卡片挂上**隧道**的指针按下处理器
    /// <para>为什么要挂在卡片根、且用隧道（Preview）：《图文按钮》内部会把左键的 PointerPressed 标记为已处理，
    /// 普通冒泡处理器收不到，双击也就无从识别（2026-10-10 用户反馈的问题）</para>
    /// </summary>
    private void 当卡片进入视口(object? 发送者, VisualTreeAttachmentEventArgs 事件参数)
    {
        if (发送者 is not Control 控件 || 控件.DataContext is not 壁纸墙条目 条目)
            return;

        if (_已挂事件.Add(控件))
            控件.AddHandler(
                InputElement.PointerPressedEvent,
                (Action<object?, PointerPressedEventArgs>)当卡片按下_隧道,
                RoutingStrategies.Tunnel,
                handledEventsToo: true);

        模型?.卡片进入视口(条目);
    }

    /// <summary>卡片离开视口：把登记簿里的卡片清掉（虚拟化回收后元素会复用，重新挂载时再登记）</summary>
    private void 当卡片离开视口(object? 发送者, VisualTreeAttachmentEventArgs 事件参数)
    {
        if (发送者 is Control 控件)
            _已挂事件.Remove(控件);
    }

    /// <summary>
    /// 卡片指针按下（隧道，先于《图文按钮》的内部处理）：
    /// 右键＝勾选（含 Shift / Ctrl 范围）；左键双击＝打开壁纸目录；左键单击交给 Click（查看）
    /// </summary>
    private void 当卡片按下_隧道(object? 发送者, PointerPressedEventArgs 事件参数)
    {
        if (模型 is not { } 视图模型)
            return;

        if (发送者 is not Control 控件 || 控件.DataContext is not 壁纸墙条目 条目)
            return;

        PointerPoint 位置 = 事件参数.GetCurrentPoint(控件);

        if (位置.Properties.IsRightButtonPressed)
        {
            视图模型.右键卡片(
                条目,
                含Shift: 事件参数.KeyModifiers.HasFlag(KeyModifiers.Shift),
                含Ctrl: 事件参数.KeyModifiers.HasFlag(KeyModifiers.Control));
            事件参数.Handled = true;
            return;
        }

        if (位置.Properties.IsLeftButtonPressed && 事件参数.ClickCount == 2)
        {
            视图模型.打开目录(条目);
            事件参数.Handled = true;   // 双击不再触发下面那次 Click（免得又切一次勾选）
            return;
        }


    }

    /// <summary>
    /// 左键单击卡片（框架《图文按钮》先按选择模式切换了勾选，这里把它**撤销**——左键只负责查看）
    /// </summary>
    private void 当卡片单击(object? 发送者, RoutedEventArgs 事件参数)
    {
        if ((发送者 as Control)?.DataContext is not 壁纸墙条目 条目 || 模型 is not { } 视图模型)
            return;

        // 撤销《图文按钮》选择模式的点击切换：用真实勾选把卡片的选择视觉同步回来（勾选只走右键）
        条目.同步选择视觉();
        视图模型.单击卡片(条目);          // 左键＝查看（详情面板）
    }
}