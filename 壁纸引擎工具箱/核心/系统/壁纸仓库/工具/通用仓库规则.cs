using System;
using System.IO;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 通用仓库规则：订阅 / 本地备份 / 官方备份 共用 —— 目录名即标识，任何非空子目录都算壁纸目录
/// <para>没有 `project.json` 的目录由解析环节跳过并记调试日志（不算错）</para>
/// </summary>
public sealed class 通用仓库规则 : 接口_仓库规则
{
    /// <summary>
    /// 构造：绑定仓库类型
    /// </summary>
    /// <param name="仓库">该规则服务的仓库</param>
    public 通用仓库规则(枚举_壁纸仓库 仓库)
    {
        this.仓库 = 仓库;
    }

    /// <inheritdoc />
    public 枚举_壁纸仓库 仓库 { get; }

    /// <inheritdoc />
    public string 解析标识(string 壁纸目录路径)
        => Path.GetFileName(Path.TrimEndingDirectorySeparator(壁纸目录路径));

    /// <inheritdoc />
    public bool 若是壁纸目录(string 子目录路径)
    {
        return Directory.Exists(子目录路径)
            && !string.IsNullOrWhiteSpace(Path.GetFileName(Path.TrimEndingDirectorySeparator(子目录路径)));
    }
}
