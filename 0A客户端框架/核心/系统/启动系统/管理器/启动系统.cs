using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.管理器;

namespace _壁纸引擎工具箱.核心.启动;

/// <summary>
/// 启动系统：把框架各处的初始化登记为《启动步骤》，按层级有序执行
/// <para>执行语义：层内并行、层间串行；每步记录开始/完成/耗时，全部结束后广播《当启动完成》</para>
/// <para>自注册：核心与扩展都在各自文件里用 [ModuleInitializer] 登记步骤，核心不引用扩展；扩展整目录删除后其步骤自然消失</para>
/// <para>冲突防护：重名、名称为空、层级为负、启动已开始 —— 一律报错拒绝，不静默覆盖</para>
/// <para>执行环境：由 程序.Main 在 Avalonia 起来之前启动，此时界面尚不存在 —— 步骤内不要触碰界面</para>
/// </summary>
public static class 启动系统
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();
    private static readonly Dictionary<string, 启动步骤> _步骤字典 = new(StringComparer.Ordinal);
    private static readonly object _锁 = new();

    private static Task? _启动任务;

    /// <summary>当前启动状态</summary>
    public static 枚举_启动状态 状态 { get; private set; } = 枚举_启动状态.未启动;

    /// <summary>启动执行完毕时触发（成功或失败都会触发一次）</summary>
    public static 事件<启动报告> 当启动完成 { get; } = new 事件<启动报告>();

    /// <summary>已登记的启动步骤（按层级与名称排序，供诊断与日志使用）</summary>
    public static IReadOnlyList<启动步骤> 步骤清单
    {
        get
        {
            lock (_锁)
            {
                return 取排序步骤();
            }
        }
    }

    /// <summary>
    /// 登记一个启动步骤（由各管理器在自己的文件里调用）
    /// </summary>
    /// <param name="步骤">启动步骤</param>
    public static void 注册(启动步骤 步骤)
    {
        lock (_锁)
        {
            if (状态 != 枚举_启动状态.未启动)
            {
                日志.报错($"启动已开始，启动步骤<{步骤.名称}>登记被拒绝。");
                return;
            }

            if (string.IsNullOrWhiteSpace(步骤.名称))
            {
                日志.报错("启动步骤名称为空，登记被拒绝。");
                return;
            }

            if (步骤.层级 < 0)
            {
                日志.报错($"启动步骤<{步骤.名称}>的层级[{步骤.层级}]为负数，登记被拒绝。");
                return;
            }

            if (_步骤字典.TryGetValue(步骤.名称, out var 已存在步骤))
            {
                日志.报错($"启动步骤<{步骤.名称}>重名（已存在同名步骤，层级[{已存在步骤.层级}]），本次登记被拒绝。");
                return;
            }

            _步骤字典[步骤.名称] = 步骤;
        }
    }

    /// <summary>
    /// 登记一个管理器：从《接口_管理器》读取名称、启动层级与初始化动作，组建启动步骤
    /// </summary>
    /// <param name="管理器">管理器实例（实现《接口_管理器》）</param>
    public static void 注册(接口_管理器 管理器)
    {
        注册(启动步骤.异步(管理器.名称, 管理器.启动层级, 管理器.初始化_异步));
    }

    /// <summary>
    /// 登记一个管理器（泛型糖：自动取其 实例）
    /// </summary>
    public static void 注册管理器<T管理器>() where T管理器 : 接口_管理器<T管理器>
    {
        注册(T管理器.实例);
    }
    /// <summary>
    /// 开始启动
    /// <para>幂等：重复调用返回同一个任务</para>
    /// </summary>
    /// <returns>启动任务</returns>
    public static Task 开始启动_异步()
    {
        lock (_锁)
        {
            if (_启动任务 != null)
                return _启动任务;

            状态 = 枚举_启动状态.启动中;
            _启动任务 = 执行启动_异步(取排序步骤());
            return _启动任务;
        }
    }

    private static List<启动步骤> 取排序步骤()
    {
        return _步骤字典.Values
            .OrderBy(步骤 => 步骤.层级)
            .ThenBy(步骤 => 步骤.名称, StringComparer.Ordinal)
            .ToList();
    }

    private static async Task 执行启动_异步(IReadOnlyList<启动步骤> 步骤列表)
    {
        var 总秒表 = Stopwatch.StartNew();
        int 层级数 = 步骤列表.Select(步骤 => 步骤.层级).Distinct().Count();

        日志.记录($"启动系统开始执行：共 {步骤列表.Count} 个步骤，分 {层级数} 层。");

        foreach (var 步骤 in 步骤列表)
            日志.记录($"  启动清单[{步骤.层级}] {步骤.名称}");

        int 失败数 = 0;
        bool 若已中止 = false;

        foreach (var 层 in 步骤列表.GroupBy(步骤 => 步骤.层级).OrderBy(组 => 组.Key))
        {
            日志.记录($"启动第 {层.Key} 层，共 {层.Count()} 个步骤。");

            var 层结果 = await Task.WhenAll(层.Select(执行单步_异步));

            var 失败步骤 = 层结果.Where(结果 => 结果.异常 != null).Select(结果 => 结果.步骤).ToList();
            失败数 += 失败步骤.Count;

            if (失败步骤.Any(步骤 => 步骤.若关键))
            {
                若已中止 = true;
                string 失败名称 = string.Join("、", 失败步骤.Where(步骤 => 步骤.若关键).Select(步骤 => 步骤.名称));
                日志.报错($"第 {层.Key} 层存在关键步骤失败（{失败名称}），启动中止。");
                break;
            }
        }

        总秒表.Stop();
        状态 = 若已中止 ? 枚举_启动状态.已失败 : 枚举_启动状态.已就绪;

        日志.记录($"启动系统执行完毕：状态<{状态}>，共 {步骤列表.Count} 步，失败 {失败数} 步，总耗时 {总秒表.ElapsedMilliseconds} 毫秒。");

        当启动完成.触发(new 启动报告(状态, 步骤列表.Count, 失败数, 总秒表.Elapsed));
    }

    private static async Task<(启动步骤 步骤, Exception? 异常)> 执行单步_异步(启动步骤 步骤)
    {
        var 秒表 = Stopwatch.StartNew();

        try
        {
            日志.记录($"开始启动步骤<{步骤.名称}>（层级 {步骤.层级}）。");
            await 步骤.动作();
            日志.记录($"启动步骤<{步骤.名称}>完成，耗时 {秒表.ElapsedMilliseconds} 毫秒。");
            return (步骤, null);
        }
        catch (Exception 异常)
        {
            日志.报错($"启动步骤<{步骤.名称}>失败，耗时 {秒表.ElapsedMilliseconds} 毫秒。异常信息如下:\n{异常}");
            return (步骤, 异常);
        }
    }
}
