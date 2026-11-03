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
/// 输入作用域与注册文本输入判定回归：作用域＝「只在这些区域里动作才生效」
/// <para>有作用域时，归属元素（指针取事件命中元素、键盘取焦点元素）不落在任一作用域子树内 → 不触发动作、也不消费事件（与阻断相反）</para>
/// <para>多层取并集，每层按《枚举_作用域范围》只约束指针或只约束键盘；阻断优先于作用域</para>
/// <para>注册文本输入判定让自定义控件声明「文本输入区」，聚焦后走既有让位规则；判定抛异常按非文本输入处理，后续按键照常</para>
/// </summary>
public class 测试_输入作用域
{
    [AvaloniaFact]
    public void 作用域_指针在范围内触发_范围外不触发且不消费()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_作用域滚轮上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_作用域滚轮", 10, 动作);

            var 控件探针 = new 事件探针<PointerWheelEventArgs>(场景.阻断区,
                InputElement.PointerWheelChangedEvent, 若含已处理: false);
            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口,
                InputElement.PointerWheelChangedEvent);

            Assert.Equal(0, 输入管理器.作用域层数);

            IDisposable 令牌 = 输入管理器.推入作用域("测试作用域_阻断区", 场景.阻断区);
            Assert.Equal(1, 输入管理器.作用域层数);

            场景.滚轮(场景.阻断区位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_作用域滚轮上", 记录器.动作触发[0].动作.标识);
            Assert.True(控件探针.若已收到);
            Assert.False(控件探针.若已消费);

            记录器.动作触发.Clear();
            控件探针.重置();
            顶层探针.重置();

            场景.滚轮(场景.放行区位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.False(控件探针.若已收到);
            Assert.True(顶层探针.若已收到);
            Assert.False(顶层探针.若已消费);

            令牌.Dispose();
            令牌.Dispose();

            Assert.Equal(0, 输入管理器.作用域层数);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 作用域_键盘焦点在范围内触发_范围外不触发也不消费()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_作用域W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_作用域键盘", 10, 动作);

            var 顶层探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            using (输入管理器.推入作用域("测试作用域_键盘", 场景.阻断区))
            {
                Assert.True(场景.阻断区按钮!.Focus());
                Dispatcher.UIThread.RunJobs();

                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
                Assert.True(顶层探针.若已消费);
                场景.松键(PhysicalKey.W);

                Assert.True(场景.放行区按钮!.Focus());
                Dispatcher.UIThread.RunJobs();
                顶层探针.重置();

                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
                Assert.False(顶层探针.若已消费);
                场景.松键(PhysicalKey.W);
            }
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 仅指针作用域_指针受限而键盘照常触发()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 滚轮动作 = 输入动作.按下("测试动作_仅指针滚轮上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            var 按键动作 = 输入动作.按下("测试动作_仅指针W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_仅指针", 10, 滚轮动作, 按键动作);

            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口,
                InputElement.PointerWheelChangedEvent);

            using (输入管理器.推入作用域("测试作用域_仅指针", 场景.阻断区, 枚举_作用域范围.仅指针))
            {
                场景.滚轮(场景.放行区位置);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
                Assert.False(顶层探针.若已消费);

                场景.滚轮(场景.阻断区位置);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.Equal("测试动作_仅指针滚轮上", 记录器.动作触发[0].动作.标识);

                Assert.True(场景.放行区按钮!.Focus());
                Dispatcher.UIThread.RunJobs();

                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(2, 记录器.动作触发.Count);
                Assert.Equal("测试动作_仅指针W", 记录器.动作触发[1].动作.标识);
                场景.松键(PhysicalKey.W);
            }
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 仅键盘作用域_键盘受限而指针照常触发()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 滚轮动作 = 输入动作.按下("测试动作_仅键盘滚轮上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            var 按键动作 = 输入动作.按下("测试动作_仅键盘W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_仅键盘", 10, 滚轮动作, 按键动作);

            var 顶层探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            using (输入管理器.推入作用域("测试作用域_仅键盘", 场景.阻断区, 枚举_作用域范围.仅键盘))
            {
                场景.滚轮(场景.放行区位置);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.Equal("测试动作_仅键盘滚轮上", 记录器.动作触发[0].动作.标识);

                Assert.True(场景.放行区按钮!.Focus());
                Dispatcher.UIThread.RunJobs();

                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
                Assert.False(顶层探针.若已消费);
                场景.松键(PhysicalKey.W);

                Assert.True(场景.阻断区按钮!.Focus());
                Dispatcher.UIThread.RunJobs();
                顶层探针.重置();

                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(2, 记录器.动作触发.Count);
                Assert.Equal("测试动作_仅键盘W", 记录器.动作触发[1].动作.标识);
                Assert.True(顶层探针.若已消费);
                场景.松键(PhysicalKey.W);
            }
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 多层作用域取并集_释放一层后按剩余层约束()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_并集滚轮上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_并集", 10, 动作);

            IDisposable 甲 = 输入管理器.推入作用域("测试作用域_甲", 场景.阻断区);
            IDisposable 乙 = 输入管理器.推入作用域("测试作用域_乙", 场景.放行区);

            Assert.Equal(2, 输入管理器.作用域层数);

            场景.滚轮(场景.阻断区位置);
            Dispatcher.UIThread.RunJobs();

            场景.滚轮(场景.放行区位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, 记录器.动作触发.Count);

            甲.Dispose();
            甲.Dispose();
            Assert.Equal(1, 输入管理器.作用域层数);

            记录器.动作触发.Clear();

            场景.滚轮(场景.阻断区位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);

            场景.滚轮(场景.放行区位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);

            乙.Dispose();
            Assert.Equal(0, 输入管理器.作用域层数);
            记录器.动作触发.Clear();

            场景.滚轮(场景.阻断区位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 作用域与阻断叠加_阻断优先吞掉范围内的输入()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_叠加滚轮上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_叠加", 10, 动作);

            var 控件探针 = new 事件探针<PointerWheelEventArgs>(场景.阻断区,
                InputElement.PointerWheelChangedEvent, 若含已处理: false);
            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口,
                InputElement.PointerWheelChangedEvent);

            using (输入管理器.推入作用域("测试作用域_叠加", 场景.阻断区))
            using (输入管理器.推入阻断("测试阻断_叠加", 枚举_阻断范围.范围内, 场景.阻断区))
            {
                场景.滚轮(场景.阻断区位置);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.False(控件探针.若已收到);
                Assert.True(顶层探针.若已收到);
                Assert.True(顶层探针.若已消费);
            }

            顶层探针.重置();

            场景.滚轮(场景.阻断区位置);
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
    public void 注册文本输入判定_自定义控件聚焦后让位_注销后恢复触发()
    {
        using var 记录器 = new 触发记录器();
        自定义场景? 场景 = null;
        try
        {
            场景 = new 自定义场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_自定义输入W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            var 穿透动作 = new 输入动作("测试动作_自定义输入Esc", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.Escape) }, 若在文本输入中生效: true);
            注册并激活("测试上下文_自定义输入", 10, 动作, 穿透动作);

            var 顶层探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            Func<object?, bool> 判定 = 元素 => 元素 is Border;
            输入管理器.注册文本输入判定(判定);
            输入管理器.注册文本输入判定(判定);

            Assert.True(场景.输入区.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.W);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.True(顶层探针.若已收到);
            Assert.False(顶层探针.若已消费);
            场景.松键(PhysicalKey.W);
            顶层探针.重置();

            场景.按键(PhysicalKey.Escape);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_自定义输入Esc", 记录器.动作触发[0].动作.标识);
            Assert.True(顶层探针.若已消费);
            场景.松键(PhysicalKey.Escape);
            记录器.动作触发.Clear();
            顶层探针.重置();

            Assert.True(输入管理器.注销文本输入判定(判定));
            Assert.False(输入管理器.注销文本输入判定(判定));

            场景.按键(PhysicalKey.W);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_自定义输入W", 记录器.动作触发[0].动作.标识);
            Assert.True(顶层探针.若已消费);
            场景.松键(PhysicalKey.W);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 文本输入判定抛异常_按非文本输入处理且后续按键正常()
    {
        using var 记录器 = new 触发记录器();
        自定义场景? 场景 = null;
        try
        {
            场景 = new 自定义场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_判定异常W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_判定异常", 10, 动作);

            输入管理器.注册文本输入判定(元素 => throw new InvalidOperationException("测试判定异常"));

            Assert.True(场景.按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.W);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_判定异常W", 记录器.动作触发[0].动作.标识);
            场景.松键(PhysicalKey.W);

            场景.按键(PhysicalKey.W);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, 记录器.动作触发.Count);
            场景.松键(PhysicalKey.W);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 重置清空作用域栈与已注册的文本输入判定()
    {
        using var 记录器 = new 触发记录器();
        自定义场景? 场景 = null;
        try
        {
            场景 = new 自定义场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_重置W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_重置", 10, 动作);

            IDisposable 令牌 = 输入管理器.推入作用域("测试作用域_重置", 场景.输入区);
            输入管理器.注册文本输入判定(元素 => 元素 is Border);

            Assert.Equal(1, 输入管理器.作用域层数);

            输入管理器.重置();

            Assert.Equal(0, 输入管理器.作用域层数);
            令牌.Dispose();

            注册并激活("测试上下文_重置后", 10, 动作);

            Assert.True(场景.输入区.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.W);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_重置W", 记录器.动作触发[0].动作.标识);
            场景.松键(PhysicalKey.W);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 列表独立类别_只让位方向键与Enter_字符键照常触发且文本输入标志不穿透()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            var 列表 = new ListBox { ItemsSource = new[] { "甲", "乙" } };
            var 按钮 = new Button { Content = "焦点锚点", Width = 80, Height = 40 };
            var 面板 = new StackPanel { Children = { 按钮, 列表 } };

            窗口 = new Window { Width = 320, Height = 240, Content = 面板 };
            窗口.Styles.Add(new Semi.Avalonia.SemiTheme());
            窗口.Show();
            Dispatcher.UIThread.RunJobs();

            输入管理器.安装(窗口);

            var 向上动作 = new 输入动作("测试动作_列表向上", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.ArrowUp) }, 若在文本输入中生效: true);
            var 确认动作 = 输入动作.按下("测试动作_列表确认", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.Enter));
            var 字符动作 = 输入动作.按下("测试动作_列表W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_列表类别", 10, 向上动作, 确认动作, 字符动作);

            var 顶层探针 = new 事件探针<KeyEventArgs>(窗口, InputElement.KeyDownEvent);

            列表.Focusable = true;
            Assert.True(列表.Focus());
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.True(顶层探针.若已收到);
            窗口.KeyReleaseQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);

            窗口.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            窗口.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_列表W", 记录器.动作触发[0].动作.标识);
            Assert.True(顶层探针.若已消费);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            记录器.动作触发.Clear();
            顶层探针.重置();

            Assert.True(按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_列表向上", 记录器.动作触发[0].动作.标识);
            Assert.True(顶层探针.若已消费);
            窗口.KeyReleaseQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
        }
        finally
        {
            收尾(窗口);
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
    /// 两区场景：左右各一块可命中的面板（面板内各有一枚按钮用于焦点判定），窗口 320×240
    /// <para>阻断区在左（x 0–160），放行区在右（x 160–320）；按钮贴在各自面板左下角（y 200–240）</para>
    /// </summary>
    private sealed class 分区场景
    {
        public 分区场景()
        {
            阻断区 = 创建区("阻断区", out Button 阻断按钮);
            放行区 = 创建区("放行区", out Button 放行按钮);
            阻断区按钮 = 阻断按钮;
            放行区按钮 = 放行按钮;

            var 网格 = new Grid { ColumnDefinitions = new ColumnDefinitions("160,160") };
            Grid.SetColumn(放行区, 1);
            网格.Children.Add(阻断区);
            网格.Children.Add(放行区);

            窗口 = new Window { Width = 320, Height = 240, Content = 网格 };
            窗口.Styles.Add(new Semi.Avalonia.SemiTheme());
            窗口.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public Window 窗口 { get; }

        public Border 阻断区 { get; }

        public Border 放行区 { get; }

        public Button 阻断区按钮 { get; }

        public Button 放行区按钮 { get; }

        /// <summary>阻断区面板空白处（避开按钮）</summary>
        public Point 阻断区位置 => new(80, 60);

        /// <summary>放行区面板空白处（避开按钮）</summary>
        public Point 放行区位置 => new(240, 60);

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

        private static Border 创建区(string 文本, out Button 按钮)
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
                Background = Brushes.Transparent,
                Child = 按钮,
            };
        }
    }

    /// <summary>
    /// 自定义控件场景：一块可聚焦的面板（用于声明「文本输入区」）加一枚普通按钮（对照组），窗口 320×240
    /// </summary>
    private sealed class 自定义场景
    {
        public 自定义场景()
        {
            输入区 = new Border
            {
                Background = Brushes.Transparent,
                Focusable = true,
                Height = 60,
            };

            按钮 = new Button { Content = "焦点锚点", Width = 80, Height = 40 };

            var 面板 = new StackPanel { Children = { 输入区, 按钮 } };

            窗口 = new Window { Width = 320, Height = 240, Content = 面板 };
            窗口.Styles.Add(new Semi.Avalonia.SemiTheme());
            窗口.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public Window 窗口 { get; }

        public Border 输入区 { get; }

        public Button 按钮 { get; }

        public void 按键(PhysicalKey 键)
        {
            窗口.KeyPressQwerty(键, RawInputModifiers.None);
        }

        public void 松键(PhysicalKey 键)
        {
            窗口.KeyReleaseQwerty(键, RawInputModifiers.None);
        }
    }

    /// <summary>
    /// 路由事件探针：在宿主上按 Bubble 阶段挂处理器，记录事件是否到达以及到达时是否已被消费
    /// <para>若含已处理 为假时看不到已被吞掉的事件，用来断言「控件收不到事件」</para>
    /// </summary>
    private sealed class 事件探针<T参数> where T参数 : RoutedEventArgs
    {
        public 事件探针(Interactive 宿主, RoutedEvent<T参数> 事件, bool 若含已处理 = true)
        {
            宿主.AddHandler(事件, 当事件, RoutingStrategies.Bubble, 若含已处理);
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

    /// <summary>动作触发的收集器（订阅与退订成对，用例之间不串味）</summary>
    private sealed class 触发记录器 : IDisposable
    {
        public 触发记录器()
        {
            输入管理器.当动作触发后事件.订阅(当动作触发);
        }

        public List<输入动作触发参数> 动作触发 { get; } = new();

        public void Dispose()
        {
            输入管理器.当动作触发后事件.退订(当动作触发);
        }

        private void 当动作触发(输入动作触发参数 参数)
        {
            动作触发.Add(参数);
        }
    }
}
