using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using NLog;
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Ursa.Controls;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.核心.输入系统;

namespace _壁纸引擎工具箱.核心.界面;

public partial class 主窗口 : UrsaWindow
{
    public static WindowNotificationManager 主窗口通知管理器 { get; private set; } = null!;

    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    // 关闭分岔状态：退出中（ShutdownRequested 置位）/ 询问中（防连点）/ 本次放行关闭（询问结果为直接关闭后重关）
    private static bool _正在退出;
    private static bool _正在询问;
    private static bool _本次放行关闭;

    // DWMWA_NCRENDERING_POLICY = 2 / DWMNCRP_DISABLED = 1
    private const int _非客户区渲染策略特性 = 2;
    private const int _禁用非客户区渲染 = 1;

    private readonly Thickness _窗口化描边厚度;

    public 主窗口()
    {
        主窗口通知管理器 = new WindowNotificationManager(this);
        主窗口通知管理器.MaxItems = 10;
        InitializeComponent();
        设置窗口边框();
        装饰层提示.设置锚点(提示锚点);
        装饰层下拉弹层.设置锚点(装饰层下拉锚点);
        Closing += 当主窗口关闭中;
        Closed += 当主窗口关闭时;
        _窗口化描边厚度 = 窗口边框.BorderThickness;
    }

    /// <summary>
    /// 唤回前台：恢复最小化并激活主窗口（供《任务栏图标》菜单与左键点击调用）
    /// </summary>
    public void 唤回前台()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;

