namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 壁纸加载状态（单个仓库）
/// </summary>
public enum 枚举_加载状态
{
    /// <summary>还没读过（懒加载：页面进入才读）</summary>
    未加载,

    /// <summary>正在读</summary>
    加载中,

    /// <summary>读完了（也可能是"未配置目录"的空数据）</summary>
    已加载,

    /// <summary>被取消（改路径、重新读取、关窗等）</summary>
    已取消,

    /// <summary>读失败（异常已记日志）</summary>
    失败,
}
