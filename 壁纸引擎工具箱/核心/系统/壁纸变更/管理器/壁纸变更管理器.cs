using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 壁纸变更管理器（阶段四 4-1，FR-10）：三源比对，得出「新增 / 变更 / 已删除」三份清单
/// <para>算法照旧版（《旧版数据与服务》§四）：合并字典（**订阅优先 + 官方备份补缺**）→ 与本地备份逐条比
/// 「标识 + 最后修改时间」；但每条差异都显式带来源与类型（旧版靠目录路径反推，回滚容易错）</para>
/// <para>比对复用三个加载器已读好的数据（没读过的先读，加载本身幂等）；结果灌进三个《数据集合属性》，
/// 等灌完才返回——页面由集合变更驱动，不会出现旧版"要点一下分级开关才刷新"的病</para>
/// </summary>
public sealed class 壁纸变更管理器
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>唯一实例（比对结果与三份集合都挂在这里）</summary>
    public static 壁纸变更管理器 实例 { get; } = new();

    /// <summary>新增：订阅 / 官方备份里有、本地备份里没有（同步 = 复制到本地备份）</summary>
    public 数据集合属性<壁纸差异项> 新增 { get; } = new();

    /// <summary>变更：源比本地备份新（同步 = 用源覆盖本地备份）</summary>
    public 数据集合属性<壁纸差异项> 变更 { get; } = new();

    /// <summary>已删除：本地备份里有、两个源都没有（同步 = 从本地备份移除）</summary>
    public 数据集合属性<壁纸差异项> 已删除 { get; } = new();

    /// <summary>最近一次比对完成的时间（供排查与界面显示）</summary>
    public DateTime 上次比对时间 { get; private set; } = DateTime.MinValue;

    private 壁纸变更管理器()
    {
    }

    /// <summary>
    /// 三源比对：先确保三个加载器已读（幂等），再在后台线程比对，最后把三份清单灌进集合
    /// </summary>
    /// <param name="令牌">取消令牌</param>
    public async Task 比对_异步(CancellationToken 令牌 = default)
    {
        壁纸加载器 订阅 = 壁纸管理器.实例.取加载器(枚举_壁纸仓库.订阅);
        壁纸加载器 官方 = 壁纸管理器.实例.取加载器(枚举_壁纸仓库.官方备份);
        壁纸加载器 本地 = 壁纸管理器.实例.取加载器(枚举_壁纸仓库.本地备份);

        await 订阅.加载_异步(令牌);
        await 官方.加载_异步(令牌);
        await 本地.加载_异步(令牌);

        Stopwatch 表 = Stopwatch.StartNew();

        (List<壁纸差异项> 新增项, List<壁纸差异项> 变更项, List<壁纸差异项> 已删除项) =
            await Task.Run(() => 比对(取全量(订阅), 取全量(官方), 取全量(本地)), 令牌);

        await 灌入_异步(新增, 新增项, 令牌);
        await 灌入_异步(变更, 变更项, 令牌);
        await 灌入_异步(已删除, 已删除项, 令牌);

        上次比对时间 = DateTime.Now;
        日志.记录($"三源比对完成：新增 {新增项.Count}、变更 {变更项.Count}、已删除 {已删除项.Count}，耗时 {表.ElapsedMilliseconds} ms。");
    }

    /// <summary>取某仓库的全量列表（不限分级、不排序——分级过滤是页面的事，照旧版 Get*ViewDic(开关)）</summary>
    private static IReadOnlyList<壁纸> 取全量(壁纸加载器 加载器)
    {
        return 加载器.取视图(new 壁纸取用条件());
    }

    /// <summary>
    /// 比对本体（纯函数）：合并字典 → 与本地备份逐条比 → 剩下的就是新增
    /// </summary>
    private static (List<壁纸差异项> 新增, List<壁纸差异项> 变更, List<壁纸差异项> 已删除) 比对(
        IReadOnlyList<壁纸> 订阅,
        IReadOnlyList<壁纸> 官方备份,
        IReadOnlyList<壁纸> 本地备份)
    {
        Dictionary<string, 壁纸> 合并 = new(StringComparer.OrdinalIgnoreCase);

        foreach (壁纸 项 in 订阅)
            合并[项.标识] = 项;

        foreach (壁纸 项 in 官方备份)
        {
            if (!合并.ContainsKey(项.标识))
                合并[项.标识] = 项;
        }

        List<壁纸差异项> 变更 = new();
        List<壁纸差异项> 已删除 = new();

        foreach (壁纸 项 in 本地备份)
        {
            if (合并.TryGetValue(项.标识, out 壁纸? 源))
            {
                if (源.最后修改时间 > 项.最后修改时间)
                    变更.Add(new 壁纸差异项(源, 源.仓库, 枚举_差异类型.变更));

                合并.Remove(项.标识);
            }
            else
            {
                已删除.Add(new 壁纸差异项(项, 枚举_壁纸仓库.本地备份, 枚举_差异类型.已删除));
            }
        }

        List<壁纸差异项> 新增 = 合并.Values
            .Select(项 => new 壁纸差异项(项, 项.仓库, 枚举_差异类型.新增))
            .ToList();

        return (新增, 变更, 已删除);
    }

    /// <summary>把清单灌进《数据集合属性》并等它灌完（分批灌入，界面不卡）</summary>
    private static async Task 灌入_异步(数据集合属性<壁纸差异项> 目标, IReadOnlyList<壁纸差异项> 列表, CancellationToken 令牌)
    {
        TaskCompletionSource 完成源 = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Action 当完成 = () => 完成源.TrySetResult();
        Action<Exception> 当异常 = 异常 => 完成源.TrySetException(异常);

        目标.加载完成回调.订阅(当完成);
        目标.加载异常回调.订阅(当异常);

        try
        {
            目标.设置数据(列表);
            await 完成源.Task.WaitAsync(令牌);
        }
        finally
        {
            目标.加载完成回调.退订(当完成);
            目标.加载异常回调.退订(当异常);
        }
    }
}