        Show();
        Activate();
    }

    private void 当主窗口关闭时(object? 发送者, EventArgs 参数)
    {
        输入管理器.卸载(this);
        输入管理器.设置保存委托(null);
        弹层宿主定位.清空();

        if (DataContext is 主窗口视图模型 视图模型)
            视图模型.记录主窗口关闭();
    }

    /// <summary>
    /// 标记正在退出（由《应用》在生命周期 ShutdownRequested 时调用）：关闭一律放行，不再分岔或询问
    /// </summary>
    public static void 标记正在退出() => _正在退出 = true;

    /// <summary>
    /// 唤回主窗口到前台（供《任务栏图标》与单实例唤醒复用）
    /// </summary>
    public static void 唤回()
    {
        if ((Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow is 主窗口 窗口)
            窗口.唤回前台();
    }

    /// <summary>
    /// 关闭分岔：直接关闭＝放行（历史行为）；隐藏到托盘＝取消关闭并隐藏；每次询问＝取消关闭并弹询问层
    /// </summary>
    private void 当主窗口关闭中(object? 发送方, WindowClosingEventArgs 参数)
    {
        if (_正在退出 || _本次放行关闭)
            return;

        if (_正在询问)
        {
            参数.Cancel = true;
            return;
        }

        switch (本地设置管理器.当前本地设置.关窗行为)
        {
            case 枚举_关窗行为.直接关闭:
                return;

            case 枚举_关窗行为.隐藏到托盘:
                参数.Cancel = true;
                隐藏到托盘();
                return;

            default:
                参数.Cancel = true;
                _正在询问 = true;
                _ = 询问并处理_异步();
                return;
        }
    }

    /// <summary>
    /// 弹出关闭询问层并按选择处理；勾选「以后都按此选择」时把《关窗行为》切换为对应固定行为
    /// </summary>
    private async Task 询问并处理_异步()
    {
        try
        {
            var 模型 = new 关闭询问弹层模型();
            var 弹层 = new 关闭询问弹层 { DataContext = 模型 };
            using (输入管理器.推入阻断("关闭询问层", 枚举_阻断范围.范围外, 弹层宿主定位.取("主窗口最高层级", this)))
            {
                await OverlayDialog.ShowCustomAsync<object?>(
                    弹层,
                    模型,
                    "主窗口最高层级",
                    new OverlayDialogOptions()
                    {
                        HorizontalAnchor = HorizontalPosition.Center,
                        VerticalAnchor = VerticalPosition.Center,
                        CanLightDismiss = true,
                        CanDragMove = false,
                        IsCloseButtonVisible = false,
                        CanResize = false,
                    },
                    null);
            }

            switch (模型.选择结果)
            {
                case 枚举_关闭询问结果.直接关闭:
                    if (模型.若记住选择)
                        本地设置管理器.设置关窗行为(枚举_关窗行为.直接关闭);
                    真正关闭();
                    break;

                case 枚举_关闭询问结果.隐藏到托盘:
                    if (模型.若记住选择)
                        本地设置管理器.设置关窗行为(枚举_关窗行为.隐藏到托盘);
                    隐藏到托盘();
                    break;

                default:
                    // 点击层外取消：保持窗口打开
                    break;
            }
        }
        catch (Exception 异常)
        {
            日志.报错($"关闭询问层出现异常，已保持窗口打开。异常信息如下:\n{异常}");
        }
        finally
        {
            _正在询问 = false;
        }
    }

    /// <summary>
    /// 隐藏到系统托盘（后台驻留）：经《任务栏图标》的菜单或左键点击恢复
    /// </summary>
    private void 隐藏到托盘()
    {
        日志.记录("主窗口已隐藏到系统托盘（后台驻留）。");
        Hide();
    }

    /// <summary>
    /// 真正关闭：置放行标志后再次关闭（供询问结果「直接关闭」使用）
    /// </summary>
    private void 真正关闭()
    {
        _本次放行关闭 = true;
        Close();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs 变更)
    {
        base.OnPropertyChanged(变更);

        if (变更.Property == WindowStateProperty)
            当窗口状态变化时();
    }

    /// <summary>
    /// 全屏时隐藏窗口描边并禁用调整大小, 窗口化时恢复
    /// <para>全屏期间必须禁用调整大小: 全屏窗口若保留系统调整大小边框(WS_THICKFRAME),
    /// 顶部若干像素会被系统视为非客户区, 指针事件无法送达应用, 装饰层的《全屏浮现条》将无法触发
    /// (Avalonia 12.1.3 上游限制: 浮现条触发区为窗口顶端 1 个逻辑像素, 依赖客户区指针事件)</para>
    /// </summary>
    private void 当窗口状态变化时()
    {
        窗口边框.BorderThickness = WindowState == WindowState.FullScreen
            ? new Thickness(0)
            : _窗口化描边厚度;

        CanResize = WindowState != WindowState.FullScreen;
    }

    protected override void OnOpened(EventArgs 参数)
    {
        base.OnOpened(参数);
        输入管理器.安装(this);
        输入管理器.设置保存委托(() => _ = 本地设置管理器.保存设置_异步());
        关闭系统窗口投影();
        界面预热.执行(this, 主窗口通知管理器);
    }

    /// <summary>
    /// 关闭 Windows 系统窗口投影与边框(DWM 非客户区渲染), 避免在自绘描边外侧叠加系统黑边
    /// </summary>
    private void 关闭系统窗口投影()
    {
        if (全局变量.当前运行平台 != 枚举_运行平台.Windows)
            return;

        var 平台句柄 = TryGetPlatformHandle();
        if (平台句柄 == null || 平台句柄.Handle == IntPtr.Zero)
            return;

        int 策略值 = _禁用非客户区渲染;
        _ = 设置窗口特性(平台句柄.Handle, _非客户区渲染策略特性, ref 策略值, sizeof(int));
    }

    [DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute")]
    private static extern int 设置窗口特性(IntPtr 窗口句柄, int 特性, ref int 值, int 值大小);

    private void 设置窗口边框()
    {
        switch (全局变量.当前运行平台)
        {
            case 枚举_运行平台.安卓:
            case 枚举_运行平台.IOS:
                窗口边框.IsVisible = false;
                break;
            case 枚举_运行平台.Windows:
                if (全局变量.若为Win11)
                    窗口边框.CornerRadius = new CornerRadius(10);
                break;
            case 枚举_运行平台.Mac:
            case 枚举_运行平台.Linux:
                窗口边框.CornerRadius = new CornerRadius(10);
                break;
            default:
                窗口边框.IsVisible = false;
                break;
        }
    }
}
