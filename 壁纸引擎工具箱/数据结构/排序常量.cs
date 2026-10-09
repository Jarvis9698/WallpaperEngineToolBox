using System;
using System.Collections.Generic;
using System.Linq;

namespace _壁纸引擎工具箱.数据结构;

/// <summary>
/// 排序常量：排序项清单、词条键与排序实现
/// <para>名称排序用当前区域文化比较（中文/日文标题按本地习惯排），不做 Ordinal 比较</para>
/// </summary>
public static class 排序常量
{
    /// <summary>排序下拉的全部选项（顺序即界面顺序）</summary>
    public static readonly IReadOnlyList<枚举_排序类型> 全部排序 = new[]
    {
        枚举_排序类型.无排序,
        枚举_排序类型.名称升序,
        枚举_排序类型.名称降序,
        枚举_排序类型.大小升序,
        枚举_排序类型.大小降序,
        枚举_排序类型.更新时间升序,
        枚举_排序类型.更新时间降序,
    };

    /// <summary>
    /// 排序类型 → 本地化词条键
    /// </summary>
    public static string 转换为词条键(枚举_排序类型 排序类型)
    {
        return 排序类型 switch
        {
            枚举_排序类型.名称升序 => "工具箱:排序_名称升序",
            枚举_排序类型.名称降序 => "工具箱:排序_名称降序",
            枚举_排序类型.大小升序 => "工具箱:排序_大小升序",
            枚举_排序类型.大小降序 => "工具箱:排序_大小降序",
            枚举_排序类型.更新时间升序 => "工具箱:排序_更新时间升序",
            枚举_排序类型.更新时间降序 => "工具箱:排序_更新时间降序",
            _ => "工具箱:排序_无排序",
        };
    }

    /// <summary>
    /// 按排序类型排序（无排序时保持原顺序）
    /// </summary>
    public static IReadOnlyList<壁纸> 应用(IEnumerable<壁纸> 列表, 枚举_排序类型 排序类型)
    {
        return 排序类型 switch
        {
            枚举_排序类型.名称升序 => 列表.OrderBy(条目 => 条目.名称, StringComparer.CurrentCulture).ToList(),
            枚举_排序类型.名称降序 => 列表.OrderByDescending(条目 => 条目.名称, StringComparer.CurrentCulture).ToList(),
            枚举_排序类型.大小升序 => 列表.OrderBy(条目 => 条目.目录大小).ToList(),
            枚举_排序类型.大小降序 => 列表.OrderByDescending(条目 => 条目.目录大小).ToList(),
            枚举_排序类型.更新时间升序 => 列表.OrderBy(条目 => 条目.最后修改时间).ToList(),
            枚举_排序类型.更新时间降序 => 列表.OrderByDescending(条目 => 条目.最后修改时间).ToList(),
            _ => 列表.ToList(),
        };
    }
}
