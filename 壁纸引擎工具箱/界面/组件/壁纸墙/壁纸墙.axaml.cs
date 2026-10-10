using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 壁纸墙：工具条 + 卡片墙 + 详情面板（四个仓库管理页共用的一套组件）
/// <para>交互照旧版：左键选择、右键勾选、Shift+右键范围勾选、Ctrl+右键范围取消、双击打开目录</para>
/// <para>卡片进入视口才请求缩略图；进入页面时由《壁纸墙视图模型》预热首屏</para>
/// </summary>
public partial class 壁纸墙 : UserControl
{
    /// <summary>构造：加载 XAML</summary>
    public 壁纸墙()
    {
        InitializeComponent();
    }

    private 壁纸墙视图模型? 模型 => DataContext as 壁纸墙视图模型;

    /// <inheritdoc />
    protected override void OnLoaded(RoutedEventArgs 事件参数)
    {
        base.OnLoaded(事件参数);

        if (模型 is { } 视图模型)
            _ = 视图模型.进入页面_异步();
    }

    /// <inheritdoc />
    protected override void OnUnloaded(RoutedEventArgs 事件参数)
    {
        base.OnUnloaded(事件参数);
        模型?.离开页面();
    }

    /// <summary>卡片格宽（与 XAML 里的 ItemWidth 保持一致）</summary>
    private const double 卡片宽 = 170;

    /// <summary>墙尺寸变化：按可用宽度算列数（列数必须是正数，Ursa 网格会校验）</summary>
    private void 当墙尺寸变化(object? 发送者, SizeChangedEventArgs 事件参数)
    {
        if (模型 is not { } 视图模型)
            return;

        double 可用宽 = 事件参数.NewSize.Width - 12;
        视图模型.列数 = Math.Max(1, (int)(可用宽 / 卡片宽));
    }

    /// <summary>
    /// 左键单击卡片：《图文按钮》的选择模式会先切换《是否选中》（= 勾选），这里再同步计数与范围锚点，并把它设为详情
    /// </summary>
    private void 当卡片单击(object? 发送者, RoutedEventArgs 事件参数)
    {
        if ((发送者 as Control)?.DataContext is not 壁纸墙条目 条目 || 模型 is not { } 视图模型)
            return;

        视图模型.卡片勾选已变化(条目);
        视图模型.单击卡片(条目);
    }

    /// <summary>卡片进入视口：请求它的缩略图（并顺带预热相邻若干张）</summary>
    private void 当卡片进入视口(object? 发送者, VisualTreeAttachmentEventArgs 事件参数)
    {
        if ((发送者 as Control)?.DataContext is 壁纸墙条目 条目)
            模型?.卡片进入视口(条目);
    }

    /// <summary>
    /// 卡片按下：右键＝勾选（含 Shift / Ctrl 范围）；左键＝选择，双击＝打开目录
    /// </summary>
    private void 当卡片按下(object? 发送者, PointerPressedEventArgs 事件参数)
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

        if (位置.Properties.IsLeftButtonPressed)
        {
            if (事件参数.ClickCount == 2)
                视图模型.打开目录(条目);
            else
                视图模型.单击卡片(条目);

            事件参数.Handled = true;
        }
    }
}