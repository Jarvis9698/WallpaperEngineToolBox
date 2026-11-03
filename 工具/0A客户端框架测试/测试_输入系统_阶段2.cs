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
/// 《输入系统阶段 2》headless 回归：序列（复合快捷键）与指针拖拽动作
/// <para>序列：首段消费并进入等待、中间段重置超时、末段触发并给出段数；超时清空、等待期间其它键重放、首段优先于同键普通动作、
/// Esc 取消并消费、阻断与捕获清空等待、自动重复不推进、段数与超时的入参校验</para>
/// <para>指针拖拽：按下只触发一次且数值 (0, 0)、按住移动给出相对位移、抬起给出相位抬起、阻断补发相位取消、左键不可绑定且解析失败</para>
/// <para>每个用例结束时统一 输入管理器.重置() 与 输入管理器.卸载(窗口)，用例之间互不影响</para>
/// </summary>
public class 测试_输入系统_阶段2
{
    [AvaloniaFact]
    public void 序列_两段命中触发并给出段数()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.序列("测试动作_序列KS", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
            注册并激活("测试上下文_序列", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.True(输入管理器.若序列等待, "首段命中后应进入等待");

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            var 触发 = 记录器.动作触发[0];
            Assert.Equal("测试动作_序列KS", 触发.动作.标识);
            Assert.Equal(枚举_动作相位.按下, 触发.相位);
            Assert.Equal(new Vector(1d, 0d), 触发.数值);
            Assert.Equal(2, 触发.序列段数);
            Assert.Equal("S", 触发.绑定.转文本());
            Assert.False(输入管理器.若序列等待, "末段命中后应清空等待");

            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.False(输入管理器.若序列等待, "后续段不参与普通索引，单按末段不应进入等待");

            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 序列_首段消费该键且不触发动作()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.序列("测试动作_序列消费KS", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
            注册并激活("测试上下文_序列消费", 10, 动作);

            var 探针 = new 事件探针<KeyEventArgs>(窗口, InputElement.KeyDownEvent);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.True(探针.若已收到);
            Assert.True(探针.若已消费, "序列首段应消费该键");

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            探针.重置();
            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.True(探针.若已消费, "序列末段应消费该键");

            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public async Task 序列_超时清空等待且不触发()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.序列("测试动作_序列超时KS", "输入.测试动作", 60,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
            注册并激活("测试上下文_序列超时", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待);

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            await 测试等待.直到异步(() => !输入管理器.若序列等待, "超时后应清空序列等待",
                () => 诊断(记录器, "测试动作_序列超时KS"), 2000);

            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 序列_等待期间其它键清空等待并走常规匹配()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 序列动作 = 输入动作.序列("测试动作_序列重放KS", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
            var 普通动作 = 输入动作.按下("测试动作_序列重放T", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.T));
            注册并激活("测试上下文_序列重放", 10, 序列动作, 普通动作);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待);

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.T, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_序列重放T", 记录器.动作触发[0].动作.标识);
            Assert.Equal(0, 记录器.动作触发[0].序列段数);
            Assert.False(输入管理器.若序列等待, "等待期间按到其它键应清空等待");

            窗口.KeyReleaseQwerty(PhysicalKey.T, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 序列_首段优先于同键普通动作()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 普通动作 = 输入动作.按下("测试动作_序列优先普通K", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.K));
            var 序列动作 = 输入动作.序列("测试动作_序列优先KS", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
            注册并激活("测试上下文_序列优先", 10, 普通动作, 序列动作);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.True(输入管理器.若序列等待, "首段应优先进入等待，同键普通动作不触发");

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_序列优先KS", 记录器.动作触发[0].动作.标识);

            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 序列_Esc取消等待并消费Esc()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.序列("测试动作_序列EscKS", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
            注册并激活("测试上下文_序列Esc", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待);

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            var 探针 = new 事件探针<KeyEventArgs>(窗口, InputElement.KeyDownEvent);

            窗口.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.True(探针.若已消费, "Esc 取消序列等待时应被消费");
            Assert.False(输入管理器.若序列等待);
            Assert.Empty(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 序列_阻断推入清空等待()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.序列("测试动作_序列阻断KS", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
            注册并激活("测试上下文_序列阻断", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待);

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            using (输入管理器.推入阻断("测试阻断_序列"))
            {
                Assert.False(输入管理器.若序列等待, "阻断推入应清空序列等待");

                窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
            }

            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 序列_捕获推入清空等待()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.序列("测试动作_序列捕获KS", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
            注册并激活("测试上下文_序列捕获", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待);

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            using (输入管理器.推入捕获(_ => { }))
            {
                Assert.False(输入管理器.若序列等待, "捕获推入应清空序列等待");
            }

            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 序列_自动重复不推进等待()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.序列("测试动作_序列重复KK", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.K));
            注册并激活("测试上下文_序列重复", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.True(输入管理器.若序列等待, "按住不放产生的重复 KeyDown 不得推进序列");

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal(2, 记录器.动作触发[0].序列段数);

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 序列_三段命中触发并给出段数()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.序列("测试动作_序列KSE", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S),
                输入绑定.物理键绑定(PhysicalKey.E));
            注册并激活("测试上下文_序列三段", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待);
            Assert.Empty(记录器.动作触发);

            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待, "中间段命中后应继续等待");
            Assert.Empty(记录器.动作触发);

            窗口.KeyPressQwerty(PhysicalKey.E, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal(3, 记录器.动作触发[0].序列段数);
            Assert.Equal(枚举_动作相位.按下, 记录器.动作触发[0].相位);
            Assert.Equal(new Vector(1d, 0d), 记录器.动作触发[0].数值);
            Assert.False(输入管理器.若序列等待);

            窗口.KeyReleaseQwerty(PhysicalKey.E, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 序列_带修饰键的两段命中()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.序列("测试动作_序列CtrlKS", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K, 枚举_修饰键组合.Ctrl),
                输入绑定.物理键绑定(PhysicalKey.S, 枚举_修饰键组合.Ctrl));
            注册并激活("测试上下文_序列修饰键", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待);
            Assert.Empty(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal(2, 记录器.动作触发[0].序列段数);
            Assert.Equal(枚举_修饰键组合.Ctrl, 记录器.动作触发[0].修饰键);
            Assert.Equal("Ctrl+S", 记录器.动作触发[0].绑定.转文本());

            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 序列_段数与超时入参非法时抛异常()
    {
        Assert.Throws<ArgumentException>(() => 输入动作.序列("测试动作_序列非法段一段", "输入.测试动作", 200,
            输入绑定.物理键绑定(PhysicalKey.K)));

        Assert.Throws<ArgumentException>(() => 输入动作.序列("测试动作_序列非法段四段", "输入.测试动作", 200,
            输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S),
            输入绑定.物理键绑定(PhysicalKey.E), 输入绑定.物理键绑定(PhysicalKey.T)));

        Assert.Throws<ArgumentOutOfRangeException>(() => 输入动作.序列("测试动作_序列超时为零", "输入.测试动作", 0,
            输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S)));

        Assert.Throws<ArgumentOutOfRangeException>(() => 输入动作.序列("测试动作_序列超时为负", "输入.测试动作", -1,
            输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S)));

        var 合法 = 输入动作.序列("测试动作_序列合法", "输入.测试动作", 200,
            输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
        Assert.Equal(枚举_触发方式.序列, 合法.触发方式);
        Assert.Equal(200, 合法.序列超时毫秒);
        Assert.Equal(2, 合法.默认绑定.Count);
    }

    [AvaloniaFact]
    public void 序列_卸载清空等待()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.序列("测试动作_序列卸载KS", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
            注册并激活("测试上下文_序列卸载", 10, 动作);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待);

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            输入管理器.卸载(窗口);

            Assert.False(输入管理器.若序列等待, "卸载应清空序列等待");
            Assert.Empty(记录器.动作触发);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 序列_上下文切换清空等待()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 序列动作 = 输入动作.序列("测试动作_序列切换KS", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
            var 背景动作 = 输入动作.按下("测试动作_序列切换背景Q", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.Q));

            输入管理器.注册上下文(new 输入上下文("测试上下文_序列切换甲", 10, new[] { 序列动作 }));
            输入管理器.注册上下文(new 输入上下文("测试上下文_序列切换乙", 10, new[] { 背景动作 }));
            输入管理器.激活上下文("测试上下文_序列切换甲");

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待);

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            using (输入管理器.推入上下文("测试上下文_序列切换乙", "测试_序列切换页面"))
            {
                Assert.False(输入管理器.若序列等待, "上下文切换应清空序列等待");

                窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
            }

            Assert.Empty(记录器.动作触发);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 指针拖拽_按下只触发一次且数值为零()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.数值("测试动作_拖拽中键", "输入.测试动作", 输入绑定.指针拖拽(枚举_鼠标键.中键));
            注册并激活("测试上下文_拖拽", 10, 动作);

            var 探针 = new 事件探针<PointerPressedEventArgs>(窗口, InputElement.PointerPressedEvent);
            var 位置 = new Point(100, 100);

            窗口.MouseDown(位置, MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_拖拽中键", 记录器.动作触发[0].动作.标识);
            Assert.Equal(枚举_动作相位.按下, 记录器.动作触发[0].相位);
            Assert.Equal(new Vector(0d, 0d), 记录器.动作触发[0].数值);
            Assert.Equal("鼠标中键拖拽", 记录器.动作触发[0].绑定.转文本());
            Assert.True(探针.若已消费, "拖拽按下应消费按下事件");

            窗口.MouseUp(位置, MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 指针拖拽_按住移动给出相对位移()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.数值("测试动作_拖拽位移", "输入.测试动作", 输入绑定.指针拖拽(枚举_鼠标键.中键));
            注册并激活("测试上下文_拖拽位移", 10, 动作);

            窗口.MouseDown(new Point(100, 100), MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);

            窗口.MouseMove(new Point(115, 130), RawInputModifiers.MiddleMouseButton);
            Dispatcher.UIThread.RunJobs();

            Assert.True(记录器.动作触发.Count > 1, "按住移动应触发一次位移");
            var 首段位移 = 记录器.动作触发[^1];
            Assert.Equal(枚举_动作相位.按下, 首段位移.相位);
            Assert.Equal(15d, 首段位移.数值.X);
            Assert.Equal(30d, 首段位移.数值.Y);

            窗口.MouseMove(new Point(120, 130), RawInputModifiers.MiddleMouseButton);
            Dispatcher.UIThread.RunJobs();

            var 次段位移 = 记录器.动作触发[^1];
            Assert.Equal(枚举_动作相位.按下, 次段位移.相位);
            Assert.Equal(5d, 次段位移.数值.X);
            Assert.Equal(0d, 次段位移.数值.Y);

            窗口.MouseUp(new Point(120, 130), MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 指针拖拽_抬起给出相位抬起并消费()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.数值("测试动作_拖拽抬起", "输入.测试动作", 输入绑定.指针拖拽(枚举_鼠标键.右键));
            注册并激活("测试上下文_拖拽抬起", 10, 动作);

            窗口.MouseDown(new Point(80, 60), MouseButton.Right, RawInputModifiers.RightMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);

            var 探针 = new 事件探针<PointerReleasedEventArgs>(窗口, InputElement.PointerReleasedEvent);

            窗口.MouseUp(new Point(80, 60), MouseButton.Right, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, 记录器.动作触发.Count);
            Assert.Equal(枚举_动作相位.抬起, 记录器.动作触发[1].相位);
            Assert.Equal(new Vector(0d, 0d), 记录器.动作触发[1].数值);
            Assert.True(探针.若已消费, "拖拽抬起应消费抬起事件");

            Assert.False(输入管理器.若按下("测试动作_拖拽抬起"));
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 指针拖拽_阻断补发相位取消()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.数值("测试动作_拖拽阻断", "输入.测试动作", 输入绑定.指针拖拽(枚举_鼠标键.中键));
            注册并激活("测试上下文_拖拽阻断", 10, 动作);

            窗口.MouseDown(new Point(60, 60), MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);
            Assert.True(输入管理器.若按下("测试动作_拖拽阻断"));

            using (输入管理器.推入阻断("测试阻断_拖拽"))
            {
                Assert.Equal(2, 记录器.动作触发.Count);
                Assert.Equal(枚举_动作相位.取消, 记录器.动作触发[1].相位);
                Assert.Equal(new Vector(0d, 0d), 记录器.动作触发[1].数值);
                Assert.False(输入管理器.若按下("测试动作_拖拽阻断"));

                窗口.MouseMove(new Point(90, 90), RawInputModifiers.MiddleMouseButton);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(2, 记录器.动作触发.Count);
            }

            窗口.MouseUp(new Point(90, 90), MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, 记录器.动作触发.Count);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 指针拖拽_左键不可绑定且文本往返一致()
    {
        Assert.Throws<ArgumentException>(() => 输入绑定.指针拖拽((枚举_鼠标键)2));
        Assert.False(输入绑定.若可解析("鼠标左键拖拽"));
        Assert.Throws<FormatException>(() => 输入绑定.解析("鼠标左键拖拽"));

        var 中键拖拽 = 输入绑定.指针拖拽(枚举_鼠标键.中键);
        Assert.Equal(枚举_输入来源.指针拖拽, 中键拖拽.来源);
        Assert.Equal(枚举_鼠标键.中键, 中键拖拽.鼠标键);
        Assert.Equal("鼠标中键拖拽", 中键拖拽.转文本());

        var 右键拖拽 = 输入绑定.指针拖拽(枚举_鼠标键.右键, 枚举_修饰键组合.Shift);
        Assert.Equal("Shift+鼠标右键拖拽", 右键拖拽.转文本());
        Assert.True(输入绑定.若可解析(右键拖拽.转文本(), out 输入绑定 回读));
        Assert.True(回读.Equals(右键拖拽));
    }

    private static string 诊断(触发记录器 记录器, string 动作标识)
    {
        string 触发说明 = 记录器.动作触发.Count == 0
            ? "尚未触发"
            : $"最后一条为<{记录器.动作触发[^1].动作.标识}>（相位={记录器.动作触发[^1].相位}，" +
                $"数值=({记录器.动作触发[^1].数值.X},{记录器.动作触发[^1].数值.Y})）";

        return $"触发条数={记录器.动作触发.Count}，{触发说明}；动作<{动作标识}>若按下={输入管理器.若按下(动作标识)}，" +
            $"若序列等待={输入管理器.若序列等待}";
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
