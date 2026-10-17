using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using NLog;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using _壁纸引擎工具箱.数据结构;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 设置视图：四个路径分组（Ursa 分组框）整块都接受拖入的目录，对应旧版的「途径二：拖拽目录」
/// <para>拖入命中哪个分组框就落到哪一项设置；拖入期间分组框边框点亮，明确"会落到哪"</para>
/// <para>仓库正被读取（被《仓库路径锁》锁住）时，分组内控件整体禁用，拖放也一并拒绝</para>
/// </summary>
public partial class 设置视图 : UserControl
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    public 设置视图()
    {
        InitializeComponent();

        DragDrop.SetAllowDrop(this, true);

        foreach (Control 可投放 in new Control[]
                 {
                     订阅分组, 本地备份分组, 官方备份分组, 解包分组,
                     订阅壁纸选择器, 本地备份选择器, 官方备份选择器, 解包选择器,
                 })
        {
            DragDrop.SetAllowDrop(可投放, true);
        }

        启用目录拖入(订阅分组, 枚举_壁纸仓库.订阅, static (视图模型, 路径) => 视图模型.订阅壁纸目录 = 路径);
        启用目录拖入(本地备份分组, 枚举_壁纸仓库.本地备份, static (视图模型, 路径) => 视图模型.本地备份目录 = 路径);
        启用目录拖入(官方备份分组, 枚举_壁纸仓库.官方备份, static (视图模型, 路径) => 视图模型.官方备份目录 = 路径);
        启用目录拖入(解包分组, 枚举_壁纸仓库.解包, static (视图模型, 路径) => 视图模型.解包目录 = 路径);
    }

    /// <summary>
    /// 让分组框整块接受拖入：拖入项统一取所在目录，再交给写入委托（写入即保存）
    /// </summary>
    /// <param name="目标">接受拖放的控件（该路径的分组框，内含路径框与按钮）</param>
    /// <param name="仓库">该分组对应的仓库（被锁住时拒绝拖放）</param>
    /// <param name="应用">把目录写回对应的设置项</param>
    private void 启用目录拖入(Control 目标, 枚举_壁纸仓库 仓库, Action<设置视图模型, string> 应用)
    {
        目标.AddHandler(DragDrop.DragOverEvent, 当拖到上方, RoutingStrategies.Bubble, handledEventsToo: true);
        目标.AddHandler(DragDrop.DragLeaveEvent, 当拖离, RoutingStrategies.Bubble, handledEventsToo: true);
        目标.AddHandler(DragDrop.DropEvent, 当放下, RoutingStrategies.Bubble, handledEventsToo: true);

        bool 若锁定() => 仓库路径锁.若锁定(仓库);

        void 当拖到上方(object? 发送者, DragEventArgs 事件参数)
        {
            bool 若可放 = !若锁定() && 取拖入目录(事件参数) is not null;

            事件参数.DragEffects = 若可放 ? DragDropEffects.Copy : DragDropEffects.None;
            事件参数.Handled = true;
            目标.Classes.Set("拖入", 若可放);
        }

        void 当拖离(object? 发送者, DragEventArgs 事件参数)
        {
            目标.Classes.Set("拖入", false);
        }

        void 当放下(object? 发送者, DragEventArgs 事件参数)
        {
            事件参数.Handled = true;
            目标.Classes.Set("拖入", false);

            if (若锁定())
                return;

            if (取拖入目录(事件参数) is not string 目录)
            {
                窗口通知.警告_高亮(
                    本地化管理器.获取本地化文本(本地化键_工具箱.设置_拖入无效标题),
                    本地化管理器.获取本地化文本(本地化键_工具箱.设置_拖入无效内容));
                return;
            }

            if (DataContext is 设置视图模型 视图模型)
                应用(视图模型, 目录);
        }
    }

    /// <summary>
    /// 复制《开启系统长路径支持》的命令：本页只给引导与命令，不代替用户改注册表
    /// </summary>
    private async void 复制长路径开启命令(object? 发送者, RoutedEventArgs 事件参数)
    {
        string 标题 = 本地化管理器.获取本地化文本(本地化键_工具箱.设置_长路径标题);

        try
        {
            if (TopLevel.GetTopLevel(this)?.Clipboard is { } 剪贴板)
                await 剪贴板.SetTextAsync(长路径支持.开启命令);

            窗口通知.成功_高亮(标题, 本地化管理器.获取本地化文本(本地化键_工具箱.设置_长路径已复制));
        }
        catch (Exception 异常)
        {
            日志.报错($"复制长路径开启命令失败：{异常}");
            窗口通知.报错_高亮(标题, 本地化管理器.获取本地化文本(本地化键_工具箱.设置_长路径复制失败));
        }
    }

    /// <summary>
    /// 取拖入项所在目录：拖入目录取自身，拖入文件取所在目录（对齐旧版 Tools.GetDirectory）
    /// </summary>
    private static string? 取拖入目录(DragEventArgs 事件参数)
    {
        string? 路径 = 事件参数.DataTransfer.TryGetFiles()?.FirstOrDefault()?.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(路径))
            return null;

        if (Directory.Exists(路径))
            return 路径;

        string? 所在目录 = Path.GetDirectoryName(路径);
        return 所在目录 is not null && Directory.Exists(所在目录) ? 所在目录 : null;
    }
}
