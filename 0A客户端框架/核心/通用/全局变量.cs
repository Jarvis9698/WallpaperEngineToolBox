using NLog;
using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using _壁纸引擎工具箱.核心.启动;

namespace _壁纸引擎工具箱.核心
{
    internal static partial class 全局变量
    {
        public static Version 当前版本 { get; private set; } = new Version(0, 0, 0, 0);

        public static 枚举_运行平台 当前运行平台 { get; set; } = 枚举_运行平台.未知;
        /// <summary>
        /// 单实例标识基名(互斥体名前缀由 单实例模式 决定)
        /// </summary>
        public static string 进程标识 { get; private set; } = "壁纸引擎工具箱";

        /// <summary>
        /// 单实例模式(默认允许多开): 允许多开=不做限制; 每会话唯一=同一登录会话一个实例; 整机唯一=整机一个实例
        /// <para>三个模式的区别与用途详见《框架说明》</para>
        /// </summary>
        public static 枚举_单实例模式 单实例模式 { get; set; } = 枚举_单实例模式.允许多开;
        public static string 产品名 { get; set; } = "壁纸引擎工具箱";

        #region 系统信息
        public static string 操作系统描述 { get; private set; } = string.Empty;
        public static Architecture 系统架构 { get; private set; }
        public static int 操作系统主版本 { get; private set; }
        public static int 操作系统次版本 { get; private set; }
        public static int 操作系统内部版本号 { get; private set; }
        #endregion 系统信息

        public static bool 若为Win11 => 当前运行平台 == 枚举_运行平台.Windows && 操作系统内部版本号 >= 22000;

        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        /// <summary>登记启动步骤（模块初始化时执行）</summary>
        [ModuleInitializer]
        internal static void 注册启动步骤()
        {
            启动系统.注册(启动步骤.同步("全局变量", 0, 初始化));
        }

        public static void 初始化()
        {
            日志.记录("开始初始化全局变量。");

            获取当前运行平台();
            获取程序集信息();

            日志.记录("全局变量初始化完成。");
        }

        private static void 获取当前运行平台()
        {
            当前运行平台 = OperatingSystem.IsWindows() ? 枚举_运行平台.Windows :
                    OperatingSystem.IsLinux() ? 枚举_运行平台.Linux :
                    OperatingSystem.IsMacOS() ? 枚举_运行平台.Mac :
                    OperatingSystem.IsAndroid() ? 枚举_运行平台.安卓 :
                    OperatingSystem.IsIOS() ? 枚举_运行平台.IOS :
                    枚举_运行平台.未知;

            操作系统描述 = RuntimeInformation.OSDescription;
            系统架构 = RuntimeInformation.OSArchitecture;
            操作系统主版本 = Environment.OSVersion.Version.Major;
            操作系统次版本 = Environment.OSVersion.Version.Minor;
            操作系统内部版本号 = Environment.OSVersion.Version.Build;
        }

        private static void 获取程序集信息()
        {
            var 程序集 = Assembly.GetExecutingAssembly();
            当前版本 = 程序集.GetName().Version ?? new Version(0, 0, 0, 0);

            var 产品属性 = 程序集.GetCustomAttribute<AssemblyProductAttribute>();
            if (产品属性 != null)
                产品名 = 产品属性.Product;
        }
    }
}
