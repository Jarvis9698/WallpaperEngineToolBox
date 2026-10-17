namespace _壁纸引擎工具箱.数据结构;

/// <summary>
/// 壁纸仓库：四个核心目录各自对应的仓库类型
/// <para>由《仓库路径锁》与后续的壁纸加载器共用，作为"哪个仓库"的统一标识</para>
/// </summary>
public enum 枚举_壁纸仓库
{
    /// <summary>创意工坊订阅壁纸（Wallpaper Engine 的 myprojects）</summary>
    订阅,

    /// <summary>本地备份仓库</summary>
    本地备份,

    /// <summary>官方备份仓库（Wallpaper Engine 的 projects\backup）</summary>
    官方备份,

    /// <summary>解包输出仓库</summary>
    解包,
}
