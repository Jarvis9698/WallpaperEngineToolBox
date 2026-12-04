using Avalonia;
using Avalonia.VisualTree;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 控件子树判定：沿 GetVisualParent 上溯，判断归属元素是否落在给定控件子树内
    /// <para>阻断范围与输入条件共用这一套上溯，避免两处各写一份判定</para>
    /// </summary>
    internal static class 控件子树
    {
        /// <summary>
        /// 判断归属元素是否落在区域控件的子树内（区域自身也算在内）
        /// </summary>
        /// <param name="归属元素">事件的归属元素，可为 null（视为不在任何子树内）</param>
        /// <param name="区域">区域控件</param>
        /// <returns>归属元素在该控件子树内时返回 true</returns>
        internal static bool 若在子树内(Visual? 归属元素, Visual 区域)
        {
            for (Visual? 当前 = 归属元素; 当前 != null; 当前 = 当前.GetVisualParent())
            {
                if (ReferenceEquals(当前, 区域))
                    return true;
            }

            return false;
        }
    }
}
