using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using NLog;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 缩略图加载器：把预览图按目标宽采样解码成缩略图，带内存 LRU 缓存与「可见优先」的预热
/// <para>策略（《开发文档/后端设计》§3.5 决策 4）：按目标宽采样解码（DecodeToWidth）+ 可见项优先 + 视口上下各预热一屏 +
/// 内存 LRU 上限；超大预览图（超过《超大阈值》）用更小的目标宽解码，避免单张卡帧；缺失 / 解码失败返回 null
/// （界面按《占位宽高比》预留位置，避免跳动）</para>
/// <para>线程：解码在后台线程完成；返回的 Bitmap 与线程无关，可直接在 UI 线程绑定。**缓存里的实例是共享的，调用方不要 Dispose**</para>
/// </summary>
public sealed class 缩略图加载器 : IDisposable
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>默认目标宽（壁纸墙卡片宽度量级）</summary>
    public const int 默认目标宽 = 160;

    /// <summary>超过这个大小（字节）的预览图按「超大」处理：目标宽减半，避免单张解码占用过久</summary>
    public const long 超大阈值 = 1024 * 1024;

    /// <summary>占位块宽高比（16:9）——界面在缩略图未就绪 / 缺失时按它预留位置</summary>
    public const double 占位宽高比 = 16d / 9d;

    private readonly object _同步 = new();
    private readonly Dictionary<string, LinkedListNode<缓存项>> _缓存 = new();
    private readonly LinkedList<缓存项> _访问序 = new();
    private readonly HashSet<string> _失败键 = new();

    private int _缓存上限 = 512;
    private int _可见请求数;
    private int _已解码次数;

    /// <summary>唯一实例（缓存与预热都在这一个实例里）</summary>
    public static 缩略图加载器 实例 { get; } = new();

    private 缩略图加载器()
    {
    }

    /// <summary>内存缓存条数上限（超出按 LRU 淘汰；160×90 的一条约 56 KB，512 条约 28 MB）</summary>
    public int 缓存上限
    {
        get => _缓存上限;
        set
        {
            _缓存上限 = Math.Max(1, value);

            lock (_同步)
                淘汰到上限();
        }
    }

    /// <summary>当前缓存条数</summary>
    public int 缓存条数
    {
        get
        {
            lock (_同步)
                return _缓存.Count;
        }
    }

    /// <summary>累计真正执行过解码的次数（缓存命中不计；诊断与性能验证用）</summary>
    public int 已解码次数 => Volatile.Read(ref _已解码次数);

    /// <summary>
    /// 取缩略图：缓存命中直接返回；未命中则后台解码
    /// </summary>
    /// <param name="目标">壁纸（用它的《预览图完整路径》）</param>
    /// <param name="目标宽">目标宽度（超大图会自动减半）</param>
    /// <param name="令牌">取消令牌</param>
    /// <returns>缩略图；没有预览图 / 解码失败返回 null（取消原样抛出）</returns>
    public async Task<Bitmap?> 取缩略图_异步(壁纸 目标, int 目标宽 = 默认目标宽, CancellationToken 令牌 = default)
    {
        string 路径 = 目标.预览图完整路径;

        if (string.IsNullOrWhiteSpace(路径) || !File.Exists(路径))
        {
            日志.调试($"壁纸<{目标.标识}>没有可用的预览图（目录<{目标.目录路径}>）。");
            return null;
        }

        string 键 = 取缓存键(路径, 目标宽, out int 实际宽);

        if (若缓存中(键, out Bitmap? 命中))
            return 命中;

        if (若已知失败(键))
            return null;

        Interlocked.Increment(ref _可见请求数);
        try
        {
            Bitmap? 解码结果 = await Task.Run(() => 解码(路径, 实际宽, 键), 令牌);
            if (解码结果 is null)
                return null;

            lock (_同步)
            {
                // 同一张图可能被并发请求：后到的丢弃自己的结果，用先进缓存的实例
                if (若缓存中(键, out Bitmap? 已有))
                {
                    解码结果.Dispose();
                    return 已有;
                }

                写入缓存(键, 解码结果);
            }

            return 解码结果;
        }
        finally
        {
            Interlocked.Decrement(ref _可见请求数);
        }
    }

    /// <summary>
    /// 预热：按顺序把列表里的缩略图解码进缓存（列表由页面按「视口上下各一屏」给出）
    /// <para>可见优先：只要还有可见请求在解码，预热就等着让路，不跟界面抢磁盘与 CPU</para>
    /// </summary>
    /// <param name="列表">要预热的壁纸（已缓存的自动跳过）</param>
    /// <param name="目标宽">目标宽度</param>
    /// <param name="令牌">取消令牌</param>
    public async Task 预热_异步(IReadOnlyList<壁纸> 列表, int 目标宽 = 默认目标宽, CancellationToken 令牌 = default)
    {
        foreach (壁纸 条目 in 列表)
        {
            令牌.ThrowIfCancellationRequested();

            string 路径 = 条目.预览图完整路径;
            if (string.IsNullOrWhiteSpace(路径) || !File.Exists(路径))
                continue;

            string 键 = 取缓存键(路径, 目标宽, out _);
            if (若缓存中(键, out _) || 若已知失败(键))
                continue;

            while (Volatile.Read(ref _可见请求数) > 0)
                await Task.Delay(30, 令牌);

            try
            {
                await 取缩略图_异步(条目, 目标宽, 令牌);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception 异常)
            {
                日志.调试($"预热缩略图失败（已跳过）。异常信息如下:\n{异常.Message}");
            }
        }
    }

    /// <summary>清空缓存（释放全部缩略图与失败记录）</summary>
    public void 清空缓存()
    {
        lock (_同步)
        {
            foreach (缓存项 项 in _访问序)
                项.图.Dispose();

            _访问序.Clear();
            _缓存.Clear();
            _失败键.Clear();
        }
    }

    /// <inheritdoc />
    public void Dispose() => 清空缓存();

    /// <summary>由路径与目标宽算缓存键（超大图的目标宽减半，故实际宽要进键）</summary>
    private string 取缓存键(string 路径, int 目标宽, out int 实际宽)
    {
        long 文件大小 = 0;
        try
        {
            文件大小 = new FileInfo(路径).Length;
        }
        catch (Exception)
        {
            // 取不到大小就按普通图处理
        }

        实际宽 = 文件大小 > 超大阈值 ? Math.Max(64, 目标宽 / 2) : 目标宽;

        if (文件大小 > 超大阈值)
            日志.调试($"预览图超过《超大阈值》（{文件大小} 字节），按更小的目标宽解码：{目标宽} → {实际宽}。文件<{路径}>");

        return 实际宽 + "|" + 路径;
    }

    private Bitmap? 解码(string 路径, int 实际宽, string 键)
    {
        try
        {
            // 共享方式给足（ReadWrite + Delete）：解码是短时的，但别在这期间把文件锁成「别人不能写 / 删」（同《文件动图源》）
            using FileStream 流 = new(路径, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            Bitmap 图 = Bitmap.DecodeToWidth(流, 实际宽);
            Interlocked.Increment(ref _已解码次数);
            return 图;
        }
        catch (Exception 异常)
        {
            日志.警告($"解码预览图失败（该壁纸显示占位块）。文件<{路径}>，异常信息如下:\n{异常.Message}");

            lock (_同步)
                _失败键.Add(键);

            return null;
        }
    }

    private bool 若缓存中(string 键, out Bitmap? 图)
    {
        lock (_同步)
        {
            if (_缓存.TryGetValue(键, out LinkedListNode<缓存项>? 节点))
            {
                _访问序.Remove(节点);
                _访问序.AddFirst(节点);
                图 = 节点.Value.图;
                return true;
            }

            图 = null;
            return false;
        }
    }

    private bool 若已知失败(string 键)
    {
        lock (_同步)
            return _失败键.Contains(键);
    }

    private void 写入缓存(string 键, Bitmap 图)
    {
        _缓存[键] = _访问序.AddFirst(new 缓存项(键, 图));
        淘汰到上限();
    }

    /// <summary>按 LRU 淘汰到上限（调用方需已持锁）</summary>
    private void 淘汰到上限()
    {
        int 淘汰数 = 0;

        while (_缓存.Count > _缓存上限 && _访问序.Last is { } 末尾)
        {
            _访问序.RemoveLast();
            _缓存.Remove(末尾.Value.键);
            末尾.Value.图.Dispose();
            淘汰数++;
        }

        if (淘汰数 > 0)
            日志.调试($"缩略图缓存超出上限（{_缓存上限}），已淘汰 {淘汰数} 张。");
    }

    private sealed record 缓存项(string 键, Bitmap 图);
}