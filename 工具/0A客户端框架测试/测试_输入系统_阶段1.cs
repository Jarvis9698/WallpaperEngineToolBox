using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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
/// 《输入系统阶段 1》headless 回归：相位（按下 / 抬起 / 取消 与取消路径）、数值（滚轮刻度 / 按住秒数 / 键类）、
/// 条件（为假跳过候选且不消费、异常按假处理、不抢让位）、同优先级先注册者优先
/// <para>每个用例结束时统一 输入管理器.重置() 与 输入管理器.卸载(窗口)，用例之间互不影响</para>
/// </summary>
public class 测试_输入系统_阶段1
{
    [AvaloniaFact]
    public void 按住_按下与释放的相位与数值()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按住("测试动作_按住W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_按住", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal(枚举_动作相位.按下, 记录器.动作触发[0].相位);
            Assert.Equal(new Vector(0d, 0d), 记录器.动作触发[0].数值);
            Assert.True(输入管理器.若按下("测试动作_按住W"));

            测试等待.保持(() => 记录器.动作触发.Count == 1, "按住期间不重复触发",
                () => 诊断(记录器, "测试动作_按住W"), 40);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, 记录器.动作触发.Count);
            var 抬起 = 记录器.动作触发[1];
            Assert.Equal("测试动作_按住W", 抬起.动作.标识);
            Assert.Equal(枚举_动作相位.抬起, 抬起.相位);
            Assert.True(抬起.数值.X > 0d, $"抬起时应带上已按住秒数，实际为 {抬起.数值.X}");
            Assert.Equal(0d, 抬起.数值.Y);
            Assert.Equal(抬起.数值.X, 抬起.标量);
            Assert.False(输入管理器.若按下("测试动作_按住W"));
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 按住_阻断补发取消且之后没有抬起()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按住("测试动作_按住阻断W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_按住阻断", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);

            using (输入管理器.推入阻断("测试阻断_按住"))
            {
                Assert.Equal(2, 记录器.动作触发.Count);
                Assert.Equal(枚举_动作相位.取消, 记录器.动作触发[1].相位);
                Assert.True(记录器.动作触发[1].数值.X > 0d, "取消时应带上已按住秒数");
                Assert.False(输入管理器.若按下("测试动作_按住阻断W"));

                窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(2, 记录器.动作触发.Count);
            }

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(3, 记录器.动作触发.Count);
            Assert.Equal(枚举_动作相位.按下, 记录器.动作触发[2].相位);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(4, 记录器.动作触发.Count);
            Assert.Equal(枚举_动作相位.抬起, 记录器.动作触发[3].相位);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 按住_卸载补发取消()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按住("测试动作_按住卸载W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_按住卸载", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);

            输入管理器.卸载(窗口);

            Assert.Equal(2, 记录器.动作触发.Count);
            Assert.Equal(枚举_动作相位.取消, 记录器.动作触发[1].相位);
            Assert.True(记录器.动作触发[1].数值.X > 0d, "取消时应带上已按住秒数");
            Assert.False(输入管理器.若按下("测试动作_按住卸载W"));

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
    public void 按住_上下文切换补发取消()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 按住动作 = 输入动作.按住("测试动作_按住切换W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 背景动作 = 输入动作.按下("测试动作_切换背景Q", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.Q));

            输入管理器.注册上下文(new 输入上下文("测试上下文_切换甲", 10, new[] { 按住动作 }));
            输入管理器.注册上下文(new 输入上下文("测试上下文_切换乙", 10, new[] { 背景动作 }));
            输入管理器.激活上下文("测试上下文_切换甲");

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);

