using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using _壁纸引擎工具箱.核心.输入系统;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 区域条件回归：动作挂在《当指针在》/《当焦点在》上后，只在归属元素落在该控件子树内（或指针落在该控件布局矩形内）时生效
/// <para>条件不成立时只跳过本候选：既不触发动作，也不把事件标记为已处理（滚轮照常滚页面、按键照常交给控件）</para>
/// <para>键盘事件没有指针位置，区域判定退化为「焦点元素是否在子树内」；每个用例结束时统一重置并卸载窗口</para>
/// </summary>
public class 测试_输入条件区域
{
    [AvaloniaFact]
    public void 当指针在_归属元素在区内触发_区外不触发且不消费()
    {
        using var 记录器 = new 触发记录器();
        区域场景? 场景 = null;
        try
        {
            场景 = new 区域场景();
            输入管理器.安装(场景.窗口);

            var 动作 = new 输入动作("测试动作_区域滚轮上", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.滚轮绑定(枚举_滚轮方向.上) },
                条件: 输入条件.当指针在(场景.区域A, "指针在区域A内"));
            注册并激活("测试上下文_区域滚轮", 10, 动作);

            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口, InputElement.PointerWheelChangedEvent);

            场景.滚轮(场景.区域A位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_区域滚轮上", 记录器.动作触发[0].动作.标识);
            Assert.True(顶层探针.若已收到);
            Assert.False(顶层探针.若已消费);

            顶层探针.重置();
            场景.滚轮(场景.区域B位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_区域滚轮上", 记录器.动作触发[0].动作.标识);
            Assert.True(顶层探针.若已收到);
            Assert.False(顶层探针.若已消费);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 当指针在_指针位置落在布局矩形内但归属元素在区外仍触发()
    {
        using var 记录器 = new 触发记录器();
        区域场景? 场景 = null;
        try
        {
            场景 = new 区域场景(若可命中区域A: false);
            输入管理器.安装(场景.窗口);

            var 动作 = new 输入动作("测试动作_区域矩形命中", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.滚轮绑定(枚举_滚轮方向.上) },
                条件: 输入条件.当指针在(场景.区域A, "指针在区域A内"));
            注册并激活("测试上下文_区域矩形", 10, 动作);

            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口, InputElement.PointerWheelChangedEvent);

            场景.滚轮(场景.区域A位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_区域矩形命中", 记录器.动作触发[0].动作.标识);
            Assert.True(顶层探针.若已收到);
            Assert.False(顶层探针.若已消费);

            顶层探针.重置();
            场景.滚轮(场景.区域B位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.True(顶层探针.若已收到);
            Assert.False(顶层探针.若已消费);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 当焦点在_焦点元素在区内触发_区外不触发()
    {
        using var 记录器 = new 触发记录器();
        区域场景? 场景 = null;
        try
        {
            场景 = new 区域场景();
            输入管理器.安装(场景.窗口);

            var 动作 = new 输入动作("测试动作_区域焦点W", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.W) },
                条件: 输入条件.当焦点在(场景.区域A, "焦点在区域A内"));
            注册并激活("测试上下文_区域焦点", 10, 动作);

            var 顶层探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            Assert.True(场景.区域A按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.W);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_区域焦点W", 记录器.动作触发[0].动作.标识);
            Assert.True(顶层探针.若已消费);

            场景.松键(PhysicalKey.W);

            Assert.True(场景.区域B按钮.Focus());
            Dispatcher.UIThread.RunJobs();
            顶层探针.重置();

            场景.按键(PhysicalKey.W);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.True(顶层探针.若已收到);
            Assert.False(顶层探针.若已消费);

            场景.松键(PhysicalKey.W);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 当指针在_键盘事件指针位置无效_只按焦点判定()
    {
        using var 记录器 = new 触发记录器();
        区域场景? 场景 = null;
        try
        {
            场景 = new 区域场景();
            输入管理器.安装(场景.窗口);

            var 动作 = new 输入动作("测试动作_区域键盘滚轮条件", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.W) },
                条件: 输入条件.当指针在(场景.区域A, "指针在区域A内"));
            注册并激活("测试上下文_区域键盘", 10, 动作);

            Assert.True(场景.区域A按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.W);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);

            场景.松键(PhysicalKey.W);

            Assert.True(场景.区域B按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.W);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);

            场景.松键(PhysicalKey.W);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 组合条件_区域内且开关为真才触发()
    {
        using var 记录器 = new 触发记录器();
        区域场景? 场景 = null;
        try
        {
            bool 开关 = true;

            场景 = new 区域场景();
            输入管理器.安装(场景.窗口);

            var 动作 = new 输入动作("测试动作_区域且开关", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.滚轮绑定(枚举_滚轮方向.上) },
                条件: 输入条件.当指针在(场景.区域A, "指针在区域A内")
                    .且(输入条件.当(() => 开关, "开关")));
            注册并激活("测试上下文_区域且开关", 10, 动作);

            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口, InputElement.PointerWheelChangedEvent);

            场景.滚轮(场景.区域A位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);

            开关 = false;
            顶层探针.重置();

            场景.滚轮(场景.区域A位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.True(顶层探针.若已收到);
            Assert.False(顶层探针.若已消费);

            开关 = true;
            顶层探针.重置();

            场景.滚轮(场景.区域B位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.True(顶层探针.若已收到);
            Assert.False(顶层探针.若已消费);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 旧写法_当布尔谓词_真触发假不触发()
    {
        using var 记录器 = new 触发记录器();
        区域场景? 场景 = null;
        try
        {
            bool 开关 = true;
            var 条件 = 输入条件.当(() => 开关, "旧写法");

            Assert.Equal("旧写法", 条件.描述);
            Assert.True(条件.若成立());

            开关 = false;
            Assert.False(条件.若成立());

            场景 = new 区域场景();
            输入管理器.安装(场景.窗口);

            var 动作 = new 输入动作("测试动作_旧写法滚轮", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.滚轮绑定(枚举_滚轮方向.上) },
                条件: 条件);
            注册并激活("测试上下文_旧写法", 10, 动作);

            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口, InputElement.PointerWheelChangedEvent);

            场景.滚轮(场景.区域B位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.True(顶层探针.若已收到);
            Assert.False(顶层探针.若已消费);

            开关 = true;
            顶层探针.重置();

            场景.滚轮(场景.区域B位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("旧写法", 记录器.动作触发[0].动作.条件!.描述);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    private static void 注册并激活(string 上下文标识, int 优先级, params 输入动作[] 动作集)
    {
        输入管理器.注册上下文(new 输入上下文(上下文标识, 优先级, 动作集));
        输入管理器.激活上下文(上下文标识);
    }

    private static void 收尾(Window? 窗口)
    {
        输入管理器.重置();

        if (窗口 == null)
            return;

        输入管理器.卸载(窗口);
        窗口.Close();
    }

    /// <summary>
    /// 两区场景：区域 A 在左（x 0–160）、区域 B 在右（x 160–320），窗口 320×240，两块里各有一枚按钮用于焦点判定
    /// <para>《若可命中区域A》为假时区域 A 不参与命中测试，用来造出「指针落在矩形内、归属元素却在区外」</para>
    /// </summary>
    private sealed class 区域场景
    {
        public 区域场景(bool 若可命中区域A = true)
        {
            区域A = 创建区(若可命中区域A, "区域A", out Button 甲按钮);
            区域B = 创建区(true, "区域B", out Button 乙按钮);
            区域A按钮 = 甲按钮;
            区域B按钮 = 乙按钮;

            var 网格 = new Grid { ColumnDefinitions = new ColumnDefinitions("160,160") };
            Grid.SetColumn(区域B, 1);
            网格.Children.Add(区域A);
            网格.Children.Add(区域B);

            窗口 = new Window { Width = 320, Height = 240, Content = 网格 };
            窗口.Styles.Add(new Semi.Avalonia.SemiTheme());
            窗口.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public Window 窗口 { get; }

        public Border 区域A { get; }

        public Border 区域B { get; }

        public Button 区域A按钮 { get; }

        public Button 区域B按钮 { get; }

        /// <summary>区域 A 面板空白处（避开按钮）</summary>
        public Point 区域A位置 => new(80, 60);

        /// <summary>区域 B 面板空白处（避开按钮）</summary>
        public Point 区域B位置 => new(240, 60);

        public void 滚轮(Point 位置)
        {
            窗口.MouseWheel(位置, new Vector(0, 1), RawInputModifiers.None);
        }

        public void 按键(PhysicalKey 键)
        {
            窗口.KeyPressQwerty(键, RawInputModifiers.None);
        }

        public void 松键(PhysicalKey 键)
        {
            窗口.KeyReleaseQwerty(键, RawInputModifiers.None);
        }

        private static Border 创建区(bool 若可命中, string 文本, out Button 按钮)
        {
            按钮 = new Button
            {
                Content = 文本,
                Width = 80,
                Height = 40,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
            };

            return new Border
            {
                Background = 若可命中 ? Brushes.Transparent : null,
                IsHitTestVisible = 若可命中,
                Child = 按钮,
            };
        }
    }

    /// <summary>
    /// 路由事件探针：在宿主上按 Bubble 阶段挂处理器，记录事件是否到达以及到达时是否已被消费
    /// </summary>
    private sealed class 事件探针<T参数> where T参数 : RoutedEventArgs
    {
        public 事件探针(Interactive 宿主, RoutedEvent<T参数> 事件)
        {
            宿主.AddHandler(事件, 当事件, RoutingStrategies.Bubble, true);
        }

        /// <summary>探针是否收到过事件</summary>
        public bool 若已收到 { get; private set; }

        /// <summary>最近一次到达探针时是否已被消费（未收到时为 null）</summary>
        public bool? 若已消费 { get; private set; }

        public void 重置()
        {
            若已收到 = false;
            若已消费 = null;
        }

        private void 当事件(object? 发送者, T参数 参数)
        {
            若已收到 = true;
            若已消费 = 参数.Handled;
        }
    }

    /// <summary>动作触发与绑定更新的收集器（订阅与退订成对，用例之间不串味）</summary>
    private sealed class 触发记录器 : IDisposable
    {
        public 触发记录器()
        {
            输入管理器.当动作触发后事件.订阅(当动作触发);
            输入管理器.当绑定更新后事件.订阅(当绑定更新);
        }

        public List<输入动作触发参数> 动作触发 { get; } = new();

        public List<string> 绑定更新 { get; } = new();

        public void Dispose()
        {
            输入管理器.当动作触发后事件.退订(当动作触发);
            输入管理器.当绑定更新后事件.退订(当绑定更新);
        }

        private void 当动作触发(输入动作触发参数 参数)
        {
            动作触发.Add(参数);
        }

        private void 当绑定更新(string 动作标识)
        {
            绑定更新.Add(动作标识);
        }
    }
}
