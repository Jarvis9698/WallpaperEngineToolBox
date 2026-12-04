using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using _壁纸引擎工具箱.扩展.界面;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 《可选文本块》回归：命中区域覆盖整个控件矩形
/// <para>行间空隙、文字下方的空白都能起选；只有控件之外才不响应</para>
/// </summary>
public class 测试_可选文本块
{
    private const string 测试文本 = "第一行文字内容足够长以便观察\n第二行文字内容足够长\n第三行文字内容";

    private static (Window 窗口, 可选文本块 块) 建块()
    {
        var 块 = new 可选文本块
        {
            Text = 测试文本,
            FontSize = 20,
            Width = 420,
            Height = 160,
            TextWrapping = TextWrapping.NoWrap,
        };
        var 窗口 = new Window { Width = 420, Height = 160, Content = 块 };
        窗口.Show();
        Dispatcher.UIThread.RunJobs();

        测试等待.直到(() => 块.TextLayout != null && 块.Bounds.Height > 0,
            "可选文本块已完成文本布局且有实际高度", () => 布局诊断(块));

        return (窗口, 块);
    }

    private static string 布局诊断(可选文本块 块)
    {
        string 布局 = 块.TextLayout == null ? "空" : $"行数 {块.TextLayout.TextLines.Count}，高 {块.TextLayout.Height}";

        return $"文本布局={布局}，Bounds={块.Bounds}，IsVisible={块.IsVisible}";
    }

    private static void 拖动(Window 窗口, 可选文本块 块, Point 起点, Point 终点)
    {
        var 窗口起点 = 块.TranslatePoint(起点, 窗口)!.Value;
        var 窗口终点 = 块.TranslatePoint(终点, 窗口)!.Value;

        窗口.MouseDown(窗口起点, MouseButton.Left, RawInputModifiers.LeftMouseButton);
        窗口.MouseMove(窗口终点, RawInputModifiers.LeftMouseButton);
        窗口.MouseUp(窗口终点, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void 文字上按下拖动_应产生选区()
    {
        var (窗口, 块) = 建块();

        拖动(窗口, 块, new Point(12, 12), new Point(300, 74));

        Assert.NotEqual(块.SelectionStart, 块.SelectionEnd);
        窗口.Close();
    }

    [AvaloniaFact]
    public void 行间空隙按下拖动_应产生选区()
    {
        var (窗口, 块) = 建块();

        var 布局 = 块.TextLayout!;
        double 行高 = 布局.Height / 布局.TextLines.Count;
        double 空隙Y = 行高 + 1;

        拖动(窗口, 块, new Point(60, 空隙Y), new Point(300, 74));

        Assert.NotEqual(块.SelectionStart, 块.SelectionEnd);
        窗口.Close();
    }

    [AvaloniaFact]
    public void 文字下方空白按下并向上拖动_应产生选区()
    {
        var (窗口, 块) = 建块();

        拖动(窗口, 块, new Point(16, 块.Bounds.Height - 6), new Point(16, 14));

        Assert.NotEqual(块.SelectionStart, 块.SelectionEnd);
        窗口.Close();
    }

    [AvaloniaFact]
    public void 若允许框选为假_按下拖动不产生选区()
    {
        var (窗口, 块) = 建块();
        块.若允许框选 = false;

        拖动(窗口, 块, new Point(12, 12), new Point(300, 74));

        Assert.Equal(块.SelectionStart, 块.SelectionEnd);
        窗口.Close();
    }
}
