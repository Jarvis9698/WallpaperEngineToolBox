using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Labs.Gif;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using _壁纸引擎工具箱.扩展;
using _壁纸引擎工具箱.扩展.界面;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 《图文按钮》扩展回归：合一 / 分离两种状态模式、右键触发、横向布局与勾选指示器接线
/// <para>另覆盖《图标几何》三选一优先级、《图标刷子》缺省取前景色、两处字号（含 NaN = 沿用继承）与《选中效果》= 实心背景</para>
/// </summary>
public class 测试_图文按钮
{
    /// <summary>带主题链的窗口（Semi + Ursa + 框架资源字典），模板相关断言用</summary>
    private static Window 建带主题窗口()
    {
        var 窗口 = new Window { Width = 360, Height = 220 };
        窗口.Styles.Add(new Semi.Avalonia.SemiTheme());
        窗口.Styles.Add(new Ursa.Themes.Semi.UrsaSemiTheme());
        窗口.Resources.MergedDictionaries.Add(new ResourceInclude(new Uri("avares://壁纸引擎工具箱/"))
        {
            Source = new Uri("avares://壁纸引擎工具箱/0A客户端框架/核心/资源字典/核心资源字典.axaml"),
        });
        return 窗口;
    }

    private static string 可视诊断(Control 控件)
    {
        return $"可视子元素数={控件.GetVisualDescendants().Count()}，Bounds={控件.Bounds}，DesiredSize={控件.DesiredSize}";
    }

    /// <summary>取模板子元素（按名字）</summary>
    private static T? 取模板子元素<T>(Control 控件, string 名称) where T : Control
    {
        return 控件.GetVisualDescendants().OfType<T>().FirstOrDefault(项 => 项.Name == 名称);
    }

    /// <summary>取画刷颜色（非纯色返回默认值）</summary>
    private static Color 取颜色(IBrush? 画刷)
    {
        return 画刷 is ISolidColorBrush 纯色 ? 纯色.Color : default;
    }

    /// <summary>取《副文本集》已实现的每一行（行容器之下的全部 TextBlock）</summary>
    private static List<TextBlock> 取副文本集行(Control 控件)
    {
        var 集 = 取模板子元素<ItemsControl>(控件, "PART_副文本集");
        return 集 == null ? new List<TextBlock>() : 集.GetVisualDescendants().OfType<TextBlock>().ToList();
    }

    /// <summary>造一张不依赖渲染后端的静态图（DrawingImage 走几何绘制，不碰平台位图）</summary>
    private static IImage 建测试图()
    {
        return new DrawingImage(new GeometryDrawing
        {
            Geometry = Geometry.Parse("M0,0 L8,0 L8,8 Z"),
            Brush = Brushes.SlateGray,
        });
    }

    /// <summary>建好窗口、挂上控件并等模板应用（返回前 PART_行 已生成）</summary>
    private static Window 显示控件(图文按钮 控件)
    {
        var 窗口 = 建带主题窗口();
        窗口.Content = 控件;
        窗口.Show();
        Dispatcher.UIThread.RunJobs();

        测试等待.直到(() => 取模板子元素<Grid>(控件, "PART_行") != null,
            "图文按钮模板已应用（PART_行 已生成）", () => 可视诊断(控件));

        return 窗口;
    }

    [AvaloniaFact]
    public void 合一模式_两个状态互为镜像()
    {
        var 控件 = new 图文按钮();

        Assert.True(控件.勾选与选中合一);
        Assert.Equal(枚举_勾选触发.左键, 控件.勾选触发);

        控件.是否选中 = true;
        Assert.True(控件.是否勾选);

        控件.是否勾选 = false;
        Assert.False(控件.是否选中);
    }

    [AvaloniaFact]
    public void 分离模式_两个状态各自独立()
    {
        var 控件 = new 图文按钮 { 勾选与选中合一 = false };

        控件.是否选中 = true;
        Assert.False(控件.是否勾选);

        控件.是否勾选 = true;
        Assert.True(控件.是否选中);
    }

