using System;
using System.Collections.Generic;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.核心.界面;

/// <summary>
/// 可选项：下拉 / 单选列表的一项 —— <b>值 + 随语言刷新的标题</b>
/// <para>《本地化》标记扩展只认 XAML 里写死的键，"键随项变"的列表得走"可观察流 + 流绑定"这条路；本件就是那条路的现成数据件</para>
/// <para>泛型与标题分开：非泛型基类给数据模板做编译绑定用（泛型类型写不好 x:DataType），值留在泛型派生类里保持强类型</para>
/// <para>列表只建一次、实例稳定；选中态按<b>值</b>往返（见《可选项扩展.按值》与《选项列表》/《选项下拉框》的《选中值》）</para>
/// </summary>
public abstract class 可选项
{
    /// <summary>构造：由派生类提供标题流</summary>
    protected 可选项(IObservable<string?> 标题)
    {
        this.标题 = 标题;
    }

    /// <summary>标题（订阅即刻回放当前文本；语言切换时自动推送新文本）</summary>
    public IObservable<string?> 标题 { get; }

    /// <summary>值的对象形态（装箱；供《选中值》按值比较用，派生类覆写）</summary>
    public abstract object? 值对象 { get; }
}

/// <summary>
/// 可选项（泛型）：值类型由消费方决定（枚举 / bool? / 字符串 / 数值均可）
/// <para>要求值走值语义比较；引用类型要自定义比较时改用控件的《取值委托》</para>
/// </summary>
/// <typeparam name="T">值类型</typeparam>
public sealed class 可选项<T> : 可选项
{
    /// <summary>构造：标题按词条键取（语言切换时自动刷新）</summary>
    /// <param name="词条键">标题词条键</param>
    /// <param name="值">该项的值</param>
    public 可选项(string 词条键, T 值)
        : base(本地化管理器.可观察文本(词条键))
    {
        this.值 = 值;
    }

    /// <summary>构造：标题走现成的可观察流</summary>
    /// <param name="标题">标题流</param>
    /// <param name="值">该项的值</param>
    public 可选项(IObservable<string?> 标题, T 值)
        : base(标题)
    {
        this.值 = 值;
    }

    /// <summary>该项的值</summary>
    public T 值 { get; }

    /// <inheritdoc />
    public override object? 值对象 => 值;

    /// <summary>
    /// 固定项：标题不随语言变化的项（如语言自名）——用现成的《可观察值》当常量流，不白订语言事件
    /// </summary>
    /// <param name="标题">固定标题</param>
    /// <param name="值">该项的值</param>
    public static 可选项<T> 固定项(string 标题, T 值) => new(new 可观察值<string?>(标题), 值);
}

/// <summary>可选项扩展：选项表按值回读</summary>
public static class 可选项扩展
{
    /// <summary>
    /// 按值回读表里的同一实例（外部改了设置后用它同步选中态，避免引用不相等）
    /// </summary>
    /// <param name="选项表">选项表</param>
    /// <param name="值">目标值</param>
    /// <returns>匹配的项；没有则返回空</returns>
    public static 可选项<T>? 按值<T>(this IReadOnlyList<可选项<T>> 选项表, T 值)
    {
        foreach (可选项<T> 项 in 选项表)
        {
            if (EqualityComparer<T>.Default.Equals(项.值, 值))
                return 项;
        }

        return null;
    }
}
