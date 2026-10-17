using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Threading;
using NLog;
using Ursa.Controls;
using Notification = Ursa.Controls.Notification;
using NotificationCard = Ursa.Controls.NotificationCard;
using NotificationType = Avalonia.Controls.Notifications.NotificationType;
using WindowNotificationManager = Ursa.Controls.WindowNotificationManager;

namespace _壁纸引擎工具箱.核心.界面;

/// <summary>
/// 界面预热：窗口打开后在后台把「首次使用才见得到」的浮层整条链路先走一遍
/// <para>一次性开销来自两处：主题字典惰性加载（<c>ResourceInclude</c> 首次访问才解析）与控件树的首次 JIT / 模板应用 / 布局渲染。</para>
/// <para>实测「发出 → 布局完成」首用 / 再用：通知卡片 104 / 2ms、文本对话框 88 / 5ms、装饰层下拉弹层 97 / 6ms、进度条对话框 33 / 4ms、关闭询问弹层 24 / 5ms；</para>
/// <para>预热把这份代价挪到启动后台（各阶段 1% 不透明度或独立预热宿主，看不见也不挡操作），首用随之落到 11ms 以内。</para>
/// <para>只是提前、不是消除；失败一律吞掉并记警告，不影响功能。</para>
/// </summary>
internal static class 界面预热
{
    private const double 预热透明度 = 0.01;
    private const int 起始延时毫秒 = 500;
    private const int 阶段间隔毫秒 = 350;
    private const int 视图驻留毫秒 = 400;
    private const int 弹层驻留毫秒 = 200;
    private const int 对话框驻留毫秒 = 300;
    private const int 宿主驻留毫秒 = 700;
    private const string 预热宿主标识 = "界面预热宿主";

    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();
    private static readonly List<Func<Control>> _附加视图工厂集 = new();
    private static bool _若已执行;

    /// <summary>
    /// 登记需要预热的附加视图（扩展在模块初始化时挂上；核心不反向引用扩展，故由扩展自报）
    /// <para>工厂每次调用应返回一个可独立挂载的新实例，构造失败由调用方兜底</para>
    /// </summary>
    /// <param name="视图工厂">视图工厂</param>
    public static void 登记附加视图(Func<Control> 视图工厂)
    {
        if (视图工厂 is null)
            return;

        _附加视图工厂集.Add(视图工厂);
    }

    /// <summary>
    /// 执行预热（窗口打开后分阶段延时执行；每次运行只跑一次）
    /// </summary>
    /// <param name="窗口">主窗口（取装饰层用）</param>
    /// <param name="通知管理器">主窗口的通知管理器</param>
    public static void 执行(Window 窗口, WindowNotificationManager 通知管理器)
    {
        if (_若已执行)
            return;

        _若已执行 = true;

        int 延时 = 起始延时毫秒;
        排程(延时, () => 预热通知卡片(窗口, 通知管理器));
        排程(延时 += 阶段间隔毫秒, () => 预热附加视图(窗口));
        排程(延时 += 阶段间隔毫秒, () => 预热下拉弹层(窗口));
        排程(延时 += 阶段间隔毫秒, () => 预热对话框外壳(窗口));
    }

    private static void 排程(int 毫秒, Action 动作) =>
        DispatcherTimer.RunOnce(
            () => Dispatcher.UIThread.Post(动作, DispatcherPriority.Background),
            TimeSpan.FromMilliseconds(毫秒));

    private static AdornerLayer? 取装饰层(Window 窗口) => AdornerLayer.GetAdornerLayer(窗口);

    private static void 挂一帧(AdornerLayer 装饰层, Control 视图, int 驻留毫秒)
    {
        var 宿主 = new Border
        {
            Child = 视图,
            Opacity = 预热透明度,
            IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
        };

        装饰层.Children.Add(宿主);
        排程(驻留毫秒, () => 装饰层.Children.Remove(宿主));
    }

    private static void 预热通知卡片(Window 窗口, WindowNotificationManager 通知管理器)
    {
        try
        {
            var 卡片 = new NotificationCard
            {
                Content = new Notification("预热", "预热"),
                NotificationType = NotificationType.Information,
                ShowIcon = true,
                ShowClose = true,
            };
            卡片.Classes.Add("Light");
            挂一帧(取装饰层(窗口) ?? throw new InvalidOperationException("拿不到装饰层"), 卡片, 视图驻留毫秒);
        }
        catch (Exception 异常)
        {
            日志.警告($"界面预热（通知卡片）失败（已忽略，不影响通知功能）。异常信息如下:\n{异常}");
        }
    }

    private static void 预热附加视图(Window 窗口)
    {
        try
        {
            var 装饰层 = 取装饰层(窗口);
            if (装饰层 is null)
                return;

            foreach (var 视图工厂 in _附加视图工厂集.ToArray())
            {
                try
                {
                    挂一帧(装饰层, 视图工厂(), 视图驻留毫秒);
                }
                catch (Exception 异常)
                {
                    日志.警告($"界面预热（附加视图）失败（已忽略）。异常信息如下:\n{异常}");
                }
            }
        }
        catch (Exception 异常)
        {
            日志.警告($"界面预热（附加视图）失败（已忽略）。异常信息如下:\n{异常}");
        }
    }

    private static void 预热下拉弹层(Window 窗口)
    {
        try
        {
            if (取装饰层(窗口) is null)
                return;

            var 按钮 = new 语言切换按钮();
            if (按钮.下拉内容 is Control 弹层内容)
                弹层内容.Opacity = 预热透明度;

            装饰层下拉弹层.切换显示(按钮);
            排程(弹层驻留毫秒, 装饰层下拉弹层.收起);
        }
        catch (Exception 异常)
        {
            日志.警告($"界面预热（装饰层下拉弹层）失败（已忽略）。异常信息如下:\n{异常}");
        }
    }

    private static void 预热对话框外壳(Window 窗口)
    {
        try
        {
            var 装饰层 = 取装饰层(窗口);
            if (装饰层 is null)
                return;

            // 用独立宿主承载预热对话框：不动真实宿主的遮罩与不透明度，真实弹出互不影响
            var 宿主 = new OverlayDialogHost
            {
                HostId = 预热宿主标识,
                Opacity = 预热透明度,
                IsHitTestVisible = false,
            };
            装饰层.Children.Add(宿主);

            var 模型 = new 关闭询问弹层模型();
            _ = OverlayDialog.ShowCustomAsync<关闭询问弹层, 关闭询问弹层模型, object?>(
                模型,
                hostId: 预热宿主标识,
                options: new OverlayDialogOptions()
                {
                    HorizontalAnchor = HorizontalPosition.Center,
                    VerticalAnchor = VerticalPosition.Center,
                    CanLightDismiss = true,
                    CanDragMove = false,
                    IsCloseButtonVisible = false,
                    CanResize = false,
                },
                token: null);

            排程(对话框驻留毫秒, 模型.Close);
            排程(宿主驻留毫秒, () => 装饰层.Children.Remove(宿主));

            日志.记录("界面预热完成（各浮层首次使用的一次性开销已提前）。");
        }
        catch (Exception 异常)
        {
            日志.警告($"界面预热（对话框外壳）失败（已忽略）。异常信息如下:\n{异常}");
        }
    }
}
