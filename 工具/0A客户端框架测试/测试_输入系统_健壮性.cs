using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using _壁纸引擎工具箱.核心.输入系统;
using _壁纸引擎工具箱.核心.本地设置系统;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 《输入系统健壮性》headless 回归：绑定字典直读、事件派发守护、卸载清理、让位逐候选、按住状态快照遍历、
/// 重置复位初始化标志与序列重放
/// <para>绑定字典不再缓存对象引用：《本地设置管理器.重置设置_异步()》会替换《当前本地设置》，缓存会让改绑写进旧字典</para>
/// <para>事件逐订阅者派发：一个订阅者抛异常只记日志，其余订阅者与调用方不受影响；改绑与上下文推入因此不会被订阅者打断</para>
/// <para>卸载同时清空作用域栈与阻断栈；让位只跳过该候选，同键的穿透动作不会被饿死</para>
/// <para>《重置》复位《若初始化完成》，重置后须重新《初始化_异步()》才重取绑定字典并重建索引</para>
/// <para>每个用例结束时统一 输入管理器.重置() 与 输入管理器.卸载(窗口)，用例之间互不影响</para>
/// </summary>
public class 测试_输入系统_健壮性
{
    [AvaloniaFact]
    public void 卸载_清空阻断栈_重新安装后动作仍可触发()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        输入阻断? 阻断令牌 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_健壮卸载W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_健壮卸载", 10, 动作);

            阻断令牌 = 输入管理器.推入阻断("测试阻断_健壮卸载");
            Assert.True(输入管理器.若阻断);

            输入管理器.卸载(窗口);
            Assert.False(输入管理器.若阻断, "卸载应清空阻断栈");

