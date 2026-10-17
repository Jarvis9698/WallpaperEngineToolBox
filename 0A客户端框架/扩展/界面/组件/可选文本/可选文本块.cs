using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 可选文本块：在原生 "SelectableTextBlock" 之上补三件事
/// <para>一、框选开关：<see cref="若允许框选"/> 为 false 时不响应鼠标框选与键盘快捷键</para>
/// <para>二、整块可点：文本控件的命中区域默认只覆盖字形笔画，行与行之间的空隙、文字下方空白都点不中；
/// 这里铺一层透明背景（透明画刷同样参与命中测试），把可点区域从“笔画”扩到“整个控件矩形”。
/// 该范围与《可选文本滑动框》的光标判定范围一致</para>
/// <para>三、悬停光标：整个控件矩形内统一为 I 形光标，框选关闭时回退为箭头</para>
/// </summary>
public class 可选文本块 : SelectableTextBlock
{
    private static readonly Cursor _文本光标 = new Cursor(StandardCursorType.Ibeam);
    private static readonly Cursor _箭头光标 = new Cursor(StandardCursorType.Arrow);

    static 可选文本块()
    {
        // 重写默认光标：裸用本控件（不套滑动框）时，也按“整块可框选”给 I 形光标
        CursorProperty.OverrideDefaultValue<可选文本块>(_文本光标);
    }

    /// <summary>构造函数：铺一层透明背景，用于扩大命中区域</summary>
    public 可选文本块()
    {
        Background = Brushes.Transparent;
    }

    public static readonly StyledProperty<bool> 若允许框选Property =
        AvaloniaProperty.Register<可选文本块, bool>(
            nameof(若允许框选),
            defaultValue: true);

    public bool 若允许框选
    {
        get => GetValue(若允许框选Property);
        set => SetValue(若允许框选Property, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs 属性)
    {
        base.OnPropertyChanged(属性);
        if (属性.Property == 若允许框选Property)
        {
            if (!若允许框选)
            {
                ClearSelection();
                Cursor = _箭头光标;
            }
            else
            {
                ClearValue(CursorProperty);
            }
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (若允许框选)
            base.OnPointerPressed(e);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if (若允许框选)
            base.OnPointerMoved(e);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (若允许框选)
            base.OnPointerReleased(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (若允许框选)
            base.OnKeyDown(e);
    }
}
