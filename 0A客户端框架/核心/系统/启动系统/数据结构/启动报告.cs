using System;

namespace _壁纸引擎工具箱.核心.启动;

/// <summary>
/// 一次启动的执行报告（随《当启动完成》事件发出）
/// </summary>
public sealed class 启动报告
{
    public 启动报告(枚举_启动状态 状态, int 步骤数, int 失败数, TimeSpan 总耗时)
    {
        this.状态 = 状态;
        this.步骤数 = 步骤数;
        this.失败数 = 失败数;
        this.总耗时 = 总耗时;
    }

    /// <summary>执行结束时的启动状态</summary>
    public 枚举_启动状态 状态 { get; }

    /// <summary>登记的步骤总数</summary>
    public int 步骤数 { get; }

    /// <summary>执行失败的步骤数</summary>
    public int 失败数 { get; }

    /// <summary>从开始到结束的总耗时</summary>
    public TimeSpan 总耗时 { get; }
}
