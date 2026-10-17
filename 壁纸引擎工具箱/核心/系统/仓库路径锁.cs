using System;
using System.Collections.Generic;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 仓库路径锁：某个壁纸仓库正在读取 / 加载时，锁住它对应的目录设置，避免"读取过程中改路径"造成状态错乱
/// <para>用法：<c>using (仓库路径锁.锁定(枚举_壁纸仓库.订阅)) { …读取… }</c> —— 句柄释放即解锁，
/// 正常返回、异常、取消都能保证解锁</para>
/// <para>同一个仓库可以重复锁定（多个读取者）：计数归零才真正解锁；状态变化时触发《当锁定变化》</para>
/// <para>本类型不依赖界面：可从后台线程锁定，界面订阅者自行切回 UI 线程</para>
/// </summary>
public static class 仓库路径锁
{
    private static readonly object _同步 = new();

    private static readonly Dictionary<枚举_壁纸仓库, int> _锁定计数 = new();

    private static readonly 事件<枚举_壁纸仓库> _当锁定变化 = new();

    /// <summary>锁定状态变化事件（参数：发生变化的仓库）</summary>
    public static 接口_只读事件<枚举_壁纸仓库> 当锁定变化 => _当锁定变化;

    /// <summary>该仓库是否已被锁住</summary>
    public static bool 若锁定(枚举_壁纸仓库 仓库)
    {
        lock (_同步)
            return _锁定计数.ContainsKey(仓库);
    }

    /// <summary>是否有任一仓库被锁住</summary>
    public static bool 若任一锁定()
    {
        lock (_同步)
            return _锁定计数.Count > 0;
    }

    /// <summary>
    /// 锁住仓库并返回解锁句柄（句柄释放即解锁；重复释放无副作用）
    /// </summary>
    /// <param name="仓库">要锁住的仓库</param>
    public static IDisposable 锁定(枚举_壁纸仓库 仓库)
    {
        bool 状态变化;
        lock (_同步)
        {
            状态变化 = !_锁定计数.TryGetValue(仓库, out int 计数);
            _锁定计数[仓库] = 计数 + 1;
        }

        if (状态变化)
            _当锁定变化.触发(仓库);

        return new 锁句柄(仓库);
    }

    private static void 解锁(枚举_壁纸仓库 仓库)
    {
        bool 状态变化 = false;

        lock (_同步)
        {
            if (!_锁定计数.TryGetValue(仓库, out int 计数))
                return;

            if (计数 > 1)
            {
                _锁定计数[仓库] = 计数 - 1;
            }
            else
            {
                _锁定计数.Remove(仓库);
                状态变化 = true;
            }
        }

        if (状态变化)
            _当锁定变化.触发(仓库);
    }

    /// <summary>
    /// 锁句柄：释放时解锁（可重复释放）
    /// </summary>
    private sealed class 锁句柄(枚举_壁纸仓库 仓库) : IDisposable
    {
        private bool _已释放;

        public void Dispose()
        {
            if (_已释放)
                return;

            _已释放 = true;
            解锁(仓库);
        }
    }
}
