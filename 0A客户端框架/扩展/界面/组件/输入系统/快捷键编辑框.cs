using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.输入系统;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 快捷键编辑框：只读文本框，显示某动作第 N 个槽位的当前绑定，点击即进入捕获态，按键即改绑
/// <para>捕获由《输入管理器.推入捕获》独占：捕获期间所有动作不触发，按键 / 鼠标中键 / 右键 / 滚轮交给本控件；
/// Esc、窗口失焦、控件卸载都会取消捕获并恢复原文本（回调收到空）</para>
/// <para>改绑成功把新绑定写入《绑定》（默认双向绑定，随槽行回写并刷新槽位文本）；冲突或非法时绑定保持不变，
/// 就地显示《输入改绑结果.说明》，失焦后恢复为绑定文本；结果另经《当改绑结果》冒泡给页面转达行模型</para>
/// <para>右键菜单只提供「恢复默认」：核心不允许移除动作的最后一个绑定，故不提供「清空绑定」</para>
/// </summary>
public sealed class 快捷键编辑框 : TextBox
{
    /// <summary>捕获态的默认提示文案（未指定《捕获提示词条键》时使用）</summary>
    public const string 默认捕获提示 = "请按键…（Esc 取消）";

    /// <summary>未绑定时的占位提示</summary>
    public const string 默认未绑定提示 = "未绑定";

    /// <summary>右键菜单项文案</summary>
    public const string 恢复默认菜单文本 = "恢复默认";

    /// <summary>动作标识属性</summary>
    public static readonly StyledProperty<string> 动作标识Property =
        AvaloniaProperty.Register<快捷键编辑框, string>(nameof(动作标识), string.Empty);

    /// <summary>槽位索引属性</summary>
    public static readonly StyledProperty<int> 槽位索引Property =
        AvaloniaProperty.Register<快捷键编辑框, int>(nameof(槽位索引));

