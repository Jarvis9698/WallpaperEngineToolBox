using System;

namespace _壁纸引擎工具箱.数据结构;

/// <summary>
/// 目录清理扫描出的一个候选目录（只读结果，界面按它显示与勾选）
/// </summary>
/// <param name="仓库">所在仓库</param>
/// <param name="名称">目录名（白名单的键之一）</param>
/// <param name="目录路径">完整路径（删除与「打开目录」用）</param>
/// <param name="分档">三档之一（= 页面上的三列）</param>
/// <param name="徽标">附加徽标（可叠）</param>
/// <param name="文件数">递归文件数</param>
/// <param name="大小">递归总字节数</param>
/// <param name="最后修改">目录最后修改时间</param>
/// <param name="内容摘要">顶层结构摘要（如「scene、shaders」；空目录给“空”）</param>
/// <param name="最大文件">最大的一个文件（名称 + 大小文本；没有文件时为空）</param>
/// <param name="预览图路径">递归里找到的 preview.*（没有则为空；界面拿它做小缩略图）</param>
/// <param name="若在白名单">是否已在《清理白名单》里（默认从候选列隐藏，开筛选才显示）</param>
public sealed record 无用目录候选(
    枚举_壁纸仓库 仓库,
    string 名称,
    string 目录路径,
    枚举_清理分档 分档,
    枚举_清理徽标 徽标,
    int 文件数,
    long 大小,
    DateTime 最后修改,
    string 内容摘要,
    string 最大文件,
    string 预览图路径,
    bool 若在白名单)
{
    /// <summary>大小文本（自带单位，与壁纸详情同一套换算）</summary>
    public string 大小文本 => 换算大小(大小);

    /// <summary>最后修改文本</summary>
    public string 时间文本 => 最后修改.ToString("yyyy-MM-dd HH:mm");

    private static string 换算大小(long 字节)
    {
        double 尺寸 = 字节;
        int 单位级 = 0;

        while (尺寸 >= 1024 && 单位级 < 3)
        {
            尺寸 /= 1024;
            单位级++;
        }

        string 单位 = 单位级 switch { 1 => "KB", 2 => "MB", 3 => "GB", _ => "B" };
        return 尺寸.ToString("0.0") + 单位;
    }
}