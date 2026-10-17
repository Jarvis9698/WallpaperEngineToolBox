using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using NLog;
using _壁纸引擎工具箱.核心;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 目录清理视图：三列（建议清理 / 待确认 / 只提示）+ 右侧详情 + 工具条
/// <para>行交互与壁纸页一致：左键只看、双击打开目录、**右键勾选**（勾选框只作展示）</para>
/// <para>进入 / 离开走《接口_页面生命周期》（外壳缓存页面视图，Loaded / Unloaded 只在第一次来）</para>
/// </summary>
public partial class 目录清理视图 : UserControl, 接口_页面生命周期
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>构造：加载 XAML，并给三个列表挂上「右键勾选」的隧道处理器</summary>
    public 目录清理视图()
    {
        InitializeComponent();

        foreach (ListBox 列表 in new[] { 建议列, 待确认列, 只提示列 })
        {
            列表.AddHandler(
                InputElement.PointerPressedEvent,
                (Action<object?, PointerPressedEventArgs>)当列表按下_隧道,
                RoutingStrategies.Tunnel,
                handledEventsToo: true);
        }
    }

    private 目录清理视图模型? 模型 => DataContext as 目录清理视图模型;

    /// <inheritdoc />
    public Task 当页面显示_异步() => 模型 is { } 视图模型 ? 视图模型.当页面显示_异步() : Task.CompletedTask;

    /// <inheritdoc />
    public void 当页面隐藏() => 模型?.当页面隐藏();

    /// <summary>行进入视口：有预览图的取一次缩略图（虚拟化反复挂载也不会重复取）</summary>
    private void 当行进入视口(object? 发送者, VisualTreeAttachmentEventArgs 事件参数)
    {
        if (发送者 is Control 控件 && 控件.DataContext is 清理行 行 && 模型 is { } 视图模型)
            _ = 视图模型.取缩略图_异步(行);
    }

    /// <summary>双击行：打开该目录</summary>
    private void 当行双击(object? 发送者, TappedEventArgs 事件参数)
    {
        if (发送者 is Control 控件 && 控件.DataContext is 清理行 行 && 模型 is { } 视图模型)
            视图模型.打开目录(行);
    }

    /// <summary>
    /// 列表按下（隧道）：**右键 = 勾选 / 取消勾选**；左键不管（单击留给 ListBox 选择 = 看详情）
    /// <para>处理器挂在列表上、从事件源往上找《清理行》——挂在行根上时，鼠标落在行外空白处就收不到（同《差异栏》的坑）</para>
    /// </summary>
    private void 当列表按下_隧道(object? 发送者, PointerPressedEventArgs 事件参数)
    {
        if (!事件参数.GetCurrentPoint((Control)发送者!).Properties.IsRightButtonPressed)
            return;

        if (事件参数.Source is not Visual 源)
            return;

        清理行? 行 = 源.GetSelfAndVisualAncestors()
            .OfType<Control>()
            .Select(控件 => 控件.DataContext as 清理行)
            .FirstOrDefault(项 => 项 is not null);

        if (行 is null)
            return;

        行.是否勾选 = !行.是否勾选;
        事件参数.Handled = true;
    }
}