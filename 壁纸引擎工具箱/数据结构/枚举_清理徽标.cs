using System;

namespace _壁纸引擎工具箱.数据结构;

/// <summary>
/// 候选目录的徽标（位标志，可叠）——界面按当前语言把每个位翻译成一句提示
/// </summary>
[Flags]
public enum 枚举_清理徽标
{
    /// <summary>没有徽标</summary>
    无 = 0,

    /// <summary>只剩预览图：递归内容只有 preview.*（本体与清单都不在）</summary>
    只剩预览图 = 1,

    /// <summary>疑似非壁纸：含压缩包 / 存在单个 >50 MB 的文件 / 顶层是 Unity、RPG Maker 之类特征目录名——「这是你自己的文件，不是壁纸残骸」</summary>
    疑似非壁纸 = 2,

    /// <summary>Steam 未跟踪（订阅仓）：不在 appworkshop_431960.acf 的 WorkshopItemsInstalled 里 → 删了是纯清理</summary>
    Steam未跟踪 = 4,

    /// <summary>Steam 认为已安装（订阅仓）：在清单里 → 删了这张壁纸要回 Steam 修复，或从回收站还原</summary>
    Steam认为已安装 = 8,
}