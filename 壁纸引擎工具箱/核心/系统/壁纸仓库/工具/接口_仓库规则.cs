using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 仓库规则：一个仓库的目录约定 —— 标识怎么解析、哪些子目录算壁纸
/// <para>三个"WE 原生"仓库（订阅 / 本地备份 / 官方备份）用《通用仓库规则》，解包仓库用《解包仓库规则》；
/// 加载器只按规则办事，不在流程里写 `if (仓库 == 解包)`（见《开发文档/后端设计》§3.1.1）</para>
/// </summary>
public interface 接口_仓库规则
{
    /// <summary>该规则服务的仓库</summary>
    枚举_壁纸仓库 仓库 { get; }

    /// <summary>由壁纸目录路径解析壁纸标识</summary>
    /// <param name="壁纸目录路径">壁纸目录（末尾分隔符可有可无）</param>
    string 解析标识(string 壁纸目录路径);

    /// <summary>该子目录是否算一个壁纸目录（决定要不要去解析它的 project.json）</summary>
    /// <param name="子目录路径">仓库下的子目录</param>
    bool 若是壁纸目录(string 子目录路径);
}
