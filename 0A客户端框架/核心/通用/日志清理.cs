using NLog;
using System;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using _壁纸引擎工具箱.核心.启动;

namespace _壁纸引擎工具箱.核心
{
    /// <summary>
    /// 日志清理: 程序启动时删除 日志/ 目录下超过保留天数的旧日志文件
    /// <para>说明: NLog 的归档机制不治理按天命名的日志文件(跨天只是换开新文件, 不触发归档动作), 因此需要自备启动清理</para>
    /// </summary>
    internal static class 日志清理
    {
        /// <summary>
        /// 日志保留天数(超过该天数的日期日志文件将在程序启动时被删除)
        /// </summary>
        public const int 保留天数 = 30;

        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// 清理超过保留天数的旧日志(仅匹配 yyyy_MM_dd.log 格式, 其它文件与 归档/ 目录不受影响)
        /// </summary>
        /// <summary>登记启动步骤（模块初始化时执行）</summary>
        [ModuleInitializer]
        internal static void 注册启动步骤()
        {
            启动系统.注册(启动步骤.同步("日志清理", 0, 清理旧日志));
        }

        public static void 清理旧日志()
        {
            var 日志目录 = Path.Combine(AppContext.BaseDirectory, "日志");
            if (!Directory.Exists(日志目录))
                return;

            int 已删除数量 = 0;
            var 今天 = DateTime.Today;

            foreach (var 文件路径 in Directory.GetFiles(日志目录, "*.log"))
            {
                var 文件名 = Path.GetFileNameWithoutExtension(文件路径);
                if (!DateTime.TryParseExact(文件名, "yyyy_MM_dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var 日志日期))
                    continue;

                if ((今天 - 日志日期).TotalDays <= 保留天数)
                    continue;

                try
                {
                    File.Delete(文件路径);
                    已删除数量++;
                }
                catch (Exception 异常)
                {
                    日志.警告($"删除旧日志文件失败, 文件路径如下:" +
                        $"\n{文件路径}" +
                        $"\n异常信息如下:\n{异常.Message}");
                }
            }

            if (已删除数量 > 0)
                日志.记录($"已清理{已删除数量}个超过{保留天数}天的旧日志文件。");
        }
    }
}
