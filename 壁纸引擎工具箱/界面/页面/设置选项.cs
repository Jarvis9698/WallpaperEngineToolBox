using System;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 设置项的一个选项：显示文本（随语言自动刷新）+ 取值
/// </summary>
/// <typeparam name="T">选项值的类型（枚举、可空布尔等）</typeparam>
internal sealed class 设置选项<T>
{
    /// <summary>
    /// 构造：按词条键取文本（语言切换时自动刷新）
    /// </summary>
    /// <param name="词条键">词条键</param>
    /// <param name="值">选项值</param>
    public 设置选项(string 词条键, T 值)
    {
        this.值 = 值;
        标题 = 本地化管理器.可观察文本(词条键);
    }

    /// <summary>
    /// 构造：按固定文本（如语言自名，不随语言翻译）
    /// </summary>
    /// <param name="标题">可观察文本</param>
    /// <param name="值">选项值</param>
    public 设置选项(IObservable<string?> 标题, T 值)
    {
        this.值 = 值;
        this.标题 = 标题;
    }

    /// <summary>选项显示文本</summary>
    public IObservable<string?> 标题 { get; }

    /// <summary>选项取值</summary>
    public T 值 { get; }
}
