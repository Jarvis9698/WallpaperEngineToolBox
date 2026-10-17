using System;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Irihi.Avalonia.Shared.Contracts;

namespace _壁纸引擎工具箱.扩展.界面
{
    internal partial class 通用对话框模型 : ObservableObject, IDialogContext, IDisposable
    {
        [ObservableProperty]
        private string _标题 = "";
        [ObservableProperty]
        private object? _视图对象;
        [ObservableProperty]
        private string _确定按钮文本 = "";
        [ObservableProperty]
        private string _取消按钮文本 = "";
        [ObservableProperty]
        private 枚举_图标类型 _图标类型 = 枚举_图标类型.无;
        [ObservableProperty]
        private 枚举_按钮样式 _确定按钮样式 = 枚举_按钮样式.默认;
        [ObservableProperty]
        private 枚举_按钮样式 _取消按钮样式 = 枚举_按钮样式.三级;
        [ObservableProperty]
        private 枚举_对话框按钮结构 _按钮结构 = 枚举_对话框按钮结构.单按钮;
        [ObservableProperty]
        private double _内容最大宽度 = double.PositiveInfinity;
        [ObservableProperty]
        private double _内容最大高度 = double.PositiveInfinity;
        public ICommand 确定命令 { get; set; }
        public ICommand 取消命令 { get; set; }

        private bool _若允许交互 = false;
        private Func<bool>? _确定回调;
        private Action? _取消回调;

        public 通用对话框模型(
            ObservableObject 目标视图模型,
            string 标题文本,
            string 确定按钮文本,
            string 取消按钮文本,
            Func<bool>? 确定回调,
            Action? 取消回调,
            枚举_图标类型 图标类型 = 枚举_图标类型.无,
            枚举_按钮样式 确定按钮样式 = 枚举_按钮样式.默认,
            枚举_按钮样式 取消按钮样式 = 枚举_按钮样式.三级,
            枚举_对话框按钮结构 按钮结构 = 枚举_对话框按钮结构.单按钮,
            double 内容最大宽度 = double.PositiveInfinity,
            double 内容最大高度 = double.PositiveInfinity)
        {
            标题 = 标题文本;
            视图对象 = 目标视图模型;
            _确定回调 = 确定回调;
            _取消回调 = 取消回调;
            this.图标类型 = 图标类型;
            this.确定按钮样式 = 确定按钮样式;
            this.取消按钮样式 = 取消按钮样式;
            this.按钮结构 = 按钮结构;
            this.内容最大宽度 = 内容最大宽度;
            this.内容最大高度 = 内容最大高度;

            确定命令 = new RelayCommand(确认);
            取消命令 = new RelayCommand(取消);

            this.确定按钮文本 = 确定按钮文本;
            this.取消按钮文本 = 取消按钮文本;
            _若允许交互 = true;
        }

        private void 确认()
        {
            if (!_若允许交互)
                return;

            if (_确定回调 != null)
            {
                var 确定结果 = _确定回调.Invoke();
                if (!确定结果)
                    return;
            }
            Close();
        }

        private void 取消()
        {
            if (!_若允许交互)
                return;

            _取消回调?.Invoke();
            Close();
        }

        private void 清空资源()
        {
            视图对象 = null;
        }

        public event EventHandler<object?>? RequestClose;

        public void Close()
        {
            // 关闭后禁止再次交互, 避免关闭过程中重复触发
            _若允许交互 = false;
            清空资源();
            RequestClose?.Invoke(this, null);
        }

        public void Dispose()
        {
            清空资源();
        }
    }
}
