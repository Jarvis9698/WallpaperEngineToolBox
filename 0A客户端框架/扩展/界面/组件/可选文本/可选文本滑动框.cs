using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using System;
using System.Linq;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 需配合项目内的 "可选文本块" 使用, 而非原生 "SelectableTextBlock"
/// </summary>
public class 可选文本滑动框 : ScrollViewer
{
    /// <summary>
    /// 以 ScrollViewer 的身份参与主题查询
    /// <para>子类默认按自身类型查询主题，会拿不到原生 ScrollViewer 模板（退化为普通内容容器、滚动失效）</para>
    /// </summary>
    protected override Type StyleKeyOverride => typeof(ScrollViewer);

    // 缓存可选文本块的引用，避免每次鼠标移动都使用 FindDescendant 遍历视觉树
    private 可选文本块? _可选文本块缓存;
    private bool _若正在尝试框选 = false;
    private static readonly Cursor _文本光标 = new Cursor(StandardCursorType.Ibeam);
    private static readonly Cursor _箭头光标 = new Cursor(StandardCursorType.Arrow);

    static 可选文本滑动框()
    {
        // 重写 CursorProperty 的默认值，以便我们可以在代码中控制光标
        CursorProperty.OverrideDefaultValue<可选文本滑动框>(_箭头光标);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // 控件加载到视觉树时，查找并缓存可选文本块
        更新可选文本块缓存();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        // 离开视觉树时释放缓存
        _可选文本块缓存 = null;
    }

    private void 更新可选文本块缓存()
    {
        _可选文本块缓存 = this.FindDescendantOfType<可选文本块>();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (若光标在滑动条上(e))
        {
            base.OnPointerPressed(e);
            return;
        }

        // 如果是触摸操作，优先保证滚动，不触发框选逻辑
        // 因为在触摸屏上，手指拖拽的默认预期是滚动页面，而不是框选文本（框选通常需要长按触发）
        if (e.Pointer.Type == PointerType.Touch)
        {
            _若正在尝试框选 = false;
            base.OnPointerPressed(e);
            return;
        }

        if (若光标位于可选文本上(e))
        {
            _若正在尝试框选 = true;
            if (_可选文本块缓存 != null && !_可选文本块缓存.IsFocused)
            {
                _可选文本块缓存.Focus(); // 直接调用控件的 Focus 方法
            }
            // 不调用 base.OnPointerPressed，阻止 ScrollViewer 捕获指针，让事件传递给 可选文本块
            return;
        }

        _若正在尝试框选 = false;
        base.OnPointerPressed(e);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        // 如果正在框选，绝不调用 base，防止 ScrollViewer 抢夺指针导致框选中断
        if (_若正在尝试框选)
        {
            // 确保在框选过程中光标保持为 IBeam
            Cursor = _文本光标;
            return;
        }

        // 未按下鼠标时，根据悬停位置动态改变光标
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            if (若光标位于可选文本上(e))
            {
                Cursor = _文本光标;
            }
            else
            {
                Cursor = _箭头光标;
            }
        }

        base.OnPointerMoved(e);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (_若正在尝试框选)
        {
            _若正在尝试框选 = false;
            // 框选结束，恢复默认光标
            Cursor = 若光标位于可选文本上(e) ? _文本光标 : _箭头光标;
            // 不调用 base，防止鼠标释放时触发意外的滚动吸附
            return;
        }

        base.OnPointerReleased(e);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        // 滚轮事件始终交给基类处理，保证滚动正常
        base.OnPointerWheelChanged(e);
    }

    private bool 若光标位于可选文本上(PointerEventArgs 事件参数)
    {
        if (_可选文本块缓存 == null)
            更新可选文本块缓存();

        if (_可选文本块缓存 == null || !_可选文本块缓存.若允许框选)
            return false;

        var 指针位置 = 事件参数.GetPosition(_可选文本块缓存);
        var 文本范围 = _可选文本块缓存.Bounds;

        return 指针位置.X >= 0 && 指针位置.X <= 文本范围.Width 
            && 指针位置.Y >= 0 && 指针位置.Y <= 文本范围.Height;
    }

    private bool 若光标在滑动条上(PointerEventArgs 事件参数)
    {
        // 检查事件源是否是 ScrollBar 或其内部元素
        if (事件参数.Source is Visual 视觉源)
        {
            var 滑动条列表 = this.GetVisualDescendants().OfType<ScrollBar>();
            foreach (var 滑动条 in 滑动条列表)
            {
                if (滑动条.IsVisible && (视觉源 == 滑动条 || 滑动条.GetVisualDescendants().Contains(视觉源)))
                {
                    return true;
                }
            }
        }
        return false;
    }
}