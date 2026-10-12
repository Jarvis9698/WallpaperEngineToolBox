using System;
using _壁纸引擎工具箱.核心.本地设置系统;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 壁纸墙卡片是否播动图（设置项《壁纸墙播放动图》的落地点）
/// <para>默认播；关掉后卡片只显示静态预览帧（省内存 / 省 CPU），右侧壁纸信息里的动图照常播</para>
/// <para>开关一变就广播：《壁纸墙视图模型》收到后立刻调整已经挂上的动图源（关 = 全摘掉；开 = 让可见卡片重新挂）</para>
/// </summary>
internal static class 壁纸墙动图
{
    /// <summary>当前是否播动图（读设置，改动即生效）</summary>
    public static bool 若播放 => 本地设置管理器.当前本地设置.壁纸墙播放动图;

    /// <summary>开关变化（设置页改完通知各处墙）</summary>
    public static 事件 当开关变化 { get; } = new();

    /// <summary>广播开关变化（设置页调用）</summary>
    public static void 通知变化() => 当开关变化.触发();
}