            输入管理器.安装(窗口);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_健壮卸载W", 记录器.动作触发[0].动作.标识);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            阻断令牌?.Dispose();
            收尾(窗口);
        }
    }

    [Fact]
    public void 绑定更新事件订阅者抛异常_改绑仍成功且保存委托被调用()
    {
        输入管理器.重置();

        int 保存次数 = 0;
        Action<string> 抛异常订阅 = _ => throw new InvalidOperationException("测试订阅者异常");
        Action 保存委托 = () => 保存次数++;

        try
        {
            var 动作 = 输入动作.按下("测试动作_健壮改绑", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_健壮改绑", 10, 动作);

            输入管理器.当绑定更新后事件.订阅(抛异常订阅);
            输入管理器.设置保存委托(保存委托);

            输入改绑结果 结果 = 输入管理器.改绑("测试动作_健壮改绑", 输入绑定.物理键绑定(PhysicalKey.Q));

            Assert.True(结果.若成功, 结果.说明);
            Assert.Equal(1, 保存次数);

            IReadOnlyList<输入绑定> 绑定集 = 输入管理器.取绑定("测试动作_健壮改绑");
            Assert.Single(绑定集);
            Assert.Equal("Q", 绑定集[0].转文本());
        }
        finally
        {
            输入管理器.设置保存委托(null);
            输入管理器.当绑定更新后事件.退订(抛异常订阅);
            本地设置管理器.当前本地设置.输入绑定.Remove("测试动作_健壮改绑");
            输入管理器.重置();
        }
    }

    [Fact]
    public void 上下文切换事件订阅者抛异常_推入上下文不抛出且栈深只加一()
    {
        输入管理器.重置();

        Action<string> 抛异常订阅 = _ => throw new InvalidOperationException("测试订阅者异常");

        try
        {
            var 基础动作 = 输入动作.按下("测试动作_健壮切换基础", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 弹层动作 = 输入动作.按下("测试动作_健壮切换弹层", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.Q));

            注册并激活("测试上下文_健壮切换基础", 10, 基础动作);
            输入管理器.注册上下文(new 输入上下文("测试上下文_健壮切换弹层", 20, new[] { 弹层动作 }));

            int 原栈深 = 输入管理器.上下文栈深度;
            string 原标识 = 输入管理器.当前上下文标识;

            输入管理器.当上下文切换后事件.订阅(抛异常订阅);

            输入阻断 令牌 = 输入管理器.推入上下文("测试上下文_健壮切换弹层", "测试弹层");

            Assert.Equal(原栈深 + 1, 输入管理器.上下文栈深度);
            Assert.Equal("测试上下文_健壮切换弹层", 输入管理器.当前上下文标识);
            Assert.Equal(2, 输入管理器.上下文栈.Count);

            令牌.Dispose();

            Assert.Equal(原栈深, 输入管理器.上下文栈深度);
            Assert.Equal(原标识, 输入管理器.当前上下文标识);
        }
        finally
        {
            输入管理器.当上下文切换后事件.退订(抛异常订阅);
            输入管理器.重置();
        }
    }

    [AvaloniaFact]
    public void 动作触发事件两个订阅者_第一个抛异常不影响第二个()
    {
        Window? 窗口 = null;
        var 收到 = new List<string>();
        Action<输入动作触发参数> 抛异常订阅 = _ => throw new InvalidOperationException("测试订阅者异常");
        Action<输入动作触发参数> 记录订阅 = 参数 => 收到.Add(参数.动作.标识);

        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_健壮订阅", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_健壮订阅", 10, 动作);

            输入管理器.当动作触发后事件.订阅(抛异常订阅);
            输入管理器.当动作触发后事件.订阅(记录订阅);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(收到);
            Assert.Equal("测试动作_健壮订阅", 收到[0]);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            输入管理器.当动作触发后事件.退订(抛异常订阅);
            输入管理器.当动作触发后事件.退订(记录订阅);
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 让位短路_同键两动作时穿透动作不被饿死()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            var 文本框 = new TextBox { Text = "内容", Height = 40 };
            窗口 = 创建窗口(new StackPanel { Children = { 文本框 } });
            输入管理器.安装(窗口);

            var 普通动作 = 输入动作.按下("测试动作_健壮让位普通", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 穿透动作 = new 输入动作("测试动作_健壮让位穿透", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.W) }, 若在文本输入中生效: true);
            注册并激活("测试上下文_健壮让位", 10, 普通动作, 穿透动作);

            Assert.True(文本框.Focus());
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_健壮让位穿透", 记录器.动作触发[0].动作.标识);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 按住抬起回调内推入阻断_不抛异常且剩余记录收到终态相位()
    {
        Window? 窗口 = null;
        输入阻断? 阻断令牌 = null;
        var 触发表 = new List<输入动作触发参数>();

        Action<输入动作触发参数> 订阅 = 参数 =>
        {
            触发表.Add(参数);

            if (参数.相位 == 枚举_动作相位.抬起 && 阻断令牌 == null)
                阻断令牌 = 输入管理器.推入阻断("测试阻断_健壮重入");
        };

        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作甲 = 输入动作.按住("测试动作_健壮重入Q", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.Q));
            var 动作乙 = 输入动作.按住("测试动作_健壮重入W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_健壮重入", 10, 动作甲, 动作乙);

            输入管理器.当动作触发后事件.订阅(订阅);

            窗口.KeyPressQwerty(PhysicalKey.Q, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.True(输入管理器.若按下("测试动作_健壮重入Q"));
            Assert.True(输入管理器.若按下("测试动作_健壮重入W"));

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.NotNull(阻断令牌);
            Assert.True(输入管理器.若阻断);

            int 抬起下标 = 触发表.FindIndex(参数 =>
                参数.动作.标识 == "测试动作_健壮重入W" && 参数.相位 == 枚举_动作相位.抬起);
            Assert.True(抬起下标 >= 0, "被松开的记录应收到相位抬起");

            int 取消下标 = 触发表.FindIndex(参数 =>
                参数.动作.标识 == "测试动作_健壮重入Q" && 参数.相位 == 枚举_动作相位.取消);
            Assert.True(取消下标 >= 0, "剩余记录应收到相位取消");
            Assert.True(取消下标 > 抬起下标, "取消应在抬起之后补发");
            Assert.Equal(0d, 触发表[取消下标].数值.Y);
            Assert.False(输入管理器.若按下("测试动作_健壮重入Q"));

            窗口.KeyReleaseQwerty(PhysicalKey.Q, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            输入管理器.当动作触发后事件.退订(订阅);
            阻断令牌?.Dispose();
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public async Task 重置后再初始化_重新取字典并重建索引()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        Dictionary<string, string> 绑定字典 = 本地设置管理器.当前本地设置.输入绑定;

        try
        {
            await 输入管理器.实例.初始化_异步();
            Assert.True(输入管理器.实例.若初始化完成);

            await 输入管理器.实例.初始化_异步();
            Assert.True(输入管理器.实例.若初始化完成);

            输入管理器.重置();
            Assert.False(输入管理器.实例.若初始化完成, "重置应复位初始化标志");

            绑定字典["测试动作_健壮重置"] = "Q";

            var 动作 = 输入动作.按下("测试动作_健壮重置", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_健壮重置", 10, 动作);

            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            await 输入管理器.实例.初始化_异步();
            Assert.True(输入管理器.实例.若初始化完成);

            IReadOnlyList<输入绑定> 绑定集 = 输入管理器.取绑定("测试动作_健壮重置");
            Assert.Single(绑定集);
            Assert.Equal("Q", 绑定集[0].转文本());

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.Q, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_健壮重置", 记录器.动作触发[0].动作.标识);

            窗口.KeyReleaseQwerty(PhysicalKey.Q, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            绑定字典.Remove("测试动作_健壮重置");
            收尾(窗口);
        }
    }

    [Fact]
    public async Task 替换当前本地设置后_改绑写入新字典()
    {
        输入管理器.重置();

        await 本地设置管理器.重置设置_异步();
        Dictionary<string, string> 新字典 = 本地设置管理器.当前本地设置.输入绑定;

        try
        {
            var 动作 = 输入动作.按下("测试动作_健壮新字典", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_健壮新字典", 10, 动作);

            输入改绑结果 结果 = 输入管理器.改绑("测试动作_健壮新字典", 输入绑定.物理键绑定(PhysicalKey.E));

            Assert.True(结果.若成功, 结果.说明);
            Assert.True(新字典.ContainsKey("测试动作_健壮新字典"), "改绑应写入替换后的新字典");
            Assert.Equal("E", 新字典["测试动作_健壮新字典"]);
        }
        finally
        {
            新字典.Remove("测试动作_健壮新字典");
            输入管理器.重置();
        }
    }

    [AvaloniaFact]
    public void 序列等待期间按到另一条序列首段_不再起新等待()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 序列甲 = 输入动作.序列("测试动作_健壮序列甲", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));
            var 序列乙 = 输入动作.序列("测试动作_健壮序列乙", "输入.测试动作", 2000,
                输入绑定.物理键绑定(PhysicalKey.T), 输入绑定.物理键绑定(PhysicalKey.Y));
            注册并激活("测试上下文_健壮序列", 10, 序列甲, 序列乙);

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待);

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.T, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.False(输入管理器.若序列等待, "重放不应让另一条序列进入等待");
            Assert.Empty(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.T, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.Y, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.Y, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(输入管理器.若序列等待, "正常起手仍然进入等待");

            窗口.KeyReleaseQwerty(PhysicalKey.K, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            窗口.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_健壮序列甲", 记录器.动作触发[0].动作.标识);
            Assert.Equal(2, 记录器.动作触发[0].序列段数);

            窗口.KeyReleaseQwerty(PhysicalKey.S, RawInputModifiers.None);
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
