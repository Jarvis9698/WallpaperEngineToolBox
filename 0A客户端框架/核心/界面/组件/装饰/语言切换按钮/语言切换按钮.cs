using System;
using Avalonia;

namespace _壁纸引擎工具箱.核心.界面
{
    /// <summary>
    /// 语言切换按钮
    /// <para>窗口装饰层的语言按钮：点击弹出语言列表（《装饰层下拉按钮》的第一个消费者）</para>
    /// </summary>
    internal class 语言切换按钮 : 装饰层下拉按钮
    {
        /// <summary>
        /// 定义《选项圆角》属性
        /// </summary>
        public static readonly StyledProperty<CornerRadius> 选项圆角Property =
            AvaloniaProperty.Register<语言切换按钮, CornerRadius>(nameof(选项圆角));

        private readonly 语言下拉列表 _列表 = new();

        /// <summary>
        /// 选项悬停背景的圆角（默认 0 = 直角；转发给内部的语言下拉列表）
        /// </summary>
        public CornerRadius 选项圆角
        {
            get => GetValue(选项圆角Property);
            set => SetValue(选项圆角Property, value);
        }

        public 语言切换按钮()
        {
            下拉内容 = _列表;
            当弹出前 += 当即将弹出;
            _列表.当选择完成时 += 当选择完成时;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs 变更)
        {
            base.OnPropertyChanged(变更);

            if (变更.Property == 选项圆角Property)
                _列表.选项圆角 = 选项圆角;
        }

        private void 当即将弹出(object? 发送者, EventArgs 参数)
        {
            _列表.刷新();
        }

        private void 当选择完成时(object? 发送者, EventArgs 参数)
        {
            收起下拉();
        }
    }
}
