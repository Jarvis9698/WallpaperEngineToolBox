using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 主页视图模型：项目简介 + 功能概念图（视图里画）+ 页入口卡片
/// <para>卡片点了走《界面导航.请求打开页面》，由外壳切页（页面之间不互相引用）</para>
/// <para>文本一律由《本地化》标记扩展与可观察文本流绑定自动刷新，本类不订阅《当语言更新后事件》</para>
/// </summary>
[视图定位器注册视图(typeof(主页视图))]
internal sealed partial class 主页视图模型
{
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
        new(本地化键_工具箱.导航_设置, 本地化键_工具箱.设置_说明, "SemiIconSetting", 本地化键_工具箱.导航_设置),
    ];

    /// <summary>卡片上的「打开」：请外壳切到该卡片指向的页面</summary>
    [RelayCommand]
    private static void 打开(主页卡片? 卡片)
    {
        if (卡片 is not null)
            界面导航.请求打开页面(卡片.目标页词条键);
    }
}
