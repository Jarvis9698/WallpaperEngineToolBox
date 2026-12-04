using Avalonia;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Irihi.Avalonia.Shared.Contracts;
using NLog;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.输入系统;
using System;
using System.Runtime.CompilerServices;
using System.Threading;
using Ursa.Controls;

namespace _壁纸引擎工具箱.扩展.界面
{
    public partial class 进度条对话框模型 : ObservableObject, IDialogContext, IDisposable
    {
        /// <summary>
        /// 进度百分比(0–100，不是 0–1 的比例)；《若为无限进度》为真时不体现
        /// </summary>
        [ObservableProperty]
        private double _进度;
        /// <summary>
        /// 是否为无限进度(不体现具体数值)
        /// </summary>
        [ObservableProperty]
        private bool _若为无限进度 = false;
        [ObservableProperty]
        private Thickness _进度条宽度 = new Thickness(16);
        [ObservableProperty]
        private bool _若显示进度 = false;
        [ObservableProperty]
        private double _进度条尺寸 = 200;
        // 标题和文本
        [ObservableProperty]
        private string _标题文本 = string.Empty;
        [ObservableProperty]
        private string _内容文本 = string.Empty;

        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();
        private readonly object _加载锁 = new();
        public bool 若正在加载 { get; private set; }
        private readonly string _宿主;
        private readonly bool _若为全屏;
        private readonly bool _若可拖拽;

        public 进度条对话框模型(
            string 宿主 = "主窗口进度条层级",
            bool 若为全屏 = false,
            bool 若可拖拽 = false)
        {
            _宿主 = 宿主;
            _若为全屏 = 若为全屏;
            _若可拖拽 = 若可拖拽;
        }

        public void 开启加载(
            string 标题 = "",
            string 内容 = "",
            double 进度 = -1,
            bool 若为无限进度 = true,
            CancellationToken? 取消令牌 = null,
            [CallerMemberName] string 函数名 = "",
            [CallerFilePath] string 文件名 = "",
            [CallerLineNumber] int 行数 = 0)
        {
            标题文本 = 标题;
            内容文本 = 内容;
            this.若为无限进度 = 若为无限进度;
            if (进度 >= 0)
            {
                this.进度 = 进度;
            }

            lock (_加载锁)
            {
                if (若正在加载)
                    return;
                若正在加载 = true;
            }

            弹出进度条对话框_覆盖式(
                取消令牌,
                函数名,
                文件名,
                行数);
        }

        private void 弹出进度条对话框_覆盖式(
            CancellationToken? 取消令牌 = null,
            [CallerMemberName] string 函数名 = "",
            [CallerFilePath] string 文件名 = "",
            [CallerLineNumber] int 行数 = 0)
        {
            var 弹层 = new 进度条对话框 { DataContext = this };
            输入阻断 阻断 = 输入管理器.推入阻断("进度条对话框", 枚举_阻断范围.范围外, 弹层宿主定位.取(_宿主));

            OverlayDialog.ShowCustomAsync<object?>(
                弹层,
                this,
                _宿主,
                new OverlayDialogOptions()
                {
                    FullScreen = _若为全屏,
                    HorizontalAnchor = HorizontalPosition.Center,
                    VerticalAnchor = VerticalPosition.Center,
                    CanLightDismiss = false,
                    CanDragMove = _若可拖拽,
                    IsCloseButtonVisible = false,
                    CanResize = false,
                },
                取消令牌)
                .ContinueWith(任务 =>
                {
                    Dispatcher.UIThread.Post(() => 阻断.Dispose());

                    if (任务.IsFaulted)
                    {
                        日志.报错($"弹出进度条对话框时出现异常! 异常信息如下:\n" +
                            $"{任务.Exception}",
                            函数名, 文件名, 行数);
                    }
                });
        }

        private void 清空资源()
        {
            lock (_加载锁)
            {
                若正在加载 = false;
            }
        }

        public event EventHandler<object?>? RequestClose;

        public void Close()
        {
            清空资源();
            RequestClose?.Invoke(this, null);
        }

        public void Dispose()
        {
            清空资源();
        }
    }
}
