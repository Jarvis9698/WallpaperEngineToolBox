using _壁纸引擎工具箱.核心.本地化系统;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace _壁纸引擎工具箱.核心.界面
{
    /// <summary>
    /// 标题栏按钮
    /// <para>窗口装饰层的自定义字幕按钮：保留平台要求的部件名与角色，外观由本框架主题负责；
    /// 悬停提示走《装饰层提示》机制（装饰层元素拿不到顶层窗口，标准 ToolTip 无法弹出）</para>
    /// </summary>
    internal class 标题栏按钮 : Button
    {
        /// <summary>
        /// 定义《提示文本键》属性
        /// </summary>
        public static readonly StyledProperty<string?> 提示文本键Property =
            AvaloniaProperty.Register<标题栏按钮, string?>(nameof(提示文本键));

        /// <summary>
        /// 提示文本键：悬停时按本地化文本标识获取文案；为空则不使用自制提示
        /// </summary>
        public string? 提示文本键
        {
            get => GetValue(提示文本键Property);
            set => SetValue(提示文本键Property, value);
        }

        protected override void OnPointerEntered(PointerEventArgs e)
        {
            base.OnPointerEntered(e);

            if (!string.IsNullOrEmpty(提示文本键))
                装饰层提示.请求显示(this, 本地化管理器.获取本地化文本(提示文本键));
        }

        protected override void OnPointerExited(PointerEventArgs e)
        {
            base.OnPointerExited(e);
            装饰层提示.请求隐藏(this);
        }

        protected override void OnClick()
        {
            base.OnClick();
            装饰层提示.请求隐藏(this);
        }
    }
}
