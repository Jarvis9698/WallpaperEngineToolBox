using System;
using System.Collections.Generic;
using Avalonia.Input;
using NLog;
using NLog.Config;
using NLog.Targets;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.核心.输入系统;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 输入系统契约（审计批次 B）：动作的《带条件》派生副本、序列段数在改绑路径的校验、Ctrl+Alt 组合的注册期警告、
/// 上下文动作集的元素判空，以及两条派生路径的链式组合
/// <para>《带条件》与《带默认绑定》同一个模式：都走《输入动作》唯一的私有全量构造，属性不会漏拷、也不会多拷；
/// 两者任意顺序链式组合后，条件与默认绑定同时生效，原实例（含静态单例）始终不变</para>
/// <para>序列动作的绑定集即段集：《改绑槽位》《追加绑定》《替换绑定集》提交前按《输入动作》的同一组常量校验 2–3 段，
/// 越界即拒绝（若成功为假并给出中文说明），绑定字典不被改写；非序列动作行为不变</para>
/// <para>修饰键恰为 Ctrl+Alt 的绑定被当作 AltGr，运行时永不触发：注册上下文与改绑两条路径都只记警告、不阻止操作</para>
/// <para>用例之间的状态由 输入管理器.重置() 与绑定字典清理隔开，用例顺序不影响结果</para>
/// </summary>
public class 测试_输入系统_契约
{
    [Fact]
    public void 带条件_返回副本且原动作不带条件()
    {
        输入条件 条件 = 输入条件.当(() => true, "测试条件");
        输入动作 原动作 = new 输入动作("测试动作_契约带条件", "输入.测试动作", 枚举_触发方式.数值,
            new[] { 输入绑定.滚轮绑定(枚举_滚轮方向.上) }, 长按间隔毫秒: 250, 若重复: true,
            若在文本输入中生效: true, 若消费滚轮: true);

        Assert.Null(原动作.条件);

        输入动作 副本 = 原动作.带条件(条件);

        Assert.NotSame(原动作, 副本);
        Assert.Same(条件, 副本.条件);
        Assert.Null(原动作.条件);

        Assert.Equal("测试动作_契约带条件", 副本.标识);
        Assert.Equal("输入.测试动作", 副本.显示名词条键);
        Assert.Equal(枚举_触发方式.数值, 副本.触发方式);
        Assert.Equal(250, 副本.长按间隔毫秒);
        Assert.True(副本.若重复);
        Assert.True(副本.若在文本输入中生效);
        Assert.True(副本.若消费滚轮);
        Assert.Equal(原动作.序列超时毫秒, 副本.序列超时毫秒);

        Assert.Single(副本.默认绑定);
        Assert.Equal(输入绑定.滚轮绑定(枚举_滚轮方向.上), 副本.默认绑定[0]);
    }

    [Fact]
    public void 带条件_传null清空条件()
    {
        输入条件 条件 = 输入条件.当(() => true, "测试条件");
        输入动作 带条件动作 = 输入动作.按下("测试动作_契约清空条件", "输入.测试动作",
            输入绑定.物理键绑定(PhysicalKey.F5)).带条件(条件);

        Assert.Same(条件, 带条件动作.条件);

        输入动作 清空副本 = 带条件动作.带条件(null);

        Assert.NotSame(带条件动作, 清空副本);
        Assert.Null(清空副本.条件);
        Assert.Same(条件, 带条件动作.条件);
        Assert.Equal("测试动作_契约清空条件", 清空副本.标识);
        Assert.Single(清空副本.默认绑定);
        Assert.Equal("F5", 清空副本.默认绑定[0].转文本());
    }