    /// <summary>绑定属性（默认双向：改绑成功后回写槽行）</summary>
    public static readonly StyledProperty<输入绑定?> 绑定Property =
        AvaloniaProperty.Register<快捷键编辑框, 输入绑定?>(
            nameof(绑定),
            default,
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>捕获提示词条键属性</summary>
    public static readonly StyledProperty<string?> 捕获提示词条键Property =
        AvaloniaProperty.Register<快捷键编辑框, string?>(nameof(捕获提示词条键));

    /// <summary>改绑结果路由事件</summary>
    public static readonly RoutedEvent<输入改绑结果事件参数> 改绑结果事件 =
        RoutedEvent.Register<快捷键编辑框, 输入改绑结果事件参数>(nameof(当改绑结果), RoutingStrategies.Bubble);

    /// <summary>
    /// 以 TextBox 身份参与主题查询
    /// <para>子类默认按自身类型查主题，会拿不到 TextBox 模板（控件有值但不渲染、零尺寸）——同《选项列表》《可选文本滑动框》的踩坑，勿删</para>
    /// </summary>
    protected override Type StyleKeyOverride => typeof(TextBox);

    private 输入阻断? _捕获令牌;
    private bool _若捕获中;

    /// <summary>
    /// 构造：置只读、隐藏光标、给未绑定占位与右键菜单
    /// </summary>
    public 快捷键编辑框()
    {
        IsReadOnly = true;
        CaretBrush = Brushes.Transparent;
        PlaceholderText = 默认未绑定提示;
        应用右键菜单();
    }

    /// <summary>
    /// 改绑结果（冒泡）：槽位改绑完成后触发，成功与失败都触发
    /// </summary>
    public event EventHandler<输入改绑结果事件参数>? 当改绑结果
    {
        add => AddHandler(改绑结果事件, value);
        remove => RemoveHandler(改绑结果事件, value);
    }

    /// <summary>动作标识（改绑目标，须已在《输入管理器》登记）</summary>
    public string 动作标识
    {
        get => GetValue(动作标识Property);
        set => SetValue(动作标识Property, value);
    }

    /// <summary>槽位索引（改绑目标槽位，从 0 起）</summary>
    public int 槽位索引
    {
        get => GetValue(槽位索引Property);
        set => SetValue(槽位索引Property, value);
    }

    /// <summary>当前绑定（为空时显示未绑定占位）</summary>
    public 输入绑定? 绑定
    {
        get => GetValue(绑定Property);
        set => SetValue(绑定Property, value);
    }

    /// <summary>捕获提示文案的词条键（为空时用《默认捕获提示》）</summary>
    public string? 捕获提示词条键
    {
        get => GetValue(捕获提示词条键Property);
        set => SetValue(捕获提示词条键Property, value);
    }

    /// <summary>
    /// 模板应用后重新挂右键菜单：避免基类文本框在模板阶段覆盖本控件的菜单
    /// </summary>
    /// <param name="参数">模板应用参数</param>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs 参数)
    {
        base.OnApplyTemplate(参数);
        应用右键菜单();
    }

    /// <summary>
    /// 控件附着后按当前绑定刷新显示
    /// </summary>
    /// <param name="参数">附着参数</param>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs 参数)
    {
        base.OnAttachedToVisualTree(参数);
        刷新显示();
    }

    /// <summary>
    /// 控件卸载时取消捕获，避免捕获层持有已离开界面的控件
    /// </summary>
    /// <param name="参数">卸载参数</param>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs 参数)
    {
        取消捕获();
        base.OnDetachedFromVisualTree(参数);
    }

    /// <summary>
    /// 获得焦点即进入捕获态
    /// </summary>
    /// <param name="参数">焦点参数</param>
    protected override void OnGotFocus(FocusChangedEventArgs 参数)
    {
        base.OnGotFocus(参数);
        开始捕获();
    }

    /// <summary>
    /// 失焦即取消捕获并恢复绑定文本
    /// </summary>
    /// <param name="参数">焦点参数</param>
    protected override void OnLostFocus(FocusChangedEventArgs 参数)
    {
        取消捕获();
        base.OnLostFocus(参数);
    }

    /// <summary>
    /// 左键按下：未在捕获时进入捕获态，已在捕获时再次点击取消
    /// </summary>
    /// <param name="参数">指针参数</param>
    protected override void OnPointerPressed(PointerPressedEventArgs 参数)
    {
        bool 按下前处于捕获 = _若捕获中;
        base.OnPointerPressed(参数);

        if (!参数.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        if (按下前处于捕获)
            取消捕获();
        else
            开始捕获();
    }

    /// <summary>
    /// Esc 取消捕获（无《输入管理器》接管键盘时的兜底）
    /// </summary>
    /// <param name="参数">键盘参数</param>
    protected override void OnKeyDown(KeyEventArgs 参数)
    {
        base.OnKeyDown(参数);

        if (!_若捕获中 || 参数.PhysicalKey != PhysicalKey.Escape)
            return;

        取消捕获();
        参数.Handled = true;
    }

    /// <summary>
    /// 绑定或槽位变化后刷新显示文本
    /// </summary>
    /// <param name="参数">属性变更参数</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs 参数)
    {
        base.OnPropertyChanged(参数);

        if (_若捕获中)
            return;

        if (参数.Property == 绑定Property
            || 参数.Property == 动作标识Property
            || 参数.Property == 槽位索引Property)
        {
            刷新显示();
        }
    }

    private void 应用右键菜单()
    {
        var 恢复默认项 = new MenuItem { Header = 恢复默认菜单文本 };
        恢复默认项.Click += (发送者, 参数) => 执行恢复默认();

        var 菜单 = new ContextMenu();
        菜单.Items.Add(恢复默认项);
        ContextMenu = 菜单;
    }

    private void 开始捕获()
    {
        if (_若捕获中 || string.IsNullOrWhiteSpace(动作标识) || 输入管理器.若捕获)
            return;

        _若捕获中 = true;
        刷新显示();

        _捕获令牌 = 输入管理器.推入捕获(当捕获结束);
    }

    private void 取消捕获()
    {
        输入阻断? 令牌 = _捕获令牌;
        _捕获令牌 = null;
        _若捕获中 = false;

        令牌?.Dispose();
        刷新显示();
    }

    private void 当捕获结束(输入绑定? 捕获绑定)
    {
        _捕获令牌 = null;
        _若捕获中 = false;

        if (!捕获绑定.HasValue)
        {
            刷新显示();
            return;
        }

        输入改绑结果 结果 = 输入管理器.改绑槽位(动作标识, 槽位索引, 捕获绑定.Value);

        if (结果.若成功)
        {
            绑定 = 捕获绑定;
            刷新显示();
        }
        else
        {
            Text = 结果.说明;
        }

        RaiseEvent(new 输入改绑结果事件参数(改绑结果事件, 动作标识, 槽位索引, 结果));
    }

    private void 执行恢复默认()
    {
        if (string.IsNullOrWhiteSpace(动作标识))
            return;

        取消捕获();
        输入管理器.恢复默认(动作标识);
        刷新绑定();
        刷新显示();
    }

    private void 刷新绑定()
    {
        IReadOnlyList<输入绑定> 绑定集 = 输入管理器.取绑定(动作标识);
        if (绑定集.Count == 0)
        {
            绑定 = null;
            return;
        }

        绑定 = 槽位索引 >= 0 && 槽位索引 < 绑定集.Count ? 绑定集[槽位索引] : 绑定集[0];
    }

    private void 刷新显示()
    {
        Text = _若捕获中 ? 取捕获提示() : 绑定?.转文本() ?? string.Empty;
    }

    private string 取捕获提示()
    {
        string? 词条键 = 捕获提示词条键;
        return string.IsNullOrWhiteSpace(词条键) ? 默认捕获提示 : 本地化管理器.获取本地化文本(词条键);
    }
}

/// <summary>
/// 改绑结果事件参数：携带动作标识、槽位索引与《输入改绑结果》，供页面把冲突提示转给行模型
/// </summary>
public sealed class 输入改绑结果事件参数 : RoutedEventArgs
{
    /// <summary>
    /// 构造改绑结果事件参数
    /// </summary>
    /// <param name="路由事件">所属路由事件</param>
    /// <param name="动作标识">动作标识</param>
    /// <param name="槽位索引">槽位索引</param>
    /// <param name="结果">改绑结果</param>
    public 输入改绑结果事件参数(RoutedEvent 路由事件, string 动作标识, int 槽位索引, 输入改绑结果 结果)
        : base(路由事件)
    {
        this.动作标识 = 动作标识;
        this.槽位索引 = 槽位索引;
        this.结果 = 结果;
    }

    /// <summary>动作标识</summary>
    public string 动作标识 { get; }

    /// <summary>槽位索引</summary>
    public int 槽位索引 { get; }

    /// <summary>改绑结果（成功 / 冲突 / 未注册 / 非法）</summary>
    public 输入改绑结果 结果 { get; }
}
