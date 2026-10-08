namespace _壁纸引擎工具箱.核心.启动;

/// <summary>
/// 启动系统的整体状态
/// </summary>
public enum 枚举_启动状态
{
    /// <summary>尚未开始</summary>
    未启动,
    /// <summary>正在按层级执行启动步骤</summary>
    启动中,
    /// <summary>步骤执行完毕（可能含非关键步骤失败）</summary>
    已就绪,
    /// <summary>存在关键步骤失败，启动已中止</summary>
    已失败,
}
