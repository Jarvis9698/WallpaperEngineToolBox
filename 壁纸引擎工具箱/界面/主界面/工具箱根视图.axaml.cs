using Avalonia.Controls;
using Avalonia.Interactivity;

namespace _壁纸引擎工具箱.界面;

public partial class 工具箱根视图 : UserControl
{
    public 工具箱根视图()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 导航收纳开关：点一下收纳 / 展开
    /// <para>状态经《NavMenu.IsHorizontalCollapsed》的双向绑定回到《若导航收纳》，由视图模型落盘到本地设置</para>
    /// </summary>
    private void 当导航开关点击(object? 发送者, RoutedEventArgs 事件参数)
    {
        导航菜单.IsHorizontalCollapsed = !导航菜单.IsHorizontalCollapsed;
    }
}
