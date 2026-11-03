using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using _壁纸引擎工具箱.核心.输入系统;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 滚轮消费语义回归：默认「观察者」—— 动作照常触发、事件不拦路（页面照常滚动）；
/// 要独占滚轮由动作的《若消费滚轮》显式声明；阻断一律吞掉范围内的输入（滚轮也不例外）；
/// 键盘与鼠标键不受影响（命中即消费），文本输入聚焦时仍让位
/// <para>每个用例结束时统一 输入管理器.重置() 与 输入管理器.卸载(窗口)，用例之间互不影响</para>
/// </summary>
public class 测试_滚轮消费
{
    [AvaloniaFact]
    public void 未阻断_命中滚轮动作触发一次且事件不被消费()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_滚轮观察上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_滚轮观察", 10, 动作);

            var 探针 = new 滚轮探针(窗口);

            窗口.MouseWheel(new Point(120, 120), new Vector(0, 1), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_滚轮观察上", 记录器.动作触发[0].动作.标识);
            Assert.Equal("滚轮上", 记录器.动作触发[0].绑定.转文本());
            Assert.True(探针.若已收到);
            Assert.False(探针.若已消费);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 全局阻断_命中滚轮动作不触发且事件被吞()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_阻断观察上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_阻断观察", 10, 动作);

            var 探针 = new 滚轮探针(窗口);

            using (输入管理器.推入阻断("测试阻断_全局"))
            {
                Assert.True(输入管理器.若阻断);

                窗口.MouseWheel(new Point(120, 120), new Vector(0, 1), RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.True(探针.若已收到);
                Assert.True(探针.若已消费);
            }

            Assert.False(输入管理器.若阻断);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 全局阻断_未命中滚轮动作也吞事件()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 探针 = new 滚轮探针(窗口);

            using (输入管理器.推入阻断("测试阻断_未命中滚轮"))
            {
                窗口.MouseWheel(new Point(120, 120), new Vector(0, 1), RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.True(探针.若已收到);
                Assert.True(探针.若已消费);
            }
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 动作声明消费滚轮_触发且事件被消费()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = new 输入动作("测试动作_滚轮独占上", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.滚轮绑定(枚举_滚轮方向.上) }, 若消费滚轮: true);
            注册并激活("测试上下文_滚轮独占", 10, 动作);

            var 探针 = new 滚轮探针(窗口);

            窗口.MouseWheel(new Point(120, 120), new Vector(0, 1), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_滚轮独占上", 记录器.动作触发[0].动作.标识);
            Assert.True(探针.若已收到);
            Assert.True(探针.若已消费);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 回归_键盘命中仍消费而文本输入聚焦时让位不消费()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            var 文本框 = new TextBox();
            var 按钮 = new Button { Content = "焦点锚点" };
            var 面板 = new StackPanel { Children = { 文本框, 按钮 } };
            窗口 = 创建窗口(面板);
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_滚轮回归W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_滚轮回归", 10, 动作);

            bool? 事件已处理 = null;
            窗口.AddHandler(InputElement.KeyDownEvent, (发送者, 参数) => 事件已处理 = 参数.Handled,
                RoutingStrategies.Bubble, true);

            Assert.True(文本框.Focus());
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.False(事件已处理);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);

            Assert.True(按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_滚轮回归W", 记录器.动作触发[0].动作.标识);
            Assert.True(事件已处理);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 回归_鼠标中键命中仍消费()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_滚轮回归中键", "输入.测试动作",
                输入绑定.鼠标键绑定(枚举_鼠标键.中键));
            注册并激活("测试上下文_滚轮回归中键", 10, 动作);

            bool? 事件已处理 = null;
            窗口.AddHandler(InputElement.PointerPressedEvent, (发送者, 参数) => 事件已处理 = 参数.Handled,
                RoutingStrategies.Bubble, true);

            var 位置 = new Point(120, 120);
            窗口.MouseDown(位置, MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("鼠标中键", 记录器.动作触发[0].绑定.转文本());
            Assert.True(事件已处理);

            窗口.MouseUp(位置, MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    private static Window 创建窗口(Control 内容)
    {
        var 窗口 = new Window { Width = 320, Height = 240, Content = 内容 };
        窗口.Styles.Add(new Semi.Avalonia.SemiTheme());
        窗口.Show();
        Dispatcher.UIThread.RunJobs();
        return 窗口;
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
    /// 滚轮事件探针：在窗口的 Bubble 阶段挂 handledEventsToo 处理器，
    /// 记录事件是否到达探针（未被上层吞掉）以及到达时是否已被消费
    /// </summary>
    private sealed class 滚轮探针
    {
        public 滚轮探针(Window 窗口)
        {
            窗口.AddHandler(InputElement.PointerWheelChangedEvent, 当滚轮变化, RoutingStrategies.Bubble, true);
        }

        /// <summary>探针是否收到过滚轮事件</summary>
        public bool 若已收到 { get; private set; }

        /// <summary>最近一次滚轮事件到达探针时是否已被消费（未收到时为 null）</summary>
        public bool? 若已消费 { get; private set; }

        private void 当滚轮变化(object? 发送者, PointerWheelEventArgs 参数)
        {
            若已收到 = true;
            若已消费 = 参数.Handled;
        }
    }

    /// <summary>动作触发与绑定更新的收集器（订阅与退订成对，用例之间不串味）</summary>
    private sealed class 触发记录器 : IDisposable
    {
        public List<输入动作触发参数> 动作触发 { get; } = new();

        public List<string> 绑定更新 { get; } = new();

        public 触发记录器()
        {
            输入管理器.当动作触发后事件.订阅(当动作触发);
            输入管理器.当绑定更新后事件.订阅(当绑定更新);
        }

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
