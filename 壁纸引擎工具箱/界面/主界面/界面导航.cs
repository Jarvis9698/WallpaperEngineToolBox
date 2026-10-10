using _壁纸引擎工具箱.核心;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 界面导航：页面向外壳发出的全局请求（页面之间不互相引用）
/// </summary>
internal static class 界面导航
{
    /// <summary>请求打开设置页（页面空态里的「去设置」入口用；由《工具箱根视图模型》响应）</summary>
    public static 事件 当请求打开设置 { get; } = new();

    /// <summary>发出「打开设置页」请求</summary>
    public static void 请求打开设置() => 当请求打开设置.触发();
}