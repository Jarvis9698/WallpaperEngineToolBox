using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Styling;

namespace _壁纸引擎工具箱.核心.界面
{
    /// <summary>
    /// 装饰层下拉弹层
    /// <para>《装饰层下拉按钮》的弹层实现：Flyout 挂到内容树锚点上弹出、收起
    /// （装饰层元素拿不到顶层窗口，标准弹层无法从装饰层打开）
    /// 锚点位置按被点击按钮在其按钮组里的位置实时计算，展开方向由按钮的《展开方向》决定</para>
    /// <para>当前框架为单主窗口结构，锚点全局唯一</para>
    /// <para>展开期间关闭来源按钮组的命中：点标题栏任意处只收起下拉；内容区由 Avalonia 浅关闭层拦截，
    /// 整体表现为「蒙版」——光标不变手型、其它控件不可交互，点击任意外部仅收起（可用《启用蒙版》关闭拦截）</para>
    /// </summary>
    internal static class 装饰层下拉弹层
    {
        private const double _横向微调 = -1;

        private static Control? _锚点;
        private static Flyout? _弹层;
        private static 装饰层下拉按钮? _当前来源;
        private static bool _已关闭按钮组命中;

        /// <summary>
        /// 设置下拉锚点：应指向内容树里一个零尺寸控件（其祖先链可到达窗口）
        /// </summary>
        public static void 设置锚点(Control 锚点)
        {
            _锚点 = 锚点;
        }

        /// <summary>
        /// 切换下拉显示：当前按钮的弹层已弹出则收起；否则摆正锚点、触发《当弹出前》后弹出
        /// </summary>
        public static void 切换显示(装饰层下拉按钮 来源)
        {
            if (_锚点 == null)
                return;

            if (_弹层 is { IsOpen: true })
            {
                _弹层.Hide();
                恢复按钮组交互(_当前来源);

                if (ReferenceEquals(来源, _当前来源))
                    return;
            }

            _当前来源 = 来源;
            关闭按钮组交互(来源);
            摆正锚点(来源);
            来源.引发弹出前();
            获取弹层(来源).ShowAt(_锚点);
        }

        /// <summary>
        /// 收起当前下拉
        /// </summary>
        public static void 收起()
        {
            _弹层?.Hide();
        }

        private static void 当弹层关闭时(object? 发送者, EventArgs 参数)
        {
            if (_弹层 is { IsOpen: true })
                return;

            恢复按钮组交互(_当前来源);
        }

        /// <summary>
        /// 关闭来源按钮所在按钮组的命中（仅《启用蒙版》时）：
        /// 指针事件落到系统浅关闭层（LightDismissOverlayLayer）上——表现为「蒙版」：
        /// 光标不变手型、点击标题栏任意处只收起下拉且不触发按钮
        /// </summary>
        private static void 关闭按钮组交互(装饰层下拉按钮 来源)
        {
            if (!来源.启用蒙版)
                return;

            if (来源.Parent is Control 按钮组)
            {
                按钮组.IsHitTestVisible = false;
                _已关闭按钮组命中 = true;
            }
        }

        /// <summary>
        /// 恢复按钮组的命中（仅恢复由本弹层关闭过的）
        /// </summary>
        private static void 恢复按钮组交互(装饰层下拉按钮? 来源)
        {
            if (!_已关闭按钮组命中)
                return;

            _已关闭按钮组命中 = false;

            if (来源?.Parent is Control 按钮组)
                按钮组.IsHitTestVisible = true;
        }

        private static Flyout 获取弹层(装饰层下拉按钮 来源)
        {
            if (_弹层 == null)
            {
                _弹层 = new Flyout();
                _弹层.Closed += 当弹层关闭时;
            }

            _弹层.Content = 来源.下拉内容;
            _弹层.Placement = 来源.展开方向 == 枚举_下拉展开方向.向左
                ? PlacementMode.BottomEdgeAlignedRight
                : PlacementMode.BottomEdgeAlignedLeft;
            _弹层.VerticalOffset = 来源.下拉垂直偏移;

            if (Application.Current is { } 应用
                && 应用.Resources.TryGetResource("装饰层下拉弹层主题", null, out object? 主题资源)
                && 主题资源 is ControlTheme 主题)
            {
                _弹层.FlyoutPresenterTheme = 主题;
            }

            return _弹层;
        }

        /// <summary>
        /// 把锚点摆到来源按钮的展开基准位置
        /// <para>向左展开对齐按钮右缘；向右展开对齐按钮左缘</para>
        /// </summary>
        private static void 摆正锚点(装饰层下拉按钮 来源)
        {
            if (_锚点 == null)
                return;

            double 右偏移 = 0;
            double 顶偏移 = 32;

            if (来源.Parent is Panel 按钮组)
            {
                double 基准位置 = 来源.展开方向 == 枚举_下拉展开方向.向左
                    ? 来源.Bounds.Right
                    : 来源.Bounds.X;
                右偏移 = 按钮组.Bounds.Width - 基准位置 + 按钮组.Margin.Right;
                顶偏移 = 按钮组.Bounds.Height;
            }

            _锚点.Margin = new Thickness(0, 顶偏移, 右偏移 + _横向微调, 0);
        }
    }
}
