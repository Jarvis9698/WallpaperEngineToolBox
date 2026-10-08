using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Labs.Gif;
using Avalonia.Media;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 图文按钮：图片在上、文本在下的卡片式按钮
/// <para>图片支持静态图（《图片》）与动图（《动图》）；四种形状：方形 / 矩形 / 圆角矩形 / 圆形；《图片边距》/《图片缩放》控制图片槽边距与缩放模式</para>
/// <para>双模式：默认普通按钮（悬停 / 按下变色）；《启用选择》后点击切换《是否选中》，选中 / 未选中两套色调 + 可选勾选角标</para>
/// <para>徽章：数字（超 99 显示 99+）/ 红点，挂在图片右上角；勾选角标挂图片右下角</para>
/// </summary>
public class 图文按钮 : Button
{
    /// <summary>定义《图片》属性（静态图）</summary>
    public static readonly StyledProperty<IImage?> 图片Property =
        AvaloniaProperty.Register<图文按钮, IImage?>(nameof(图片));

    /// <summary>定义《动图》属性（GIF 动图源）</summary>
    public static readonly StyledProperty<IGifSource?> 动图Property =
        AvaloniaProperty.Register<图文按钮, IGifSource?>(nameof(动图));

    /// <summary>定义《图片宽度》属性</summary>
    public static readonly StyledProperty<double> 图片宽度Property =
        AvaloniaProperty.Register<图文按钮, double>(nameof(图片宽度), 96d);

    /// <summary>定义《图片高度》属性</summary>
    public static readonly StyledProperty<double> 图片高度Property =
        AvaloniaProperty.Register<图文按钮, double>(nameof(图片高度), 96d);

    /// <summary>定义《图片形状》属性</summary>
    public static readonly StyledProperty<枚举_图片形状> 图片形状Property =
        AvaloniaProperty.Register<图文按钮, 枚举_图片形状>(nameof(图片形状), 枚举_图片形状.矩形);

    /// <summary>定义《图片圆角》属性（形状为圆角矩形时生效）</summary>
    public static readonly StyledProperty<CornerRadius> 图片圆角Property =
        AvaloniaProperty.Register<图文按钮, CornerRadius>(nameof(图片圆角), new CornerRadius(8));

    /// <summary>定义《图片边距》属性（图片槽相对内容区的额外边距，支持负值外扩）</summary>
    public static readonly StyledProperty<Thickness> 图片边距Property =
        AvaloniaProperty.Register<图文按钮, Thickness>(nameof(图片边距));

    /// <summary>定义《图片缩放》属性（UniformToFill 裁剪填满 / Uniform 等比完整 / Fill 拉伸 / None 原始）</summary>
    public static readonly StyledProperty<Stretch> 图片缩放Property =
        AvaloniaProperty.Register<图文按钮, Stretch>(nameof(图片缩放), Stretch.UniformToFill);

    /// <summary>定义《文本》属性</summary>
    public static readonly StyledProperty<string?> 文本Property =
        AvaloniaProperty.Register<图文按钮, string?>(nameof(文本));

    /// <summary>定义《图文间距》属性</summary>
    public static readonly StyledProperty<double> 图文间距Property =
        AvaloniaProperty.Register<图文按钮, double>(nameof(图文间距), 6d);

    /// <summary>定义《启用选择》属性：开启后点击切换《是否选中》</summary>
    public static readonly StyledProperty<bool> 启用选择Property =
        AvaloniaProperty.Register<图文按钮, bool>(nameof(启用选择));