    [Fact]
    public void 序列动作追加绑定到四段_被拒绝且给出说明()
    {
        输入管理器.重置();

        try
        {
            var 序列动作 = 输入动作.序列("测试动作_契约序列四段", "输入.测试动作", 500,
                输入绑定.物理键绑定(PhysicalKey.K),
                输入绑定.物理键绑定(PhysicalKey.S),
                输入绑定.物理键绑定(PhysicalKey.E));
            注册并激活("测试上下文_契约序列四段", 10, 序列动作);

            Assert.Equal(3, 输入管理器.取绑定("测试动作_契约序列四段").Count);

            输入改绑结果 追加结果 = 输入管理器.追加绑定("测试动作_契约序列四段", 输入绑定.物理键绑定(PhysicalKey.X));

            Assert.False(追加结果.若成功);
            Assert.Contains("序列动作", 追加结果.说明);
            Assert.Contains("2–3 段", 追加结果.说明);
            Assert.Equal(3, 输入管理器.取绑定("测试动作_契约序列四段").Count);

            输入改绑结果 替换结果 = 输入管理器.替换绑定集("测试动作_契约序列四段", new[]
            {
                输入绑定.物理键绑定(PhysicalKey.K),
                输入绑定.物理键绑定(PhysicalKey.S),
                输入绑定.物理键绑定(PhysicalKey.E),
                输入绑定.物理键绑定(PhysicalKey.X),
            });

            Assert.False(替换结果.若成功);
            Assert.Contains("2–3 段", 替换结果.说明);

            IReadOnlyList<输入绑定> 未改动绑定集 = 输入管理器.取绑定("测试动作_契约序列四段");
            Assert.Equal(3, 未改动绑定集.Count);
            Assert.Equal("K", 未改动绑定集[0].转文本());

            输入改绑结果 合法结果 = 输入管理器.替换绑定集("测试动作_契约序列四段", new[]
            {
                输入绑定.物理键绑定(PhysicalKey.K, 枚举_修饰键组合.Ctrl),
                输入绑定.物理键绑定(PhysicalKey.S, 枚举_修饰键组合.Ctrl),
            });

            Assert.True(合法结果.若成功, 合法结果.说明);
            Assert.Equal(2, 输入管理器.取绑定("测试动作_契约序列四段").Count);
        }
        finally
        {
            清理("测试动作_契约序列四段");
        }
    }

