using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using _壁纸引擎工具箱.扩展.界面;

namespace _壁纸引擎工具箱演示.页面;

/// <summary>
/// 图文按钮视图：壁纸墙的虚拟化按需加载
/// <para>卡片被实现时才异步取预览图，滚出视口即回收；滚动本身不做任何降级/模板切换（实测切换模板反而让墙体变空白）</para>
/// </summary>
public partial class 图文按钮视图 : UserControl
{
    public 图文按钮视图()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 卡片被实现（进入可视树）：异步加载预览 + 登记虚拟化指标
    /// <para>虚拟化下只有视口内的卡片会被实现，因此「按需加载」等价于「被实现时才加载」</para>
    /// </summary>
    private void 当卡片附着(object? 发送方, VisualTreeAttachmentEventArgs 参数)
    {
        if (发送方 is 图文按钮 卡片 && 卡片.DataContext is 壁纸条目 条目)
        {
            条目.加载预览();
            (DataContext as 图文按钮视图模型)?.登记实现(true);
        }
    }

    /// <summary>
    /// 卡片被回收（离开可视树）：登记虚拟化指标
    /// </summary>
    private void 当卡片分离(object? 发送方, VisualTreeAttachmentEventArgs 参数)
    {
        if (发送方 is 图文按钮 卡片 && 卡片.DataContext is 壁纸条目)
            (DataContext as 图文按钮视图模型)?.登记实现(false);
    }

    /// <summary>
    /// 点击卡片：更新详情面板
    /// </summary>
    private void 当点击卡片(object? 发送方, RoutedEventArgs 参数)
    {
        if (发送方 is 图文按钮 卡片 && 卡片.DataContext is 壁纸条目 条目 && DataContext is 图文按钮视图模型 页)
            页.当前详情条目 = 条目;
    }
}
