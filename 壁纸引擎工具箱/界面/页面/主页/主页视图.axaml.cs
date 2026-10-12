using System;
using Avalonia;
using Avalonia.Controls;

namespace _壁纸引擎工具箱.界面;

public partial class 主页视图 : UserControl
{
    /// <summary>入口卡片宽（与 主页视图.axaml 里卡片的 Width 保持一致）</summary>
    private const double 卡片宽 = 304;

    /// <summary>入口卡片右边距（与 主页视图.axaml 里卡片的 Margin 保持一致）</summary>
    private const double 卡片间距 = 10;

    public 主页视图()
    {
        InitializeComponent();
        内容列.SizeChanged += 当内容列尺寸变化;
    }

    /// <summary>
    /// 内容列宽度变化：把《功能概念图》面板的右边距对齐到入口卡片行断行后的右缘
    /// <para>卡片是固定宽度、按行尾空隙断行的——面板跟着留同样宽的空隙，两边的右缘就始终对得上（换窗口尺寸也对）</para>
    /// </summary>
    private void 当内容列尺寸变化(object? 发送者, SizeChangedEventArgs 事件参数)
    {
        double 可用宽 = 事件参数.NewSize.Width;
        int 每行张数 = Math.Max(1, (int)(可用宽 / (卡片宽 + 卡片间距)));
        double 行用宽 = 每行张数 * 卡片宽 + (每行张数 - 1) * 卡片间距;

        概念图面板.Margin = new Thickness(0, 0, Math.Max(0, 可用宽 - 行用宽), 0);
    }
}
