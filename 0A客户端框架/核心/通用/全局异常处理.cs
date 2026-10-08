using Avalonia.Threading;
using NLog;
using System;
using System.Threading.Tasks;

namespace _壁纸引擎工具箱.核心
{
    /// <summary>
    /// 全局异常处理: 在进程崩溃关闭前把最后的异常信息写入日志
    /// <para>进程级处理器在 程序.Main 最先注册; 界面线程处理器在 应用 初始化完成后注册</para>
    /// </summary>
    internal static class 全局异常处理
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// 注册进程级异常处理器(任意线程的未处理异常、无人观察的任务异常)
        /// </summary>
        public static void 注册进程级异常处理()
        {
            AppDomain.CurrentDomain.UnhandledException += 当线程异常未处理时;
            TaskScheduler.UnobservedTaskException += 当任务异常未观察时;
        }

        /// <summary>
        /// 注册界面线程异常处理器(Avalonia 调度器)
        /// </summary>
        public static void 注册界面线程异常处理()
        {
            Dispatcher.UIThread.UnhandledException += 当界面线程异常未处理时;
        }

        private static void 当线程异常未处理时(object? 发送者, UnhandledExceptionEventArgs 参数)
        {
            日志.遗言($"进程中出现未处理的线程异常(是否终止进程: {参数.IsTerminating}), 异常信息如下:" +
                $"\n{参数.ExceptionObject}");
        }

        private static void 当任务异常未观察时(object? 发送者, UnobservedTaskExceptionEventArgs 参数)
        {
            日志.报错($"检测到未观察的任务异常(默认不导致崩溃, 仅记录), 异常信息如下:" +
                $"\n{参数.Exception}");
            参数.SetObserved();
        }

        private static void 当界面线程异常未处理时(object 发送者, DispatcherUnhandledExceptionEventArgs 参数)
        {
            日志.遗言($"界面线程出现未处理异常, 异常将继续向上传播, 异常信息如下:" +
                $"\n{参数.Exception}");
            // 不设置 参数.Handled = true: 保持默认崩溃行为, 由程序入口统一兜底
        }
    }
}
