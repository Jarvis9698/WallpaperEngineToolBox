using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 设置视图：四个路径框支持把目录（或目录里的文件）拖进来，对应旧版的「途径二：拖拽目录」
/// </summary>
public partial class 设置视图 : UserControl
{
    public 设置视图()
    {
        InitializeComponent();

        启用目录拖入(订阅壁纸选择器, static (视图模型, 路径) => 视图模型.订阅壁纸目录 = 路径);
        启用目录拖入(本地备份选择器, static (视图模型, 路径) => 视图模型.本地备份目录 = 路径);
        启用目录拖入(官方备份选择器, static (视图模型, 路径) => 视图模型.官方备份目录 = 路径);
        启用目录拖入(解包选择器, static (视图模型, 路径) => 视图模型.解包目录 = 路径);
    }

    /// <summary>
    /// 让路径框接受拖入：拖入项统一取所在目录，再交给写入委托（写入即保存）
    /// </summary>
    /// <param name="目标">接受拖放的控件（路径框）</param>
    /// <param name="应用">把目录写回对应的设置项</param>
    private void 启用目录拖入(Control 目标, Action<设置视图模型, string> 应用)
    {
        DragDrop.SetAllowDrop(目标, true);
        DragDrop.AddDragOverHandler(目标, 当拖到上方);
        DragDrop.AddDropHandler(目标, 当放下);

        void 当拖到上方(object? 发送者, DragEventArgs 事件参数)
        {
            事件参数.DragEffects = 取拖入目录(事件参数) is null ? DragDropEffects.None : DragDropEffects.Copy;
            事件参数.Handled = true;
        }

        void 当放下(object? 发送者, DragEventArgs 事件参数)
        {
            事件参数.Handled = true;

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
