using System;
using System.IO;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 解包仓库规则：只认 `*_unpack` 目录（RePKG 解出的其它目录不算壁纸），标识去掉 `_unpack` 后缀
/// <para>后缀比较不区分大小写；后缀前的名字为空时不算壁纸目录</para>
/// </summary>
public sealed class 解包仓库规则 : 接口_仓库规则
{
    /// <summary>解包产物的目录后缀</summary>
    public const string 目录后缀 = "_unpack";

    /// <inheritdoc />
    public 枚举_壁纸仓库 仓库 => 枚举_壁纸仓库.解包;

    /// <inheritdoc />
    public string 解析标识(string 壁纸目录路径)
    {
        string 目录名 = Path.GetFileName(Path.TrimEndingDirectorySeparator(壁纸目录路径));

        return 目录名.EndsWith(目录后缀, StringComparison.OrdinalIgnoreCase)
            ? 目录名[..^目录后缀.Length]
            : 目录名;
    }

    /// <inheritdoc />
    public bool 若是壁纸目录(string 子目录路径)
    {
        if (!Directory.Exists(子目录路径))
            return false;

        string 目录名 = Path.GetFileName(Path.TrimEndingDirectorySeparator(子目录路径));

        return 目录名.Length > 目录后缀.Length
            && 目录名.EndsWith(目录后缀, StringComparison.OrdinalIgnoreCase);
    }
}
