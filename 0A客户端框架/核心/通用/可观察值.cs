using System;
using System.Collections.Generic;
using System.Linq;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 可观察值：持有当前值 + 变更通知（实现《IObservable》以支持 XAML 流绑定「路径^」）
/// <para>与《事件》的分工：《事件》是纯广播（无状态），本类型订阅时**立即回放当前值**（behavior subject 语义）</para>
/// <para>用于"订阅方永远不需要先手工取一次初值"的场景（如本地化文本的响应式刷新）</para>
/// </summary>
/// <typeparam name="T">值类型</typeparam>
public sealed class 可观察值<T> : IObservable<T>
{
    private readonly List<Action<T>> _观察者集 = new();
    private T _当前值;

    public 可观察值(T 初值)
    {
        _当前值 = 初值;
    }

    /// <summary>当前值</summary>
    public T 当前值 => _当前值;

    /// <summary>
    /// 订阅：立即用当前值回调一次，此后每次推送都会回调
    /// </summary>
    /// <param name="回调">回调</param>
    public void 订阅(Action<T> 回调)
    {
        _观察者集.Add(回调);
        回调(_当前值);
    }

    /// <summary>
    /// 退订
    /// </summary>
    /// <param name="回调">回调</param>
    public void 退订(Action<T> 回调)
    {
        _观察者集.Remove(回调);
    }

    /// <summary>
    /// 订阅（《IObservable》形态：立即用当前值回调一次，此后每次推送都会回调）
    /// </summary>
    /// <param name="观察者">观察者</param>
    public IDisposable Subscribe(IObserver<T> 观察者)
    {
        Action<T> 回调 = 值 => 观察者.OnNext(值);

        订阅(回调);

        return new 退订句柄(() => 退订(回调));
    }

    /// <summary>
    /// 推送新值并广播（遍历副本，允许回调中订阅/退订）
    /// </summary>
    /// <param name="值">新值</param>
    public void 推送(T 值)
    {
        _当前值 = 值;

        foreach (var 回调 in _观察者集.ToArray())
            回调(值);
    }
}
