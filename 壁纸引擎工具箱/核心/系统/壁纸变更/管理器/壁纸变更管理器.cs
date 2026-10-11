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

    private readonly 事件<(枚举_比对阶段 阶段, double 百分比)> _当比对进度变化 = new();

    /// <summary>
    /// 比对进度（阶段 + 0~100）：读取三仓库 0~60（每个仓库 20）、比对 60~70、刷新三栏 70~100（每栏 10）
    /// <para>可能从后台线程触发，界面订阅者自行切回 UI 线程（与《壁纸加载器》的进度事件同规矩）</para>
    /// </summary>
    public 接口_只读事件<(枚举_比对阶段 阶段, double 百分比)> 当比对进度变化 => _当比对进度变化;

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

        await 带进度加载_异步(订阅, 0, 20, 令牌);
        await 带进度加载_异步(官方, 20, 40, 令牌);
        await 带进度加载_异步(本地, 40, 60, 令牌);

        Stopwatch 表 = Stopwatch.StartNew();

        (List<壁纸差异项> 新增项, List<壁纸差异项> 变更项, List<壁纸差异项> 已删除项) =
            await Task.Run(() => 比对(取全量(订阅), 取全量(官方), 取全量(本地), 比例 => 报告(枚举_比对阶段.比对, 60 + 10 * 比例)), 令牌);

        await 带进度灌入_异步(新增, 新增项, 70, 80, 令牌);
        await 带进度灌入_异步(变更, 变更项, 80, 90, 令牌);
        await 带进度灌入_异步(已删除, 已删除项, 90, 100, 令牌);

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
        IReadOnlyList<壁纸> 本地备份,
        Action<double>? 报告比例 = null)
    {
        int 总数 = 订阅.Count + 官方备份.Count + 本地备份.Count;
        int 已完成 = 0;

        void 记一笔()
        {
            已完成++;

            if (总数 > 0 && 已完成 % 32 == 0)
                报告比例?.Invoke((double)已完成 / 总数);
        }

        Dictionary<string, 壁纸> 合并 = new(StringComparer.OrdinalIgnoreCase);

        foreach (壁纸 项 in 订阅)
        {
            合并[项.标识] = 项;
            记一笔();
        }

        foreach (壁纸 项 in 官方备份)
        {
            if (!合并.ContainsKey(项.标识))
                合并[项.标识] = 项;

            记一笔();
        }

        List<壁纸差异项> 变更 = new();
        List<壁纸差异项> 已删除 = new();

        foreach (壁纸 项 in 本地备份)
        {
            记一笔();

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

        报告比例?.Invoke(1);

        return (新增, 变更, 已删除);
    }

    /// <summary>报告进度（夹在 0~100）</summary>
    private void 报告(枚举_比对阶段 阶段, double 百分比)
    {
        _当比对进度变化.触发((阶段, Math.Clamp(百分比, 0, 100)));
    }

    /// <summary>加载一个仓库，并把它的解析进度映射到 [起点, 终点] 这段区间（已读过的仓库直接落到终点）</summary>
    private async Task 带进度加载_异步(壁纸加载器 加载器, double 起点, double 终点, CancellationToken 令牌)
    {
        void 当加载进度((int 已完成, int 总数) 进度)
        {
            double 比例 = 进度.总数 <= 0 ? 1 : (double)进度.已完成 / 进度.总数;
            报告(枚举_比对阶段.读取仓库, 起点 + (终点 - 起点) * 比例);
        }

        加载器.当进度变化.订阅(当加载进度);

        try
        {
            await 加载器.加载_异步(令牌);
            报告(枚举_比对阶段.读取仓库, 终点);
        }
        finally
        {
            加载器.当进度变化.退订(当加载进度);
        }
    }

    /// <summary>灌一栏，并把分批灌入的进度映射到 [起点, 终点] 这段区间</summary>
    private async Task 带进度灌入_异步(数据集合属性<壁纸差异项> 目标, IReadOnlyList<壁纸差异项> 列表, double 起点, double 终点, CancellationToken 令牌)
    {
        void 当灌入进度(double 百分比) => 报告(枚举_比对阶段.刷新三栏, 起点 + (终点 - 起点) * (百分比 / 100.0));

        目标.进度回调.订阅(当灌入进度);

        try
        {
            await 灌入_异步(目标, 列表, 令牌);
            报告(枚举_比对阶段.刷新三栏, 终点);
        }
        finally
        {
            目标.进度回调.退订(当灌入进度);
        }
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
