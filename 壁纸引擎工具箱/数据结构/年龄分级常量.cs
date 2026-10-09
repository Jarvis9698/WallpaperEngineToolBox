namespace _壁纸引擎工具箱.数据结构;

/// <summary>
/// 年龄分级常量与转换
/// <para>界面显示文本一律走本地化词条（见《开发文档/功能/壁纸数据与解析》），本类只做"原文 ↔ 枚举 ↔ 词条键"的转换</para>
/// </summary>
public static class 年龄分级常量
{
    /// <summary>分级原文：全年龄</summary>
    public const string 全年龄 = "Everyone";

    /// <summary>分级原文：青少年（13+）</summary>
    public const string 青少年 = "Questionable";

    /// <summary>分级原文：成人（18+）</summary>
    public const string 成人 = "Mature";

    /// <summary>
    /// 分级原文 → 枚举（缺失 / 未知一律按大众级处理，与旧版一致）
    /// </summary>
    public static 枚举_年龄分级 转换为枚举(string? 分级原文)
    {
        return 分级原文 switch
        {
            全年龄 => 枚举_年龄分级.大众级,
            青少年 => 枚举_年龄分级.限制级,
            成人 => 枚举_年龄分级.成人级,
            _ => 枚举_年龄分级.大众级,
        };
    }

    /// <summary>
    /// 分级原文 → 本地化词条键
    /// </summary>
    public static string 转换为词条键(string? 分级原文)
    {
        return 转换为枚举(分级原文) switch
        {
            枚举_年龄分级.限制级 => "工具箱:分级_限制级",
            枚举_年龄分级.成人级 => "工具箱:分级_成人级",
            _ => "工具箱:分级_大众级",
        };
    }

    /// <summary>
    /// 该分级是否命中三个开关（大众级 / 13+ / 18+）
    /// </summary>
    public static bool 若命中(枚举_年龄分级 分级, bool 含大众级, bool 含限制级, bool 含成人级)
    {
        return 分级 switch
        {
            枚举_年龄分级.限制级 => 含限制级,
            枚举_年龄分级.成人级 => 含成人级,
            _ => 含大众级,
        };
    }

    /// <summary>
    /// 该分级是否命中三个开关（按壁纸原始分级文本）
    /// </summary>
    public static bool 若命中(string? 分级原文, bool 含大众级, bool 含限制级, bool 含成人级)
        => 若命中(转换为枚举(分级原文), 含大众级, 含限制级, 含成人级);
}
