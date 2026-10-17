using System;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 壁纸类型的标签配色：**一种类型一种颜色**（方便一眼区分）
/// <para>scene = 蓝（最常见，用主色系）· web = 绿 · video = 橙 · application = 紫 · 其它 / 缺失 = 灰</para>
/// <para>给 XAML 的条件类用（`Classes.Blue="{Binding 若类型蓝}"` 这类写法要布尔值，所以按颜色拆成几个判断）</para>
/// </summary>
internal static class 类型配色
{
    /// <summary>蓝色（scene）</summary>
    public static bool 若蓝(string? 类型) => 命中(类型, "scene");

    /// <summary>绿色（web）</summary>
    public static bool 若绿(string? 类型) => 命中(类型, "web");

    /// <summary>橙色（video）</summary>
    public static bool 若橙(string? 类型) => 命中(类型, "video");

    /// <summary>紫色（application）</summary>
    public static bool 若紫(string? 类型) => 命中(类型, "application");

    /// <summary>灰色（其它 / 缺失）</summary>
    public static bool 若灰(string? 类型) => !(若蓝(类型) || 若绿(类型) || 若橙(类型) || 若紫(类型));

    private static bool 命中(string? 类型, string 目标)
        => string.Equals(类型?.Trim(), 目标, StringComparison.OrdinalIgnoreCase);
}
