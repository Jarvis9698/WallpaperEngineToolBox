using System;
using Avalonia;
using Avalonia.Controls;

namespace _壁纸引擎工具箱.核心.界面
{
    /// <summary>
    /// 装饰层下拉按钮
    /// <para>窗口装饰层里的通用「点击弹下拉」按钮：外观、悬停提示与手型光标继承《标题栏按钮》；
    /// 弹层经《装饰层下拉弹层》挂到内容树锚点上弹出（装饰层元素拿不到顶层窗口）</para>
    /// <para>用法：设置《下拉内容》（任意控件）即可；按钮图标用 Content（与标题栏按钮一致）</para>
    /// </summary>
    internal class 装饰层下拉按钮 : 标题栏按钮
    {
        /// <summary>
        /// 定义《下拉内容》属性
        /// </summary>
        public static readonly StyledProperty<object?> 下拉内容Property =
            AvaloniaProperty.Register<装饰层下拉按钮, object?>(nameof(下拉内容));

        /// <summary>
        /// 定义《展开方向》属性
        /// </summary>
        public static readonly StyledProperty<枚举_下拉展开方向> 展开方向Property =
            AvaloniaProperty.Register<装饰层下拉按钮, 枚举_下拉展开方向>(nameof(展开方向), 枚举_下拉展开方向.向左);

        /// <summary>
        /// 定义《下拉垂直偏移》属性
        /// </summary>
        public static readonly StyledProperty<double> 下拉垂直偏移Property =
            AvaloniaProperty.Register<装饰层下拉按钮, double>(nameof(下拉垂直偏移), 4d);

        /// <summary>
        /// 定义《启用蒙版》属性
        /// </summary>
        public static readonly StyledProperty<bool> 启用蒙版Property =
            AvaloniaProperty.Register<装饰层下拉按钮, bool>(nameof(启用蒙版), true);

        /// <summary>
        /// 下拉内容：点击后弹出的任意控件
        /// </summary>
        public object? 下拉内容
        {
            get => GetValue(下拉内容Property);
            set => SetValue(下拉内容Property, value);
        }

        /// <summary>
        /// 展开方向：向左=与按钮右缘对齐向左铺开（默认）；向右=与按钮左缘对齐向右铺开
        /// </summary>
        public 枚举_下拉展开方向 展开方向
        {
            get => GetValue(展开方向Property);
            set => SetValue(展开方向Property, value);
        }

        /// <summary>
        /// 下拉相对标题栏底部的垂直偏移，默认 4
        /// </summary>
        public double 下拉垂直偏移
        {
            get => GetValue(下拉垂直偏移Property);
            set => SetValue(下拉垂直偏移Property, value);
        }

        /// <summary>
        /// 启用蒙版：展开期间关闭来源按钮组的命中，使标题栏其它按钮不可交互、点击只收起下拉（默认开启）
        /// </summary>
        public bool 启用蒙版
        {
            get => GetValue(启用蒙版Property);
            set => SetValue(启用蒙版Property, value);
        }

        /// <summary>
        /// 当弹出前事件：每次即将弹出时触发，订阅方可刷新下拉内容
        /// </summary>
        public event EventHandler? 当弹出前;

        protected override void OnClick()
        {
            base.OnClick();
            装饰层下拉弹层.切换显示(this);
        }

        /// <summary>
        /// 收起本按钮弹出的下拉（供下拉内容主动关闭，如选中某项后）
        /// </summary>
        public void 收起下拉()
        {
            装饰层下拉弹层.收起();
        }

        /// <summary>
        /// 触发《当弹出前》事件（由弹层在弹出前调用）
        /// </summary>
        internal void 引发弹出前()
        {
            当弹出前?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// 下拉展开方向
    /// </summary>
    internal enum 枚举_下拉展开方向
    {
        向左,
        向右,
    }
}
