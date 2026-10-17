using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 同步（阶段四 4-3，FR-11）：把三源比对的勾选项落到本地备份目录
/// <para>新增 / 变更 → 从**源**（订阅或官方备份）复制到 本地备份\&lt;标识&gt;（目标同名旧目录先移入回收站，绝不永久删除）；
/// 已删除 → 把 本地备份\&lt;标识&gt; 移入回收站</para>
/// <para>走《批量操作服务》的通用壳子（确认 → 锁本地备份 → 进度 → 汇总 → 重载）；一致性由 4-1 的差异项保证：
/// 每条都自带来源与类型，不再像旧版那样靠目录路径反推</para>
/// <para>要在 UI 线程调用（壳子要弹对话框与通知）</para>
/// </summary>
public static class 同步操作
{
    /// <summary>
    /// 同步一批差异项（带确认对话框；确认文案里带「复制 / 替换 / 移除」三个数）
    /// </summary>
    /// <param name="目标">要同步的差异项（来自三栏的勾选）</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<批量操作结果?> 同步_异步(IReadOnlyList<壁纸差异项> 目标, CancellationToken 令牌 = default)
    {
        string 操作名 = 本地化管理器.获取本地化文本(本地化键_工具箱.操作_同步);

        if (string.IsNullOrWhiteSpace(本地设置管理器.当前本地设置.本地备份目录))
        {
            窗口通知.警告_高亮(操作名, 本地化管理器.获取本地化文本(本地化键_工具箱.操作_同步_未配置内容));
            return null;
        }

        if (目标.Count == 0)
            return null;

        (List<壁纸> 清单, Dictionary<string, 壁纸差异项> 索引) = 建索引(目标);

        return await 批量操作服务.执行_异步(
            清单,
            枚举_壁纸仓库.本地备份,
            操作名,
            本地化管理器.获取本地化文本(
                本地化键_工具箱.操作_同步_确认内容,
                目标.Count,
                数(目标, 枚举_差异类型.新增),
                数(目标, 枚举_差异类型.变更),
                数(目标, 枚举_差异类型.已删除)),
            (壁纸, 令牌一) => 单项执行_异步(索引[壁纸.标识], 令牌一),
            受影响仓库: [枚举_壁纸仓库.本地备份],
            令牌: 令牌);
    }

    /// <summary>
    /// 同步一批差异项（跳过确认，供已确认流程与自动化验证使用）
    /// </summary>
    /// <param name="目标">要同步的差异项</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<批量操作结果?> 同步已确认_异步(IReadOnlyList<壁纸差异项> 目标, CancellationToken 令牌 = default)
    {
        string 操作名 = 本地化管理器.获取本地化文本(本地化键_工具箱.操作_同步);

        if (string.IsNullOrWhiteSpace(本地设置管理器.当前本地设置.本地备份目录))
        {
            窗口通知.警告_高亮(操作名, 本地化管理器.获取本地化文本(本地化键_工具箱.操作_同步_未配置内容));
            return null;
        }

        if (目标.Count == 0)
            return null;

        (List<壁纸> 清单, Dictionary<string, 壁纸差异项> 索引) = 建索引(目标);

        return await 批量操作服务.执行已确认_异步(
            清单,
            枚举_壁纸仓库.本地备份,
            操作名,
            (壁纸, 令牌一) => 单项执行_异步(索引[壁纸.标识], 令牌一),
            受影响仓库: [枚举_壁纸仓库.本地备份],
            令牌: 令牌);
    }

    private static int 数(IReadOnlyList<壁纸差异项> 目标, 枚举_差异类型 类型)
    {
        return 目标.Count(项 => 项.类型 == 类型);
    }

    /// <summary>壳子只认《壁纸》，这里用标识把差异项找回来（同一次同步里标识唯一）</summary>
    private static (List<壁纸> 清单, Dictionary<string, 壁纸差异项> 索引) 建索引(IReadOnlyList<壁纸差异项> 目标)
    {
        Dictionary<string, 壁纸差异项> 索引 = new(StringComparer.OrdinalIgnoreCase);
        List<壁纸> 清单 = new();

        foreach (壁纸差异项 项 in 目标)
        {
            索引[项.壁纸.标识] = 项;
            清单.Add(项.壁纸);
        }

        return (清单, 索引);
    }

    /// <summary>单项执行体：按差异类型决定「复制到本地备份」还是「从本地备份移除」</summary>
    private static async Task<(bool 若成功, string 报错)> 单项执行_异步(壁纸差异项 项, CancellationToken 令牌)
    {
        string 目标目录 = Path.Combine(本地设置管理器.当前本地设置.本地备份目录, 项.壁纸.标识);

        if (项.类型 == 枚举_差异类型.已删除)
        {
            文件操作结果 删除结果 = await 文件工具.删除到回收站_异步([目标目录], 令牌: 令牌);

            if (删除结果.成功数 > 0)
                return (true, "");

            return (false, 删除结果.失败项.Count > 0 ? 删除结果.失败项[0].原因 : "回收站没有返回失败明细，原因未知");
        }

        文件操作结果 复制结果 = await 文件工具.复制目录_异步(项.壁纸.目录路径, 目标目录, 令牌);

        if (复制结果.失败项.Count == 0)
            return (true, "");

        return (false, 复制结果.失败项[0].原因);
    }
}
