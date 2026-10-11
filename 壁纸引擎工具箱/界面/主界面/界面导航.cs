using _壁纸引擎工具箱.核心;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 界面导航：页面向外壳发出的全局请求（页面之间不互相引用）
/// <para>主页的页入口卡片、壁纸墙空态的「去设置」都通过它喊话，外壳收到后切页</para>
/// </summary>
internal static class 界面导航
{
    /// <summary>请求打开设置页（壁纸墙空态里的「去设置」等入口用；由《工具箱根视图模型》响应）</summary>
    public static 事件 当请求打开设置 { get; } = new();

    /// <summary>请求打开某个页面（按导航词条键匹配；设置页也走这里）</summary>
    public static 事件<string> 当请求打开页面 { get; } = new();

    /// <summary>发出「打开设置页」请求</summary>
    public static void 请求打开设置() => 当请求打开设置.触发();

    /// <summary>发出「打开指定页面」请求</summary>
    /// <param name="页面词条键">目标页的导航词条键（见 本地化文本/表格/工具箱.csv 的 导航_*）</param>
    public static void 请求打开页面(string 页面词条键) => 当请求打开页面.触发(页面词条键);
}
