using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 测试等待助手：把「固定睡一段毫秒再断言」换成「等条件成立再断言」
/// <para>每轮先跑一遍界面队列再判条件，条件不成立时阻塞一个间隔；超时抛出带条件描述、已等待毫秒与关键状态的异常</para>
/// <para>阻塞式轮询不让出界面线程，因此等待期间不会被别的用例插进来改写共享静态状态</para>
/// </summary>
internal static class 测试等待
{
    /// <summary>默认超时毫秒</summary>
    internal const int 默认超时毫秒 = 3000;

    /// <summary>默认轮询间隔毫秒</summary>
    internal const int 默认间隔毫秒 = 10;

    /// <summary>超时上限毫秒：任何一次等待都不许超过 5 秒</summary>
    internal const int 超时上限毫秒 = 5000;

    /// <summary>
    /// 等到条件成立；期间持续跑界面队列
    /// </summary>
    /// <param name="条件">需要成立的条件</param>
    /// <param name="条件描述">条件的中文描述（进超时消息）</param>
    /// <param name="诊断">取关键状态的函数（进超时消息）</param>
    /// <param name="超时毫秒">超时上限，默认 3000，不得超过 5000</param>
    /// <param name="间隔毫秒">轮询间隔，默认 10</param>
    /// <exception cref="TimeoutException">超时仍未成立</exception>
    internal static void 直到(Func<bool> 条件, string 条件描述, Func<string> 诊断,
        int 超时毫秒 = 默认超时毫秒, int 间隔毫秒 = 默认间隔毫秒)
    {
        校验参数(条件, 条件描述, 超时毫秒, 间隔毫秒);
        ArgumentNullException.ThrowIfNull(诊断);

        var 秒表 = Stopwatch.StartNew();

        while (true)
        {
            Dispatcher.UIThread.RunJobs();

            if (条件())
                return;

            long 已等待毫秒 = 秒表.ElapsedMilliseconds;
            if (已等待毫秒 >= 超时毫秒)
                throw new TimeoutException(建超时说明("等待条件成立超时", 条件描述, 已等待毫秒, 超时毫秒, 间隔毫秒, 诊断));

            Thread.Sleep(间隔毫秒);
        }
    }

    /// <summary>
    /// 等到条件成立（不带附加诊断）
    /// </summary>
    /// <param name="条件">需要成立的条件</param>
    /// <param name="条件描述">条件的中文描述（进超时消息）</param>
    /// <param name="超时毫秒">超时上限，默认 3000，不得超过 5000</param>
    /// <param name="间隔毫秒">轮询间隔，默认 10</param>
    /// <exception cref="TimeoutException">超时仍未成立</exception>
    internal static void 直到(Func<bool> 条件, string 条件描述,
        int 超时毫秒 = 默认超时毫秒, int 间隔毫秒 = 默认间隔毫秒)
    {
        直到(条件, 条件描述, () => "无附加诊断", 超时毫秒, 间隔毫秒);
    }

    /// <summary>
    /// 在整段观察期内持续跑界面队列，并确认条件一直成立（用于「不该再增长 / 不该再触发」这类反证）
    /// </summary>
    /// <param name="条件">观察期内必须始终成立的条件</param>
    /// <param name="条件描述">条件的中文描述（进异常消息）</param>
    /// <param name="诊断">取关键状态的函数（进异常消息）</param>
    /// <param name="观察毫秒">观察期长度，不得超过 5000</param>
    /// <param name="间隔毫秒">轮询间隔，默认 10</param>
    /// <exception cref="TimeoutException">观察期内条件被打破</exception>
    internal static void 保持(Func<bool> 条件, string 条件描述, Func<string> 诊断, int 观察毫秒,
        int 间隔毫秒 = 默认间隔毫秒)
    {
        校验参数(条件, 条件描述, 观察毫秒, 间隔毫秒);
        ArgumentNullException.ThrowIfNull(诊断);

        var 秒表 = Stopwatch.StartNew();

        while (秒表.ElapsedMilliseconds < 观察毫秒)
        {
            Dispatcher.UIThread.RunJobs();

            if (!条件())
            {
                long 已观察毫秒 = 秒表.ElapsedMilliseconds;
                throw new TimeoutException(建超时说明($"观察期内条件被打破（第 {已观察毫秒} 毫秒）", 条件描述,
                    已观察毫秒, 观察毫秒, 间隔毫秒, 诊断));
            }

            Thread.Sleep(间隔毫秒);
        }

        Dispatcher.UIThread.RunJobs();

        if (!条件())
            throw new TimeoutException(建超时说明("观察期结束时条件已不成立", 条件描述, 观察毫秒, 观察毫秒, 间隔毫秒, 诊断));
    }

