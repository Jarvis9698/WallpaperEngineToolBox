using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using NLog;
using _壁纸引擎工具箱.界面;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.启动;

namespace _壁纸引擎工具箱.核心.界面
{
    /// <summary>
    /// 主窗口视图模型
    /// <para>负责主窗口标题、主题切换、启动流程与主内容区视图切换</para>
    /// </summary>
    internal partial class 主窗口视图模型 : ObservableObject
    {
        /// <summary>
        /// 程序标题：本地化显示名 + 版本（随语言自动刷新）
        /// </summary>
        public IObservable<string?> 程序标题 => 本地化管理器.可观察文本(获取程序标题);
        [ObservableProperty]
        private object? _视图对象;

        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        public 主窗口视图模型()
        {
            日志.记录("主窗口已打开。");

            启动客户端_异步().ContinueWith(任务 =>
            {
                if (任务.IsFaulted)
                {
                    日志.报错($"启动客户端_异步过程中发生异常, 异常信息如下:" +
                        $"\n{任务.Exception}");
                }
            });
        }

        /// <summary>
        /// 记录主窗口关闭(由 主窗口 的 Closed 事件调用)
        /// </summary>
        public void 记录主窗口关闭()
        {
            日志.记录("主窗口已关闭。");
        }

        /// <summary>
        /// 组装程序标题: 本地化显示名 + 版本
        /// </summary>
        private static string 获取程序标题()
        {
            return $"{本地化管理器.获取本地化文本(本地化键_窗口.程序标题)} {全局变量.当前版本}";
        }

        private async Task 启动客户端_异步()
        {
            // 等待框架启动步骤全部完成（含扩展登记的步骤），首个视图出现时一切就绪
            await 启动系统.开始启动_异步();

            if (启动系统.状态 != 枚举_启动状态.已就绪)
            {
                日志.报错($"启动系统未全部成功（状态<{启动系统.状态}>），首个视图仍将接入，请检查上方启动日志。");
            }

            // 接入点：切换到「壁纸引擎工具箱」自己的首个视图模型（项目源码见 壁纸引擎工具箱/ 目录）。
            // 内置演示（0A客户端框架演示/）保留作参考用例，不再默认接入；需要对照查看时把下一行换回 演示接入.获取演示根视图模型() 即可。
            切换主窗口视图(new 工具箱根视图模型());
        }

        /// <summary>
        /// 切换主窗口内容区所展示的视图
        /// </summary>
        /// <param name="目标视图模型">目标视图模型，置空则内容区为空</param>
        private void 切换主窗口视图(ObservableObject? 目标视图模型)
        {
            视图对象 = 目标视图模型;
        }
    }
}
