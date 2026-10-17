using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 选项下拉框：与《选项列表》同一套 API，换成下拉形态（弹层沿用 Semi 的 ComboBox 外观）
/// <para>消费方零模板：<c>&lt;扩展:选项下拉框 ItemsSource="{Binding 选项表}" 选中值="{Binding 选中项}" /&gt;</c></para>
/// <para>键盘上下选择、虚拟化、弹层滚动沿用 ComboBox 原生能力</para>
/// </summary>
public class 选项下拉框 : ComboBox
{
    /// <summary>定义《选中值》属性（按值选中；默认双向，绑上视图模型的枚举属性即可）</summary>
    public static readonly StyledProperty<object?> 选中值Property =
        AvaloniaProperty.Register<选项下拉框, object?>(
            nameof(选中值),
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>定义《取值委托》属性：自定义项类型时由它取值（默认读《可选项.值对象》）</summary>
    public static readonly StyledProperty<Func<object, object?>?> 取值委托Property =
        AvaloniaProperty.Register<选项下拉框, Func<object, object?>?>(nameof(取值委托));

    /// <summary>
    /// 以 ComboBox 的身份参与主题查询
    /// <para>子类默认按自身类型查主题，会拿不到原生 ComboBox 模板（退化为普通内容容器、整块不显示）——同《可选文本滑动框》的踩坑</para>
    /// </summary>
    protected override Type StyleKeyOverride => typeof(ComboBox);

    private bool _若同步中;

    public 选项下拉框()
    {
        ItemTemplate = 可选项选定器.创建默认项模板();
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
}