    /// <summary>
    /// 等到条件成立（异步版，给本来就要 await 的用例用）
    /// </summary>
    /// <param name="条件">需要成立的条件</param>
    /// <param name="条件描述">条件的中文描述（进超时消息）</param>
    /// <param name="诊断">取关键状态的函数（进超时消息）</param>
    /// <param name="超时毫秒">超时上限，默认 3000，不得超过 5000</param>
    /// <param name="间隔毫秒">轮询间隔，默认 10</param>
    /// <exception cref="TimeoutException">超时仍未成立</exception>
    internal static async Task 直到异步(Func<bool> 条件, string 条件描述, Func<string> 诊断,
        int 超时毫秒 = 默认超时毫秒, int 间隔毫秒 = 默认间隔毫秒)
    {
        校验参数(条件, 条件描述, 超时毫秒, 间隔毫秒);
        ArgumentNullException.ThrowIfNull(诊断);

        var 秒表 = Stopwatch.StartNew();

        while (true)
        {
            Dispatcher.UIThread.RunJobs();

            if (条件())
                return;

            long 已等待毫秒 = 秒表.ElapsedMilliseconds;
            if (已等待毫秒 >= 超时毫秒)
                throw new TimeoutException(建超时说明("等待条件成立超时", 条件描述, 已等待毫秒, 超时毫秒, 间隔毫秒, 诊断));

            await Task.Delay(间隔毫秒);
        }
    }

    /// <summary>
    /// 在整段观察期内运行界面队列，并确认条件一直成立（异步版）
    /// </summary>
    /// <param name="条件">观察期内必须始终成立的条件</param>
    /// <param name="条件描述">条件的中文描述（进异常消息）</param>
    /// <param name="诊断">取关键状态的函数（进异常消息）</param>
    /// <param name="观察毫秒">观察期长度，不得超过 5000</param>
    /// <param name="间隔毫秒">轮询间隔，默认 10</param>
    /// <exception cref="TimeoutException">观察期内条件被打破</exception>
    internal static async Task 保持异步(Func<bool> 条件, string 条件描述, Func<string> 诊断, int 观察毫秒,
        int 间隔毫秒 = 默认间隔毫秒)
    {
        校验参数(条件, 条件描述, 观察毫秒, 间隔毫秒);
        ArgumentNullException.ThrowIfNull(诊断);

        var 秒表 = Stopwatch.StartNew();

        while (秒表.ElapsedMilliseconds < 观察毫秒)
        {
            Dispatcher.UIThread.RunJobs();

            if (!条件())
            {
                long 已观察毫秒 = 秒表.ElapsedMilliseconds;
                throw new TimeoutException(建超时说明($"观察期内条件被打破（第 {已观察毫秒} 毫秒）", 条件描述,
                    已观察毫秒, 观察毫秒, 间隔毫秒, 诊断));
            }

            await Task.Delay(间隔毫秒);
        }

        Dispatcher.UIThread.RunJobs();

        if (!条件())
            throw new TimeoutException(建超时说明("观察期结束时条件已不成立", 条件描述, 观察毫秒, 观察毫秒, 间隔毫秒, 诊断));
    }

    private static void 校验参数(Func<bool> 条件, string 条件描述, int 毫秒上限, int 间隔毫秒)
    {
        ArgumentNullException.ThrowIfNull(条件);
        ArgumentException.ThrowIfNullOrWhiteSpace(条件描述);

        if (毫秒上限 <= 0 || 毫秒上限 > 超时上限毫秒)
            throw new ArgumentOutOfRangeException(nameof(毫秒上限), 毫秒上限, $"等待时长必须在 1 到 {超时上限毫秒} 毫秒之间");

        if (间隔毫秒 <= 0 || 间隔毫秒 > 毫秒上限)
            throw new ArgumentOutOfRangeException(nameof(间隔毫秒), 间隔毫秒, $"轮询间隔必须在 1 到 {毫秒上限} 毫秒之间");
    }

    private static string 建超时说明(string 结论, string 条件描述, long 已等待毫秒, int 上限毫秒, int 间隔毫秒,
        Func<string> 诊断)
    {
        string 状态;

        try
        {
            状态 = 诊断();
        }
        catch (Exception 异常)
        {
            状态 = $"诊断取值时抛出 {异常.GetType().Name}：{异常.Message}";
        }

        return $"{结论}：{条件描述}；已等待 {已等待毫秒} 毫秒（上限 {上限毫秒} 毫秒，轮询间隔 {间隔毫秒} 毫秒）；关键状态：{状态}";
    }
}