    [AvaloniaFact]
    public void 右键触发_翻转勾选而不碰选中()
    {
        var 窗口 = 建带主题窗口();
        var 控件 = new 图文按钮
        {
            启用选择 = true,
            勾选与选中合一 = false,
            勾选触发 = 枚举_勾选触发.右键,
            Width = 120,
            Height = 60,
            图片宽度 = 24,
            图片高度 = 24,
        };
        窗口.Content = 控件;
        窗口.Show();
        Dispatcher.UIThread.RunJobs();

        测试等待.直到(() => 控件.GetVisualDescendants().OfType<Grid>().Any(项 => 项.Name == "PART_行"),
            "图文按钮模板已应用（PART_行 已生成）", () => 可视诊断(控件));
        测试等待.直到(() => 控件.TranslatePoint(new Point(60, 20), 窗口) != null,
            "图文按钮已完成坐标变换（控件坐标可映射到窗口）", () => 可视诊断(控件));

        // 模板必须已应用（无模板时控件没有可命中的尺寸）
        Assert.NotNull(控件.GetVisualDescendants().OfType<Grid>().FirstOrDefault(项 => 项.Name == "PART_行"));

        var 点 = 控件.TranslatePoint(new Point(60, 20), 窗口)!.Value;

        窗口.MouseDown(点, MouseButton.Right, RawInputModifiers.RightMouseButton);
        窗口.MouseUp(点, MouseButton.Right, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.True(控件.是否勾选);
        Assert.False(控件.是否选中);

        窗口.MouseDown(点, MouseButton.Left, RawInputModifiers.LeftMouseButton);
        窗口.MouseUp(点, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.True(控件.是否勾选);
        Assert.False(控件.是否选中);

        窗口.Close();
    }

    [AvaloniaFact]
    public void 模板_横向布局自适应且指示器接线正确()
    {
        var 窗口 = 建带主题窗口();
        var 复选框 = new CheckBox();
        var 控件 = new 图文按钮
        {
            文本 = "很长的标题文本内容，用来验证横向布局不会被文本撑宽",
            副文本 = "3026680859",
            副文本集 = new List<string?> { "2026-08-21 19:55" },
            文本位置 = 枚举_文本位置.左,
            图片宽度 = 44,
            图片高度 = 44,
            勾选与选中合一 = false,
            勾选指示器位置 = 枚举_勾选指示器位置.图片外左,
            勾选指示器内容 = 复选框,
        };
        窗口.Content = 控件;
        窗口.Show();
        Dispatcher.UIThread.RunJobs();

        测试等待.直到(() => 控件.GetVisualDescendants().OfType<StackPanel>().Any(项 => 项.Name == "PART_文本堆")
                && 控件.GetVisualDescendants().OfType<ContentControl>().Any(项 => 项.Name == "PART_外指示器")
                && 控件.GetVisualDescendants().OfType<ItemsControl>().Any(项 => 项.Name == "PART_副文本集"),
            "图文按钮模板已应用（文本堆 / 外指示器 / 副文本集 已生成）", () => 可视诊断(控件));

        var 文本堆 = 控件.GetVisualDescendants().OfType<StackPanel>().FirstOrDefault(项 => 项.Name == "PART_文本堆");
        var 外指示器 = 控件.GetVisualDescendants().OfType<ContentControl>().FirstOrDefault(项 => 项.Name == "PART_外指示器");
        var 副文本集 = 控件.GetVisualDescendants().OfType<ItemsControl>().FirstOrDefault(项 => 项.Name == "PART_副文本集");

        Assert.NotNull(文本堆);
        Assert.True(double.IsNaN(文本堆!.Width));
        Assert.Equal(HorizontalAlignment.Stretch, 文本堆.HorizontalAlignment);
        Assert.NotNull(副文本集);
        Assert.True(副文本集!.IsVisible);

        Assert.NotNull(外指示器);
        Assert.False(外指示器!.IsVisible);
        Assert.True(控件.DesiredSize.Width <= 窗口.Width);

        控件.是否勾选 = true;
        Dispatcher.UIThread.RunJobs();

        Assert.True(外指示器.IsVisible);
        Assert.Same(复选框, 外指示器.Content);

        窗口.Close();
    }

    [AvaloniaFact]
    public void 图标几何_优先显示并隐藏图片与动图_置空后逐级回落()
    {
        var 控件 = new 图文按钮
        {
            图标几何 = Geometry.Parse("M0,0 L10,0 L10,10 Z"),
            图片 = 建测试图(),
            动图 = new 动图文件源("avares://壁纸引擎工具箱/资源/示例图/动图示例.gif"),
            图片宽度 = 24,
            图片高度 = 24,
        };

        var 窗口 = 显示控件(控件);

        var 图标 = 取模板子元素<Avalonia.Controls.Shapes.Path>(控件, "PART_图标");
        var 静态图 = 取模板子元素<Image>(控件, "PART_静态图");
        var 动图控件 = 取模板子元素<GifImage>(控件, "PART_动图");

        Assert.NotNull(图标);
        Assert.NotNull(静态图);
        Assert.NotNull(动图控件);

        Assert.True(图标!.IsVisible);
        Assert.False(静态图!.IsVisible);
        Assert.False(动图控件!.IsVisible);

        控件.图标几何 = null;
        Dispatcher.UIThread.RunJobs();

        Assert.False(图标.IsVisible);
        Assert.False(静态图.IsVisible);
        Assert.True(动图控件.IsVisible);

        控件.动图 = null;
        Dispatcher.UIThread.RunJobs();

        Assert.False(图标.IsVisible);
        Assert.False(动图控件.IsVisible);
        Assert.True(静态图.IsVisible);

        窗口.Close();
    }

    [AvaloniaFact]
    public void 图标刷子_缺省跟随控件前景色_显式设置优先()
    {
        var 控件 = new 图文按钮
        {
            图标几何 = Geometry.Parse("M0,0 L10,0 L10,10 Z"),
            图片宽度 = 24,
            图片高度 = 24,
        };

        var 窗口 = 显示控件(控件);

        var 图标 = 取模板子元素<Avalonia.Controls.Shapes.Path>(控件, "PART_图标");
        Assert.NotNull(图标);
        Assert.Null(控件.图标刷子);

        测试等待.直到(() => 图标!.Fill != null && 取颜色(图标.Fill) == 取颜色(控件.Foreground),
            "图标刷子为 null 时 Path 的填充取控件前景色", () => $"Fill={图标!.Fill}，Foreground={控件.Foreground}");

        控件.Foreground = new SolidColorBrush(Colors.OrangeRed);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Colors.OrangeRed, 取颜色(图标.Fill));

        控件.图标刷子 = new SolidColorBrush(Colors.SeaGreen);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Colors.SeaGreen, 取颜色(图标.Fill));

        控件.图标刷子 = null;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Colors.OrangeRed, 取颜色(图标.Fill));

