namespace _壁纸引擎工具箱.数据结构;

/// <summary>
/// 一键开启系统长路径开关的结果（设置页据此给不同提示）
/// </summary>
public enum 枚举_长路径开启结果
{
    /// <summary>命令执行成功，且回读系统开关已是开启</summary>
    成功,

    /// <summary>用户在授权窗口里取消了（没有改动系统设置）</summary>
    已取消,

    /// <summary>命令执行失败（非零退出码 / 进程起不来 / 抛异常）</summary>
    失败,

    /// <summary>命令跑完了，但系统开关仍读不到开启</summary>
    未生效,
}