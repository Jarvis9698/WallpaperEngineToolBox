using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.扩展;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 备份到官方目录（阶段三 3-4）：把已勾选的壁纸**复制**到官方备份目录的 &lt;标识&gt; 子目录
/// <para>走《批量操作服务》的通用壳子；单项执行体 = 《文件工具》的复制目录（**同名旧备份先移入回收站**，绝不永久删除）</para>
/// <para>锁定与主重载的是**官方备份**仓库（写入目标）；来源仓库一并重载，勾选随重建清零</para>
/// <para>要在 UI 线程调用（壳子要弹对话框与通知）</para>
/// </summary>
public static class 备份操作
{
    /// <summary>
    /// 添加到官方备份（带确认对话框）；官方备份目录未配置时给通知并放弃
    /// </summary>
    /// <param name="来源仓库">勾选项的来源仓库（操作完成后一并重载，勾选清零）</param>
    /// <param name="目标">要备份的壁纸清单</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<批量操作结果?> 添加_异步(枚举_壁纸仓库 来源仓库, IReadOnlyList<壁纸> 目标, CancellationToken 令牌 = default)
    {
        string 操作名 = 本地化管理器.获取本地化文本(本地化键_工具箱.操作_添加到官方备份);

        if (string.IsNullOrWhiteSpace(本地设置管理器.当前本地设置.官方备份目录))
        {
            窗口通知.警告_高亮(操作名, 本地化管理器.获取本地化文本(本地化键_工具箱.操作_添加到官方备份_未配置内容));
            return null;
        }

        return await 批量操作服务.执行_异步(
            目标,
            枚举_壁纸仓库.官方备份,
            操作名,
            本地化管理器.获取本地化文本(本地化键_工具箱.操作_添加到官方备份_确认内容, 目标.Count),
            单项执行_异步,
            受影响仓库: [枚举_壁纸仓库.官方备份, 来源仓库],
            令牌: 令牌);
    }

    /// <summary>单项执行体：把壁纸目录复制到 官方备份目录\&lt;标识&gt;（目标已存在时先整目录移入回收站）</summary>
    private static async Task<(bool 若成功, string 报错)> 单项执行_异步(壁纸 壁纸, CancellationToken 令牌)
    {
        string 目标目录 = Path.Combine(本地设置管理器.当前本地设置.官方备份目录, 壁纸.标识);

        文件操作结果 结果 = await 文件工具.复制目录_异步(壁纸.目录路径, 目标目录, 令牌);

        if (结果.失败项.Count == 0)
            return (true, "");

        return (false, 结果.失败项[0].原因);
    }
}
