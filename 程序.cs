using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Dialogs;
using Avalonia.Logging;
using NLog;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.启动;
using Logger = NLog.Logger;

namespace _壁纸引擎工具箱
{
    internal static class 程序
    {
        private static Mutex? _客户端互斥体;
        private static string _唤醒事件名 = "";
        private static EventWaitHandle? _唤醒事件;
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();


        /// <summary>
        /// 程序入口
        /// <para>方法名必须保持 Main：CLR 按此名称定位入口点</para>
        /// <para>调用 AppMain 之前不要使用任何 Avalonia API、第三方 API 或依赖同步上下文的代码，此时尚未完成初始化</para>
        /// </summary>
        /// <param name="参数">命令行参数</param>
        [STAThread]
        public static void Main(string[] 参数)
        {
            // 最先注册全局异常处理, 保证启动阶段的异常也能留下日志
            全局异常处理.注册进程级异常处理();

            // 本项目取「每会话唯一」：同一登录会话里只允许一个实例，二次启动会唤醒已有窗口并退出自己
            // （放在框架的《全局变量》默认值之外设置，框架文件保持原样）
            全局变量.单实例模式 = 枚举_单实例模式.每会话唯一;

            if (全局变量.单实例模式 != 枚举_单实例模式.允许多开)
            {
                string 前缀 = 全局变量.单实例模式 == 枚举_单实例模式.整机唯一 ? @"Global\" : @"Local\";
                string 互斥体全名 = 前缀 + 全局变量.进程标识;
                _唤醒事件名 = 前缀 + 全局变量.进程标识 + ".唤醒";

                _客户端互斥体 = new Mutex(true, 互斥体全名, out var 若是新实例);
                if (!若是新实例)
                {
                    日志.记录($"当前进程标识[{互斥体全名}]已存在实例, 正在唤醒已有实例并退出当前进程。");
                    try
                    {
                        if (OperatingSystem.IsWindows())
                            EventWaitHandle.OpenExisting(_唤醒事件名).Set();
                    }
                    catch (Exception 异常)
                    {
                        日志.警告($"唤醒已有实例失败（已忽略）。异常信息如下:\n{异常}");
                    }
                    // 非首个实例并不持有互斥体, 此处不能调用 ReleaseMutex
                    return;
                }

                _唤醒事件 = new EventWaitHandle(false, EventResetMode.AutoReset, _唤醒事件名);
                _ = Task.Run(等待唤醒信号);
            }

            try
            {
                发送启动日志();

                // 按层级执行各管理器登记好的启动步骤（清单与逐层耗时见启动日志，机制见《启动系统》）
                启动系统.开始启动_异步().ContinueWith(任务 =>
                {
                    if (任务.IsFaulted)
                    {
                        日志.报错($"启动系统执行失败, 异常信息如下:" +
                            $"\n{任务.Exception}");
                    }
                });

                var 构建器 = BuildAvaloniaApp();
                Avalonia.Logging.Logger.Sink = new 动图日志降噪(Avalonia.Logging.Logger.Sink);
                构建器.StartWithClassicDesktopLifetime(参数);
            }
            catch (Exception 异常)
            {
                Environment.ExitCode = 1;
                日志.遗言($"程序出现重大异常导致客户端崩溃(版本:{全局变量.当前版本}), 异常信息如下:" +
                    $"\n{异常}");
            }
            finally
            {
                _客户端互斥体?.ReleaseMutex();
            }
        }

        /// <summary>
        /// 后台等待单实例唤醒信号：收到后把主窗口唤回前台（界面就绪前收到信号则无处可唤，静默忽略）
        /// </summary>
        private static void 等待唤醒信号()
        {
            while (true)
            {
                try
                {
                    _唤醒事件?.WaitOne();
                    Avalonia.Threading.Dispatcher.UIThread.Post(主窗口.唤回);
                }
                catch (Exception 异常)
                {
                    日志.警告($"等待唤醒信号出现异常（已停止监听）。异常信息如下:\n{异常}");
                    return;
                }
            }
        }

        /// <summary>
        /// 构建 Avalonia 应用配置
        /// <para>方法名必须保持 BuildAvaloniaApp：Avalonia 可视化设计器按此名称反射查找，改名后 XAML 预览失效</para>
        /// </summary>
        public static AppBuilder BuildAvaloniaApp()
        {
            AppBuilder 构建器 = AppBuilder.Configure<应用>();

            // 托管（自绘）系统对话框仅桌面三端可用，其余平台回退原生对话框
            if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            {
                构建器 = 构建器.UseManagedSystemDialogs();
            }

            return 构建器
                .UsePlatformDetect()
#if DEBUG
                .WithDeveloperTools()
#endif
                .WithInterFont()
                .LogToTrace();
        }

        private static void 发送启动日志()
        {
            日志.记录(
                "\n=========================================================================================================================================================================================================" +
                "\n" +
                "\n\t" + @" ________  ________  ________  ________  ________        ___  _______   ________ _________  ________ ________  ________  _____ ______   _______   ___       __   ________  ________  ___  __" +
                "\n\t" + @"|\   __  \|\   __  \|\   __  \|\   __  \|\   __  \      |\  \|\  ___ \ |\   ____\\___   ___\\  _____\\   __  \|\   __  \|\   _ \  _   \|\  ___ \ |\  \     |\  \|\   __  \|\   __  \|\  \|\  \" +
                "\n\t" + @"\ \  \|\  \ \  \|\  \ \  \|\  \ \  \|\  \ \  \|\  \     \ \  \ \   __/|\ \  \___\|___ \  \_\ \  \__/\ \  \|\  \ \  \|\  \ \  \\\__\ \  \ \   __/|\ \  \    \ \  \ \  \|\  \ \  \|\  \ \  \/  /|_" +
                "\n\t" + @" \ \  \\\  \ \   __  \ \   ____\ \   _  _\ \  \\\  \  __ \ \  \ \  \_|/_\ \  \       \ \  \ \ \   __\\ \   _  _\ \   __  \ \  \\|__| \  \ \  \_|/_\ \  \  __\ \  \ \  \\\  \ \   _  _\ \   ___  \" +
                "\n\t" + @"  \ \  \\\  \ \  \ \  \ \  \___|\ \  \\  \\ \  \\\  \|\  \\_\  \ \  \_|\ \ \  \____   \ \  \ \ \  \_| \ \  \\  \\ \  \ \  \ \  \    \ \  \ \  \_|\ \ \  \|\__\_\  \ \  \\\  \ \  \\  \\ \  \\ \  \" +
                "\n\t" + @"   \ \_______\ \__\ \__\ \__\    \ \__\\ _\\ \_______\ \________\ \_______\ \_______\  \ \__\ \ \__\   \ \__\\ _\\ \__\ \__\ \__\    \ \__\ \_______\ \____________\ \_______\ \__\\ _\\ \__\\ \__\" +
                "\n\t" + @"    \|_______|\|__|\|__|\|__|     \|__|\|__|\|_______|\|________|\|_______|\|_______|   \|__|  \|__|    \|__|\|__|\|__|\|__|\|__|     \|__|\|_______|\|____________|\|_______|\|__|\|__|\|__| \|__|" +
                "\n" +
                "\n========================================================================================================================================================================================================="
                );
        }
    }
}
