using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using NLog;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.扩展.界面;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 差异栏：差异页的一栏（标题 + 全选 + 合计 / 已选 + 列表）
/// <para>行为：行进入视口才请求缩略图；双击打开该壁纸目录（不存在时给可操作提示）</para>
/// </summary>
public partial class 差异栏 : UserControl
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>缩略图目标宽（行内小图）</summary>
    private const int 缩略图宽 = 96;

    /// <summary>构造：加载 XAML，并把「右键勾选」挂到整个列表上（隧道）</summary>
    public 差异栏()
    {
        InitializeComponent();

        行列表.AddHandler(
            InputElement.PointerPressedEvent,
            (Action<object?, PointerPressedEventArgs>)当列表按下_隧道,
            RoutingStrategies.Tunnel,
            handledEventsToo: true);
    }


    /// <summary>行进入视口：请求该行的缩略图（虚拟化反复挂载也不会重复解码，加载器里有缓存）</summary>
    private void 当行进入视口(object? 发送者, VisualTreeAttachmentEventArgs 事件参数)
    {
        if (发送者 is not Control 控件 || 控件.DataContext is not 差异栏条目 条目)
            return;

        if (条目.缩略图 is null)
            _ = 取缩略图_异步(条目);
    }


    /// <summary>
    /// 左键点行（行体《图文按钮》的 Click）：把这一行选进列表 —— 详情面板跟着切过去
    /// <para>为什么不让列表自己选：行体是 Button，按下事件被它吃掉，ListBoxItem 收不到（与仓库页卡片同一个道理）</para>
    /// </summary>
    private void 当行点击(object? 发送者, RoutedEventArgs 事件参数)
    {
        if (发送者 is Control 控件 && 控件.DataContext is 差异栏条目 条目)
            行列表.SelectedItem = 条目;
    }


    /// <summary>
    /// 列表按下（隧道）：**右键 = 勾选 / 取消勾选**；左键一律不管（单击 = 看详情，双击 = 打开目录）
    /// <para>与仓库页卡片的操作逻辑对齐：左键只看、右键才勾</para>
    /// <para>行体《图文按钮》的《勾选触发》设成「无」（控件不碰任何状态），所以右键在行体上也不会被重复处理 ——
    /// 这个隧道处理器是唯一的勾选入口</para>
    /// <para>**为什么要挂在列表上、还要从事件源往上找条目**：如果挂在「行根」上，只有当事件目标正好是行根
    /// （图片 / 文字 / 行内空隙）时才在事件路径里 —— 鼠标落在行的空白边角、目标变成 ListBoxItem 或列表本身时，
    /// 行根上的处理器根本收不到（2026-10-11 用户反馈「只有压在图片或文字上右键才勾得上」）。挂在列表上就覆盖整行任意位置</para>
    /// </summary>
    private void 当列表按下_隧道(object? 发送者, PointerPressedEventArgs 事件参数)
    {
        if (!事件参数.GetCurrentPoint(行列表).Properties.IsRightButtonPressed)
            return;

        if (事件参数.Source is not Visual 源)
            return;

        差异栏条目? 条目 = 源.GetSelfAndVisualAncestors()
            .OfType<Control>()
            .Select(控件 => 控件.DataContext as 差异栏条目)
            .FirstOrDefault(项 => 项 is not null);

        if (条目 is null)
            return;      // 点在列表空白处（不在任何一行上）：不该勾任何东西

        条目.是否勾选 = !条目.是否勾选;
        事件参数.Handled = true;
    }

    private static async Task 取缩略图_异步(差异栏条目 条目)
    {
        try
        {
            var 图 = await 缩略图加载器.实例.取缩略图_异步(条目.差异.壁纸, 缩略图宽);
            if (图 is not null)
                条目.缩略图 = 图;
        }
        catch (Exception 异常)
        {
            日志.调试($"差异行取缩略图失败（已忽略）。壁纸<{条目.标识}>，异常信息如下:\n{异常.Message}");
        }
    }

    /// <summary>双击行：打开该壁纸目录（目录不存在时提示）</summary>
    private void 当行双击(object? 发送者, TappedEventArgs 事件参数)
    {
        if (发送者 is not Control 控件 || 控件.DataContext is not 差异栏条目 条目)
            return;

        string 目录 = 条目.差异.壁纸.目录路径;

        try
        {
            if (!Directory.Exists(目录))
            {
                窗口通知.警告_高亮(
                    本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_目录不存在标题),
                    本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_目录不存在内容, 目录));
                return;
            }

            Process.Start(new ProcessStartInfo { FileName = 目录, UseShellExecute = true });
        }
        catch (Exception 异常)
        {
            日志.警告($"打开差异行目录失败（已忽略）。目录<{目录}>，异常信息如下:\n{异常.Message}");
        }
    }
}