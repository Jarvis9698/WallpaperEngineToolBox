using System.Collections.Generic;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 仓库规则集：按仓库类型取对应的《仓库规则》（订阅 / 本地备份 / 官方备份 共用一份通用规则，解包单独一份）
/// </summary>
public static class 仓库规则集
{
    private static readonly 通用仓库规则 订阅规则 = new(枚举_壁纸仓库.订阅);
    private static readonly 通用仓库规则 本地备份规则 = new(枚举_壁纸仓库.本地备份);
    private static readonly 通用仓库规则 官方备份规则 = new(枚举_壁纸仓库.官方备份);
    private static readonly 解包仓库规则 解包规则 = new();

    private static readonly Dictionary<枚举_壁纸仓库, 接口_仓库规则> 规则表 = new()
    {
        [枚举_壁纸仓库.订阅] = 订阅规则,
        [枚举_壁纸仓库.本地备份] = 本地备份规则,
        [枚举_壁纸仓库.官方备份] = 官方备份规则,
        [枚举_壁纸仓库.解包] = 解包规则,
    };

    /// <summary>
    /// 取某个仓库的规则
    /// </summary>
    /// <param name="仓库">仓库类型</param>
    public static 接口_仓库规则 取(枚举_壁纸仓库 仓库) => 规则表[仓库];
}
