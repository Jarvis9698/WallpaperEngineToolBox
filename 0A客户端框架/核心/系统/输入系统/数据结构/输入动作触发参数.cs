using System;
using Avalonia;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 动作触发时交给使用方的参数
    /// <para>旧触发方式（按下 / 抬起 / 长按）的相位恒为《按下》、数值恒为 (1, 0)；
    /// 《按住》会给出相位 按下 / 抬起 / 取消，数值的 X 为已按住秒数；
    /// 《数值》的滚轮触发给出数值 (0, 刻度)；
    /// 《序列》给出相位《按下》、数值 (1, 0) 与命中段数</para>
    /// <para>数值用 <see cref="Vector"/>（双精度），与 Avalonia 的指针事件同一套词汇，使用方无须在两套向量类型间转换</para>
    /// </summary>
    public readonly struct 输入动作触发参数
    {
        private readonly 输入动作 _动作;
        private readonly 输入绑定 _绑定;
        private readonly bool _若重复;
        private readonly 枚举_修饰键组合 _修饰键;
        private readonly DateTime _触发时刻;
        private readonly 枚举_动作相位 _相位;
        private readonly Vector _数值;
        private readonly int _序列段数;

        /// <summary>
        /// 构造触发参数：相位固定为《按下》、数值固定为 (1, 0)（旧触发方式的参数形态）
        /// </summary>
        /// <param name="动作">被触发的动作</param>
        /// <param name="绑定">命中的绑定</param>
        /// <param name="若重复">本次触发是否来自长按续发</param>
        /// <param name="修饰键">触发时按下的修饰键组合</param>
        /// <param name="触发时刻">触发时刻</param>
        /// <exception cref="ArgumentNullException">动作为 null</exception>
        public 输入动作触发参数(输入动作 动作, 输入绑定 绑定, bool 若重复,
            枚举_修饰键组合 修饰键, DateTime 触发时刻)
            : this(动作, 绑定, 若重复, 修饰键, 触发时刻, 枚举_动作相位.按下, new Vector(1d, 0d))
        {
        }

        /// <summary>
        /// 构造触发参数
        /// </summary>
        /// <param name="动作">被触发的动作</param>
        /// <param name="绑定">命中的绑定</param>
        /// <param name="若重复">本次触发是否来自长按续发</param>
        /// <param name="修饰键">触发时按下的修饰键组合</param>
        /// <param name="触发时刻">触发时刻</param>
        /// <param name="相位">动作相位</param>
        /// <param name="数值">动作数值：滚轮用 Y、按住用 X（已按住秒数）、键类动作用 (1, 0)</param>
        /// <exception cref="ArgumentNullException">动作为 null</exception>
        public 输入动作触发参数(输入动作 动作, 输入绑定 绑定, bool 若重复,
            枚举_修饰键组合 修饰键, DateTime 触发时刻, 枚举_动作相位 相位, Vector 数值)
            : this(动作, 绑定, 若重复, 修饰键, 触发时刻, 相位, 数值, 0)
        {
        }

        /// <summary>
        /// 构造触发参数（带序列段数）
        /// </summary>
        /// <param name="动作">被触发的动作</param>
        /// <param name="绑定">命中的绑定（序列取末段绑定）</param>
        /// <param name="若重复">本次触发是否来自长按续发</param>
        /// <param name="修饰键">触发时按下的修饰键组合</param>
        /// <param name="触发时刻">触发时刻</param>
        /// <param name="相位">动作相位</param>
        /// <param name="数值">动作数值</param>
        /// <param name="序列段数">本次命中序列的段数；非序列动作为 0</param>
        /// <exception cref="ArgumentNullException">动作为 null</exception>
        public 输入动作触发参数(输入动作 动作, 输入绑定 绑定, bool 若重复,
            枚举_修饰键组合 修饰键, DateTime 触发时刻, 枚举_动作相位 相位, Vector 数值, int 序列段数)
        {
            ArgumentNullException.ThrowIfNull(动作);

            _动作 = 动作;
            _绑定 = 绑定;
            _若重复 = 若重复;
            _修饰键 = 修饰键;
            _触发时刻 = 触发时刻;
            _相位 = 相位;
            _数值 = 数值;
            _序列段数 = 序列段数;
        }

        /// <summary>
        /// 被触发的动作
        /// </summary>
        public 输入动作 动作 => _动作;

        /// <summary>
        /// 命中的绑定
        /// </summary>
        public 输入绑定 绑定 => _绑定;

        /// <summary>
        /// 本次触发是否来自长按续发
        /// </summary>
        public bool 若重复 => _若重复;

        /// <summary>
        /// 触发时按下的修饰键组合
        /// </summary>
        public 枚举_修饰键组合 修饰键 => _修饰键;

        /// <summary>
        /// 触发时刻
        /// </summary>
        public DateTime 触发时刻 => _触发时刻;

        /// <summary>
        /// 动作相位：按下 / 抬起 / 取消
        /// </summary>
        public 枚举_动作相位 相位 => _相位;

        /// <summary>
        /// 动作数值（双精度）：滚轮用 Y（刻度原样透传，含小数）、按住用 X（已按住秒数）、键类动作用 (1, 0)、按住按下时为 (0, 0)
        /// </summary>
        public Vector 数值 => _数值;

        /// <summary>
        /// 标量便捷读法：Y 非零取 Y（滚轮刻度），否则取 X（按住秒数与键类动作）
        /// </summary>
        public double 标量 => 数值.Y != 0 ? 数值.Y : 数值.X;

        /// <summary>
        /// 本次命中序列的段数：0 表示普通动作，命中序列时为该序列的段数（2 或 3）
        /// </summary>
        public int 序列段数 => _序列段数;
    }
}
