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
/// 《输入管理器》headless 回归：按下触发、自动重复、文本 / 列表让位、阻断、上下文优先级、
/// 改绑与冲突拒绝、鼠标中键与滚轮、长按计时与阻断停表
/// <para>每个用例结束时统一 输入管理器.重置() 与 输入管理器.卸载(窗口)，用例之间互不影响</para>
/// </summary>
public class 测试_输入管理器
{
    [AvaloniaFact]
    public void 按下触发_参数带命中绑定()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_按下W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_按下", 10, 动作);

            bool? 事件已处理 = null;
            窗口.AddHandler(InputElement.KeyDownEvent, (发送者, 参数) => 事件已处理 = 参数.Handled, RoutingStrategies.Bubble, true);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            var 触发 = 记录器.动作触发[0];
            Assert.Equal("测试动作_按下W", 触发.动作.标识);
            Assert.Equal("W", 触发.绑定.转文本());
            Assert.False(触发.若重复);
            Assert.Equal(枚举_修饰键组合.无, 触发.修饰键);
            Assert.True(输入管理器.若按下("测试动作_按下W"));
            Assert.True(事件已处理);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Assert.False(输入管理器.若按下("测试动作_按下W"));
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 重复按下_不重复触发()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_重复W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_重复", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.True(输入管理器.若按下("测试动作_重复W"));

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.False(输入管理器.若按下("测试动作_重复W"));
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 文本让位_字符键不触发而标记动作仍触发()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            var 文本框 = new TextBox();
            窗口 = 创建窗口(文本框);
            输入管理器.安装(窗口);

