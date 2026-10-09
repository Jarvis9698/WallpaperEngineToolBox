using System.Collections.Generic;
using System.Linq;

namespace _壁纸引擎工具箱.数据结构;

/// <summary>
/// 壁纸取用条件：分级三开关 + 排序类型（旧版 GetViewList 的入参）
/// </summary>
/// <param name="含大众级">是否包含大众级</param>
/// <param name="含限制级">是否包含 13+</param>
/// <param name="含成人级">是否包含 18+</param>
/// <param name="排序类型">排序方式</param>
public sealed record 壁纸取用条件(
    bool 含大众级 = true,
    bool 含限制级 = true,
    bool 含成人级 = true,
    枚举_排序类型 排序类型 = 枚举_排序类型.无排序)
{
    /// <summary>
    /// 过滤 + 排序，得到页面要展示的列表（纯函数，不碰界面）
    /// </summary>
    public IReadOnlyList<壁纸> 应用到(IEnumerable<壁纸> 列表)
    {
        IEnumerable<壁纸> 过滤后 = 列表.Where(条目 =>
            年龄分级常量.若命中(条目.年龄分级, 含大众级, 含限制级, 含成人级));

        return 排序常量.应用(过滤后, 排序类型);
    }
}
