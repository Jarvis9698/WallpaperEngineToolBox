using System.Collections.Generic;
using System.Globalization;

namespace _壁纸引擎工具箱.核心.本地化系统;

/// <summary>
/// 语言与 .NET 区域（CultureInfo）的映射
/// <para>「语言 → 区域」在本项目只有这一处定义；新增语言时同步改《枚举_语言》与本表</para>
/// <para>映射值须落在 Semi / Ursa 主题内置的语言清单内（zh-CN / en-US / ja-JP 均在列），否则主题内置文案不会被替换</para>
/// </summary>
public static class 语言区域
{
    private static readonly Dictionary<枚举_语言, CultureInfo> _映射 = new()
    {
        [枚举_语言.中文] = new CultureInfo("zh-CN"),
        [枚举_语言.英文] = new CultureInfo("en-US"),
        [枚举_语言.日文] = new CultureInfo("ja-JP"),
    };

    /// <summary>
    /// 获取语言对应的区域
    /// </summary>
    /// <param name="语言">目标语言</param>
    /// <returns>对应区域；语言不在映射内时返回固定区域性（不抛异常）</returns>
    public static CultureInfo 获取(枚举_语言 语言)
    {
        return _映射.TryGetValue(语言, out var 区域) ? 区域 : CultureInfo.InvariantCulture;
    }
}
