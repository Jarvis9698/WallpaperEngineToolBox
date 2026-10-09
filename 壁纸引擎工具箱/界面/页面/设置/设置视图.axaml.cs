using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using _壁纸引擎工具箱.数据结构;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 设置视图：四个路径框支持把目录（或目录里的文件）拖进来，对应旧版的「途径二：拖拽目录」
/// <para>仓库正被读取（被《仓库路径锁》锁住）时，路径框与按钮整体禁用，拖放也一并拒绝</para>
/// </summary>
public partial class 设置视图 : UserControl
{
    public 设置视图()
    {
        InitializeComponent();

        启用目录拖入(订阅壁纸选择器, 枚举_壁纸仓库.订阅, static (视图模型, 路径) => 视图模型.订阅壁纸目录 = 路径);
        启用目录拖入(本地备份选择器, 枚举_壁纸仓库.本地备份, static (视图模型, 路径) => 视图模型.本地备份目录 = 路径);
        启用目录拖入(官方备份选择器, 枚举_壁纸仓库.官方备份, static (视图模型, 路径) => 视图模型.官方备份目录 = 路径);
        启用目录拖入(解包选择器, 枚举_壁纸仓库.解包, static (视图模型, 路径) => 视图模型.解包目录 = 路径);
    }

    /// <summary>
    /// 让路径框接受拖入：拖入项统一取所在目录，再交给写入委托（写入即保存）
    /// </summary>
    /// <param name="目标">接受拖放的控件（路径框）</param>
    /// <param name="仓库">该路径框对应的仓库（被锁住时拒绝拖放）</param>
    /// <param name="应用">把目录写回对应的设置项</param>
    private void 启用目录拖入(Control 目标, 枚举_壁纸仓库 仓库, Action<设置视图模型, string> 应用)
    {
        DragDrop.SetAllowDrop(目标, true);
        DragDrop.AddDragOverHandler(目标, 当拖到上方);
        DragDrop.AddDropHandler(目标, 当放下);

        bool 若锁定() => 仓库路径锁.若锁定(仓库);

        void 当拖到上方(object? 发送者, DragEventArgs 事件参数)
        {
            事件参数.DragEffects = 若锁定() || 取拖入目录(事件参数) is null
                ? DragDropEffects.None
                : DragDropEffects.Copy;
            事件参数.Handled = true;
        }

        void 当放下(object? 发送者, DragEventArgs 事件参数)
        {
            事件参数.Handled = true;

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
