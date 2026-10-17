using System;
using System.Collections.Generic;
using System.Linq;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地设置系统;

namespace _壁纸引擎工具箱.核心.本地化系统;

/// <summary>
/// 枚举选项集：把「枚举值 ↔ 词条键」的映射收成一张表
/// <para>框架自有的枚举见《框架选项集》；应用自己的枚举用《构建》一行成表（键选择器里写强类型键，改词条时编译期就能发现）</para>
/// </summary>
public static class 枚举选项
{
    /// <summary>
    /// 按枚举取值顺序构建选项表
    /// </summary>
    /// <param name="词条键选择">枚举值 → 标题词条键</param>
    /// <typeparam name="T枚举">枚举类型</typeparam>
    public static IReadOnlyList<可选项<T枚举>> 构建<T枚举>(Func<T枚举, string> 词条键选择)
        where T枚举 : struct, Enum
    {
        return Enum.GetValues<T枚举>()
            .Select(值 => new 可选项<T枚举>(词条键选择(值), 值))
            .ToArray();
    }
}

/// <summary>
/// 框架选项集：框架自有枚举的现成选项表 —— 值 ↔ 词条的映射属于框架知识，不该漏到应用侧
/// <para>三张表都是静态只读、实例稳定，可直接绑给《选项列表》/《选项下拉框》；标题随语言自动刷新</para>
/// </summary>
public static class 框架选项集
{
    /// <summary>语言（用自名，不翻译）</summary>
    public static IReadOnlyList<可选项<枚举_语言>> 语言 { get; } =
        Enum.GetValues<枚举_语言>()
            .Select(值 => 可选项<枚举_语言>.固定项(语言显示名.获取(值), 值))
            .ToArray();

    /// <summary>关闭主窗口时的行为（三档）</summary>
    public static IReadOnlyList<可选项<枚举_关窗行为>> 关窗行为 { get; } = new[]
    {
        new 可选项<枚举_关窗行为>(本地化键_框架.每次询问, 枚举_关窗行为.每次询问),
        new 可选项<枚举_关窗行为>(本地化键_框架.直接关闭, 枚举_关窗行为.直接关闭),
        new 可选项<枚举_关窗行为>(本地化键_框架.隐藏到托盘, 枚举_关窗行为.隐藏到托盘),
    };

    /// <summary>界面主题（跟随系统 / 浅色 / 深色；值 null / true / false，与《主题管理器》一致）</summary>
    public static IReadOnlyList<可选项<bool?>> 界面主题 { get; } = new[]
    {
        new 可选项<bool?>(本地化键_框架.跟随系统, null),
        new 可选项<bool?>(本地化键_框架.浅色模式, true),
        new 可选项<bool?>(本地化键_框架.深色模式, false),
    };
}
