using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 《本地化管理器》线程与并发回归：
/// 非界面线程切语言不抛异常、并发读文本与切语言不抛异常、未知词条回落不回归
/// <para>用例一律同步等待（《测试等待.直到》）：异步续体在本测试宿主上会落到线程池，
/// 界面队列会被非界面线程代为泵动，线程相关的观察就失去意义</para>
/// </summary>
public class 测试_本地化线程
{
    /// <summary>「框架:直接关闭」的中文文本</summary>
    private const string 中文文本 = "直接关闭";

    /// <summary>「框架:直接关闭」的英文文本</summary>
    private const string 英文文本 = "Close immediately";

    /// <summary>「框架:直接关闭」的日文文本</summary>
    private const string 日文文本 = "そのまま終了";

    /// <summary>生成物里不存在的词条（字典存在、词条不存在）</summary>
    private const string 未知词条 = "框架:不存在的词条";

    /// <summary>生成物里不存在的字典</summary>
    private const string 未知字典词条 = "不存在的字典:任意词条";

    private sealed class 文本收集器 : IObserver<string?>
    {
        public string? 最新 { get; private set; }

        public bool 若推送在界面线程 { get; private set; } = true;

        public int 推送线程号 { get; private set; }

        public void OnCompleted() { }

        public void OnError(Exception 异常) { }

        public void OnNext(string? 值)
        {
            最新 = 值;
            若推送在界面线程 = Dispatcher.UIThread.CheckAccess();
            推送线程号 = Environment.CurrentManagedThreadId;
        }
    }

    private static string 推送诊断(文本收集器 收集器) =>
        $"当前文本=<{收集器.最新}>，当前语言={本地化管理器.当前语言}，" +
        $"用例线程={Environment.CurrentManagedThreadId}，推送线程={收集器.推送线程号}，" +
        $"推送时可否访问界面={收集器.若推送在界面线程}";

    /// <summary>
    /// 后台线程切语言：调用本身不抛异常，新语言最终生效并推给可观察文本的订阅者，收尾切回中文
    /// <para>本用例不断言「推送发生在界面线程」：headless 宿主里跨线程投递的作业由宿主自己的调度线程执行，
    /// 与真实平台线程的对应关系不成立，那条语义只在真实应用里可观察（正是它在真实控件上抛 VerifyAccess 异常）</para>
    /// </summary>
    [AvaloniaFact]
    public void 后台线程切换语言_不抛异常且可观察文本跟随()
    {
        本地化管理器.初始化();
        本地化管理器.切换语言(枚举_语言.中文);

        var 收集器 = new 文本收集器();

        try
        {
            using (本地化管理器.可观察文本(本地化键_框架.直接关闭).Subscribe(收集器))
            {
                Assert.Equal(中文文本, 收集器.最新);

                var 切换任务 = Task.Run(() => 本地化管理器.切换语言(枚举_语言.英文));

                测试等待.直到(() => 切换任务.IsCompleted && 收集器.最新 == 英文文本,
                    "后台线程发起的切语言最终把英文文本推给订阅者",
                    () => $"{推送诊断(收集器)}，后台任务状态={切换任务.Status}");

                Assert.False(切换任务.IsFaulted, $"后台线程切换语言抛异常：{切换任务.Exception}");
                Assert.Equal(枚举_语言.英文, 本地化管理器.当前语言);
            }
        }
        finally
        {
            本地化管理器.切换语言(枚举_语言.中文);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal(枚举_语言.中文, 本地化管理器.当前语言);
    }

    /// <summary>
    /// 多个后台线程循环读文本 + 界面线程连续切语言：读侧不抛异常、不读到半成品文本，收尾后文本与当前语言一致
    /// </summary>
    [AvaloniaFact]
    public void 并发读取文本与切换语言_不抛异常且最终文本正确()
    {
        const int 读取线程数 = 4;
        const int 切换轮次 = 6;

        本地化管理器.初始化();
        本地化管理器.切换语言(枚举_语言.中文);

        var 读取异常集 = new ConcurrentQueue<Exception>();
        var 读到半成品集 = new ConcurrentQueue<string>();
        int 读取次数 = 0;

        using var 取消源 = new CancellationTokenSource();

        var 读取任务集 = Enumerable.Range(0, 读取线程数).Select(序号 => Task.Run(() =>
        {
            while (!取消源.IsCancellationRequested)
            {
                try
                {
                    string 文本 = 本地化管理器.获取本地化文本(本地化键_框架.直接关闭);

                    if (文本 != 中文文本 && 文本 != 英文文本 && 文本 != 日文文本)
                        读到半成品集.Enqueue($"第{序号}个读取线程读到<{文本}>");

                    Interlocked.Increment(ref 读取次数);
                }
                catch (Exception 异常)
                {
                    读取异常集.Enqueue(异常);
                    return;
                }
            }
        })).ToArray();

        try
        {
            测试等待.直到(() => Volatile.Read(ref 读取次数) >= 读取线程数, "各后台读取线程都已读到至少一条文本",
                () => $"累计读取 {Volatile.Read(ref 读取次数)} 次");

            for (int 轮次 = 0; 轮次 < 切换轮次; 轮次++)
            {
                int 起点次数 = Volatile.Read(ref 读取次数);

                本地化管理器.切换语言(轮次 % 2 == 0 ? 枚举_语言.英文 : 枚举_语言.中文);
                Dispatcher.UIThread.RunJobs();

                测试等待.直到(() => Volatile.Read(ref 读取次数) > 起点次数,
                    "切语言清空字典缓存后后台读取线程仍在正常取文本",
                    () => $"第 {轮次 + 1} 轮切语言后累计读取 {Volatile.Read(ref 读取次数)} 次");
            }

            本地化管理器.切换语言(枚举_语言.英文);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(英文文本, 本地化管理器.获取本地化文本(本地化键_框架.直接关闭));
        }
        finally
        {
            取消源.Cancel();

            try
            {
                Task.WaitAll(读取任务集, 5000);
            }
            catch (AggregateException 异常)
            {
                读取异常集.Enqueue(异常);
            }

            本地化管理器.切换语言(枚举_语言.中文);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Empty(读取异常集);
        Assert.Empty(读到半成品集);
        Assert.True(Volatile.Read(ref 读取次数) > 读取线程数 * 切换轮次,
            $"并发压力不足：整个用例只读了 {Volatile.Read(ref 读取次数)} 次");
        Assert.Equal(枚举_语言.中文, 本地化管理器.当前语言);
        Assert.Equal(中文文本, 本地化管理器.获取本地化文本(本地化键_框架.直接关闭));
    }

    /// <summary>
    /// 未知词条、未知字典与空标识仍返回既有回落占位文本（加锁与线程切换不改这条既有行为）
    /// </summary>
    [Fact]
    public void 未知文本标识_仍返回错误占位文本()
    {
        Assert.Equal($"_错误:<{未知词条}>获取失败_", 本地化管理器.获取本地化文本(未知词条));
        Assert.Equal($"_错误:<{未知字典词条}>获取失败_", 本地化管理器.获取本地化文本(未知字典词条));
        Assert.Equal("_错误:<没有分隔符>获取失败_", 本地化管理器.获取本地化文本("没有分隔符"));
        Assert.Equal("_错误:<>获取失败_", 本地化管理器.获取本地化文本(""));
    }
}
