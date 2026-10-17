using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Irihi.Avalonia.Shared.Contracts;

namespace _壁纸引擎工具箱.核心.界面
{
    /// <summary>
    /// 关闭询问结果
    /// </summary>
    public enum 枚举_关闭询问结果
    {
        /// <summary>未选择（点击层外取消时保持窗口打开）</summary>
        无,

        /// <summary>本次直接关闭程序</summary>
        直接关闭,

        /// <summary>本次隐藏到系统托盘</summary>
        隐藏到托盘,
    }

    /// <summary>
    /// 关闭询问弹层模型：当次选择（直接关闭 / 隐藏到托盘）与「以后都按此选择」
    /// <para>未勾选「记住」时选择只对本次生效；勾选后由《主窗口》把《关窗行为》切换为固定行为</para>
    /// </summary>
    internal partial class 关闭询问弹层模型 : ObservableObject, IDialogContext, IDisposable
    {
        [ObservableProperty]
        private bool _若记住选择;

        /// <summary>当次选择结果（关闭层时写入）</summary>
        public 枚举_关闭询问结果 选择结果 { get; private set; } = 枚举_关闭询问结果.无;

        public IRelayCommand 直接关闭命令 { get; }
        public IRelayCommand 隐藏到托盘命令 { get; }

        private bool _若允许交互 = true;

        public 关闭询问弹层模型()
        {
            直接关闭命令 = new RelayCommand(() => 请求关闭(枚举_关闭询问结果.直接关闭));
            隐藏到托盘命令 = new RelayCommand(() => 请求关闭(枚举_关闭询问结果.隐藏到托盘));
        }

        private void 请求关闭(枚举_关闭询问结果 结果)
        {
            if (!_若允许交互)
                return;

            _若允许交互 = false;
            选择结果 = 结果;
            RequestClose?.Invoke(this, 结果);
        }

        public event EventHandler<object?>? RequestClose;

        public void Close()
        {
            if (!_若允许交互)
                return;

            _若允许交互 = false;
            RequestClose?.Invoke(this, null);
        }

        public void Dispose()
        {
            _若允许交互 = false;
        }
    }
}
