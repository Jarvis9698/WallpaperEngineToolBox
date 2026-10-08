using System.Runtime.CompilerServices;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱演示;

/// <summary>
/// 演示内容注册：以模块初始化把演示根视图模型工厂挂到框架的演示接入点上
/// <para>本文件是演示与主框架之间唯一的"信号线"，框架不反向引用演示类型；</para>
/// <para>整个「演示」目录删除后，此注册随之消失，框架回落为空壳，编译与运行不受影响。</para>
/// </summary>
internal static class 演示注册
{
    [ModuleInitializer]
    internal static void 注册演示内容()
    {
        演示接入.根视图模型工厂 = () => new 演示根视图模型();
    }
}
