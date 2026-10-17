using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;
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

    /// <summary>构造：加载 XAML（遮罩宿主标识随数据上下文同步；列数去抖计时器就位）</summary>
    public 壁纸墙()
    {
        InitializeComponent();
        同步遮罩宿主();
        DataContextChanged += (_, _) =>
        {
            同步遮罩宿主();
            重订阅模型();
        };

        _列数去抖 = new System.Threading.Timer(_ =>
        {
            Dispatcher.UIThread.Post(应用列数, DispatcherPriority.Send);
        });

        恢复缓存计时器 = new System.Threading.Timer(_ =>
        {
            Dispatcher.UIThread.Post(恢复缓存, DispatcherPriority.Send);
        });
    }

    /// <summary>
    /// 把视图模型算好的宿主标识写到内置的《OverlayDialogHost》上
    /// <para>Ursa 在宿主挂上视觉树时按 HostId 注册，**同名宿主只有先注册的那一个生效**；
    /// 四个仓库管理页的墙同时挂在树里（换页只切可见性），所以标识必须每页一个；
    /// 视图模型是在页面视图加进树之前赋上的（外壳先设 DataContext 再挂 Children），这里改完才轮到注册</para>
    /// </summary>
    private void 同步遮罩宿主()
    {
        if (模型 is not { } 视图模型 || 遮罩宿主体.HostId == 视图模型.遮罩宿主)
            return;

        if (遮罩宿主体.HostId is not null && TopLevel.GetTopLevel(遮罩宿主体) is not null)
            日志.报错($"遮罩宿主标识在挂上视觉树之后才变（{遮罩宿主体.HostId} → {视图模型.遮罩宿主}）：Ursa 只在挂树时注册一次，这次改动不会生效");

        遮罩宿主体.HostId = 视图模型.遮罩宿主;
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

    /// <summary>列数去抖的静默窗口：只在动画期间压住，动画一结束就落地（动画 0.2s，取 120ms 让落地紧贴动画尾巴，2026-10-11 用户反馈 500ms 体感延迟后再收紧）</summary>
    private const int 去抖毫秒 = 120;

    /// <summary>卡片格宽（与 XAML 里的 ItemWidth 保持一致）</summary>
    private const double 卡片宽 = 117;

    /// <summary>列数去抖：收纳动画 / 拖拽窗口时尺寸每帧都在变，而 Ursa 的网格【列数一变就把已物化卡片全量回收重物化】（实测一次 ~150~300ms），
    /// 所以连续变化期间只记最新宽度，等停稳（250ms 静默）再算一次列数（见《页面/壁纸墙组件》「列数去抖」）
    /// <para>**不能用《DispatcherTimer》**：它跑在界面线程的队列里，页面一忙（GIF 解码 / 卡片重物化）就会被压后——
    /// 实测 Background 会被饿到「好几秒」（用户实测反馈）、Normal / Render 也还要晚 ~270ms；改成线程池计时器（不受界面忙影响），
    /// 到点后用《Send》优先级投回界面线程落地</para></summary>
    private readonly System.Threading.Timer _列数去抖;

    /// <summary>重排后还原网格缓存的计时器</summary>
    private readonly System.Threading.Timer 恢复缓存计时器;

    /// <summary>重排后多久还原缓存（够那一下重排过去即可）</summary>
    private const int 恢复缓存毫秒 = 200;

    /// <summary>网格平时的缓存长度（前后各半屏）</summary>
    private const double 默认缓存长度 = 0.5;

    /// <summary>去抖期间攒下来的最新可用宽度</summary>
    private double _最新可用宽;

    /// <summary>是否已经按宽度算过一次列数（首次要立刻算，别让卡片先用默认列数排一遍再跳）</summary>
    private bool _已按宽度算过列数;

    /// <summary>是否有等着应用的列数变化</summary>
    private bool _有待应用的变化;

    /// <summary>等着应用的目标列数（-1 = 没有waiting）：宽度抖动但算出来还是这个数时，不去重启去抖（比如动画结束后滚动条出现那一下）</summary>
    private int _待应用列数 = -1;


    /// <summary>墙尺寸变化：记下最新宽度；首次立刻算列数，之后交给去抖（列数必须是正数，Ursa 网格会校验）</summary>
    private void 当墙尺寸变化(object? 发送者, SizeChangedEventArgs 事件参数)
    {
        if (模型 is not { } 视图模型)
            return;

        _最新可用宽 = 事件参数.NewSize.Width - 12;

        if (!_已按宽度算过列数)
        {
            应用列数();      // 首次（进页面 / 首次布局）立刻算：别让卡片先按默认列数排一遍再跳
            return;
        }

        int 目标列数 = 算列数();

        if (目标列数 == 视图模型.列数)
        {
            // 宽度变了但列数不变（拖窗口最常见）：没必要排这一趟活，别白白重物化
            _列数去抖.Change(Timeout.Infinite, Timeout.Infinite);
            _有待应用的变化 = false;
            _待应用列数 = -1;
            return;
        }

        if (_有待应用的变化 && 目标列数 == _待应用列数)
            return;      // 目标没变（动画结束后的宽度抖动）：让已经排好的那一次照常到点落地，不再往后推

        _有待应用的变化 = true;
        _待应用列数 = 目标列数;
        _列数去抖.Change(去抖毫秒, Timeout.Infinite);      // 每次变化重新计时（重入安全：threading 计时器可并发 Change）
    }

    /// <summary>
    /// 降缓存再落地：列数一变会全量回收重物化，先把网格的《CacheLength》压到 0（只物化视口内的那几排），
    /// 落地后由《恢复缓存》计时器还原 —— 少物化约半屏卡片，重排那一下的代价就小一截
    /// </summary>
    private void 降缓存再重排(壁纸墙视图模型 视图模型, int 列数)
    {
        if (取网格() is { } 网格)
            网格.CacheLength = 0;

        视图模型.列数 = 列数;
        恢复缓存计时器.Change(恢复缓存毫秒, Timeout.Infinite);
    }

    /// <summary>还原网格的缓存长度（重排过去了）</summary>
    private void 恢复缓存()
    {
        if (取网格() is { } 网格)
            网格.CacheLength = 默认缓存长度;
    }

    /// <summary>已订阅的视图模型（换页 / 重建时重新订阅）</summary>
    private 壁纸墙视图模型? _已订阅模型;

    /// <summary>把《条目集》整体换掉的那一刻订阅上：重建卡片集是一次 Reset，物化全部重建 —— 先把缓存压到 0 少物化半屏（同列数变化那一套）</summary>
    private void 重订阅模型()
    {
        if (_已订阅模型 is not null)
        {
            _已订阅模型.PropertyChanged -= 当模型属性变化;
            _已订阅模型 = null;
        }

        _已订阅模型 = DataContext as 壁纸墙视图模型;

        if (_已订阅模型 is not null)
            _已订阅模型.PropertyChanged += 当模型属性变化;
    }

    private void 当模型属性变化(object? 发送者, System.ComponentModel.PropertyChangedEventArgs 参数)
    {
        if (参数.PropertyName != nameof(壁纸墙视图模型.条目集))
            return;

        // 布局还没跑（当回合只发通知）：这里压缓存赶得上，少物化视口外那半屏卡片
        if (取网格() is { } 网格)
            网格.CacheLength = 0;

        恢复缓存计时器.Change(恢复缓存毫秒, Timeout.Infinite);
    }

    /// <summary>取网格（卡片墙的 Ursa 虚拟化网格）</summary>
    private Ursa.Controls.VirtualizingUniformGrid? 取网格()
        => this.GetVisualDescendants().OfType<Ursa.Controls.VirtualizingUniformGrid>().FirstOrDefault();

    /// <summary>按攒下来的宽度算列数（永远 ≥ 1：Ursa 网格的 Columns 校验为正数）</summary>
    private int 算列数() => Math.Max(1, (int)(_最新可用宽 / 卡片宽));

    /// <summary>按攒下来的宽度算一次列数并写回（列数为正；没变就不写，免得白白触发绑定）</summary>
    private void 应用列数()
    {
        if (模型 is not { } 视图模型)
            return;

        _已按宽度算过列数 = true;
        _有待应用的变化 = false;
        _待应用列数 = -1;
        _列数去抖.Change(Timeout.Infinite, Timeout.Infinite);

        int 列数 = 算列数();

        if (列数 == 视图模型.列数)
            return;

        // 列数一变，Ursa 网格会把已物化卡片全部回收重物化：把缓存长度降到 0 再落地，少物化一批卡（视口外那半屏）
        降缓存再重排(视图模型, 列数);
    }

    /// <summary>页面被显示：确保加载并重建（幂等）</summary>
    public Task 当页面显示_异步()
    {
        同步遮罩宿主();     // 兜底：开加载框之前再确认一次标识

        return 模型 is { } 视图模型 ? 视图模型.进入页面_异步() : Task.CompletedTask;
    }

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

    /// <summary>
    /// 卡片离开视口：把登记簿里的卡片清掉（虚拟化回收后元素会复用，重新挂载时再登记），并让视图模型**摘掉动图源**
    /// <para>动图只在可见期间挂着：内容读进内存后一直挂着的话，滚动一圈就留下几百份 GIF 内容（2026-10-12 用户要求）</para>
    /// </summary>
    private void 当卡片离开视口(object? 发送者, VisualTreeAttachmentEventArgs 事件参数)
    {
        if (发送者 is not Control 控件)
            return;

        _已挂事件.Remove(控件);

        if (控件.DataContext is 壁纸墙条目 条目)
            模型?.卡片离开视口(条目);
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
    /// 左键单击卡片：查看（详情面板）
    /// <para>框架《图文按钮》的《勾选触发》= 无，左键不会翻任何状态，这里不需要再撤销什么（2026-10-12 起去掉「影子选中态」）</para>
    /// </summary>
    private void 当卡片单击(object? 发送者, RoutedEventArgs 事件参数)
    {
        if ((发送者 as Control)?.DataContext is not 壁纸墙条目 条目 || 模型 is not { } 视图模型)
            return;

        视图模型.单击卡片(条目);          // 左键＝查看（详情面板）
    }
}