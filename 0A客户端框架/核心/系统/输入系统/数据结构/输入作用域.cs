using System;
using Avalonia;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 输入作用域令牌：令牌存活期间，只有归属元素落在其子树内的输入才触发动作
    /// <para>与阻断正交：作用域只决定「动作生不生效」，从不消费事件 —— 范围外的输入不触发动作，但照常传给控件（阻断则会把事件吞掉）</para>
    /// <para>与《输入条件》的区域条件不同：区域条件是「单个动作的生效条件」，作用域是「一层共享范围」，作用于所有动作</para>
    /// <para>多层作用域取并集：任一层判为「包含」即放行；每层按《枚举_作用域范围》只约束指针类或键盘类输入</para>
    /// <para>典型用法：视口 / 画布 / 侧栏 —— 由《输入管理器.推入作用域》创建，用 using 包住生效期</para>
    /// <para>释放幂等：重复释放不会重复生效，也不会抛异常；释放只摘自己那一层</para>
    /// </summary>
    public sealed class 输入作用域 : IDisposable
    {
        private readonly string _说明;
        private readonly Visual _范围;
        private readonly 枚举_作用域范围 _范围模式;
        private Action? _解除;
        private bool _若已解除;

        /// <summary>
        /// 构造作用域令牌（由《输入管理器.推入作用域》创建，外部不直接 new）
        /// </summary>
        /// <param name="说明">作用域说明（日志与诊断展示用）</param>
        /// <param name="解除">解除本层作用域时要执行的动作</param>
        /// <param name="范围">范围控件：归属元素须落在其子树内</param>
        /// <param name="范围模式">作用域范围模式，默认《枚举_作用域范围.指针与键盘》</param>
        /// <exception cref="ArgumentNullException">说明、解除动作或范围控件为 null</exception>
        internal 输入作用域(string 说明, Action 解除, Visual 范围,
            枚举_作用域范围 范围模式 = 枚举_作用域范围.指针与键盘)
        {
            ArgumentNullException.ThrowIfNull(说明);
            ArgumentNullException.ThrowIfNull(解除);
            ArgumentNullException.ThrowIfNull(范围);

            _说明 = 说明;
            _解除 = 解除;
            _范围 = 范围;
            _范围模式 = 范围模式;
        }

        /// <summary>
        /// 作用域说明
        /// </summary>
        public string 说明 => _说明;

        /// <summary>
        /// 范围控件：归属元素须落在其子树内
        /// </summary>
        public Visual 范围 => _范围;

        /// <summary>
        /// 作用域范围模式
        /// </summary>
        public 枚举_作用域范围 范围模式 => _范围模式;

        /// <summary>
        /// 是否已解除（重复释放后仍为真）
        /// </summary>
        public bool 若已解除 => _若已解除;

        /// <summary>
        /// 解除本层作用域（幂等：只有第一次调用生效，且只摘自己那一层）
        /// </summary>
        public void Dispose()
        {
            if (_若已解除)
                return;

            _若已解除 = true;

            Action? 解除 = _解除;
            _解除 = null;

            if (解除 != null)
                解除();
        }

        /// <summary>
        /// 判定本层作用域是否约束某类输入
        /// </summary>
        /// <param name="若指针类">true 表示指针类输入，false 表示键盘类输入</param>
        /// <returns>本层的范围模式覆盖该类输入时返回 true</returns>
        internal bool 若约束(bool 若指针类)
        {
            return 若指针类 ? _范围模式 != 枚举_作用域范围.仅键盘 : _范围模式 != 枚举_作用域范围.仅指针;
        }

        /// <summary>
        /// 判定归属元素是否落在本层作用域的子树内（复用《控件子树》的同一套上溯，不另写一份）
        /// <para>归属元素为 null（例如键盘没有焦点）时视为「不在任何子树内」</para>
        /// </summary>
        /// <param name="归属元素">事件的归属元素（指针取事件命中元素，键盘取焦点元素）</param>
        /// <returns>归属元素落在范围内时返回 true</returns>
        internal bool 若包含(Visual? 归属元素)
        {
            return 控件子树.若在子树内(归属元素, _范围);
        }
    }
}
