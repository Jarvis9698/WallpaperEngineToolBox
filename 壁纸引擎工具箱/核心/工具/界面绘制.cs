using System.Threading.Tasks;
using Avalonia.Threading;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 界面绘制的小节拍：等「浮层真的画到屏幕上」再开始干重活
/// <para>项目里所有「先弹进度框、再干活」的入口都该用它把顺序摆正 —— `开启加载` 只是把浮层挂进视觉树、
/// 排一次布局，**真正绘制要等下一帧**；如果紧接着就干重活（枚举目录、灌数据、重建几百张卡片），
/// 界面线程一直忙，渲染那一帧会被一直往后压：用户看到的是「先卡一下、进度条才冒出来、冒出来就完了」
/// （2026-10-12 用户反馈：本地备份页「重新读取」卡在进度条之前）</para>
/// <para>做法：在**低优先级**（`Background`，排在渲染那档任务之后）投一个空任务，等它执行就说明这一帧已经画完；
/// 每轮带超时兜底，避免界面被更高优先级的任务长期占住时把加载挂死</para>
/// </summary>
internal static class 界面绘制
{
    /// <summary>单轮等待的上限（毫秒）：等不到就放行，宁可回到「先卡一下」也不要把加载挂住</summary>
    private const int 单轮超时毫秒 = 250;

    /// <summary>等界面把当前这一帧画出来</summary>
    /// <param name="轮数">等几轮（默认 2：一轮走完布局 + 绘制，一轮兜掉首帧之后的绑定 / 模板收尾）</param>
    public static async Task 等一帧_异步(int 轮数 = 2)
    {
        for (int 轮 = 0; 轮 < 轮数; 轮++)
        {
            TaskCompletionSource 完成 = new();

            Dispatcher.UIThread.Post(完成.SetResult, DispatcherPriority.Background);

            await Task.WhenAny(完成.Task, Task.Delay(单轮超时毫秒));
        }
    }
}
