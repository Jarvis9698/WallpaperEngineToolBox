using System;
using System.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 可选项选定器：两个选项控件共用的取值 / 按值回读 / 默认项模板
/// <para>值为 null 的项（如界面主题的「跟随系统」）参与按值匹配，因此《选中值》为 null 时优先选中它，找不到才置空选中</para>
/// </summary>
internal static class 可选项选定器
{
    /// <summary>取一项的值（默认读《可选项.值对象》，给了取值委托就用委托）</summary>
    internal static object? 取值(object 项, Func<object, object?>? 取值委托)
        => 取值委托 != null ? 取值委托(项) : (项 as 可选项)?.值对象;

    /// <summary>按值回读表里的同一实例（找不到返回空）</summary>
    internal static object? 按值找项(IEnumerable? 项集, object? 值, Func<object, object?>? 取值委托)
    {
        if (项集 == null)
            return null;

        foreach (object? 项 in 项集)
        {
            if (项 != null && Equals(取值(项, 取值委托), 值))
                return 项;
        }

        return null;
    }

    /// <summary>默认项模板：标题走《可选项.标题》的流绑定，随语言刷新（消费方要自定义就覆盖 ItemTemplate）</summary>
    internal static IDataTemplate 创建默认项模板()
    {
        return new FuncDataTemplate<可选项>((项, _) =>
        {
            var 文本 = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = global::Avalonia.Media.TextTrimming.CharacterEllipsis,
            };
            文本.Bind(TextBlock.TextProperty, new Binding("标题^"));
            return 文本;
        }, supportsRecycling: true);
    }
}
