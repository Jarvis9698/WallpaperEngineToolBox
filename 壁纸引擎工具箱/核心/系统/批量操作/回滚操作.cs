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
/// 撤销更改 / 回滚（阶段四 4-4，FR-12）：把本地备份的状态还原回两个源目录
/// <para>新增 → 删除**源**目录（订阅或官方备份，取决于它从哪来）；变更 → 用 本地备份\&lt;标识&gt; 覆盖回源；
/// 已删除 → 从 本地备份\&lt;标识&gt; 复制回 官方备份\&lt;标识&gt;</para>
/// <para>删除一律走回收站；覆盖前同样先把旧目录移入回收站（比旧版"不可恢复"更稳）</para>
/// <para>警告（沿用旧版口径）：被替换的订阅目录若没取消订阅，Steam 可能重新下载</para>
/// <para>要在 UI 线程调用（壳子要弹对话框与通知）</para>
/// </summary>
public static class 回滚操作
{
    /// <summary>
    /// 撤销更改（带确认对话框；确认文案带「删除源 / 覆盖源 / 恢复」三个数）
    /// </summary>
    /// <param name="目标">要撤销的差异项（来自三栏的勾选）</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<批量操作结果?> 撤销_异步(IReadOnlyList<壁纸差异项> 目标, CancellationToken 令牌 = default)
    {
        string 操作名 = 本地化管理器.获取本地化文本(本地化键_工具箱.操作_撤销更改);

        if (!前置检查(操作名, 目标))
            return null;

        (List<壁纸> 清单, Dictionary<string, 壁纸差异项> 索引) = 建索引(目标);

        return await 批量操作服务.执行_异步(
            清单,
            枚举_壁纸仓库.本地备份,
            操作名,
            本地化管理器.获取本地化文本(
                本地化键_工具箱.操作_撤销更改_确认内容,
                目标.Count,
                数(目标, 枚举_差异类型.新增),
                数(目标, 枚举_差异类型.变更),
                数(目标, 枚举_差异类型.已删除)),
            (壁纸, 令牌一) => 单项执行_异步(索引[壁纸.标识], 令牌一),
            受影响仓库: [枚举_壁纸仓库.订阅, 枚举_壁纸仓库.官方备份, 枚举_壁纸仓库.本地备份],
            令牌: 令牌);
    }

    /// <summary>撤销更改（跳过确认，供已确认流程与自动化验证使用）</summary>
    /// <param name="目标">要撤销的差异项</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<批量操作结果?> 撤销已确认_异步(IReadOnlyList<壁纸差异项> 目标, CancellationToken 令牌 = default)
    {
        string 操作名 = 本地化管理器.获取本地化文本(本地化键_工具箱.操作_撤销更改);

        if (!前置检查(操作名, 目标))
            return null;

        (List<壁纸> 清单, Dictionary<string, 壁纸差异项> 索引) = 建索引(目标);

        return await 批量操作服务.执行已确认_异步(
            清单,
            枚举_壁纸仓库.本地备份,
            操作名,
            (壁纸, 令牌一) => 单项执行_异步(索引[壁纸.标识], 令牌一),
            受影响仓库: [枚举_壁纸仓库.订阅, 枚举_壁纸仓库.官方备份, 枚举_壁纸仓库.本地备份],
            令牌: 令牌);
    }

    private static bool 前置检查(string 操作名, IReadOnlyList<壁纸差异项> 目标)
    {
        if (目标.Count == 0)
            return false;

        if (string.IsNullOrWhiteSpace(本地设置管理器.当前本地设置.本地备份目录))
        {
            窗口通知.警告_高亮(操作名, 本地化管理器.获取本地化文本(本地化键_工具箱.操作_同步_未配置内容));
            return false;
        }

        return true;
    }

    private static int 数(IReadOnlyList<壁纸差异项> 目标, 枚举_差异类型 类型)
    {
        return 目标.Count(项 => 项.类型 == 类型);
    }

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

    /// <summary>单项执行体：按差异类型决定「删源 / 覆盖回源 / 恢复到官方备份」</summary>
    private static async Task<(bool 若成功, string 报错)> 单项执行_异步(壁纸差异项 项, CancellationToken 令牌)
    {
        string 本地备份 = 本地设置管理器.当前本地设置.本地备份目录;
        string 本地目录 = Path.Combine(本地备份, 项.壁纸.标识);

        switch (项.类型)
        {
            case 枚举_差异类型.新增:
            {
                文件操作结果 结果 = await 文件工具.删除到回收站_异步([项.壁纸.目录路径], 令牌: 令牌);
                return 结果.成功数 > 0
                    ? (true, "")
                    : (false, 结果.失败项.Count > 0 ? 结果.失败项[0].原因 : "回收站没有返回失败明细，原因未知");
            }

            case 枚举_差异类型.变更:
            {
                文件操作结果 结果 = await 文件工具.复制目录_异步(本地目录, 项.壁纸.目录路径, 令牌);
                return 结果.失败项.Count == 0 ? (true, "") : (false, 结果.失败项[0].原因);
            }

            default:
            {
                string 官方目标 = Path.Combine(本地设置管理器.当前本地设置.官方备份目录, 项.壁纸.标识);
                文件操作结果 结果 = await 文件工具.复制目录_异步(本地目录, 官方目标, 令牌);
                return 结果.失败项.Count == 0 ? (true, "") : (false, 结果.失败项[0].原因);
            }
        }
    }
}
