namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 输入来源：一个绑定到底来自物理键、鼠标键、滚轮还是指针拖拽
    /// </summary>
    public enum 枚举_输入来源
    {
        /// <summary>
        /// 物理键（按物理位置引用的 PhysicalKey）
        /// </summary>
        物理键,

        /// <summary>
        /// 鼠标键（仅中键与右键）
        /// </summary>
        鼠标键,

        /// <summary>
        /// 滚轮（向上或向下滚动）
        /// </summary>
        滚轮,

        /// <summary>
        /// 指针拖拽（按住鼠标键移动）：按下与抬起给出相位，按住期间的每次移动给出相对上一次位置的位移
        /// </summary>
        指针拖拽,
    }
}
