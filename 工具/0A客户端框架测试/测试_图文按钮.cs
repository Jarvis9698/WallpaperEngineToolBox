using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using _壁纸引擎工具箱.扩展;
using _壁纸引擎工具箱.扩展.界面;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 《图文按钮》扩展回归：合一 / 分离两种状态模式、右键触发、横向布局与勾选指示器接线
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
}
