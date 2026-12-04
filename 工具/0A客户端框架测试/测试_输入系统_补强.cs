using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.核心.输入系统;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 输入系统补强：文本输入区判定（若为文本输入区 + 条件积木）、焦点导航（移动焦点 + 导航动作集自动分发）
/// 与动作的公开绑键路径（带默认绑定副本 + 导航分发的惰性幂等订阅）
/// <para>《若为文本输入区》与让位规则共用同一实现：内置文本控件沿父链上溯命中或任一注册判定返回 true；空值与非可视元素为假，判定异常见 false</para>
/// <para>《输入条件.当焦点不在文本输入区》把同一口径做成条件积木：不成立只跳过本动作，同键的其它候选照常裁决</para>
/// <para>焦点导航按 TabIndex 顺序移动并返回是否真的移动；导航动作触发后由管理器按标识自动分发，业务只需注册动作并绑键</para>
/// <para>《输入动作.带默认绑定》给出「静态单例 + 自己的默认键」的正确写法：返回只换默认绑定的副本，原单例仍为零绑定；
/// 默认绑定等于默认即不进设置存储，《恢复默认》恢复成的也是它</para>
/// <para>导航分发改为惰性幂等订阅：首次《注册上下文》即订阅（初始化里的调用保留），只装不跑启动系统的宿主也能导航，重复注册不重复订阅</para>
/// </summary>
public class 测试_输入系统_补强
{
    [AvaloniaFact]
    public void 若为文本输入区_内置文本控件为真_普通按钮与空值与非可视元素为假()
    {
        文本场景? 场景 = null;
        try
        {
            场景 = new 文本场景();
            输入管理器.安装(场景.窗口);

            Assert.True(场景.文本框.Focus());
            Dispatcher.UIThread.RunJobs();

            Assert.True(输入管理器.若为文本输入区(取焦点(场景.窗口)));

            Assert.True(场景.按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            Assert.False(输入管理器.若为文本输入区(取焦点(场景.窗口)));
            Assert.False(输入管理器.若为文本输入区(null));
            Assert.False(输入管理器.若为文本输入区("不是可视元素"));
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 若为文本输入区_自定义判定命中为真_判定抛异常按假处理()
    {
        文本场景? 场景 = null;
        try
        {
            场景 = new 文本场景();
            输入管理器.安装(场景.窗口);

            Assert.False(输入管理器.若为文本输入区(场景.输入区));

            Func<object?, bool> 判定 = 元素 => 元素 is Border;
            输入管理器.注册文本输入判定(判定);

            Assert.True(输入管理器.若为文本输入区(场景.输入区));
            Assert.False(输入管理器.若为文本输入区(场景.按钮));

            Assert.True(输入管理器.注销文本输入判定(判定));
            Assert.False(输入管理器.若为文本输入区(场景.输入区));

            输入管理器.注册文本输入判定(元素 => throw new InvalidOperationException("测试判定异常"));

            Assert.False(输入管理器.若为文本输入区(场景.输入区));
            Assert.True(输入管理器.若为文本输入区(场景.文本框));
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 条件方案_焦点在文本输入区时不触发且不消费_焦点移出后立即恢复()
    {
        using var 记录器 = new 触发记录器();
        文本场景? 场景 = null;
        try
        {
            场景 = new 文本场景();
            输入管理器.安装(场景.窗口);

            var 折叠动作 = new 输入动作("测试动作_补强条件Tab", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.Tab) }, 条件: 输入条件.当焦点不在文本输入区());
            注册并激活("测试上下文_补强条件", 10, 折叠动作);

            var 文本框探针 = new 事件探针<KeyEventArgs>(场景.文本框, InputElement.KeyDownEvent);
            var 窗口探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            Assert.True(场景.文本框.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.Tab);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.True(文本框探针.若已收到);
            Assert.False(文本框探针.若已消费);
            场景.松键(PhysicalKey.Tab);

            记录器.动作触发.Clear();
            文本框探针.重置();
            窗口探针.重置();

            Assert.True(场景.按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.Tab);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_补强条件Tab", 记录器.动作触发[0].动作.标识);
            Assert.True(窗口探针.若已收到);
            Assert.True(窗口探针.若已消费);
            场景.松键(PhysicalKey.Tab);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 同键两动作_文本输入区聚焦时只有带正向开关的那个命中()
    {
        using var 记录器 = new 触发记录器();
        文本场景? 场景 = null;
        try
        {
            场景 = new 文本场景();
            输入管理器.安装(场景.窗口);

            var 条件动作 = new 输入动作("测试动作_补强同键条件", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.Tab) }, 条件: 输入条件.当焦点不在文本输入区());
            var 穿透动作 = new 输入动作("测试动作_补强同键穿透", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.Tab) }, 若在文本输入中生效: true);
            注册并激活("测试上下文_补强同键", 10, 条件动作, 穿透动作);

            var 窗口探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            Assert.True(场景.文本框.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.Tab);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_补强同键穿透", 记录器.动作触发[0].动作.标识);
            Assert.True(窗口探针.若已消费);
            场景.松键(PhysicalKey.Tab);

            记录器.动作触发.Clear();
            窗口探针.重置();

            Assert.True(场景.按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.Tab);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_补强同键条件", 记录器.动作触发[0].动作.标识);
            Assert.True(窗口探针.若已消费);
            场景.松键(PhysicalKey.Tab);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 文本输入区_普通字符键的让位行为不变()
    {
        using var 记录器 = new 触发记录器();
        文本场景? 场景 = null;
        try
        {
            场景 = new 文本场景();
            输入管理器.安装(场景.窗口);

            var 字母动作 = 输入动作.按下("测试动作_补强字母W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_补强字母", 10, 字母动作);

            var 文本框探针 = new 事件探针<KeyEventArgs>(场景.文本框, InputElement.KeyDownEvent);
            var 窗口探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            Assert.True(场景.文本框.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.W);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.True(文本框探针.若已收到);
            Assert.False(文本框探针.若已消费);
            Assert.Same(场景.文本框, 取焦点(场景.窗口));
            场景.松键(PhysicalKey.W);

            文本框探针.重置();
            窗口探针.重置();

            Assert.True(场景.按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.W);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_补强字母W", 记录器.动作触发[0].动作.标识);
            Assert.True(窗口探针.若已消费);
            场景.松键(PhysicalKey.W);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 正向开关_文本输入区聚焦时照常穿透()
    {
        using var 记录器 = new 触发记录器();
        文本场景? 场景 = null;
        try
        {
            场景 = new 文本场景();
            输入管理器.安装(场景.窗口);

            var 穿透动作 = new 输入动作("测试动作_补强正向Tab", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.Tab) }, 若在文本输入中生效: true);
            注册并激活("测试上下文_补强正向", 10, 穿透动作);

            var 冒泡探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            Assert.True(场景.文本框.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.Tab);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_补强正向Tab", 记录器.动作触发[0].动作.标识);
            Assert.True(冒泡探针.若已收到);
            Assert.True(冒泡探针.若已消费);
            Assert.Same(场景.文本框, 取焦点(场景.窗口));
            场景.松键(PhysicalKey.Tab);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 移动焦点_三按钮按TabIndex依次移动与直达()
    {
        导航场景? 场景 = null;
        try
        {
            场景 = new 导航场景();
            输入管理器.安装(场景.窗口);

            Assert.True(场景.按钮甲.Focus());
            Dispatcher.UIThread.RunJobs();
            Assert.Same(场景.按钮甲, 取焦点(场景.窗口));

            Assert.True(输入管理器.移动焦点(枚举_导航方向.下一个));
            Dispatcher.UIThread.RunJobs();
            Assert.Same(场景.按钮乙, 取焦点(场景.窗口));

            Assert.True(输入管理器.移动焦点(枚举_导航方向.下一个));
            Dispatcher.UIThread.RunJobs();
            Assert.Same(场景.按钮丙, 取焦点(场景.窗口));

            Assert.True(输入管理器.移动焦点(枚举_导航方向.上一个));
            Dispatcher.UIThread.RunJobs();
            Assert.Same(场景.按钮乙, 取焦点(场景.窗口));

            Assert.True(输入管理器.移动焦点(枚举_导航方向.第一个));
            Dispatcher.UIThread.RunJobs();
            Assert.Same(场景.按钮甲, 取焦点(场景.窗口));

            Assert.True(输入管理器.移动焦点(枚举_导航方向.最后一个));
            Dispatcher.UIThread.RunJobs();
            Assert.Same(场景.按钮丙, 取焦点(场景.窗口));

            Assert.True(输入管理器.移动焦点(枚举_导航方向.下一个));
            Dispatcher.UIThread.RunJobs();
            Assert.Same(场景.按钮甲, 取焦点(场景.窗口));
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 移动焦点_只有一个可聚焦控件时返回false()
    {
        单控件场景? 场景 = null;
        try
        {
            场景 = new 单控件场景();
            输入管理器.安装(场景.窗口);

            Assert.True(场景.按钮.Focus());
            Dispatcher.UIThread.RunJobs();

            Assert.False(输入管理器.移动焦点(枚举_导航方向.下一个));
            Dispatcher.UIThread.RunJobs();
            Assert.Same(场景.按钮, 取焦点(场景.窗口));

            Assert.False(输入管理器.移动焦点(枚举_导航方向.上一个));
            Dispatcher.UIThread.RunJobs();
            Assert.Same(场景.按钮, 取焦点(场景.窗口));

            Assert.False(输入管理器.移动焦点(枚举_导航方向.最后一个));
            Dispatcher.UIThread.RunJobs();
            Assert.Same(场景.按钮, 取焦点(场景.窗口));
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public async Task 导航动作_触发后自动分发到移动焦点且消费事件()
    {
        using var 记录器 = new 触发记录器();
        导航场景? 场景 = null;
        try
        {
            await 输入管理器.实例.初始化_异步();

            场景 = new 导航场景();
            输入管理器.安装(场景.窗口);

            注册并激活("测试上下文_补强导航", 10, 导航动作集.下一个);

            输入改绑结果 改绑结果 = 输入管理器.替换绑定集("导航_下一个",
                new[] { 输入绑定.物理键绑定(PhysicalKey.Tab, 枚举_修饰键组合.Ctrl) });
            Assert.True(改绑结果.若成功, 改绑结果.说明);

            var 冒泡探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            Assert.True(场景.按钮甲.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.Tab, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();

            Assert.NotEmpty(记录器.动作触发);
            Assert.Equal("导航_下一个", 记录器.动作触发[^1].动作.标识);
            Assert.Same(场景.按钮乙, 取焦点(场景.窗口));
            Assert.True(冒泡探针.若已收到);
            Assert.True(冒泡探针.若已消费);
            场景.松键(PhysicalKey.Tab, RawInputModifiers.Control);

            输入管理器.恢复默认("导航_下一个");
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [Fact]
    public void 导航动作集_八条动作默认绑定为空且标识可用于分发()
    {
        var 期望方向表 = new Dictionary<string, 枚举_导航方向>
        {
            ["导航_下一个"] = 枚举_导航方向.下一个,
            ["导航_上一个"] = 枚举_导航方向.上一个,
            ["导航_左"] = 枚举_导航方向.左,
            ["导航_右"] = 枚举_导航方向.右,
            ["导航_上"] = 枚举_导航方向.上,
            ["导航_下"] = 枚举_导航方向.下,
            ["导航_第一个"] = 枚举_导航方向.第一个,
            ["导航_最后一个"] = 枚举_导航方向.最后一个,
        };

        Assert.Equal(8, 导航动作集.全部.Count);

        foreach (输入动作 动作 in 导航动作集.全部)
        {
            Assert.Empty(动作.默认绑定);
            Assert.StartsWith("框架:导航_", 动作.显示名词条键, StringComparison.Ordinal);
            Assert.True(期望方向表.TryGetValue(动作.标识, out 枚举_导航方向 期望方向), 动作.标识);
            Assert.True(导航动作集.若为导航动作(动作.标识, out 枚举_导航方向 方向));
            Assert.Equal(期望方向, 方向);
        }

        Assert.False(导航动作集.若为导航动作("测试动作_补强非导航", out _));
        Assert.False(导航动作集.若为导航动作(null, out _));
        Assert.False(导航动作集.若为导航动作("", out _));
    }

    [Fact]
    public void 带默认绑定_返回副本且原单例仍为零绑定()
    {
        输入动作 原动作 = 导航动作集.下一个;
        输入绑定 默认键 = 输入绑定.物理键绑定(PhysicalKey.Tab, 枚举_修饰键组合.Ctrl);

        输入动作 副本 = 原动作.带默认绑定(默认键);

        Assert.NotSame(原动作, 副本);
        Assert.Equal(原动作.标识, 副本.标识);
        Assert.Equal(原动作.显示名词条键, 副本.显示名词条键);
        Assert.Equal(原动作.触发方式, 副本.触发方式);
        Assert.Equal(原动作.长按间隔毫秒, 副本.长按间隔毫秒);
        Assert.Equal(原动作.若重复, 副本.若重复);
        Assert.Equal(原动作.若在文本输入中生效, 副本.若在文本输入中生效);
        Assert.Equal(原动作.若消费滚轮, 副本.若消费滚轮);
        Assert.Equal(原动作.序列超时毫秒, 副本.序列超时毫秒);
        Assert.Null(副本.条件);
        Assert.Single(副本.默认绑定);
        Assert.Equal(默认键, 副本.默认绑定[0]);

        Assert.Empty(原动作.默认绑定);

        foreach (输入动作 导航动作 in 导航动作集.全部)
            Assert.Empty(导航动作.默认绑定);
    }

    [Fact]
    public void 带默认绑定_保留长按参数与条件等全部属性()
    {
        输入条件 条件 = 输入条件.当(() => true, "测试条件");
        输入动作 原动作 = new 输入动作("测试动作_补强副本属性", "输入.测试动作", 枚举_触发方式.长按,
            new[] { 输入绑定.物理键绑定(PhysicalKey.F5) }, 长按间隔毫秒: 250, 若重复: true,
            若在文本输入中生效: true, 若消费滚轮: true, 条件: 条件);

        输入动作 副本 = 原动作.带默认绑定(
            输入绑定.物理键绑定(PhysicalKey.F6),
            输入绑定.鼠标键绑定(枚举_鼠标键.右键));

        Assert.NotSame(原动作, 副本);
        Assert.Equal("测试动作_补强副本属性", 副本.标识);
        Assert.Equal("输入.测试动作", 副本.显示名词条键);
        Assert.Equal(枚举_触发方式.长按, 副本.触发方式);
        Assert.Equal(250, 副本.长按间隔毫秒);
        Assert.True(副本.若重复);
        Assert.True(副本.若在文本输入中生效);
        Assert.True(副本.若消费滚轮);
        Assert.Same(条件, 副本.条件);
        Assert.Equal(0, 副本.序列超时毫秒);

        Assert.Equal(2, 副本.默认绑定.Count);
        Assert.Equal("F6", 副本.默认绑定[0].转文本());
        Assert.Equal("鼠标右键", 副本.默认绑定[1].转文本());

        Assert.Single(原动作.默认绑定);
        Assert.Equal("F5", 原动作.默认绑定[0].转文本());
    }

    [Fact]
    public void 带默认绑定_传null抛异常_空数组与零绑定等价()
    {
        Assert.Throws<ArgumentNullException>(() => 导航动作集.下一个.带默认绑定(null!));

        输入动作 副本 = 导航动作集.上一个.带默认绑定(Array.Empty<输入绑定>());

        Assert.NotSame(导航动作集.上一个, 副本);
        Assert.Equal("导航_上一个", 副本.标识);
        Assert.Empty(副本.默认绑定);
        Assert.Empty(导航动作集.上一个.默认绑定);
    }

    [Fact]
    public void 带默认绑定_序列动作传入即段且段数越界抛异常()
    {
        输入动作 原动作 = 输入动作.序列("测试动作_补强序列副本", "输入.测试动作", 500,
            输入绑定.物理键绑定(PhysicalKey.K), 输入绑定.物理键绑定(PhysicalKey.S));

        输入动作 副本 = 原动作.带默认绑定(
            输入绑定.物理键绑定(PhysicalKey.K, 枚举_修饰键组合.Ctrl),
            输入绑定.物理键绑定(PhysicalKey.S, 枚举_修饰键组合.Ctrl));

        Assert.NotSame(原动作, 副本);
        Assert.Equal(枚举_触发方式.序列, 副本.触发方式);
        Assert.Equal(500, 副本.序列超时毫秒);
        Assert.Equal(2, 副本.默认绑定.Count);
        Assert.Equal("Ctrl+K", 副本.默认绑定[0].转文本());
        Assert.Equal("Ctrl+S", 副本.默认绑定[1].转文本());

        Assert.Equal("K", 原动作.默认绑定[0].转文本());
        Assert.Equal("S", 原动作.默认绑定[1].转文本());

        Assert.Throws<ArgumentException>(() => 原动作.带默认绑定(输入绑定.物理键绑定(PhysicalKey.K)));
        Assert.Throws<ArgumentException>(() => 原动作.带默认绑定(
            输入绑定.物理键绑定(PhysicalKey.K),
            输入绑定.物理键绑定(PhysicalKey.S),
            输入绑定.物理键绑定(PhysicalKey.E),
            输入绑定.物理键绑定(PhysicalKey.X)));
    }

    [Fact]
    public void 带默认绑定_默认即默认故不进存储差量且恢复默认后仍是给定绑定()
    {
        输入管理器.重置();
        Dictionary<string, string> 绑定字典 = 本地设置管理器.当前本地设置.输入绑定;

        try
        {
            输入绑定 默认键 = 输入绑定.物理键绑定(PhysicalKey.Tab, 枚举_修饰键组合.Ctrl);
            输入动作 动作 = 导航动作集.下一个.带默认绑定(默认键);
            注册并激活("测试上下文_补强默认绑定差量", 10, 动作);

            Assert.False(绑定字典.ContainsKey("导航_下一个"));

            IReadOnlyList<输入绑定> 绑定集 = 输入管理器.取绑定("导航_下一个");
            Assert.Single(绑定集);
            Assert.Equal("Ctrl+Tab", 绑定集[0].转文本());

            输入改绑结果 改绑结果 = 输入管理器.改绑("导航_下一个", 输入绑定.物理键绑定(PhysicalKey.Tab));
            Assert.True(改绑结果.若成功, 改绑结果.说明);
            Assert.Equal("Tab", 绑定字典["导航_下一个"]);

            输入管理器.恢复默认("导航_下一个");

            Assert.False(绑定字典.ContainsKey("导航_下一个"));

            绑定集 = 输入管理器.取绑定("导航_下一个");
            Assert.Single(绑定集);
            Assert.Equal("Ctrl+Tab", 绑定集[0].转文本());
        }
        finally
        {
            绑定字典.Remove("导航_下一个");
            输入管理器.重置();
        }
    }

    [AvaloniaFact]
    public void 未初始化时_注册上下文即惰性订阅并能导航()
    {
        using var 记录器 = new 触发记录器();
        导航场景? 场景 = null;
        try
        {
            场景 = new 导航场景();
            输入管理器.安装(场景.窗口);

            注册并激活("测试上下文_补强惰性导航", 10,
                导航动作集.下一个.带默认绑定(输入绑定.物理键绑定(PhysicalKey.Tab, 枚举_修饰键组合.Ctrl)));

            Assert.True(输入管理器.若已订阅导航分发);

            var 冒泡探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            Assert.True(场景.按钮甲.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.Tab, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Equal("导航_下一个", 记录器.动作触发[0].动作.标识);
            Assert.Same(场景.按钮乙, 取焦点(场景.窗口));
            Assert.True(冒泡探针.若已收到);
            Assert.True(冒泡探针.若已消费);
            场景.松键(PhysicalKey.Tab, RawInputModifiers.Control);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 重复注册上下文_导航分发只订阅一次且一次按键只走一格()
    {
        using var 记录器 = new 触发记录器();
        导航场景? 场景 = null;
        try
        {
            场景 = new 导航场景();
            输入管理器.安装(场景.窗口);

            输入动作 导航动作 = 导航动作集.下一个.带默认绑定(
                输入绑定.物理键绑定(PhysicalKey.Tab, 枚举_修饰键组合.Ctrl));
            注册并激活("测试上下文_补强幂等", 10, 导航动作);
            输入管理器.注册上下文(new 输入上下文("测试上下文_补强幂等", 10, new[] { 导航动作 }));
            输入管理器.注册上下文(new 输入上下文("测试上下文_补强幂等旁观", 20, new[] { 导航动作 }));

            Assert.True(输入管理器.若已订阅导航分发);

            Assert.True(场景.按钮甲.Focus());
            Dispatcher.UIThread.RunJobs();

            场景.按键(PhysicalKey.Tab, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.Same(场景.按钮乙, 取焦点(场景.窗口));
            场景.松键(PhysicalKey.Tab, RawInputModifiers.Control);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    private static object? 取焦点(Window 窗口)
    {
        return 窗口.FocusManager?.GetFocusedElement();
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
    /// 文本输入场景：一个文本框、一块可聚焦面板（供自定义判定声明为输入区）与一枚普通按钮，窗口 320×240
    /// </summary>
    private sealed class 文本场景
    {
        public 文本场景()
        {
            文本框 = new TextBox { Text = "内容", Height = 40 };
            输入区 = new Border { Background = Brushes.Transparent, Focusable = true, Height = 40 };
            按钮 = new Button { Content = "焦点锚点", Width = 80, Height = 40 };

            var 面板 = new StackPanel { Children = { 文本框, 输入区, 按钮 } };

            窗口 = new Window { Width = 320, Height = 240, Content = 面板 };
            窗口.Styles.Add(new Semi.Avalonia.SemiTheme());
            窗口.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public Window 窗口 { get; }

        public TextBox 文本框 { get; }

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
    /// 导航场景：三枚按钮按 TabIndex 0 / 1 / 2 竖向排列，窗口 320×240
    /// </summary>
    private sealed class 导航场景
    {
        public 导航场景()
        {
            按钮甲 = 创建按钮("甲", 0);
            按钮乙 = 创建按钮("乙", 1);
            按钮丙 = 创建按钮("丙", 2);

            var 面板 = new StackPanel { Children = { 按钮甲, 按钮乙, 按钮丙 } };

            窗口 = new Window { Width = 320, Height = 240, Content = 面板 };
            窗口.Styles.Add(new Semi.Avalonia.SemiTheme());
            窗口.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public Window 窗口 { get; }

        public Button 按钮甲 { get; }

        public Button 按钮乙 { get; }

        public Button 按钮丙 { get; }

        public void 按键(PhysicalKey 键, RawInputModifiers 修饰键)
        {
            窗口.KeyPressQwerty(键, 修饰键);
        }

        public void 松键(PhysicalKey 键, RawInputModifiers 修饰键)
        {
            窗口.KeyReleaseQwerty(键, 修饰键);
        }

        private static Button 创建按钮(string 文本, int 顺序)
        {
            return new Button
            {
                Content = 文本,
                Width = 80,
                Height = 40,
                TabIndex = 顺序,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
        }
    }

    /// <summary>
    /// 单控件场景：窗口里只有一枚可聚焦按钮，用于验证「无处可移」时《移动焦点》返回 false 且焦点停住
    /// </summary>
    private sealed class 单控件场景
    {
        public 单控件场景()
        {
            按钮 = new Button { Content = "唯一焦点", Width = 100, Height = 40 };
            var 面板 = new StackPanel { Children = { 按钮 } };

            窗口 = new Window { Width = 320, Height = 240, Content = 面板 };
            窗口.Styles.Add(new Semi.Avalonia.SemiTheme());
            窗口.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public Window 窗口 { get; }

        public Button 按钮 { get; }
    }

    /// <summary>
    /// 路由事件探针：在宿主上挂处理器，记录事件是否到达以及到达时是否已被消费
    /// <para>隧道阶段挂（须在《输入管理器.安装》之后创建）观察管理器有没有消费；冒泡阶段挂观察控件链路上的最终状态</para>
    /// </summary>
    private sealed class 事件探针<T参数> where T参数 : RoutedEventArgs
    {
        public 事件探针(Interactive 宿主, RoutedEvent<T参数> 事件, RoutingStrategies 阶段 = RoutingStrategies.Bubble)
        {
            宿主.AddHandler(事件, 当事件, 阶段, true);
        }

        public bool 若已收到 { get; private set; }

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
