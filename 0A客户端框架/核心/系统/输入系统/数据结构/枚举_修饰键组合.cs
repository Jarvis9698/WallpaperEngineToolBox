using System;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 绑定可要求的修饰键组合（按位组合，可同时要求多个修饰键）
    /// </summary>
    [Flags]
    public enum 枚举_修饰键组合
    {
        /// <summary>
        /// 不要求修饰键
        /// </summary>
        无 = 0,

        /// <summary>
        /// Ctrl 键
        /// </summary>
        Ctrl = 1,

        /// <summary>
        /// Shift 键
        /// </summary>
        Shift = 2,

        /// <summary>
        /// Alt 键
        /// </summary>
        Alt = 4,

        /// <summary>
        /// Meta 键（Windows 键 / Command 键）
        /// </summary>
        Meta = 8,
    }
}
