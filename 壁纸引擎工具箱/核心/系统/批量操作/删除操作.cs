using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 批量删除（阶段三 3-3）：把已勾选的壁纸**移入回收站**（可恢复，不做永久删除）
/// <para>走《批量操作服务》的通用壳子（确认 → 锁仓库 → 进度 → 汇总 → 重载仓库）；单项执行体 = 《文件工具》的删除到回收站</para>
/// <para>要在 UI 线程调用（壳子要弹对话框与通知）</para>
/// </summary>
public static class 删除操作
{
    /// <summary>
    /// 删除一批壁纸（带确认对话框）
    /// </summary>
    /// <param name="仓库">目标仓库（执行期间锁住它的设置行）</param>
    /// <param name="目标">要删除的壁纸清单</param>
    /// <param name="令牌">取消令牌</param>
    public static Task<批量操作结果> 删除_异步(枚举_壁纸仓库 仓库, IReadOnlyList<壁纸> 目标, CancellationToken 令牌 = default)
    {
        return 批量操作服务.执行_异步(
            目标,
            仓库,
            本地化管理器.获取本地化文本(本地化键_工具箱.操作_删除),
            本地化管理器.获取本地化文本(本地化键_工具箱.操作_删除_确认内容, 目标.Count),
            单项执行_异步,
            令牌: 令牌);
    }

    /// <summary>单项执行体：把一个壁纸目录移入回收站（失败原因原样回给壳子）</summary>
    private static async Task<(bool 若成功, string 报错)> 单项执行_异步(壁纸 壁纸, CancellationToken 令牌)
    {
        文件操作结果 结果 = await 文件工具.删除到回收站_异步([壁纸.目录路径], 令牌: 令牌);

        if (结果.成功数 > 0)
            return (true, "");

        return (false, 结果.失败项.Count > 0 ? 结果.失败项[0].原因 : "回收站没有返回失败明细，原因未知");
    }
}
