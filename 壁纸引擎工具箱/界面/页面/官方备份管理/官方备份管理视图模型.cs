using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 官方备份管理视图模型：Wallpaper Engine 的 projects\backup 仓库
/// <para>浏览 / 筛选 / 排序 / 勾选由共享的《壁纸墙》提供（数据源 = 官方备份 仓库）；批量操作按钮在阶段三接入</para>
/// </summary>
[视图定位器注册视图(typeof(官方备份管理视图))]
internal sealed partial class 官方备份管理视图模型 : ObservableObject
{
    /// <summary>壁纸墙（数据源 = 官方备份 仓库）</summary>
    public 壁纸墙视图模型 壁纸墙 { get; } = new(枚举_壁纸仓库.官方备份);
}