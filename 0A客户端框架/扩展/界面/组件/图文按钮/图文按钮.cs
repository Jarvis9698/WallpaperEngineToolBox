using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Labs.Gif;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 图文按钮：图片 + 文本的卡片式按钮（默认图片在上、单行文本在下）
/// <para>图片槽三通道互斥显示，优先级自高到低：《图标几何》（矢量图标）→《动图》→《图片》；三种形状：方形 / 矩形 / 圆角矩形 / 圆形；《图片边距》/《图片缩放》控制图片槽边距与缩放模式</para>
/// <para>图标着色：《图标刷子》为空时填充取控件 Foreground，主题与选中态改前景色时图标自动跟随（几何与刷子都是动态资源，切换主题不重建任何对象）</para>
/// <para>双模式：默认普通按钮（悬停 / 按下变色）；《启用选择》后按《勾选触发》（左键默认 / 右键 / 无）翻转选中，选中 / 未选中两套色调 + 勾选指示器</para>
/// <para>选中与勾选：默认《勾选与选中合一》= 一个状态；关闭后《是否选中》只管视觉、《是否勾选》只管指示器（同一行即可同时表达「查看」与「勾选」）</para>
/// <para>文本：《文本位置》（下 / 上 / 左 / 右，左 / 右 即横向行）+《文本》/《副文本》/《副文本集》三段 +《文本对齐》</para>
/// <para>勾选指示器：《勾选指示器位置》（图片内四角 / 图片外两侧）+《勾选指示器内容》（任意控件）+《勾选指示器边距》；徽章：数字 / 红点挂图片右上角</para>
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

    /// <summary>定义《图标几何》属性（矢量图标；非空时只显示图标，隐藏图片与动图）</summary>
    public static readonly StyledProperty<Geometry?> 图标几何Property =
        AvaloniaProperty.Register<图文按钮, Geometry?>(nameof(图标几何));

    /// <summary>定义《图标刷子》属性（为空时图标填充跟随控件 Foreground）</summary>
    public static readonly StyledProperty<IBrush?> 图标刷子Property =
        AvaloniaProperty.Register<图文按钮, IBrush?>(nameof(图标刷子));

    /// <summary>定义《图标实际刷子》属性（派生值：《图标刷子》为空时取控件 Foreground）</summary>
    public static readonly StyledProperty<IBrush?> 图标实际刷子Property =
        AvaloniaProperty.Register<图文按钮, IBrush?>(nameof(图标实际刷子));

    /// <summary>定义《图片框背景》属性（图片槽底色；主题默认 SemiColorFill0 = 旧外观）</summary>
    public static readonly StyledProperty<IBrush?> 图片框背景Property =
        AvaloniaProperty.Register<图文按钮, IBrush?>(nameof(图片框背景));

    /// <summary>定义《文本》属性</summary>
    public static readonly StyledProperty<string?> 文本Property =
        AvaloniaProperty.Register<图文按钮, string?>(nameof(文本));

    /// <summary>定义《图文间距》属性</summary>
    public static readonly StyledProperty<double> 图文间距Property =
        AvaloniaProperty.Register<图文按钮, double>(nameof(图文间距), 6d);

    /// <summary>定义《启用选择》属性：开启后点击切换《是否选中》</summary>
    public static readonly StyledProperty<bool> 启用选择Property =
        AvaloniaProperty.Register<图文按钮, bool>(nameof(启用选择));

    /// <summary>定义《是否选中》属性（可双向绑定；合一模式下即「选中 / 勾选」合并状态）</summary>
    public static readonly StyledProperty<bool> 是否选中Property =
        AvaloniaProperty.Register<图文按钮, bool>(nameof(是否选中), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>定义《是否勾选》属性（可双向绑定；分离模式下的业务勾选态，驱动勾选指示器）</summary>
    public static readonly StyledProperty<bool> 是否勾选Property =
        AvaloniaProperty.Register<图文按钮, bool>(nameof(是否勾选), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>定义《勾选与选中合一》属性（默认 true：两者是同一个状态，互相镜像；false：各自独立）</summary>
    public static readonly StyledProperty<bool> 勾选与选中合一Property =
        AvaloniaProperty.Register<图文按钮, bool>(nameof(勾选与选中合一), true);

    /// <summary>定义《勾选触发》属性（哪个键翻转勾选；《启用选择》为假时不自动翻转）</summary>
    public static readonly StyledProperty<枚举_勾选触发> 勾选触发Property =
        AvaloniaProperty.Register<图文按钮, 枚举_勾选触发>(nameof(勾选触发), 枚举_勾选触发.左键);

    /// <summary>定义《文本位置》属性（图片与文本的相对位置）</summary>
    public static readonly StyledProperty<枚举_文本位置> 文本位置Property =
        AvaloniaProperty.Register<图文按钮, 枚举_文本位置>(nameof(文本位置), 枚举_文本位置.下);

    /// <summary>定义《文本对齐》属性（默认居中 = 旧行为；横向行一般用左对齐）</summary>
    public static readonly StyledProperty<TextAlignment> 文本对齐Property =
        AvaloniaProperty.Register<图文按钮, TextAlignment>(nameof(文本对齐), TextAlignment.Center);

    /// <summary>定义《副文本》属性（第二段，单行省略）</summary>
    public static readonly StyledProperty<string?> 副文本Property =
        AvaloniaProperty.Register<图文按钮, string?>(nameof(副文本));

    /// <summary>定义《副文本集》属性（第三段起，0..N 行）；与《副文本》同时设置时按「先副文本、再副文本集」渲染</summary>
    public static readonly StyledProperty<IReadOnlyList<string?>?> 副文本集Property =
        AvaloniaProperty.Register<图文按钮, IReadOnlyList<string?>?>(nameof(副文本集));

    /// <summary>定义《文本字号》属性（主文本字号；double.NaN = 沿用继承，即不设置 FontSize）</summary>
    public static readonly StyledProperty<double> 文本字号Property =
        AvaloniaProperty.Register<图文按钮, double>(nameof(文本字号), double.NaN);

    /// <summary>定义《副文本字号》属性（《副文本》与《副文本集》共用；double.NaN = 沿用继承，即不设置 FontSize）</summary>
    public static readonly StyledProperty<double> 副文本字号Property =
        AvaloniaProperty.Register<图文按钮, double>(nameof(副文本字号), 12d);

    /// <summary>定义《副文本透明度》属性（《副文本》与《副文本集》共用）</summary>
    public static readonly StyledProperty<double> 副文本透明度Property =
        AvaloniaProperty.Register<图文按钮, double>(nameof(副文本透明度), 0.6d);

    /// <summary>定义《勾选指示器位置》属性（图片内四角默认右下；图片外两侧）</summary>
    public static readonly StyledProperty<枚举_勾选指示器位置> 勾选指示器位置Property =
        AvaloniaProperty.Register<图文按钮, 枚举_勾选指示器位置>(nameof(勾选指示器位置), 枚举_勾选指示器位置.右下);

    /// <summary>定义《勾选指示器内容》属性（任意控件；为空时用内置勾选角标，内容以本控件为 DataContext）</summary>
    public static readonly StyledProperty<object?> 勾选指示器内容Property =
        AvaloniaProperty.Register<图文按钮, object?>(nameof(勾选指示器内容));

    /// <summary>定义《勾选指示器边距》属性（默认 0,0,6,6 = 贴所选角的边距）</summary>
    public static readonly StyledProperty<Thickness> 勾选指示器边距Property =
        AvaloniaProperty.Register<图文按钮, Thickness>(nameof(勾选指示器边距), new Thickness(0, 0, 6, 6));

    /// <summary>定义《徽章类型》属性</summary>
    public static readonly StyledProperty<枚举_徽章类型> 徽章类型Property =
        AvaloniaProperty.Register<图文按钮, 枚举_徽章类型>(nameof(徽章类型), 枚举_徽章类型.无);

    /// <summary>定义《徽章数值》属性（数字徽章用，超 99 显示 99+）</summary>
    public static readonly StyledProperty<int> 徽章数值Property =
        AvaloniaProperty.Register<图文按钮, int>(nameof(徽章数值));

    /// <summary>定义《显示勾选角标》属性（选择模式下选中时是否显示右下角勾选角标）</summary>
    public static readonly StyledProperty<bool> 显示勾选角标Property =
        AvaloniaProperty.Register<图文按钮, bool>(nameof(显示勾选角标), true);

    /// <summary>定义《选中效果》属性（描边 / 背景 / 两者 / 实心背景）</summary>
    public static readonly StyledProperty<枚举_选中效果> 选中效果Property =
        AvaloniaProperty.Register<图文按钮, 枚举_选中效果>(nameof(选中效果), 枚举_选中效果.描边加背景);

    /// <summary>定义《选中颜色》属性（选中描边与背景色；背景默认同色 12% 透明，《选中效果》为实心背景时取原色）</summary>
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

    /// <summary>
    /// 矢量图标几何
    /// <para>显示优先级：本属性非空 → 只显示图标（图片槽里的 Path），《图片》与《动图》一并隐藏；本属性为空 → 《动图》非空则显示动图；再为空才显示《图片》（三者互斥）</para>
    /// <para>尺寸沿用《图片宽度》/《图片高度》；Stretch 固定 Uniform（图标等比完整显示、不裁剪，不跟随《图片缩放》）；形状裁剪、边距与居中沿用《图片形状》/《图片圆角》/《图片边距》</para>
    /// </summary>
    public Geometry? 图标几何
    {
        get => GetValue(图标几何Property);
        set => SetValue(图标几何Property, value);
    }

    /// <summary>
    /// 图标填充刷子
    /// <para>为 null 时取控件 Foreground（随主题、选中态与使用方设置自动跟随，不写死颜色）</para>
    /// </summary>
    public IBrush? 图标刷子
    {
        get => GetValue(图标刷子Property);
        set => SetValue(图标刷子Property, value);
    }

    /// <summary>
    /// 图标实际填充刷子（派生值，由控件维护：《图标刷子》非空取它，为空取控件 Foreground）
    /// <para>模板只把这一个属性接到图标填充上，图标着色因此只有一处赋值、不依赖样式声明顺序；请勿直接赋值</para>
    /// </summary>
    public IBrush? 图标实际刷子
    {
        get => GetValue(图标实际刷子Property);
        set => SetValue(图标实际刷子Property, value);
    }

    /// <summary>图片槽底色（默认跟随主题 SemiColorFill0；纯图标工具条一般传 Transparent）</summary>
    public IBrush? 图片框背景
    {
        get => GetValue(图片框背景Property);
        set => SetValue(图片框背景Property, value);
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

    /// <summary>是否选中（选择模式；合一模式下即「选中 / 勾选」合并状态）</summary>
    public bool 是否选中
    {
        get => GetValue(是否选中Property);
        set => SetValue(是否选中Property, value);
    }

    /// <summary>是否勾选（分离模式下的业务勾选态；合一模式下与《是否选中》互为镜像）</summary>
    public bool 是否勾选
    {
        get => GetValue(是否勾选Property);
        set => SetValue(是否勾选Property, value);
    }

    /// <summary>勾选与选中合一（默认 true = 一个状态；false = 各自独立，控件按《勾选触发》只翻转勾选）</summary>
    public bool 勾选与选中合一
    {
        get => GetValue(勾选与选中合一Property);
        set => SetValue(勾选与选中合一Property, value);
    }

    /// <summary>勾选触发：左键（默认）/ 右键 / 无</summary>
    public 枚举_勾选触发 勾选触发
    {
        get => GetValue(勾选触发Property);
        set => SetValue(勾选触发Property, value);
    }

    /// <summary>文本位置：下（默认）/ 上 / 左 / 右</summary>
    public 枚举_文本位置 文本位置
    {
        get => GetValue(文本位置Property);
        set => SetValue(文本位置Property, value);
    }

    /// <summary>文本对齐（默认居中；横向行一般用左对齐）</summary>
    public TextAlignment 文本对齐
    {
        get => GetValue(文本对齐Property);
        set => SetValue(文本对齐Property, value);
    }

    /// <summary>第二段文本（单行省略）</summary>
    public string? 副文本
    {
        get => GetValue(副文本Property);
        set => SetValue(副文本Property, value);
    }

    /// <summary>第三段起（0..N 行，与《副文本》同字号同透明度）</summary>
    public IReadOnlyList<string?>? 副文本集
    {
        get => GetValue(副文本集Property);
        set => SetValue(副文本集Property, value);
    }

    /// <summary>主文本字号（默认 double.NaN = 沿用继承，即不设置 FontSize）</summary>
    public double 文本字号
    {
        get => GetValue(文本字号Property);
        set => SetValue(文本字号Property, value);
    }

    /// <summary>副文本字号（默认 12；double.NaN = 沿用继承，不设置 FontSize；单行《副文本》与多行《副文本集》同受此值控制）</summary>
    public double 副文本字号
    {
        get => GetValue(副文本字号Property);
        set => SetValue(副文本字号Property, value);
    }

    /// <summary>副文本透明度（默认 0.6）</summary>
    public double 副文本透明度
    {
        get => GetValue(副文本透明度Property);
        set => SetValue(副文本透明度Property, value);
    }

    /// <summary>勾选指示器位置：右下（默认）/ 右上 / 左上 / 左下 / 图片外左 / 图片外右</summary>
    public 枚举_勾选指示器位置 勾选指示器位置
    {
        get => GetValue(勾选指示器位置Property);
        set => SetValue(勾选指示器位置Property, value);
    }

    /// <summary>勾选指示器内容（任意控件；为空时用内置勾选角标）</summary>
    public object? 勾选指示器内容
    {
        get => GetValue(勾选指示器内容Property);
        set => SetValue(勾选指示器内容Property, value);
    }

    /// <summary>勾选指示器边距（默认 0,0,6,6）</summary>
    public Thickness 勾选指示器边距
    {
        get => GetValue(勾选指示器边距Property);
        set => SetValue(勾选指示器边距Property, value);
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

    /// <summary>选中效果：描边加背景（默认）/ 仅描边 / 仅背景 / 实心背景</summary>
    public 枚举_选中效果 选中效果
    {
        get => GetValue(选中效果Property);
        set => SetValue(选中效果Property, value);
    }

    /// <summary>选中颜色（描边色；背景取同色 12% 透明，实心背景档取原色全不透明）</summary>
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

    private Grid? _行;
    private Grid? _内容堆;
    private Panel? _图片区;
    private StackPanel? _文本堆;
    private TextBlock? _主文本;
    private TextBlock? _副文本;
    private ItemsControl? _副文本集;
    private ContentControl? _图内指示器;
    private ContentControl? _外指示器;
    private Border? _内置角标;
    private Border? _图片框;
    private Image? _静态图;
    private GifImage? _动图控件;
    private Path? _图标;
    private Border? _徽章数字;
    private TextBlock? _徽章文本;
    private Border? _红点;
    private bool _若同步状态中;

    static 图文按钮()
    {
        图片Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        动图Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        图片宽度Property.Changed.AddClassHandler<图文按钮>((控件, _) =>
        {
            控件.更新图片外观();
            控件.更新布局();
        });
        图片高度Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        图片形状Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        图片圆角Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        图标几何Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图片外观());
        图标刷子Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图标刷子());
        徽章类型Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新徽章());
        徽章数值Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新徽章());
        徽章底色Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新徽章());
        启用选择Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新选择态());
        是否选中Property.Changed.AddClassHandler<图文按钮>((控件, 参数) => 控件.当选中变化(参数.GetNewValue<bool>()));
        是否勾选Property.Changed.AddClassHandler<图文按钮>((控件, 参数) => 控件.当勾选变化(参数.GetNewValue<bool>()));
        勾选与选中合一Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.当合一切换());
        文本位置Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新布局());
        图文间距Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新布局());
        副文本Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新文本外观());
        副文本集Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新文本外观());
        文本字号Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新文本外观());
        副文本字号Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新文本外观());
        ForegroundProperty.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新图标刷子());
        勾选指示器位置Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新指示器());
        勾选指示器内容Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新指示器());
        勾选指示器边距Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新指示器());
        显示勾选角标Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新指示器());
        选中效果Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新选择态());
        选中颜色Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新选择态());
        角标底色Property.Changed.AddClassHandler<图文按钮>((控件, _) => 控件.更新指示器());
    }

    /// <summary>
    /// 点击：左键触发勾选时先翻转状态，再触发 Click（订阅方读到的即新状态）
    /// </summary>
    protected override void OnClick()
    {
        if (勾选触发 == 枚举_勾选触发.左键)
            切换勾选();

        base.OnClick();
    }

    /// <summary>
    /// 右键：只有《勾选触发》为右键时接管（翻转状态并吞掉事件），其余情况一律不碰（留给使用方做上下文菜单等）
    /// </summary>
    protected override void OnPointerPressed(PointerPressedEventArgs 参数)
    {
        base.OnPointerPressed(参数);

        if (勾选触发 != 枚举_勾选触发.右键)
            return;

        if (!参数.GetCurrentPoint(this).Properties.IsRightButtonPressed)
            return;

        切换勾选();
        参数.Handled = true;
    }

    /// <summary>
    /// 翻转勾选：合一模式下翻「选中 / 勾选」合并状态，分离模式下只翻《是否勾选》；未启用选择时不翻转
    /// </summary>
    private void 切换勾选()
    {
        if (!启用选择)
            return;

        if (勾选与选中合一)
            是否选中 = !是否选中;
        else
            是否勾选 = !是否勾选;
    }

    /// <summary>《是否选中》变化：合一模式下镜像《是否勾选》，并刷新视觉</summary>
    private void 当选中变化(bool 新值)
    {
        if (勾选与选中合一)
            同步合一状态(新值);

        更新选择态();
    }

    /// <summary>《是否勾选》变化：合一模式下镜像《是否选中》，并刷新指示器</summary>
    private void 当勾选变化(bool 新值)
    {
        if (勾选与选中合一)
            同步合一状态(新值);

        更新指示器();
    }

    /// <summary>《勾选与选中合一》切换：开启时以《是否选中》为准同步两者</summary>
    private void 当合一切换()
    {
        if (勾选与选中合一)
            同步合一状态(是否选中);

        更新指示器();
    }

    /// <summary>合一模式下让两个状态保持一致（带重入保护）</summary>
    private void 同步合一状态(bool 值)
    {
        if (_若同步状态中)
            return;

        _若同步状态中 = true;
        try
        {
            if (是否选中 != 值)
                是否选中 = 值;

            if (是否勾选 != 值)
                是否勾选 = 值;
        }
        finally
        {
            _若同步状态中 = false;
        }
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _行 = e.NameScope.Find<Grid>("PART_行");
        _内容堆 = e.NameScope.Find<Grid>("PART_内容堆");
        _图片区 = e.NameScope.Find<Panel>("PART_图片区");
        _文本堆 = e.NameScope.Find<StackPanel>("PART_文本堆");
        _主文本 = e.NameScope.Find<TextBlock>("PART_主文本");
        _副文本 = e.NameScope.Find<TextBlock>("PART_副文本");
        _副文本集 = e.NameScope.Find<ItemsControl>("PART_副文本集");
        _图内指示器 = e.NameScope.Find<ContentControl>("PART_图内指示器");
        _外指示器 = e.NameScope.Find<ContentControl>("PART_外指示器");
        _图片框 = e.NameScope.Find<Border>("PART_图片框");
        _静态图 = e.NameScope.Find<Image>("PART_静态图");
        _动图控件 = e.NameScope.Find<GifImage>("PART_动图");
        _图标 = e.NameScope.Find<Path>("PART_图标");
        _徽章数字 = e.NameScope.Find<Border>("PART_徽章数字");
        _徽章文本 = e.NameScope.Find<TextBlock>("PART_徽章文本");
        _红点 = e.NameScope.Find<Border>("PART_红点");

        // 指示器内容以本控件为 DataContext：使用方在里面可直接写 {Binding 是否选中} / {Binding 是否勾选}
        if (_图内指示器 != null)
            _图内指示器.DataContext = this;

        if (_外指示器 != null)
            _外指示器.DataContext = this;

        更新图片外观();
        更新图标刷子();
        更新徽章();
        更新布局();
        更新文本外观();
        更新选择态();
    }

    /// <summary>
    /// 更新图片槽：三通道互斥显示（《图标几何》→《动图》→《图片》）+ 四形状裁剪与尺寸换算
    /// <para>图标、动图、静态图共用同一个图片槽，因此尺寸、圆角、边距与居中规则三者完全一致</para>
    /// <para>必需部件只有《图片框》/ 《静态图》/ 《动图》；PART_图标 可选，缺失时仅不渲染矢量图标，尺寸、圆角、裁剪、显隐与图片源照常更新</para>
    /// </summary>
    private void 更新图片外观()
    {
        if (_图片框 == null || _静态图 == null || _动图控件 == null)
            return;

        bool 有图标 = 图标几何 != null;
        bool 有动图 = !有图标 && 动图 != null;
        bool 有静态 = !有图标 && !有动图 && 图片 != null;

        if (_图标 != null)
            _图标.IsVisible = 有图标;

        _静态图.Source = 图片;
        _静态图.IsVisible = 有静态;

        _动图控件.Source = 动图;
        _动图控件.IsVisible = 有动图;

        _图片框.IsVisible = 有图标 || 有动图 || 图片 != null;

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
    /// 更新选择态：伪类（供主题与使用方自定义样式）+ 选中描边 / 背景 + 勾选指示器
    /// <para>《选中效果》= 实心背景时另打「选中实心」伪类，由主题触发器把图片槽一起填成选中颜色，形成整块高亮</para>
    /// </summary>
    private void 更新选择态()
    {
        PseudoClasses.Set(":checked", 是否选中);
        PseudoClasses.Set(":selectable", 启用选择);
        PseudoClasses.Set(":选中实心", 是否选中 && 选中效果 == 枚举_选中效果.实心背景);

        if (是否选中 && 选中颜色 != null && 选中效果 != 枚举_选中效果.无)
        {
            if (选中效果 is 枚举_选中效果.仅背景 or 枚举_选中效果.实心背景)
                ClearValue(BorderBrushProperty);
            else
                BorderBrush = 选中颜色;

            if (选中效果 == 枚举_选中效果.仅描边)
                ClearValue(BackgroundProperty);
            else if (选中效果 == 枚举_选中效果.实心背景)
                Background = 选中颜色;
            else
                Background = 取半透明画刷(选中颜色);
        }
        else
        {
            ClearValue(BorderBrushProperty);
            ClearValue(BackgroundProperty);
        }

        更新指示器();
    }

    /// <summary>
    /// 更新布局：文本位置决定内容堆的排列与文本区宽度
    /// <para>竖向（下 / 上）：文本区宽 = 图片宽度（旧行为）；横向（左 / 右）：文本区自适应剩余空间，不额外撑宽</para>
    /// </summary>
    private void 更新布局()
    {
        if (_内容堆 == null || _图片区 == null || _文本堆 == null)
            return;

        bool 横向 = 文本位置 is 枚举_文本位置.左 or 枚举_文本位置.右;

        _内容堆.RowSpacing = 横向 ? 0 : 图文间距;
        _内容堆.ColumnSpacing = 横向 ? 图文间距 : 0;

        if (横向)
        {
            bool 图片在左 = 文本位置 == 枚举_文本位置.左;

            _内容堆.ColumnDefinitions = new ColumnDefinitions(图片在左 ? "Auto,*" : "*,Auto");

            Grid.SetRow(_图片区, 0);
            Grid.SetRow(_文本堆, 0);
            Grid.SetColumn(_图片区, 图片在左 ? 0 : 1);
            Grid.SetColumn(_文本堆, 图片在左 ? 1 : 0);

            _图片区.HorizontalAlignment = HorizontalAlignment.Center;
            _图片区.VerticalAlignment = VerticalAlignment.Center;
            _文本堆.Width = double.NaN;
            _文本堆.HorizontalAlignment = HorizontalAlignment.Stretch;
            _文本堆.VerticalAlignment = VerticalAlignment.Center;
        }
        else
        {
            bool 图片在上 = 文本位置 == 枚举_文本位置.下;

            _内容堆.ColumnDefinitions = new ColumnDefinitions("Auto,*");

            Grid.SetColumn(_图片区, 0);
            Grid.SetColumn(_文本堆, 0);
            Grid.SetRow(_图片区, 图片在上 ? 0 : 1);
            Grid.SetRow(_文本堆, 图片在上 ? 1 : 0);

            _图片区.HorizontalAlignment = HorizontalAlignment.Center;
            _图片区.VerticalAlignment = VerticalAlignment.Top;
            _文本堆.Width = 图片宽度;
            _文本堆.HorizontalAlignment = HorizontalAlignment.Center;
            _文本堆.VerticalAlignment = VerticalAlignment.Top;
        }

        更新指示器();
    }

    /// <summary>
    /// 更新文本外观：主文本取《文本字号》、副文本与副文本集取《副文本字号》（两处均为 NaN 时清空字号沿用继承）
    /// <para>副文本集是行容器，字号交给容器继承，单行与多行因此得到同一个字号</para>
    /// </summary>
    private void 更新文本外观()
    {
        if (_主文本 != null)
            应用字号(_主文本, 文本字号);

        if (_副文本 != null)
            应用字号(_副文本, 副文本字号);

        if (_副文本集 != null)
            应用字号(_副文本集, 副文本字号);

        if (_副文本 == null || _副文本集 == null)
            return;

        _副文本.IsVisible = !string.IsNullOrEmpty(副文本);
        _副文本集.IsVisible = 副文本集 is { Count: > 0 };
    }

    /// <summary>
    /// 应用字号：为 double.NaN 时清空字号属性（沿用继承值），否则赋值（NaN 不是合法的 FontSize）
    /// <para>字号是可继承属性，作用于文本行容器即可把同一个字号带给容器里的每一行</para>
    /// </summary>
    private static void 应用字号(Control 目标, double 字号)
    {
        if (double.IsNaN(字号))
            目标.ClearValue(TextElement.FontSizeProperty);
        else
            目标.SetValue(TextElement.FontSizeProperty, 字号);
    }

    /// <summary>
    /// 更新图标刷子：《图标刷子》与控件 Foreground 合成《图标实际刷子》（图标填充的唯一来源，无样式先后依赖）
    /// <para>《图标刷子》为空时另打上「图标随前景」伪类，供使用方自定义样式识别当前处于跟随态</para>
    /// </summary>
    private void 更新图标刷子()
    {
        IBrush? 实际刷子 = 图标刷子 ?? Foreground;

        if (!Equals(图标实际刷子, 实际刷子))
            图标实际刷子 = 实际刷子;

        PseudoClasses.Set(":图标随前景", 图标刷子 == null);
    }

    /// <summary>
    /// 当前勾选态：合一模式下即《是否选中》（且要求《启用选择》，与旧行为一致）；分离模式下只看《是否勾选》
    /// </summary>
    private bool 取勾选态() => 勾选与选中合一 ? 启用选择 && 是否选中 : 是否勾选;

    /// <summary>
    /// 更新勾选指示器：显隐 + 内置角标 / 自定义内容 + 位置（图片内四角 / 图片外两侧）
    /// </summary>
    private void 更新指示器()
    {
        if (_图内指示器 == null || _外指示器 == null || _行 == null || _内容堆 == null)
            return;

        bool 可见 = 显示勾选角标 && 取勾选态();
        bool 图片外 = 勾选指示器位置 is 枚举_勾选指示器位置.图片外左 or 枚举_勾选指示器位置.图片外右;
        bool 贴右侧 = 勾选指示器位置 == 枚举_勾选指示器位置.图片外右;

        _图内指示器.IsVisible = 可见 && !图片外;
        _外指示器.IsVisible = 可见 && 图片外;
        _外指示器.Margin = 勾选指示器边距;

        if (勾选指示器位置 == 枚举_勾选指示器位置.右上)
        {
            _图内指示器.HorizontalAlignment = HorizontalAlignment.Right;
            _图内指示器.VerticalAlignment = VerticalAlignment.Top;
        }
        else if (勾选指示器位置 == 枚举_勾选指示器位置.左上)
        {
            _图内指示器.HorizontalAlignment = HorizontalAlignment.Left;
            _图内指示器.VerticalAlignment = VerticalAlignment.Top;
        }
        else if (勾选指示器位置 == 枚举_勾选指示器位置.左下)
        {
            _图内指示器.HorizontalAlignment = HorizontalAlignment.Left;
            _图内指示器.VerticalAlignment = VerticalAlignment.Bottom;
        }
        else
        {
            _图内指示器.HorizontalAlignment = HorizontalAlignment.Right;
            _图内指示器.VerticalAlignment = VerticalAlignment.Bottom;
        }

        _行.ColumnDefinitions = new ColumnDefinitions(图片外 && 贴右侧 ? "*,Auto" : "Auto,*");
        Grid.SetColumn(_外指示器, 图片外 && 贴右侧 ? 1 : 0);
        Grid.SetColumn(_内容堆, 图片外 && 贴右侧 ? 0 : 1);

        object 内容 = 勾选指示器内容 ?? 取内置角标();
        var 活跃 = 图片外 ? _外指示器 : _图内指示器;
        var 闲置 = 图片外 ? _图内指示器 : _外指示器;

        if (闲置.Content != null)
            闲置.Content = null;

        if (!ReferenceEquals(活跃.Content, 内容))
            活跃.Content = 内容;
    }

    /// <summary>
    /// 取内置勾选角标（20 圆 + 对勾；颜色取《角标底色》）
    /// </summary>
    private Border 取内置角标()
    {
        if (_内置角标 == null)
        {
            var 图标 = new PathIcon
            {
                Width = 12,
                Height = 12,
                Foreground = Brushes.White,
            };

            if (this.TryFindResource("SemiIconTick", out object? 资源) && 资源 is Geometry 几何)
                图标.Data = 几何;

            _内置角标 = new Border
            {
                Width = 20,
                Height = 20,
                CornerRadius = new CornerRadius(10),
                Child = 图标,
            };
        }

        _内置角标.Background = 角标底色;
        return _内置角标;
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
