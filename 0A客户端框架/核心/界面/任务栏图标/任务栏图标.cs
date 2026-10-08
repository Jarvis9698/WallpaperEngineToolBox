using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using NLog;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.本地化文本;

namespace _壁纸引擎工具箱.核心.界面
{
    /// <summary>
    /// 任务栏图标（通知区域）：常驻图标 + 原生右键菜单（显示主窗口 / 退出程序）
    /// <para>基于 Avalonia《TrayIcon》：图标面由《应用图标》矢量运行时渲染（零新增资源）；左键单击与菜单「显示主窗口」均唤回主窗口</para>
    /// <para>平台策略：启用过程以异常保护——个别平台（如部分 Linux 桌面环境）不支持时仅记日志、不影响启动</para>
    /// </summary>
    internal static class 任务栏图标
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        private static TrayIcon? _图标;
        private static NativeMenuItem? _显示主窗口项;
        private static NativeMenuItem? _退出项;

        /// <summary>
        /// 启用任务栏图标（幂等；由《应用》在主窗口创建后调用）
        /// </summary>
        public static void 启用()
        {
            if (_图标 != null)
                return;

            if (Application.Current == null)
                return;

            try
            {
                _显示主窗口项 = new NativeMenuItem { Header = 本地化管理器.获取本地化文本(本地化键_框架.显示主窗口) };
                _显示主窗口项.Click += 当显示主窗口;

                _退出项 = new NativeMenuItem { Header = 本地化管理器.获取本地化文本(本地化键_框架.退出程序) };
                _退出项.Click += 当退出程序;

                var 菜单 = new NativeMenu();
                菜单.Items.Add(_显示主窗口项);
                菜单.Items.Add(new NativeMenuItemSeparator());
                菜单.Items.Add(_退出项);

                _图标 = new TrayIcon
                {
                    Icon = 生成图标(),
                    ToolTipText = 本地化管理器.获取本地化文本(本地化键_窗口.程序标题),
                    Menu = 菜单,
                    IsVisible = true,
                };
                _图标.Clicked += 当图标被点击;

                TrayIcon.SetIcons(Application.Current, new TrayIcons { _图标 });
                本地化管理器.当语言更新后事件.订阅(当语言更新时);

                日志.记录($"任务栏图标已启用（平台:{全局变量.当前运行平台}）。");
            }
            catch (Exception 异常)
            {
                _图标 = null;
                _显示主窗口项 = null;
                _退出项 = null;
                日志.警告($"任务栏图标启用失败（平台:{全局变量.当前运行平台}），已跳过，不影响其它功能。异常信息如下:\n{异常}");
            }
        }

        /// <summary>
        /// 停用任务栏图标（幂等；退出前调用，保证图标不残留）
        /// </summary>
        public static void 停用()
        {
            if (_图标 == null)
                return;

            本地化管理器.当语言更新后事件.退订(当语言更新时);

            try
            {
                _图标.IsVisible = false;
                _图标.Dispose();
            }
            catch (Exception 异常)
            {
                日志.警告($"任务栏图标停用异常（已忽略）。异常信息如下:\n{异常}");
            }

            _图标 = null;
            _显示主窗口项 = null;
            _退出项 = null;

            if (Application.Current != null)
                TrayIcon.SetIcons(Application.Current, new TrayIcons());
        }

        /// <summary>
        /// 生成托盘图标：优先使用官方 .ico（Windows 托盘标准格式、多尺寸最清晰），失败回落《应用图标》矢量渲染
        /// </summary>
        private static WindowIcon? 生成图标()
        {
            try
            {
                var 流 = AssetLoader.Open(new Uri("avares://壁纸引擎工具箱/资源/图标/0AProjectIcon_256.ico"));
                return new WindowIcon(流);
            }
            catch (Exception 异常)
            {
                日志.警告($"读取应用图标(.ico)失败，回落矢量渲染。异常信息如下:\n{异常}");
            }

            if (Application.Current?.TryFindResource("应用图标", out object? 资源) != true || 资源 is not DrawingImage 矢量)
                return null;

            const int 画布边长 = 64;
            var 画布 = new RenderTargetBitmap(new PixelSize(画布边长, 画布边长));
            using (var 上下文 = 画布.CreateDrawingContext())
            {
                double 比例 = Math.Min(画布边长 / 矢量.Size.Width, 画布边长 / 矢量.Size.Height);
                double 宽 = 矢量.Size.Width * 比例;
                double 高 = 矢量.Size.Height * 比例;
                上下文.DrawImage(矢量, new Rect((画布边长 - 宽) / 2, (画布边长 - 高) / 2, 宽, 高));
            }

            return new WindowIcon(画布);
        }

        /// <summary>
        /// 语言更新时刷新提示与菜单标题（原生菜单项不是可视树元素，需手动刷新）
        /// </summary>
        private static void 当语言更新时(枚举_语言 语言) => 刷新文本();

        private static void 刷新文本()
        {
            if (_图标 == null)
                return;

            _图标.ToolTipText = 本地化管理器.获取本地化文本(本地化键_窗口.程序标题);
            if (_显示主窗口项 != null)
                _显示主窗口项.Header = 本地化管理器.获取本地化文本(本地化键_框架.显示主窗口);
            if (_退出项 != null)
                _退出项.Header = 本地化管理器.获取本地化文本(本地化键_框架.退出程序);
        }

        private static void 当图标被点击(object? 发送方, EventArgs 参数) => 唤回主窗口();

        private static void 当显示主窗口(object? 发送方, EventArgs 参数) => 唤回主窗口();

        private static void 唤回主窗口() => 主窗口.唤回();

        private static void 当退出程序(object? 发送方, EventArgs 参数)
        {
            停用();

            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime 桌面生命周期)
                桌面生命周期.Shutdown();
        }
    }
}
