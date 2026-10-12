using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 订阅壁纸管理视图模型：创意工坊订阅壁纸仓库（Steam 工坊 431960 内容目录）
/// <para>浏览 / 筛选 / 排序 / 勾选由共享的《壁纸墙》提供（数据源 = 订阅 仓库）；「删除」（3-3）与「添加到官方备份」（3-4）已接线</para>
/// </summary>
[视图定位器注册视图(typeof(订阅壁纸管理视图))]
internal sealed partial class 订阅壁纸管理视图模型 : ObservableObject
{
    /// <summary>壁纸墙（数据源 = 订阅 仓库）</summary>
    public 壁纸墙视图模型 壁纸墙 { get; } = new(枚举_壁纸仓库.订阅);
    
    /// <summary>解包已勾选：scene 场景包解到解包目录，完成后解包仓库与本仓库自动重载（阶段三 3-5）</summary>
    [RelayCommand]
    private async Task 解包已选_异步()
    {
        IReadOnlyList<壁纸> 目标 = 壁纸墙.取已勾选数据();
        if (目标.Count == 0)
            return;

        await 解包操作.解包_异步(壁纸墙.仓库, 目标);
    }

    /// <summary>删除已勾选：确认后移入回收站，完成后仓库自动重载（阶段三 3-3）</summary>
    [RelayCommand]
    private async Task 删除已选_异步()
    {
        IReadOnlyList<壁纸> 目标 = 壁纸墙.取已勾选数据();
        if (目标.Count == 0)
            return;

        await 删除操作.删除_异步(壁纸墙.仓库, 目标);
    }

    /// <summary>添加到官方备份：逐个复制到官方备份目录，同名旧备份先移入回收站（阶段三 3-4）</summary>
    [RelayCommand]
    private async Task 添加到官方备份_异步()
    {
        IReadOnlyList<壁纸> 目标 = 壁纸墙.取已勾选数据();
        if (目标.Count == 0)
            return;

        await 备份操作.添加_异步(壁纸墙.仓库, 目标);
    }

    /// <summary>工具条快捷入口：跳到《目录清理》页（页面里可以按仓库筛选）</summary>
    [RelayCommand]
    private static void 去清理() => 界面导航.请求打开页面(本地化键_工具箱.导航_目录清理);
}