using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 选项列表：把《可选项》列表一次绑好 —— 标题随语言刷新、选中态按值双向
/// <para>消费方零模板：<c>&lt;扩展:选项列表 ItemsSource="{Binding 选项表}" 选中值="{Binding 选中项}" /&gt;</c></para>
/// <para>横向《布局方向》用于"平铺单选"；键盘上下选择、虚拟化沿用 ListBox 原生能力</para>
/// </summary>
public class 选项列表 : ListBox
{
    /// <summary>定义《选中值》属性（按值选中；默认双向，绑上视图模型的枚举属性即可）</summary>
    public static readonly StyledProperty<object?> 选中值Property =
        AvaloniaProperty.Register<选项列表, object?>(
            nameof(选中值),
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>定义《取值委托》属性：自定义项类型时由它取值（默认读《可选项.值对象》）</summary>
    public static readonly StyledProperty<Func<object, object?>?> 取值委托Property =
        AvaloniaProperty.Register<选项列表, Func<object, object?>?>(nameof(取值委托));

    /// <summary>定义《布局方向》属性（默认纵向；横向即平铺一行）</summary>
    public static readonly StyledProperty<Orientation> 布局方向Property =
        AvaloniaProperty.Register<选项列表, Orientation>(nameof(布局方向), Orientation.Vertical);

    /// <summary>
    /// 以 ListBox 的身份参与主题查询
    /// <para>子类默认按自身类型查主题，会拿不到原生 ListBox 模板（退化为普通内容容器、整块不显示）——同《可选文本滑动框》的踩坑</para>
    /// </summary>
    protected override Type StyleKeyOverride => typeof(ListBox);

    private bool _若同步中;

    static 选项列表()
    {
        布局方向Property.Changed.AddClassHandler<选项列表>((列表, _) => 列表.更新项面板());
    }

    public 选项列表()
    {
        SelectionMode = SelectionMode.Single;
        ItemTemplate = 可选项选定器.创建默认项模板();
        更新项面板();
    }

    /// <summary>选中的值（按值匹配，不必是同一实例；找不到匹配项时清空选中）</summary>
    public object? 选中值
    {
        get => GetValue(选中值Property);
        set => SetValue(选中值Property, value);
    }

    /// <summary>取值委托（默认为空 = 读《可选项.值对象》；自定义项类型时才需要）</summary>
    public Func<object, object?>? 取值委托
    {
        get => GetValue(取值委托Property);
        set => SetValue(取值委托Property, value);
    }

    /// <summary>布局方向（纵向 / 横向）</summary>
    public Orientation 布局方向
    {
        get => GetValue(布局方向Property);
        set => SetValue(布局方向Property, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs 变更)
    {
        base.OnPropertyChanged(变更);

        if (_若同步中)
            return;

        if (变更.Property == SelectedItemProperty)
            由选中项写值();
        else if (变更.Property == 选中值Property || 变更.Property == ItemsSourceProperty || 变更.Property == 取值委托Property)
            由值回读选中项();
    }

    private void 由选中项写值()
    {
        _若同步中 = true;
        try
        {
            SetCurrentValue(选中值Property, SelectedItem is null ? null : 可选项选定器.取值(SelectedItem, 取值委托));
        }
        finally
        {
            _若同步中 = false;
        }
    }

    private void 由值回读选中项()
    {
        _若同步中 = true;
        try
        {
            SetCurrentValue(SelectedItemProperty, 可选项选定器.按值找项(ItemsSource, 选中值, 取值委托));
        }
        finally
        {
            _若同步中 = false;
        }
    }

    private void 更新项面板()
    {
        ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel
        {
            Orientation = 布局方向,
            Spacing = 布局方向 == Orientation.Horizontal ? 8 : 0,
        });
    }
}