    /// <summary>定义《是否选中》属性（可双向绑定）</summary>
    public static readonly StyledProperty<bool> 是否选中Property =
        AvaloniaProperty.Register<图文按钮, bool>(nameof(是否选中), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>定义《徽章类型》属性</summary>
    public static readonly StyledProperty<枚举_徽章类型> 徽章类型Property =
        AvaloniaProperty.Register<图文按钮, 枚举_徽章类型>(nameof(徽章类型), 枚举_徽章类型.无);

    /// <summary>定义《徽章数值》属性（数字徽章用，超 99 显示 99+）</summary>
    public static readonly StyledProperty<int> 徽章数值Property =
        AvaloniaProperty.Register<图文按钮, int>(nameof(徽章数值));

    /// <summary>定义《显示勾选角标》属性（选择模式下选中时是否显示右下角勾选角标）</summary>
    public static readonly StyledProperty<bool> 显示勾选角标Property =
        AvaloniaProperty.Register<图文按钮, bool>(nameof(显示勾选角标), true);

    /// <summary>定义《选中效果》属性（描边 / 背景 / 两者）</summary>
    public static readonly StyledProperty<枚举_选中效果> 选中效果Property =
        AvaloniaProperty.Register<图文按钮, 枚举_选中效果>(nameof(选中效果), 枚举_选中效果.描边加背景);

    /// <summary>定义《选中颜色》属性（选中描边与背景色，背景为同色 12% 透明）</summary>
    public static readonly StyledProperty<IBrush?> 选中颜色Property =
        AvaloniaProperty.Register<图文按钮, IBrush?>(nameof(选中颜色));

    /// <summary>定义《徽章底色》属性（数字徽章与红点的底色）</summary>
    public static readonly StyledProperty<IBrush?> 徽章底色Property =
        AvaloniaProperty.Register<图文按钮, IBrush?>(nameof(徽章底色));

    /// <summary>定义《角标底色》属性（勾选角标的底色）</summary>
    public static readonly StyledProperty<IBrush?> 角标底色Property =
        AvaloniaProperty.Register<图文按钮, IBrush?>(nameof(角标底色));

    /// <summary>静态图；与《动图》同时设置时《动图》优先</summary>
    public IImage? 图片
    {
        get => GetValue(图片Property);
        set => SetValue(图片Property, value);
    }

    /// <summary>GIF 动图源（Avalonia.Labs.Gif）</summary>
    public IGifSource? 动图
    {
        get => GetValue(动图Property);
        set => SetValue(动图Property, value);
    }

    /// <summary>图片宽度（方形 / 圆形同时作为高度）</summary>
    public double 图片宽度
    {
        get => GetValue(图片宽度Property);
        set => SetValue(图片宽度Property, value);
    }

    /// <summary>图片高度（矩形 / 圆角矩形用）</summary>
    public double 图片高度
    {
        get => GetValue(图片高度Property);
        set => SetValue(图片高度Property, value);
    }

    /// <summary>图片形状</summary>
    public 枚举_图片形状 图片形状
    {
        get => GetValue(图片形状Property);
        set => SetValue(图片形状Property, value);
    }

    /// <summary>圆角矩形的圆角</summary>
    public CornerRadius 图片圆角
    {
        get => GetValue(图片圆角Property);
        set => SetValue(图片圆角Property, value);
    }

    /// <summary>图片槽相对内容区的额外边距（负值可外扩贴边）</summary>
    public Thickness 图片边距
    {
        get => GetValue(图片边距Property);
        set => SetValue(图片边距Property, value);
    }

    /// <summary>图片缩放模式（默认 UniformToFill 裁剪填满）</summary>
    public Stretch 图片缩放
    {
        get => GetValue(图片缩放Property);
        set => SetValue(图片缩放Property, value);
    }

    /// <summary>图片下方文本</summary>
    public string? 文本
    {
        get => GetValue(文本Property);
        set => SetValue(文本Property, value);
    }

    /// <summary>图片与文本的垂直间距</summary>
    public double 图文间距
    {
        get => GetValue(图文间距Property);
        set => SetValue(图文间距Property, value);
    }

    /// <summary>启用选择：点击切换《是否选中》（默认关闭=普通按钮）</summary>
    public bool 启用选择
    {
        get => GetValue(启用选择Property);
        set => SetValue(启用选择Property, value);
    }

    /// <summary>是否选中（选择模式；也可由容器 / 使用方外控）</summary>
    public bool 是否选中
    {
        get => GetValue(是否选中Property);
        set => SetValue(是否选中Property, value);
    }

    /// <summary>徽章类型</summary>
    public 枚举_徽章类型 徽章类型
    {
        get => GetValue(徽章类型Property);
        set => SetValue(徽章类型Property, value);
    }

    /// <summary>徽章数值（数字徽章）</summary>
    public int 徽章数值
    {
        get => GetValue(徽章数值Property);
        set => SetValue(徽章数值Property, value);
    }

    /// <summary>选择模式下选中时是否显示右下角勾选角标（默认显示）</summary>
    public bool 显示勾选角标
    {
        get => GetValue(显示勾选角标Property);
        set => SetValue(显示勾选角标Property, value);
    }

    /// <summary>选中效果：描边加背景（默认）/ 仅描边 / 仅背景</summary>
    public 枚举_选中效果 选中效果
    {
        get => GetValue(选中效果Property);
        set => SetValue(选中效果Property, value);
    }

    /// <summary>选中颜色（描边色；背景取同色 12% 透明）</summary>
    public IBrush? 选中颜色
    {
        get => GetValue(选中颜色Property);
        set => SetValue(选中颜色Property, value);
    }

    /// <summary>数字徽章与红点的底色（默认 Semi 风格警示红）</summary>
    public IBrush? 徽章底色
    {
        get => GetValue(徽章底色Property);
        set => SetValue(徽章底色Property, value);
    }

    /// <summary>勾选角标的底色（默认主题主色）</summary>
    public IBrush? 角标底色
    {
        get => GetValue(角标底色Property);
        set => SetValue(角标底色Property, value);
    }

    private Border? _图片框;
    private Image? _静态图;
    private GifImage? _动图控件;
    private Border? _徽章数字;
    private TextBlock? _徽章文本;
    private Border? _红点;
    private Border? _勾选角标;

    static 图文按钮()
    {
        图片Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        动图Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        图片宽度Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        图片高度Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        图片形状Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        图片圆角Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        徽章类型Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新徽章());
        徽章数值Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新徽章());
        徽章底色Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新徽章());
        启用选择Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新选择态());
        是否选中Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新选择态());
        显示勾选角标Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新选择态());
        选中效果Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新选择态());
        选中颜色Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新选择态());
        角标底色Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新选择态());
    }

    /// <summary>
    /// 点击：选择模式下先切换选中，再触发 Click（订阅方读到的即新状态）
    /// </summary>
    protected override void OnClick()
    {
        if (启用选择)
            是否选中 = !是否选中;

        base.OnClick();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _图片框 = e.NameScope.Find<Border>("PART_图片框");
        _静态图 = e.NameScope.Find<Image>("PART_静态图");
        _动图控件 = e.NameScope.Find<GifImage>("PART_动图");
        _徽章数字 = e.NameScope.Find<Border>("PART_徽章数字");
        _徽章文本 = e.NameScope.Find<TextBlock>("PART_徽章文本");
        _红点 = e.NameScope.Find<Border>("PART_红点");
        _勾选角标 = e.NameScope.Find<Border>("PART_勾选角标");

        更新图片外观();
        更新徽章();
        更新选择态();
    }

    /// <summary>
    /// 更新图片槽：动图优先、四形状裁剪与尺寸换算
    /// </summary>
    private void 更新图片外观()
    {
        if (_图片框 == null || _静态图 == null || _动图控件 == null)
            return;

        bool 有动图 = 动图 != null;
        bool 有静态 = !有动图 && 图片 != null;

        _静态图.Source = 图片;
        _静态图.IsVisible = 有静态;

        _动图控件.Source = 动图;
        _动图控件.IsVisible = 有动图;

        _图片框.IsVisible = 有动图 || 图片 != null;

        if (!_图片框.IsVisible)
            return;

        bool 强制正方 = 图片形状 is 枚举_图片形状.方形 or 枚举_图片形状.圆形;
        _图片框.Width = 图片宽度;
        _图片框.Height = 强制正方 ? 图片宽度 : 图片高度;
        _图片框.CornerRadius = 图片形状 switch
        {
            枚举_图片形状.圆形 => new CornerRadius(图片宽度 / 2),
            枚举_图片形状.圆角矩形 => 图片圆角,
            _ => default,
        };
    }

    /// <summary>
    /// 更新徽章：数字（99+ 截断）/ 红点（自制覆盖层，避免第三方徽章容器裁剪）
    /// </summary>
    private void 更新徽章()
    {
        if (_徽章数字 == null || _徽章文本 == null || _红点 == null)
            return;

        _徽章数字.IsVisible = 徽章类型 == 枚举_徽章类型.数字;
        _红点.IsVisible = 徽章类型 == 枚举_徽章类型.红点;

        if (_徽章数字.IsVisible)
            _徽章文本.Text = 徽章数值 > 99 ? "99+" : 徽章数值.ToString();

        if (徽章底色 != null)
        {
            _徽章数字.Background = 徽章底色;
            _红点.Background = 徽章底色;
        }
    }

    /// <summary>
    /// 更新选择态：伪类（供主题与使用方自定义样式）+ 勾选角标 + 选中描边 / 背景
    /// </summary>
    private void 更新选择态()
    {
        PseudoClasses.Set(":checked", 是否选中);
        PseudoClasses.Set(":selectable", 启用选择);

        if (_勾选角标 != null)
        {
            _勾选角标.IsVisible = 启用选择 && 是否选中 && 显示勾选角标;

            if (角标底色 != null)
                _勾选角标.Background = 角标底色;
        }

        if (是否选中 && 选中颜色 != null)
        {
            if (选中效果 != 枚举_选中效果.仅背景)
                BorderBrush = 选中颜色;
            else
                ClearValue(BorderBrushProperty);

            if (选中效果 != 枚举_选中效果.仅描边)
                Background = 取半透明画刷(选中颜色);
            else
                ClearValue(BackgroundProperty);
        }
        else
        {
            ClearValue(BorderBrushProperty);
            ClearValue(BackgroundProperty);
        }
    }

    /// <summary>
    /// 由选中颜色派生 12% 透明的底色画刷（非纯色时原样返回）
    /// </summary>
    private static IBrush 取半透明画刷(IBrush 画刷)
    {
        return 画刷 is ISolidColorBrush 纯色
            ? new SolidColorBrush(纯色.Color, 0.12)
            : 画刷;
    }
}
