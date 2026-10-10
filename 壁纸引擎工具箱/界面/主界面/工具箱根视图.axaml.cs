using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace _壁纸引擎工具箱.界面;

public partial class 工具箱根视图 : UserControl
{
    private const string 验证目录 = @"D:\.temp\layout_check";

    public 工具箱根视图()
    {
        InitializeComponent();
        AttachedToVisualTree += 当挂到视觉树;
    }

    /// <summary>导航收纳开关：点一下收纳 / 展开</summary>
    private void 当导航开关点击(object? 发送者, RoutedEventArgs 事件参数)
    {
        导航菜单.IsHorizontalCollapsed = !导航菜单.IsHorizontalCollapsed;
    }

    private void 当挂到视觉树(object? 发送者, VisualTreeAttachmentEventArgs 事件参数)
    {
        AttachedToVisualTree -= 当挂到视觉树;
        _ = 验证_异步();
    }

    private async Task 验证_异步()
    {
        Directory.CreateDirectory(验证目录);
        await Task.Delay(2000);

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (DataContext is 工具箱根视图模型 模型 && 模型.页条目集.Count > 3)
                模型.当前页条目 = 模型.页条目集[3];
        });
        for (int 秒 = 1; 秒 <= 9; 秒++)
        {
            await Task.Delay(1000);
            await Dispatcher.UIThread.InvokeAsync(() => 截图(Path.Combine(验证目录, "卡片.png")));
        }

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (DataContext is 工具箱根视图模型 模型 && 模型.页条目集.Count > 0)
                模型.当前页条目 = 模型.页条目集[0];
        });
        await Task.Delay(1500);
        await Dispatcher.UIThread.InvokeAsync(() => 截图(Path.Combine(验证目录, "主页.png")));

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (DataContext is 工具箱根视图模型 模型)
                模型.打开设置Command.Execute(null);
        });
        await Task.Delay(1500);
        await Dispatcher.UIThread.InvokeAsync(() => 截图(Path.Combine(验证目录, "设置.png")));
    }

    private void 截图(string 路径)
    {
        if (TopLevel.GetTopLevel(this) is not Window 窗口 || 窗口.ClientSize.Width < 1)
            return;

        var 尺寸 = new PixelSize((int)窗口.ClientSize.Width, (int)窗口.ClientSize.Height);
        using var 位图 = new RenderTargetBitmap(尺寸, new Vector(96, 96));
        位图.Render(窗口);
        位图.Save(路径);
    }
}
