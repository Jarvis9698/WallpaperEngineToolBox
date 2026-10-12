using System;
using System.Collections.Generic;
using System.Diagnostics;
using CommunityToolkit.Mvvm.Input;
using NLog;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.扩展.界面;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 主页视图模型：项目简介 + 功能概念图（视图里画）+ 页入口卡片
/// <para>卡片点了走《界面导航.请求打开页面》，由外壳切页（页面之间不互相引用）</para>
/// <para>文本一律由《本地化》标记扩展与可观察文本流绑定自动刷新，本类不订阅《当语言更新后事件》</para>
/// </summary>
[视图定位器注册视图(typeof(主页视图))]
internal sealed partial class 主页视图模型
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>本项目仓库地址（主页上直接显示、可点击在浏览器打开；以后有 GitHub 镜像再加一条）</summary>
    public const string 仓库地址 = "https://gitee.com/Jarvis_9698/WallpaperEngineToolbox";

    /// <summary>旧版（WinForms，仅作参考）仓库地址：GitHub</summary>
    public const string 旧版仓库地址_GitHub = "https://github.com/Jarvis9698/WallpaperToolBox";

    /// <summary>旧版（WinForms，仅作参考）仓库地址：Gitee</summary>
    public const string 旧版仓库地址_Gitee = "https://gitee.com/Jarvis_9698/wallpaperToolBox";

    /// <summary>引用的开源项目（名称 / 版本 / 许可；与仓库 README 里的表格一致）</summary>
    public IReadOnlyList<开源项目条目> 开源项目集 { get; } =
    [
        new("Avalonia", "12.1.3", "MIT"),
        new("Semi.Avalonia", "12.1.0.1", "MIT"),
        new("Irihi.Ursa / Themes.Semi", "2.2.0", "MIT"),
        new("CommunityToolkit.Mvvm", "8.4.2", "MIT"),
        new("NLog / NLog.OutputDebugString", "6.2.1", "BSD-3-Clause"),
        new("Avalonia.Labs.Gif", "12.0.2", "MIT"),
        new("RePKG", "0.4.0", "MIT"),
        new("AvaloniaUI.DiagnosticsSupport", "2.2.3", "MIT"),
    ];

    /// <summary>
    /// 版本（带插值参数：随语言自动刷新）
    /// </summary>
    public IObservable<string?> 版本 => 本地化管理器.可观察文本(本地化键_工具箱.主页_版本, 全局变量.当前版本);

    /// <summary>
    /// 页入口卡片（四个仓库管理页 + 差异变更 + 设置）
    /// </summary>
    public IReadOnlyList<主页卡片> 页面卡片 { get; } =
    [
        new(本地化键_工具箱.导航_订阅壁纸管理, 本地化键_工具箱.订阅壁纸管理_说明, "SemiIconImage", 本地化键_工具箱.导航_订阅壁纸管理),
        new(本地化键_工具箱.导航_本地备份管理, 本地化键_工具箱.本地备份管理_说明, "SemiIconArchive", 本地化键_工具箱.导航_本地备份管理),
        new(本地化键_工具箱.导航_官方备份管理, 本地化键_工具箱.官方备份管理_说明, "SemiIconCloud", 本地化键_工具箱.导航_官方备份管理),
        new(本地化键_工具箱.导航_解包壁纸管理, 本地化键_工具箱.解包壁纸管理_说明, "SemiIconBox", 本地化键_工具箱.导航_解包壁纸管理),
        new(本地化键_工具箱.导航_差异变更, 本地化键_工具箱.差异变更_说明, "SemiIconSync", 本地化键_工具箱.导航_差异变更),
        new(本地化键_工具箱.导航_目录清理, 本地化键_工具箱.目录清理_说明, "SemiIconDelete", 本地化键_工具箱.导航_目录清理),
        new(本地化键_工具箱.导航_设置, 本地化键_工具箱.设置_说明, "SemiIconSetting", 本地化键_工具箱.导航_设置),
    ];

    /// <summary>
    /// 打开网址（主页上点链接）：交给系统默认浏览器；打不开给可操作提示（失败明细进日志）
    /// </summary>
    /// <param name="地址">要打开的网址</param>
    [RelayCommand]
    private static void 打开链接(string? 地址)
    {
        if (string.IsNullOrWhiteSpace(地址))
            return;

        try
        {
            Process.Start(new ProcessStartInfo { FileName = 地址, UseShellExecute = true });
        }
        catch (Exception 异常)
        {
            日志.警告($"打开网址失败（已忽略）。地址<{地址}>，异常信息如下:\n{异常.Message}");
            窗口通知.报错_高亮(
                本地化管理器.获取本地化文本(本地化键_工具箱.主页_链接_打开失败标题),
                本地化管理器.获取本地化文本(本地化键_工具箱.主页_链接_打开失败内容, 地址));
        }
    }

    /// <summary>卡片上的「打开」：请外壳切到该卡片指向的页面</summary>
    [RelayCommand]
    private static void 打开(主页卡片? 卡片)
    {
        if (卡片 is not null)
            界面导航.请求打开页面(卡片.目标页词条键);
    }
}
