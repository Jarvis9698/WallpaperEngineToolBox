using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Styling;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.核心.界面;

internal partial class 语言下拉列表 : UserControl
{
    public 语言下拉列表()
    {
        InitializeComponent();
        列表.AddHandler(Button.ClickEvent, 当项被点击时);
    }

    /// <summary>
    /// 定义《选项圆角》属性
    /// </summary>
    public static readonly StyledProperty<CornerRadius> 选项圆角Property =
        AvaloniaProperty.Register<语言下拉列表, CornerRadius>(nameof(选项圆角));

    /// <summary>
    /// 选项悬停背景的圆角（默认 0 = 直角，与 Semi 的 ComboBox 一致）
    /// </summary>
    public CornerRadius 选项圆角
    {
        get => GetValue(选项圆角Property);
        set => SetValue(选项圆角Property, value);
    }

    /// <summary>
    /// 当某个语言项被选中（点击）后触发
    /// </summary>
    public event EventHandler? 当选择完成时;

    /// <summary>
    /// 按枚举重建语言项列表，并标记当前语言
    /// </summary>
    public void 刷新()
    {
        列表.Children.Clear();

        foreach (枚举_语言 语言 in Enum.GetValues<枚举_语言>())
        {
            var 项 = new ToggleButton
            {
                Tag = 语言,
                Content = 语言显示名.获取(语言),
                IsChecked = 语言 == 本地化管理器.当前语言,
                CornerRadius = 选项圆角,
            };

            if (this.TryFindResource("语言下拉项主题", out object? 主题资源)
                && 主题资源 is ControlTheme 主题)
            {
                项.Theme = 主题;
            }

            列表.Children.Add(项);
        }
    }

    private void 当项被点击时(object? 发送者, RoutedEventArgs 参数)
    {
        if (参数.Source is not ToggleButton 项 || 项.Tag is not 枚举_语言 语言)
            return;

        if (语言 != 本地化管理器.当前语言)
            本地化管理器.切换语言(语言);

        当选择完成时?.Invoke(this, EventArgs.Empty);
    }
}
