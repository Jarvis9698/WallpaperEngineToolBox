namespace _壁纸引擎工具箱.数据结构;

/// <summary>
/// 三源比对的阶段（界面据此把进度条的文案说清楚）
/// </summary>
public enum 枚举_比对阶段
{
    /// <summary>确保三个仓库已读取（逐个读，加载器本身幂等）</summary>
    读取仓库,

    /// <summary>在内存里比对（合并字典 → 与本地备份逐条比）</summary>
    比对,

    /// <summary>把三份清单灌进三栏</summary>
    刷新三栏,
}