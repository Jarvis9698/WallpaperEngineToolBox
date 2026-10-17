using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 壁纸加载器：一个仓库的读取器（枚举目录 → 并行解析 → 分批灌入数据集合 + 目录大小统计）
/// <para>并发要点：每次加载递增"代次"，回填前比对，旧任务的结果一律丢弃（防串话）；每个仓库一个实例，互不共享状态</para>
/// <para>加载期间用《仓库路径锁》锁住本仓库 —— 设置页对应那一行会自动禁用</para>
/// <para>进度与状态事件可能在后台线程触发，界面订阅者自行切回 UI 线程</para>
/// </summary>
public sealed class 壁纸加载器
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    private readonly 接口_仓库规则 _规则;
    private readonly object _同步 = new();
    private readonly List<壁纸> _全量列表 = new();
    private readonly 事件<(int 已完成, int 总数)> _当进度变化 = new();
    private readonly 事件<枚举_加载状态> _当状态变化 = new();
    private readonly 事件<壁纸> _当大小统计完成 = new();
    private readonly 事件<(int 已完成, int 总数)> _当统计进度变化 = new();

    private CancellationTokenSource? _当前取消;
    private int _代次;
    private bool _若统计完成 = true;
    private int _统计完成数;
    private int _统计总数;

    /// <summary>
    /// 构造：绑定仓库（规则由《仓库规则集》自动匹配）
    /// </summary>
    /// <param name="仓库">仓库类型</param>
    public 壁纸加载器(枚举_壁纸仓库 仓库)
    {
        this.仓库 = 仓库;
        _规则 = 仓库规则集.取(仓库);
        壁纸集 = new 数据集合属性<壁纸>();
    }

    /// <summary>仓库类型</summary>
    public 枚举_壁纸仓库 仓库 { get; }

    /// <summary>数据集合（分批灌入，UI 绑定它）</summary>
    public 数据集合属性<壁纸> 壁纸集 { get; }

    /// <summary>解析进度（已完成 / 总数）</summary>
    public 接口_只读事件<(int 已完成, int 总数)> 当进度变化 => _当进度变化;

    /// <summary>状态变化</summary>
    public 接口_只读事件<枚举_加载状态> 当状态变化 => _当状态变化;

    /// <summary>某个壁纸的目录大小补算完成（界面借此把详情里的「统计中…」换成真实大小）</summary>
    public 接口_只读事件<壁纸> 当大小统计完成 => _当大小统计完成;

    /// <summary>大小补算进度（已完成 / 总数）</summary>
    public 接口_只读事件<(int 已完成, int 总数)> 当统计进度变化 => _当统计进度变化;

    /// <summary>当前目录（由《壁纸管理器》从本地设置挂入）</summary>
    public string 目录 { get; private set; } = "";

    /// <summary>当前状态</summary>
    public 枚举_加载状态 状态 { get; private set; } = 枚举_加载状态.未加载;

    /// <summary>上一次加载跳过的目录数（无清单 / 坏清单）</summary>
    public int 跳过数 { get; private set; }

    /// <summary>数据版本号：每次灌入完成 +1（视图侧据此判断"要不要重建列表"，避免页面来回切换时重复重建）</summary>
    public int 数据版本 { get; private set; }

    /// <summary>最近一次加载失败的原因（成功 / 进行中时为空；界面把它显示在空态里，用户不用翻日志就知道为什么）</summary>
    public string 最近失败原因 { get; private set; } = "";

    /// <summary>目录大小是否都补算完了（按大小排序前要等它；没数据 / 没在统计时为真）</summary>
    public bool 若统计完成
    {
        get
        {
            lock (_同步)
                return _若统计完成;
        }
    }

    /// <summary>等目录大小补算完（没在统计时立刻返回）</summary>
    public async Task 等待大小统计_异步(CancellationToken 令牌 = default)
    {
        while (!若统计完成)
        {
            令牌.ThrowIfCancellationRequested();
            await Task.Delay(80, 令牌);
        }
    }

    /// <summary>确保单个壁纸的目录大小已补算（详情面板用：后台算完会触发《当大小统计完成》）</summary>
    public Task 确保大小_异步(壁纸 目标, CancellationToken 令牌 = default)
    {
        return 目标.已统计大小
            ? Task.CompletedTask
            : Task.Run(() => 统计单个大小(目标, 令牌), 令牌);
    }

    /// <summary>
    /// 设置目录：目录变化会取消当前加载、清空数据并回到"未加载"
    /// </summary>
    /// <param name="目录">仓库根目录</param>
    public void 设置目录(string 目录)
    {
        string 新目录 = 目录 ?? "";

        if (this.目录 == 新目录)
            return;

        this.目录 = 新目录;
        取消当前加载();
        清空();
        置状态(枚举_加载状态.未加载);
    }

    /// <summary>
    /// 加载（幂等：加载中 / 已加载直接返回）
    /// </summary>
    /// <param name="外部令牌">外部取消令牌（与内部令牌联动）</param>
    public async Task 加载_异步(CancellationToken 外部令牌 = default)
    {
        lock (_同步)
        {
            if (状态 == 枚举_加载状态.加载中 || 状态 == 枚举_加载状态.已加载)
                return;
        }

        await 执行加载_异步(外部令牌);
    }

    /// <summary>
    /// 重新加载：取消当前加载 → 清空 → 从头再来
    /// </summary>
    /// <param name="外部令牌">外部取消令牌（与内部令牌联动）</param>
    public async Task 重新加载_异步(CancellationToken 外部令牌 = default)
    {
        取消当前加载();
        清空();
        await 执行加载_异步(外部令牌);
    }

    /// <summary>取消当前加载（不影响已加载的数据）</summary>
    public void 取消当前加载()
    {
        lock (_同步)
            _当前取消?.Cancel();
    }

    /// <summary>
    /// 清空数据集合与内部快照（回到未加载前的样子）
    /// <para>UI 线程调用时同步清空（换目录后立刻看不到旧数据）；其它线程则派发到 UI 线程清空</para>
    /// </summary>
    public void 清空()
    {
        lock (_同步)
        {
            _全量列表.Clear();
            _若统计完成 = true;      // 没有数据就没有待补算的大小
            _统计完成数 = 0;
            _统计总数 = 0;
        }

        壁纸集.取消添加数据();

        if (Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            壁纸集.Clear();
        else
            Avalonia.Threading.Dispatcher.UIThread.Post(壁纸集.Clear);
    }

    /// <summary>
    /// 取视图：按《壁纸取用条件》过滤 + 排序（纯函数，操作内部快照，不碰界面）
    /// </summary>
    /// <param name="条件">分级三开关 + 排序类型</param>
    public IReadOnlyList<壁纸> 取视图(壁纸取用条件 条件)
    {
        List<壁纸> 快照;

        lock (_同步)
            快照 = new List<壁纸>(_全量列表);

        return 条件.应用到(快照);
    }

    /// <summary>
    /// 按标识取壁纸（取不到返回 null）
    /// </summary>
    /// <param name="标识">壁纸标识</param>
    public 壁纸? 取(string 标识)
    {
        lock (_同步)
            return _全量列表.FirstOrDefault(条目 => 条目.标识 == 标识);
    }

    private async Task 执行加载_异步(CancellationToken 外部令牌)
    {
        int 本次代次;
        CancellationTokenSource 本次取消;

        lock (_同步)
        {
            _当前取消?.Cancel();
            _当前取消?.Dispose();

            本次取消 = 外部令牌.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(外部令牌)
                : new CancellationTokenSource();

            _当前取消 = 本次取消;
            本次代次 = ++_代次;
        }

        CancellationToken 令牌 = 本次取消.Token;
        置状态(枚举_加载状态.加载中);

        lock (_同步)
            _若统计完成 = false;      // 新数据的大小还没补：等《等待大小统计_异步》的人要在这里等住

        string 当前目录 = 目录;

        if (string.IsNullOrWhiteSpace(当前目录) || !Directory.Exists(当前目录))
        {
            日志.记录($"仓库<{仓库}>未配置目录或目录不存在，按空数据加载：<{当前目录}>");
            await 回填_异步(本次代次, [], 0);
            开始补算大小([], 本次代次, CancellationToken.None);
            return;
        }

        var 计时 = Stopwatch.StartNew();

        try
        {
            using (仓库路径锁.锁定(仓库))
            {
                // ① 枚举：哪些子目录算壁纸（规矩交给《仓库规则》，加载流程不写 if(仓库==解包)）
                //    跑在后台线程：目录枚举 + 每个子目录一次存在性检查是几百次文件系统调用，
                //    放在调用方（界面线程）上跑会正好堵住「遮罩刚开、还没画出来」的那一帧（2026-10-12 用户反馈重新读取卡在进度条之前）
                List<string> 壁纸目录集 = await Task.Run(
                    () =>
                    {
                        List<string> 命中 = new();

                        foreach (string 子目录 in Directory.EnumerateDirectories(当前目录))
                        {
                            令牌.ThrowIfCancellationRequested();

                            if (_规则.若是壁纸目录(子目录))
                                命中.Add(子目录);
                        }

                        return 命中;
                    },
                    令牌);

                int 总数 = 壁纸目录集.Count;
                报告进度(0, 总数);

                // ② 并行解析：目录级分片，谁空谁取下一个；结果按下标写回，保证顺序稳定
                var 结果 = new 壁纸?[总数];
                int 已完成 = 0;
                int 工作序号 = -1;
                int 跳过数 = 0;
                int 并行度 = 取并行度();
                int 工作数 = Math.Clamp(并行度, 1, Math.Max(1, 总数));

                var 工作集 = new Task[工作数];

                for (int i = 0; i < 工作数; i++)
                {
                    工作集[i] = Task.Run(async () =>
                    {
                        while (true)
                        {
                            令牌.ThrowIfCancellationRequested();

                            int 下标 = Interlocked.Increment(ref 工作序号);

                            if (下标 >= 总数)
                                return;

                            壁纸? 条目 = await 目录解析.解析_异步(壁纸目录集[下标], _规则, 令牌).ConfigureAwait(false);
                            结果[下标] = 条目;

                            if (条目 is null)
                                Interlocked.Increment(ref 跳过数);

                            报告进度(Interlocked.Increment(ref 已完成), 总数);
                        }
                    }, 令牌);
                }

                await Task.WhenAll(工作集);

                List<壁纸> 最终列表 = 结果.Where(条目 => 条目 is not null).Select(条目 => 条目!).ToList();

                await 回填_异步(本次代次, 最终列表, 跳过数);

                // 目录大小不进加载主流程：卡片先出来，大小在后台慢慢补（按大小排序时再等它，见《若统计完成》）
                开始补算大小(最终列表, 本次代次, 令牌);

                if (若仍是本次(本次代次))
                    最近失败原因 = "";
                    日志.记录($"仓库<{仓库}>加载完成：{最终列表.Count} 条，跳过 {跳过数} 条，并行度 {并行度}，耗时 {计时.ElapsedMilliseconds} ms");
            }
        }
        catch (OperationCanceledException)
        {
            日志.记录($"仓库<{仓库}>加载已取消（已加载的数据保持不变）。");
            置状态(枚举_加载状态.已取消, 限定代次: 本次代次);

            lock (_同步)
                _若统计完成 = true;      // 这次没跑成，别把等统计的调用方挂住
        }
        catch (Exception 异常)
        {
            日志.报错($"仓库<{仓库}>加载失败。异常信息如下:\n{异常}");

            string 原因 = 异常.Message.Trim();
            最近失败原因 = 原因.Length > 200 ? 原因[..200] + "…" : 原因;

            置状态(枚举_加载状态.失败, 限定代次: 本次代次);

            lock (_同步)
                _若统计完成 = true;      // 没有数据要补算，别把等统计的调用方挂住
        }
    }

    /// <summary>
    /// 后台补算目录大小（一个后台线程按序走；取消 / 换目录 / 又一次加载都会停下）
    /// <para>为什么不放进加载主流程：大小只有详情面板和「按大小排序」用得上，而递归统计要把每个壁纸目录整棵树走一遍——
    /// 进页面先出卡片更重要（2026-10-11 用户反馈「本地备份页加载非常慢」后改的）</para>
    /// <para>每算完一个都触发《当大小统计完成》；全部算完把《若统计完成》置真（按大小排序前会等它）</para>
    /// </summary>
    private void 开始补算大小(IReadOnlyList<壁纸> 列表, int 代次, CancellationToken 令牌)
    {
        lock (_同步)
        {
            _统计总数 = 列表.Count;
            _统计完成数 = 0;
            _若统计完成 = 列表.Count == 0;
        }

        if (列表.Count == 0)
            return;

        _ = Task.Run(() =>
        {
            foreach (壁纸 条目 in 列表)
            {
                if (令牌.IsCancellationRequested || !若仍是本次(代次))
                    return;

                try
                {
                    统计单个大小(条目, 令牌);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception 异常)
                {
                    日志.调试($"补算目录大小失败（已跳过）。壁纸<{条目.标识}>，异常信息如下:\n{异常.Message}");
                }

                int 已完成;
                int 总数;

                lock (_同步)
                {
                    已完成 = ++_统计完成数;
                    总数 = _统计总数;

                    if (已完成 >= 总数)
                        _若统计完成 = true;      // 先置真再触发，订阅者才看得到「全部完成」
                }

                _当统计进度变化.触发((已完成, 总数));
            }
        });
    }

    /// <summary>算一个壁纸的目录大小并回写（已算过直接返回；算完触发《当大小统计完成》）</summary>
    private void 统计单个大小(壁纸 目标, CancellationToken 令牌)
    {
        if (目标.已统计大小)
            return;

        目标.目录大小 = 目录解析.统计目录大小(目标.目录路径, 令牌);
        目标.已统计大小 = true;

        _当大小统计完成.触发(目标);
    }

    /// <summary>
    /// 回填：更新内部快照 → 让数据集合分批灌入 → **等它灌完**才置"已加载"
    /// <para>状态语义：已加载 = 数据确实就绪（集合里已有全部条目），页面可以直接用 Count 判断空态</para>
    /// </summary>
    private async Task 回填_异步(int 代次, IReadOnlyList<壁纸> 列表, int 跳过数)
    {
        if (!若仍是本次(代次))
            return;

        lock (_同步)
        {
            _全量列表.Clear();
            _全量列表.AddRange(列表);
            this.跳过数 = 跳过数;
        }

        var 完成源 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Action 当灌入完成 = () => 完成源.TrySetResult();
        Action<Exception> 当灌入异常 = 异常 => 完成源.TrySetException(异常);

        壁纸集.加载完成回调.订阅(当灌入完成);
        壁纸集.加载异常回调.订阅(当灌入异常);

        try
        {
            壁纸集.设置数据(列表);
            await 完成源.Task;
        }
        catch (Exception 异常)
        {
            日志.报错($"仓库<{仓库}>数据灌入失败。异常信息如下:\n{异常}");
            置状态(枚举_加载状态.失败, 限定代次: 代次);
            return;
        }
        finally
        {
            壁纸集.加载完成回调.退订(当灌入完成);
            壁纸集.加载异常回调.退订(当灌入异常);
        }

        数据版本++;
        置状态(枚举_加载状态.已加载, 限定代次: 代次);
    }

    private bool 若仍是本次(int 代次)
    {
        lock (_同步)
            return _代次 == 代次;
    }

    /// <summary>
    /// 取并行度：设置值是**上限**——自动（0）取 min(4, 核数)；具体数字最多开到核数（设备开不满就按实际来）
    /// </summary>
    private static int 取并行度()
    {
        int 设置值 = 本地设置管理器.当前本地设置.加载线程数;
        int 核数 = Math.Max(1, Environment.ProcessorCount);

        return 设置值 <= 0
            ? Math.Clamp(Math.Min(4, 核数), 1, 16)
            : Math.Clamp(Math.Min(设置值, 核数), 1, 16);
    }

    private void 报告进度(int 已完成, int 总数)
        => _当进度变化.触发((已完成, 总数));

    private void 置状态(枚举_加载状态 新状态, int? 限定代次 = null)
    {
        if (限定代次 is int 代次 && !若仍是本次(代次))
            return;

        lock (_同步)
        {
            if (状态 == 新状态)
                return;

            状态 = 新状态;
        }

        _当状态变化.触发(新状态);
    }
}
