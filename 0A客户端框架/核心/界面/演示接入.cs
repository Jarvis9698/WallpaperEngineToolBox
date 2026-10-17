using System;
using CommunityToolkit.Mvvm.ComponentModel;
using NLog;

namespace _壁纸引擎工具箱.核心.界面
{
    /// <summary>
    /// 演示内容接入点：主框架与「演示」目录之间的单向挂钩
    /// <para>演示内容在模块初始化时(见 0A客户端框架演示/演示注册.cs)把根视图模型工厂挂到 根视图模型工厂；</para>
    /// <para>框架只读取该工厂，从不引用演示类型，因此整个「演示」目录可以随时删除，不影响框架的编译与运行；</para>
    /// <para>演示被删除后工厂为空，启动回落为空壳，与不使用演示的框架行为一致。</para>
    /// </summary>
    internal static class 演示接入
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// 演示根视图模型工厂(由演示内容在模块初始化时注入)
        /// </summary>
        public static Func<ObservableObject?>? 根视图模型工厂 { get; set; }

        /// <summary>
        /// 创建演示根视图模型；无演示内容或创建失败时返回空(回落为空壳)
        /// </summary>
        public static ObservableObject? 获取演示根视图模型()
        {
            if (根视图模型工厂 == null)
                return null;

            try
            {
                return 根视图模型工厂();
            }
            catch (Exception 异常)
            {
                日志.报错($"创建演示根视图模型失败, 已回落为空壳。异常信息如下:" +
                    $"\n{异常}");
                return null;
            }
        }
    }
}
