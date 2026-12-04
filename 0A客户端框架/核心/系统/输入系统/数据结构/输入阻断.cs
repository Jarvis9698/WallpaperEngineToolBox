using System;
using Avalonia;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 输入阻断令牌：令牌存活期间，落在其阻断范围内的输入既不触发动作，也不继续传递（事件被标记为已处理）
    /// <para>阻断范围由《枚举_阻断范围》与一个控件共同决定：全部 / 范围内（只吞该子树）/ 范围外（放行该子树，模态弹层用它）</para>
    /// <para>多个令牌同时存在时取并集：任一令牌判为阻断即阻断；捕获态优先于阻断（捕获期间按捕获规则处理）</para>
    /// <para>典型用法：关闭询问弹层 / 对话框 / 属性面板编辑中 —— 由《输入管理器.推入阻断》创建，用 using 包住屏蔽期</para>
    /// <para>释放幂等：重复释放不会重复生效，也不会抛异常</para>
    /// </summary>
    public sealed class 输入阻断 : IDisposable
    {
        private readonly string _说明;
        private readonly 枚举_阻断范围 _范围模式;
        private readonly Visual? _范围;
        private Action? _解除;
        private bool _若已解除;

        /// <summary>
        /// 构造阻断令牌（由《输入管理器.推入阻断》创建，外部不直接 new）
        /// </summary>
        /// <param name="说明">阻断原因说明（日志与诊断展示用）</param>
        /// <param name="解除">解除阻断时要执行的动作</param>
        /// <param name="范围模式">阻断范围模式，默认《枚举_阻断范围.全部》</param>
        /// <param name="范围">范围控件（范围内与范围外模式使用；全部模式忽略）</param>
        /// <exception cref="ArgumentNullException">说明或解除动作为 null</exception>
        internal 输入阻断(string 说明, Action 解除, 枚举_阻断范围 范围模式 = 枚举_阻断范围.全部, Visual? 范围 = null)
        {
            ArgumentNullException.ThrowIfNull(说明);
            ArgumentNullException.ThrowIfNull(解除);

            _说明 = 说明;
            _解除 = 解除;
            _范围模式 = 范围模式;
            _范围 = 范围;
        }

        /// <summary>
        /// 阻断原因说明
        /// </summary>
        public string 说明 => _说明;

        /// <summary>
        /// 阻断范围模式
        /// </summary>
        public 枚举_阻断范围 范围模式 => _范围模式;

        /// <summary>
        /// 范围控件（范围模式为全部时为 null）
        /// </summary>
        public Visual? 范围 => _范围;

        /// <summary>
        /// 是否已解除（重复释放后仍为真）
        /// </summary>
        public bool 若已解除 => _若已解除;

        /// <summary>
        /// 解除阻断（幂等：只有第一次调用生效）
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
        /// 判定某次输入的归属元素是否落在本令牌的阻断范围内
        /// <para>归属元素为 null（例如键盘没有焦点）时视为「不在任何子树内」：范围内不阻断、范围外阻断</para>
        /// </summary>
        /// <param name="归属元素">事件的归属元素（指针取事件源，键盘取当前焦点元素）</param>
        /// <returns>该输入是否应被本令牌阻断</returns>
        internal bool 若阻断归属(Visual? 归属元素)
        {
            switch (_范围模式)
            {
                case 枚举_阻断范围.范围内:
                    return _范围 != null && 控件子树.若在子树内(归属元素, _范围);

                case 枚举_阻断范围.范围外:
                    return !(_范围 != null && 控件子树.若在子树内(归属元素, _范围));

                default:
                    return true;
            }
        }
    }
}
