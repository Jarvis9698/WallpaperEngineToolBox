using System;
using System.Collections.Generic;
using System.Linq;
using _壁纸引擎工具箱.核心;

namespace _壁纸引擎工具箱.核心.本地化系统;

/// <summary>
/// 可观察文本：按当前语言取值，语言变更时向订阅者推送新值
/// <para>订阅即刻回放当前文本；**没有订阅者时自动退订静态的《当语言更新后事件》**（避免长期持有引用）</para>
/// <para>用于 XAML 流绑定「路径^」；文本若还依赖会变化的业务数据（如本地设置的当前值），由持有方在数据变化后调用《刷新》</para>
/// </summary>
public sealed class 可观察文本 : IObservable<string?>
{
    private readonly Func<string?> _取值;
    private readonly List<IObserver<string?>> _观察者集 = new();

    private string? _当前文本;
    private bool _若已订阅语言事件;

    /// <summary>
    /// 构造
    /// </summary>
    /// <param name="取值">取文本的委托（每次语言变更后重新调用）</param>
    public 可观察文本(Func<string?> 取值)
    {
        _取值 = 取值;
    }

    public IDisposable Subscribe(IObserver<string?> 观察者)
    {
        if (!_若已订阅语言事件)
        {
            本地化管理器.当语言更新后事件.订阅(当语言更新时);
            _若已订阅语言事件 = true;
        }

        _观察者集.Add(观察者);

        _当前文本 ??= _取值();
        观察者.OnNext(_当前文本);

        return new 退订句柄(() => 退订观察者(观察者));
    }

    private void 退订观察者(IObserver<string?> 观察者)
    {
        _观察者集.Remove(观察者);

        if (_观察者集.Count > 0)
            return;

        本地化管理器.当语言更新后事件.退订(当语言更新时);
        _若已订阅语言事件 = false;
        _当前文本 = null;
    }

    private void 当语言更新时(枚举_语言 语言)
    {
        _当前文本 = _取值();

        foreach (var 观察者 in _观察者集.ToArray())
            观察者.OnNext(_当前文本);
    }

    /// <summary>
    /// 刷新：按当前语言与当前数据重新取值并推送（数据变化后手工调用；语言变更由《当语言更新后事件》自动触发）
    /// </summary>
    public void 刷新()
    {
        _当前文本 = _取值();

        foreach (var 观察者 in _观察者集.ToArray())
            观察者.OnNext(_当前文本);
    }
}
