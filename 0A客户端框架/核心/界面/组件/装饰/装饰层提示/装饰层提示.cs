using Avalonia.Controls;
using Avalonia.Threading;
using System;

namespace _壁纸引擎工具箱.核心.界面
{
    /// <summary>
    /// 装饰层提示
    /// <para>窗口装饰层里的元素拿不到顶层窗口（TopLevel.GetTopLevel 返回 null，上游限制），
    /// 标准 ToolTip 无法弹出；这里借助内容树里的《提示锚点》手动驱动标准 ToolTip 显示。
    /// 当前框架为单主窗口结构，锚点全局唯一</para>
    /// </summary>
    internal static class 装饰层提示
    {
        private const int 显示延时毫秒 = 400;

        private static Control? _锚点;
        private static object? _来源;
        private static DispatcherTimer? _计时器;

        /// <summary>
        /// 设置提示锚点：应指向内容树里一个不可命中、零尺寸的控件（其祖先链可到达窗口）
        /// </summary>
        public static void 设置锚点(Control 锚点)
        {
            _锚点 = 锚点;
        }

        /// <summary>
        /// 请求显示提示：延时后若指针仍停留在来源控件上则弹出
        /// </summary>
        public static void 请求显示(object 来源, string? 文本)
        {
            if (_锚点 == null || string.IsNullOrEmpty(文本))
                return;

            取消计时器();
            _来源 = 来源;
            _计时器 = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(显示延时毫秒) };
            _计时器.Tick += (发送者, 参数) =>
            {
                取消计时器();

                if (!ReferenceEquals(_来源, 来源) || _锚点 == null)
                    return;

                ToolTip.SetTip(_锚点, 文本);
                ToolTip.SetIsOpen(_锚点, true);
            };
            _计时器.Start();
        }

        /// <summary>
        /// 更新正在显示的提示文本（例如主题切换后文案变化）
        /// </summary>
        public static void 更新文本(object 来源, string? 文本)
        {
            if (_锚点 == null || !ReferenceEquals(_来源, 来源))
                return;

            if (ToolTip.GetIsOpen(_锚点))
                ToolTip.SetTip(_锚点, 文本);
        }

        /// <summary>
        /// 请求隐藏提示：取消未弹出的延时，关闭已弹出的提示
        /// </summary>
        public static void 请求隐藏(object 来源)
        {
            if (!ReferenceEquals(_来源, 来源))
                return;

            取消计时器();

            if (_锚点 != null && ToolTip.GetIsOpen(_锚点))
                ToolTip.SetIsOpen(_锚点, false);

            _来源 = null;
        }

        private static void 取消计时器()
        {
            _计时器?.Stop();
            _计时器 = null;
        }
    }
}
