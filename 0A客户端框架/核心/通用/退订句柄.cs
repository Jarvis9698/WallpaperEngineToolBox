using System;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 退订句柄：释放时执行退订动作（《可观察值》《可观察文本》等订阅返回的句柄）
/// </summary>
internal sealed class 退订句柄 : IDisposable
{
    private readonly Action _退订;

    public 退订句柄(Action 退订)
    {
        _退订 = 退订;
    }

    public void Dispose()
    {
        _退订();
    }
}