            using (输入管理器.推入上下文("测试上下文_切换乙", "测试_切换页面"))
            {
                Assert.Equal(2, 记录器.动作触发.Count);
                Assert.Equal(枚举_动作相位.取消, 记录器.动作触发[1].相位);
                Assert.False(输入管理器.若按下("测试动作_按住切换W"));

                窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(2, 记录器.动作触发.Count);
            }
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 旧动作_相位恒为按下且数值恒为一零()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 按下动作 = 输入动作.按下("测试动作_旧按下W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 抬起动作 = 输入动作.抬起("测试动作_旧抬起E", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.E));
            var 滚轮动作 = 输入动作.按下("测试动作_旧滚轮上", "输入.测试动作", 输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_旧动作", 10, 按下动作, 抬起动作, 滚轮动作);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal(枚举_动作相位.按下, 记录器.动作触发[0].相位);
            Assert.Equal(new Vector(1d, 0d), 记录器.动作触发[0].数值);
            Assert.Equal(1d, 记录器.动作触发[0].标量);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);

            窗口.KeyPressQwerty(PhysicalKey.E, RawInputModifiers.None);
            窗口.KeyReleaseQwerty(PhysicalKey.E, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, 记录器.动作触发.Count);
            Assert.Equal("测试动作_旧抬起E", 记录器.动作触发[1].动作.标识);
            Assert.Equal(枚举_动作相位.按下, 记录器.动作触发[1].相位);
            Assert.Equal(1d, 记录器.动作触发[1].数值.X);
            Assert.Equal(0d, 记录器.动作触发[1].数值.Y);

            窗口.MouseWheel(new Point(120, 120), new Vector(0, 1), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(3, 记录器.动作触发.Count);
            Assert.Equal("测试动作_旧滚轮上", 记录器.动作触发[2].动作.标识);
            Assert.Equal(枚举_动作相位.按下, 记录器.动作触发[2].相位);
            Assert.Equal(1d, 记录器.动作触发[2].数值.X);
            Assert.Equal(0d, 记录器.动作触发[2].数值.Y);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public async Task 长按_相位与数值同为旧形态()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.长按("测试动作_旧长按W", "输入.测试动作", 60, false,
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_旧长按", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            await 测试等待.直到异步(() => 记录器.动作触发.Count >= 1, "长按计时器到点触发",
                () => 诊断(记录器, "测试动作_旧长按W"), 4000);

            Assert.Single(记录器.动作触发);
            Assert.Equal(枚举_动作相位.按下, 记录器.动作触发[0].相位);
            Assert.Equal(1d, 记录器.动作触发[0].数值.X);
            Assert.Equal(0d, 记录器.动作触发[0].数值.Y);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 数值_滚轮小数刻度如实传递()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.数值("测试动作_刻度上", "输入.测试动作", 输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_刻度", 10, 动作);

            窗口.MouseWheel(new Point(120, 120), new Vector(0, 0.5), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal(枚举_动作相位.按下, 记录器.动作触发[0].相位);
            Assert.Equal(new Vector(0d, 0.5d), 记录器.动作触发[0].数值);
            Assert.Equal(0.5d, 记录器.动作触发[0].标量);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 数值_滚轮反向刻度带符号传递()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.数值("测试动作_刻度下", "输入.测试动作", 输入绑定.滚轮绑定(枚举_滚轮方向.下));
            注册并激活("测试上下文_刻度下", 10, 动作);

            窗口.MouseWheel(new Point(120, 120), new Vector(0, -1), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_刻度下", 记录器.动作触发[0].动作.标识);
            Assert.Equal("滚轮下", 记录器.动作触发[0].绑定.转文本());
            Assert.Equal(0d, 记录器.动作触发[0].数值.X);
            Assert.Equal(-1d, 记录器.动作触发[0].数值.Y);
            Assert.Equal(-1d, 记录器.动作触发[0].标量);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 数值_键盘触发数值为一零()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.数值("测试动作_键盘数值W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_键盘数值", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal(枚举_动作相位.按下, 记录器.动作触发[0].相位);
            Assert.Equal(1d, 记录器.动作触发[0].数值.X);
            Assert.Equal(0d, 记录器.动作触发[0].数值.Y);
            Assert.False(输入管理器.若按下("测试动作_键盘数值W"));

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 条件为假跳过候选且不消费事件()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            bool 允许 = false;
            var 动作 = new 输入动作("测试动作_条件W", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.W) }, 条件: 输入条件.当(() => 允许, "允许开关"));
            注册并激活("测试上下文_条件", 10, 动作);

            bool? 事件已处理 = null;
            窗口.AddHandler(InputElement.KeyDownEvent, (发送者, 参数) => 事件已处理 = 参数.Handled,
                RoutingStrategies.Bubble, true);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.False(事件已处理);
            Assert.False(输入管理器.若按下("测试动作_条件W"));

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            允许 = true;
            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_条件W", 记录器.动作触发[0].动作.标识);
            Assert.True(事件已处理);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 条件为假时由下一个候选接手()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            bool 允许 = false;
            var 高优先动作 = new 输入动作("测试动作_接手高优先W", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.W) }, 条件: 输入条件.当(() => 允许, "高优先开关"));
            var 低优先动作 = 输入动作.按下("测试动作_接手低优先W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));

            输入管理器.注册上下文(new 输入上下文("测试上下文_接手低", 10, new[] { 低优先动作 }));
            输入管理器.注册上下文(new 输入上下文("测试上下文_接手高", 20, new[] { 高优先动作 }));
            using var 低令牌 = 输入管理器.推入上下文("测试上下文_接手低", "测试_低优先页面");
            using var 高令牌 = 输入管理器.推入上下文("测试上下文_接手高", "测试_高优先页面");

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_接手低优先W", 记录器.动作触发[0].动作.标识);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            允许 = true;
            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, 记录器.动作触发.Count);
            Assert.Equal("测试动作_接手高优先W", 记录器.动作触发[1].动作.标识);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 条件谓词抛异常按假处理且后续按键正常()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            int 求值次数 = 0;
            var 异常动作 = new 输入动作("测试动作_条件异常W", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.W) },
                条件: 输入条件.当(() =>
                {
                    求值次数++;
                    throw new InvalidOperationException("测试条件谓词异常");
                }, "会抛异常的条件"));
            var 正常动作 = 输入动作.按下("测试动作_条件异常后E", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.E));
            注册并激活("测试上下文_条件异常", 10, 异常动作, 正常动作);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.Equal(1, 求值次数);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.E, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_条件异常后E", 记录器.动作触发[0].动作.标识);

            窗口.KeyReleaseQwerty(PhysicalKey.E, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 同优先级先注册的上下文优先()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 先注册动作 = 输入动作.按下("测试动作_先注册W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 后注册动作 = 输入动作.按下("测试动作_后注册W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));

            输入管理器.注册上下文(new 输入上下文("测试上下文_先注册", 10, new[] { 先注册动作 }));
            输入管理器.注册上下文(new 输入上下文("测试上下文_后注册", 10, new[] { 后注册动作 }));

            using var 先令牌 = 输入管理器.推入上下文("测试上下文_先注册", "测试_先注册页面");
            using var 后令牌 = 输入管理器.推入上下文("测试上下文_后注册", "测试_后注册页面");

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_先注册W", 记录器.动作触发[0].动作.标识);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 同上下文同键同优先级先声明者优先且注册不崩()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 先声明动作 = 输入动作.按下("测试动作_同键甲", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 后声明动作 = 输入动作.按下("测试动作_同键乙", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 上下文 = new 输入上下文("测试上下文_同键", 10, new[] { 先声明动作, 后声明动作 });

            Assert.Null(Record.Exception(() => 输入管理器.注册上下文(上下文)));
            输入管理器.激活上下文("测试上下文_同键");

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_同键甲", 记录器.动作触发[0].动作.标识);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 条件为真也先让位给文本输入()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            var 文本框 = new TextBox();
            窗口 = 创建窗口(文本框);
            输入管理器.安装(窗口);

            var 动作 = new 输入动作("测试动作_条件让位W", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.W) }, 条件: 输入条件.当(() => true, "恒成立的条件"));
            注册并激活("测试上下文_条件让位", 10, 动作);

            Assert.True(文本框.Focus());
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.False(输入管理器.若按下("测试动作_条件让位W"));

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 条件组合_且或非按真值表求值()
    {
        bool 左 = true;
        bool 右 = false;

        var 左条件 = 输入条件.当(() => 左, "左");
        var 右条件 = 输入条件.当(() => 右, "右");

        Assert.False(左条件.且(右条件).若成立());
        Assert.True(左条件.或(右条件).若成立());
        Assert.False(左条件.非().若成立());
        Assert.Contains("左", 左条件.描述);
        Assert.Contains("且", 左条件.且(右条件).描述);
        Assert.Contains("或", 左条件.或(右条件).描述);
        Assert.Contains("非", 左条件.非().描述);

        右 = true;
        Assert.True(左条件.且(右条件).若成立());
        Assert.False(左条件.或(右条件).非().若成立());
    }

    private static string 诊断(触发记录器 记录器, string 动作标识)
    {
        string 触发说明 = 记录器.动作触发.Count == 0
            ? "尚未触发"
            : $"最后一条为<{记录器.动作触发[^1].动作.标识}>（相位={记录器.动作触发[^1].相位}，" +
                $"数值=({记录器.动作触发[^1].数值.X},{记录器.动作触发[^1].数值.Y})）";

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

    /// <summary>动作触发的收集器（订阅与退订成对，用例之间不串味）</summary>
    private sealed class 触发记录器 : IDisposable
    {
        public List<输入动作触发参数> 动作触发 { get; } = new();

        public 触发记录器()
        {
            输入管理器.当动作触发后事件.订阅(当动作触发);
        }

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