    [Fact]
    public void 非序列动作追加到四段_行为不变()
    {
        输入管理器.重置();

        try
        {
            var 动作 = 输入动作.按下("测试动作_契约多段", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.K));
            注册并激活("测试上下文_契约多段", 10, 动作);

            Assert.True(输入管理器.追加绑定("测试动作_契约多段", 输入绑定.物理键绑定(PhysicalKey.S)).若成功);
            Assert.True(输入管理器.追加绑定("测试动作_契约多段", 输入绑定.物理键绑定(PhysicalKey.E)).若成功);
            Assert.True(输入管理器.追加绑定("测试动作_契约多段", 输入绑定.物理键绑定(PhysicalKey.X)).若成功);

            Assert.Equal(4, 输入管理器.取绑定("测试动作_契约多段").Count);
        }
        finally
        {
            清理("测试动作_契约多段");
        }
    }

    [Fact]
    public void CtrlAlt组合默认绑定_注册期记警告且注册成功()
    {
        输入管理器.重置();

        var 记忆目标 = new MemoryTarget("测试记忆目标_契约AltGr") { Layout = "${message}" };
        var 测试配置 = new LoggingConfiguration();
        测试配置.AddRule(LogLevel.Debug, LogLevel.Fatal, 记忆目标);
        LoggingConfiguration? 原配置 = LogManager.Configuration;

        try
        {
            LogManager.Configuration = 测试配置;

            var 动作 = new 输入动作("测试动作_契约AltGr", "输入.测试动作", 枚举_触发方式.按下,
                new[] { 输入绑定.物理键绑定(PhysicalKey.K, 枚举_修饰键组合.Ctrl | 枚举_修饰键组合.Alt) });

            注册并激活("测试上下文_契约AltGr", 10, 动作);

            Assert.Contains(记忆目标.Logs, 条目 => 条目.Contains("AltGr", StringComparison.Ordinal));

            IReadOnlyList<输入绑定> 绑定集 = 输入管理器.取绑定("测试动作_契约AltGr");
            Assert.Single(绑定集);
            Assert.Equal("Ctrl+Alt+K", 绑定集[0].转文本());

            记忆目标.Logs.Clear();

            输入改绑结果 改绑结果 = 输入管理器.改绑("测试动作_契约AltGr",
                输入绑定.物理键绑定(PhysicalKey.J, 枚举_修饰键组合.Ctrl | 枚举_修饰键组合.Alt));

            Assert.True(改绑结果.若成功, 改绑结果.说明);
            Assert.Contains(记忆目标.Logs, 条目 => 条目.Contains("AltGr", StringComparison.Ordinal));
            Assert.Equal("Ctrl+Alt+J", 输入管理器.取绑定("测试动作_契约AltGr")[0].转文本());
        }
        finally
        {
            LogManager.Configuration = 原配置;
            清理("测试动作_契约AltGr");
        }
    }

    [Fact]
    public void 动作集含null_注册时抛ArgumentException()
    {
        输入管理器.重置();

        try
        {
            var 动作 = 输入动作.按下("测试动作_契约空元素", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.K));

            ArgumentException 异常 = Assert.Throws<ArgumentException>(
                () => new 输入上下文("测试上下文_契约空元素", 10, new[] { 动作, null! }));

            Assert.Contains("第 1 个元素为 null", 异常.Message);

            Assert.Throws<ArgumentException>(
                () => new 输入上下文("测试上下文_契约空元素", 10, new 输入动作[] { null! }));

            Assert.Equal(2, new 输入上下文("测试上下文_契约非空元素", 10, new[] { 动作, 动作 }).动作集.Count);
        }
        finally
        {
            输入管理器.重置();
        }
    }

    [Fact]
    public void 带条件与带默认绑定可链式组合()
    {
        输入条件 条件 = 输入条件.当(() => true, "测试条件");
        输入动作 原动作 = 输入动作.数值("测试动作_契约链式", "输入.测试动作", 输入绑定.滚轮绑定(枚举_滚轮方向.上));

        输入动作 先条件后绑定 = 原动作
            .带条件(条件)
            .带默认绑定(输入绑定.物理键绑定(PhysicalKey.T, 枚举_修饰键组合.Ctrl),
                输入绑定.鼠标键绑定(枚举_鼠标键.中键));

        输入动作 先绑定后条件 = 原动作
            .带默认绑定(输入绑定.物理键绑定(PhysicalKey.T, 枚举_修饰键组合.Ctrl),
                输入绑定.鼠标键绑定(枚举_鼠标键.中键))
            .带条件(条件);

        foreach (输入动作 副本 in new[] { 先条件后绑定, 先绑定后条件 })
        {
            Assert.NotSame(原动作, 副本);
            Assert.Same(条件, 副本.条件);
            Assert.Equal("测试动作_契约链式", 副本.标识);
            Assert.Equal(枚举_触发方式.数值, 副本.触发方式);
            Assert.Equal(2, 副本.默认绑定.Count);
            Assert.Equal("Ctrl+T", 副本.默认绑定[0].转文本());
            Assert.Equal("鼠标中键", 副本.默认绑定[1].转文本());
        }

        Assert.Null(原动作.条件);
        Assert.Single(原动作.默认绑定);
        Assert.Equal("滚轮上", 原动作.默认绑定[0].转文本());
    }

    private static void 注册并激活(string 上下文标识, int 优先级, params 输入动作[] 动作集)
    {
        输入管理器.注册上下文(new 输入上下文(上下文标识, 优先级, 动作集));
        输入管理器.激活上下文(上下文标识);
    }

    private static void 清理(string 动作标识)
    {
        本地设置管理器.当前本地设置.输入绑定.Remove(动作标识);
        输入管理器.重置();
    }
}
