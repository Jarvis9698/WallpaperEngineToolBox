using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱
{
    /// <summary>
    /// 应用程序
    /// <para>负责加载应用级 XAML、装配主窗口与数据上下文</para>
    /// </summary>
    public partial class 应用 : Application
    {
        /// <summary>
        /// 加载应用级 XAML 资源
        /// </summary>
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);

            // 主题内置文案与当前区域跟随语言（语言在启动流程中可能被本地设置改写，故此处只做首次套用并订阅后续变更）
            区域适配.初始化();
        }

        /// <summary>
        /// 框架初始化完成后的处理
        /// </summary>
        public override void OnFrameworkInitializationCompleted()
        {
            // 注册界面线程异常处理器(Avalonia 已完成初始化)
            全局异常处理.注册界面线程异常处理();

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime 桌面生命周期)
            {
                桌面生命周期.MainWindow = new 主窗口
                {
                    DataContext = new 主窗口视图模型(),
                };

                // 显式退出（托盘「退出程序」等）统一置「正在退出」标志：关闭一律放行，不再走驻留 / 询问分岔
                桌面生命周期.ShutdownRequested += (_, _) => 主窗口.标记正在退出();

                // 任务栏图标（通知区域）：右键菜单「显示主窗口 / 退出程序」；退出时先停用，保证图标不残留
                任务栏图标.启用();
                桌面生命周期.Exit += (_, _) => 任务栏图标.停用();
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
