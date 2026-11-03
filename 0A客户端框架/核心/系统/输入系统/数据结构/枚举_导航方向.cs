namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 焦点导航方向：交给《输入管理器.移动焦点》的八种移动意图，对应 Avalonia 的 <see cref="Avalonia.Input.NavigationDirection"/>
    /// <para>下一个 / 上一个按容器的 TabIndex 顺序遍历（同序时按视觉顺序）；左 / 右 / 上 / 下按几何方向就近移动；
    /// 第一个 / 最后一个直达首个 / 末个可聚焦控件</para>
    /// </summary>
    public enum 枚举_导航方向
    {
        /// <summary>
        /// 下一个：按 TabIndex 顺序前移（NavigationDirection.Next）
        /// </summary>
        下一个,

        /// <summary>
        /// 上一个：按 TabIndex 顺序后退（NavigationDirection.Previous）
        /// </summary>
        上一个,

        /// <summary>
        /// 左：向几何左侧移动（NavigationDirection.Left）
        /// </summary>
        左,

        /// <summary>
        /// 右：向几何右侧移动（NavigationDirection.Right）
        /// </summary>
        右,

        /// <summary>
        /// 上：向几何上方移动（NavigationDirection.Up）
        /// </summary>
        上,

        /// <summary>
        /// 下：向几何下方移动（NavigationDirection.Down）
        /// </summary>
        下,

        /// <summary>
        /// 第一个：直达首个可聚焦控件（NavigationDirection.First）
        /// </summary>
        第一个,

        /// <summary>
        /// 最后一个：直达末个可聚焦控件（NavigationDirection.Last）
        /// </summary>
        最后一个,
    }
}