        窗口.Close();
    }

    [AvaloniaFact]
    public void 文本字号_设定时覆盖继承_NaN时沿用继承()
    {
        var 控件 = new 图文按钮
        {
            文本 = "主文本",
            图片宽度 = 24,
            图片高度 = 24,
            FontSize = 20,
        };

        var 窗口 = 显示控件(控件);

        var 主文本 = 取模板子元素<TextBlock>(控件, "PART_主文本");
        Assert.NotNull(主文本);
        Assert.True(double.IsNaN(控件.文本字号));
        Assert.Equal(20, 主文本!.FontSize);

        控件.文本字号 = 18;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(18, 主文本.FontSize);
        Assert.Equal(12, 取模板子元素<TextBlock>(控件, "PART_副文本")!.FontSize);

        控件.文本字号 = double.NaN;
        Dispatcher.UIThread.RunJobs();

        测试等待.直到(() => 主文本.FontSize == 20,
            "文本字号回到 NaN 后主文本沿用继承字号", () => $"FontSize={主文本.FontSize}");
        Assert.False(double.IsNaN(主文本.FontSize));

        窗口.Close();
    }

    [AvaloniaFact]
    public void 副文本字号与透明度_同时作用于单行与多行()
    {
        var 控件 = new 图文按钮
        {
            文本 = "主文本",
            副文本 = "第二段",
            副文本集 = new List<string?> { "第三段", "第四段" },
            副文本字号 = 18,
            副文本透明度 = 0.42,
            图片宽度 = 24,
            图片高度 = 24,
        };

        var 窗口 = 显示控件(控件);

        var 单行 = 取模板子元素<TextBlock>(控件, "PART_副文本");
        Assert.NotNull(单行);
        Assert.Equal(18, 单行!.FontSize);
        Assert.Equal(0.42, 单行.Opacity, 3);

        测试等待.直到(() => 取副文本集行(控件).Count == 2,
            "副文本集两行已实现", () => $"行数={取副文本集行(控件).Count}");

        var 多行 = 取副文本集行(控件);
        Assert.Equal(2, 多行.Count);
        Assert.All(多行, 行 => Assert.Equal(18, 行.FontSize));
        Assert.All(多行, 行 => Assert.Equal(0.42, 行.Opacity, 3));

        窗口.Close();
    }

    [AvaloniaFact]
    public void 副文本字号_模板应用后修改应即时生效()
    {
        var 控件 = new 图文按钮
        {
            文本 = "主文本",
            副文本 = "第二段",
            副文本集 = new List<string?> { "第三段", "第四段" },
            图片宽度 = 24,
            图片高度 = 24,
        };

        var 窗口 = 显示控件(控件);

        var 单行 = 取模板子元素<TextBlock>(控件, "PART_副文本");
        Assert.NotNull(单行);
        Assert.Equal(12, 单行!.FontSize);

        测试等待.直到(() => 取副文本集行(控件).Count == 2,
            "副文本集两行已实现", () => $"行数={取副文本集行(控件).Count}");

        控件.副文本字号 = 30;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(30, 单行.FontSize);
        Assert.All(取副文本集行(控件), 行 => Assert.Equal(30, 行.FontSize));

        窗口.Close();
    }

    [AvaloniaFact]
    public void 字号NaN_不写入非法字号且全部沿用继承()
    {
        var 控件 = new 图文按钮
        {
            文本 = "主文本",
            副文本 = "第二段",
            副文本集 = new List<string?> { "第三段" },
            文本字号 = double.NaN,
            副文本字号 = double.NaN,
            FontSize = 17,
            图片宽度 = 24,
            图片高度 = 24,
        };

        var 窗口 = 显示控件(控件);

        测试等待.直到(() => 取副文本集行(控件).Count == 1,
            "副文本集一行已实现", () => $"行数={取副文本集行(控件).Count}");

        var 主文本 = 取模板子元素<TextBlock>(控件, "PART_主文本")!;
        var 单行 = 取模板子元素<TextBlock>(控件, "PART_副文本")!;
        var 多行 = 取副文本集行(控件);

        Assert.False(double.IsNaN(主文本.FontSize));
        Assert.False(double.IsNaN(单行.FontSize));
        Assert.All(多行, 行 => Assert.False(double.IsNaN(行.FontSize)));

        Assert.Equal(17, 主文本.FontSize);
        Assert.Equal(17, 单行.FontSize);
        Assert.All(多行, 行 => Assert.Equal(17, 行.FontSize));

        窗口.Close();
    }

    [AvaloniaFact]
    public void 选中实心背景_图片框填实且无描边_其余档位回归()
    {
        var 选中颜色 = new SolidColorBrush(Colors.MediumBlue);
        var 控件 = new 图文按钮
        {
            图标几何 = Geometry.Parse("M0,0 L10,0 L10,10 Z"),
            图片宽度 = 24,
            图片高度 = 24,
            启用选择 = true,
            选中效果 = 枚举_选中效果.实心背景,
            选中颜色 = 选中颜色,
        };

        var 窗口 = 显示控件(控件);

        var 图片框 = 取模板子元素<Border>(控件, "PART_图片框");
        Assert.NotNull(图片框);
        Assert.NotSame(选中颜色, 图片框!.Background);

        控件.是否选中 = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Same(选中颜色, 控件.Background);
        Assert.Equal(byte.MaxValue, 取颜色(控件.Background).A);
        Assert.Same(选中颜色, 图片框.Background);
        Assert.Equal(0, 取颜色(控件.BorderBrush).A);

        控件.选中效果 = 枚举_选中效果.仅背景;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, 取颜色(控件.BorderBrush).A);
        Assert.Equal(0.12, ((ISolidColorBrush)控件.Background!).Opacity, 3);
        Assert.NotSame(选中颜色, 图片框.Background);

        控件.选中效果 = 枚举_选中效果.仅描边;
        Dispatcher.UIThread.RunJobs();

        Assert.Same(选中颜色, 控件.BorderBrush);
        Assert.Equal(0, 取颜色(控件.Background).A);
        Assert.NotSame(选中颜色, 图片框.Background);

        窗口.Close();
    }

    [AvaloniaFact]
    public void 未设图标几何_静态图可见且图标不占位()
    {
        var 控件 = new 图文按钮
        {
            图片 = 建测试图(),
            图片宽度 = 40,
            图片高度 = 32,
        };

        var 窗口 = 显示控件(控件);

        var 图标 = 取模板子元素<Avalonia.Controls.Shapes.Path>(控件, "PART_图标");
        var 静态图 = 取模板子元素<Image>(控件, "PART_静态图");
        var 图片框 = 取模板子元素<Border>(控件, "PART_图片框");
        var 副文本 = 取模板子元素<TextBlock>(控件, "PART_副文本");

        Assert.NotNull(图标);
        Assert.NotNull(静态图);
        Assert.NotNull(图片框);
        Assert.NotNull(副文本);

        Assert.Null(控件.图标几何);
        Assert.False(图标!.IsVisible);
        Assert.Equal(new Size(0, 0), 图标.DesiredSize);

        Assert.True(静态图!.IsVisible);
        Assert.Equal(Stretch.UniformToFill, 静态图.Stretch);

        测试等待.直到(() => 图片框!.Bounds.Size == new Size(40, 32),
            "图片框尺寸等于《图片宽度》×《图片高度》", () => $"Bounds={图片框!.Bounds}，DesiredSize={图片框.DesiredSize}");
        Assert.Equal(new Size(40, 32), 图片框!.Bounds.Size);

        Assert.Equal(12, 副文本!.FontSize);

        窗口.Close();
    }

    [AvaloniaFact]
    public void 图片框背景_默认取主题且覆写生效()
    {
        var 控件 = new 图文按钮
        {
            图片 = 建测试图(),
            图片宽度 = 24,
            图片高度 = 24,
        };

        var 窗口 = 显示控件(控件);

        var 图片框 = 取模板子元素<Border>(控件, "PART_图片框");
        Assert.NotNull(图片框);

        测试等待.直到(() => 图片框!.Background != null,
            "图片框背景默认取主题填充色",
            () => $"Background={图片框!.Background}，控件属性={控件.图片框背景}");
        Assert.Equal(取颜色(控件.图片框背景), 取颜色(图片框!.Background));

        控件.图片框背景 = Brushes.Transparent;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Colors.Transparent, 取颜色(图片框.Background));

        窗口.Close();
    }
}

