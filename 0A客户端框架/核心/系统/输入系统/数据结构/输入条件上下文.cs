using Avalonia;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 输入条件上下文：把「本次输入落在哪个元素上」交给条件做区域判定
    /// <para>归属元素：指针类事件取事件命中元素，键盘事件取焦点元素；为空表示本次输入没有归属（例如键盘没有焦点）</para>
    /// <para>指针位置：与顶层（TopLevel）同一坐标系；滚轮与指针事件有效，键盘事件标记为无效</para>
    /// <para>不可变值语义：由《输入管理器》在求值条件时构造并传入，条件只读不改</para>
    /// </summary>
    public readonly struct 输入条件上下文
    {
        private 输入条件上下文(Visual? 归属元素, Point 指针位置, bool 若指针位置有效)
        {
            this.归属元素 = 归属元素;
            this.指针位置 = 指针位置;
            this.若指针位置有效 = 若指针位置有效;
        }

        /// <summary>
        /// 构造键盘类事件的上下文：只有归属元素（焦点元素），指针位置标记为无效
        /// </summary>
        /// <param name="归属元素">焦点元素，可为 null</param>
        public 输入条件上下文(Visual? 归属元素)
            : this(归属元素, default, false)
        {
        }

        /// <summary>
        /// 构造指针类事件的上下文：归属元素为事件命中元素，指针位置有效
        /// </summary>
        /// <param name="归属元素">事件命中元素，可为 null</param>
        /// <param name="指针位置">指针位置（与顶层同一坐标系）</param>
        public 输入条件上下文(Visual? 归属元素, Point 指针位置)
            : this(归属元素, 指针位置, true)
        {
        }

        /// <summary>
        /// 本次输入的归属元素（指针取事件命中元素，键盘取焦点元素），可能为 null
        /// </summary>
        public Visual? 归属元素 { get; }

        /// <summary>
        /// 指针位置（与顶层同一坐标系）：《若指针位置有效》为假时无意义
        /// </summary>
        public Point 指针位置 { get; }

        /// <summary>
        /// 指针位置是否有效：指针类事件为真，键盘事件为假
        /// </summary>
        public bool 若指针位置有效 { get; }
    }
}