            var 字符动作 = 输入动作.按下("测试动作_文本W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 转义动作 = new 输入动作("测试动作_文本Esc", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.Escape) }, 若在文本输入中生效: true);
            注册并激活("测试上下文_文本", 10, 字符动作, 转义动作);

            Assert.True(文本框.Focus());
            Dispatcher.UIThread.RunJobs();

            bool? 事件已处理 = null;
            窗口.AddHandler(InputElement.KeyDownEvent, (发送者, 参数) => 事件已处理 = 参数.Handled, RoutingStrategies.Bubble, true);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.False(事件已处理);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            窗口.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_文本Esc", 记录器.动作触发[0].动作.标识);
            Assert.True(事件已处理);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 列表让位_方向键不触发而普通焦点触发()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            var 列表 = new ListBox { ItemsSource = new[] { "甲", "乙" } };
            var 按钮 = new Button { Content = "焦点锚点" };
            var 面板 = new StackPanel { Children = { 按钮, 列表 } };
            窗口 = 创建窗口(面板);
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_列表向上", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.ArrowUp));
            注册并激活("测试上下文_列表", 10, 动作);

            列表.Focusable = true;
            Assert.True(列表.Focus());
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Assert.True(按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_列表向上", 记录器.动作触发[0].动作.标识);

            窗口.KeyReleaseQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 阻断_推入后不触发_释放后恢复()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_阻断W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_阻断", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Assert.Single(记录器.动作触发);

            var 令牌 = 输入管理器.推入阻断("测试阻断");
            Assert.True(输入管理器.若阻断);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);

            令牌.Dispose();
            令牌.Dispose();
            Assert.False(输入管理器.若阻断);
            Assert.True(令牌.若已解除);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, 记录器.动作触发.Count);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 上下文优先级_同键只有高优先级触发()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 低优先动作 = 输入动作.按下("测试动作_低优先W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 高优先动作 = 输入动作.按下("测试动作_高优先W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));

            输入管理器.注册上下文(new 输入上下文("测试上下文_低", 10, new[] { 低优先动作 }));
            输入管理器.注册上下文(new 输入上下文("测试上下文_高", 20, new[] { 高优先动作 }));
            输入管理器.激活上下文("测试上下文_低");
            输入管理器.激活上下文("测试上下文_高");

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_高优先W", 记录器.动作触发[0].动作.标识);
            Assert.False(输入管理器.若按下("测试动作_低优先W"));

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 改绑_新键触发且旧键失效()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_改绑", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_改绑", 10, 动作);

            var 结果 = 输入管理器.改绑("测试动作_改绑", 输入绑定.物理键绑定(PhysicalKey.X));

            Assert.True(结果.若成功);
            Assert.Null(结果.冲突动作标识);
            Assert.Single(记录器.绑定更新);
            Assert.Equal("测试动作_改绑", 记录器.绑定更新[0]);

            var 绑定集 = 输入管理器.取绑定("测试动作_改绑");
            Assert.Single(绑定集);
            Assert.Equal("X", 绑定集[0].转文本());

            窗口.KeyPressQwerty(PhysicalKey.X, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);
            Assert.Equal("X", 记录器.动作触发[0].绑定.转文本());
            窗口.KeyReleaseQwerty(PhysicalKey.X, RawInputModifiers.None);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);

            输入管理器.恢复默认("测试动作_改绑");
            Assert.Equal("W", 输入管理器.取绑定("测试动作_改绑")[0].转文本());
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 冲突_同上下文已占用键被拒绝且绑定不变()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 甲动作 = 输入动作.按下("测试动作_冲突甲", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 乙动作 = 输入动作.按下("测试动作_冲突乙", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.E));
            注册并激活("测试上下文_冲突", 10, 甲动作, 乙动作);

            var 结果 = 输入管理器.改绑("测试动作_冲突乙", 输入绑定.物理键绑定(PhysicalKey.W));

            Assert.False(结果.若成功);
            Assert.Equal("测试动作_冲突甲", 结果.冲突动作标识);
            Assert.NotEmpty(结果.说明);

            var 绑定集 = 输入管理器.取绑定("测试动作_冲突乙");
            Assert.Single(绑定集);
            Assert.Equal("E", 绑定集[0].转文本());
            Assert.Empty(记录器.绑定更新);

            窗口.KeyPressQwerty(PhysicalKey.E, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_冲突乙", 记录器.动作触发[0].动作.标识);
            窗口.KeyReleaseQwerty(PhysicalKey.E, RawInputModifiers.None);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 改绑到未注册动作_返回未注册()
    {
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 结果 = 输入管理器.改绑("测试动作_从未注册", 输入绑定.物理键绑定(PhysicalKey.X));

            Assert.False(结果.若成功);
            Assert.Null(结果.冲突动作标识);
            Assert.Empty(输入管理器.取绑定("测试动作_从未注册"));
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 鼠标中键_触发并进入按下状态()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_中键", "输入.测试动作",
                输入绑定.鼠标键绑定(枚举_鼠标键.中键));
            注册并激活("测试上下文_中键", 10, 动作);

            var 位置 = new Point(120, 120);
            窗口.MouseDown(位置, MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("鼠标中键", 记录器.动作触发[0].绑定.转文本());
            Assert.True(输入管理器.若按下("测试动作_中键"));

            窗口.MouseUp(位置, MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.False(输入管理器.若按下("测试动作_中键"));
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 滚轮上_触发一次()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_滚轮上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_滚轮", 10, 动作);

            窗口.MouseWheel(new Point(120, 120), new Vector(0, 1), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("滚轮上", 记录器.动作触发[0].绑定.转文本());
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public async Task 长按_按间隔触发一次且不续发()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.长按("测试动作_长按W", "输入.测试动作", 60, false,
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_长按", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.True(输入管理器.若按下("测试动作_长按W"));

            await 测试等待.直到异步(() => 记录器.动作触发.Count >= 1, "长按计时器到点触发首个动作",
                () => 长按诊断(记录器, "测试动作_长按W"), 4000);
            Assert.Single(记录器.动作触发);
            Assert.False(记录器.动作触发[0].若重复);

            await 测试等待.保持异步(() => 记录器.动作触发.Count == 1, "长按不续发：观察期内触发条数停在一",
                () => 长按诊断(记录器, "测试动作_长按W"), 250);
            Assert.Single(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Assert.False(输入管理器.若按下("测试动作_长按W"));
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public async Task 长按_按住期间阻断会清空状态并停表()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.长按("测试动作_长按阻断", "输入.测试动作", 60, true,
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_长按阻断", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若按下("测试动作_长按阻断"));

            using (输入管理器.推入阻断("测试阻断"))
            {
                Assert.False(输入管理器.若按下("测试动作_长按阻断"));
                await 测试等待.保持异步(() => 记录器.动作触发.Count == 0, "阻断期间长按计时器停表：观察期内一次也不触发",
                    () => 长按诊断(记录器, "测试动作_长按阻断"), 250);
                Assert.Empty(记录器.动作触发);
            }

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
        }
        finally
        {
            收尾(窗口);
        }
    }

    private static string 长按诊断(触发记录器 记录器, string 动作标识)
    {
        string 触发说明 = 记录器.动作触发.Count == 0
            ? "尚未触发"
            : $"最后一条为<{记录器.动作触发[^1].动作.标识}>（若重复={记录器.动作触发[^1].若重复}）";

        return $"触发条数={记录器.动作触发.Count}，{触发说明}；动作<{动作标识}>若按下={输入管理器.若按下(动作标识)}";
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