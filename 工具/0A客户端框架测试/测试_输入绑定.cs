using System;
using System.Collections.Generic;
using Avalonia.Input;
using _壁纸引擎工具箱.核心.输入系统;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 《输入绑定》文本往返与相等语义、《输入动作》默认值、《输入上下文》校验、
/// 《输入绑定存储》差量保存 / 未知标识保留 / 坏条目跳过
/// </summary>
public class 测试_输入绑定
{
    [Fact]
    public void 物理键_解析与转文本往返()
    {
        (string 文本, PhysicalKey 键, 枚举_修饰键组合 修饰键)[] 各例 =
        {
            ("W", PhysicalKey.W, 枚举_修饰键组合.无),
            ("Shift+W", PhysicalKey.W, 枚举_修饰键组合.Shift),
            ("Ctrl+Alt+K", PhysicalKey.K, 枚举_修饰键组合.Ctrl | 枚举_修饰键组合.Alt),
        };

        foreach (var 例 in 各例)
        {
            Assert.True(输入绑定.若可解析(例.文本), 例.文本);

            var 绑定 = 输入绑定.解析(例.文本);
            Assert.Equal(枚举_输入来源.物理键, 绑定.来源);
            Assert.Equal(例.键, 绑定.物理键);
            Assert.Equal(例.修饰键, 绑定.修饰键);
            Assert.Equal(例.文本, 绑定.转文本());
            Assert.Equal(例.文本, 绑定.ToString());
        }
    }

    [Fact]
    public void 鼠标键与滚轮_解析与转文本往返()
    {
        Assert.Equal("鼠标中键", 输入绑定.鼠标键绑定(枚举_鼠标键.中键).转文本());
        Assert.Equal("鼠标右键", 输入绑定.鼠标键绑定(枚举_鼠标键.右键).转文本());
        Assert.Equal("滚轮上", 输入绑定.滚轮绑定(枚举_滚轮方向.上).转文本());
        Assert.Equal("滚轮下", 输入绑定.滚轮绑定(枚举_滚轮方向.下).转文本());

        var 中键 = 输入绑定.解析("鼠标中键");
        Assert.Equal(枚举_输入来源.鼠标键, 中键.来源);
        Assert.Equal(枚举_鼠标键.中键, 中键.鼠标键);
        Assert.Equal(枚举_修饰键组合.无, 中键.修饰键);

        var 右键 = 输入绑定.解析("鼠标右键");
        Assert.Equal(枚举_输入来源.鼠标键, 右键.来源);
        Assert.Equal(枚举_鼠标键.右键, 右键.鼠标键);

        var 滚轮 = 输入绑定.解析("滚轮上");
        Assert.Equal(枚举_输入来源.滚轮, 滚轮.来源);
        Assert.Equal(枚举_滚轮方向.上, 滚轮.滚轮方向);

        Assert.Equal(枚举_滚轮方向.下, 输入绑定.解析("滚轮下").滚轮方向);
    }

    [Fact]
    public void 非法文本_若可解析为假且解析抛FormatException()
    {
        string?[] 各例 = { "", "   ", null, "鼠标左键", "不存在的键", "Ctrl+", "+W", "Ctrl+Ctrl+W" };

        foreach (string? 文本 in 各例)
        {
            Assert.False(输入绑定.若可解析(文本));
            Assert.Throws<FormatException>(() => 输入绑定.解析(文本!));
        }
    }

    [Fact]
    public void 相等与哈希_同键同修饰相等且改修饰不相等()
    {
        var 甲 = 输入绑定.物理键绑定(PhysicalKey.W, 枚举_修饰键组合.Shift);
        var 乙 = 输入绑定.解析("Shift+W");
        var 丙 = 输入绑定.物理键绑定(PhysicalKey.W);

        Assert.Equal(甲, 乙);
        Assert.Equal(甲.GetHashCode(), 乙.GetHashCode());
        Assert.True(甲.Equals((object)乙));
        Assert.NotEqual(甲, 丙);

        var 集合 = new HashSet<输入绑定> { 甲, 乙, 丙 };
        Assert.Equal(2, 集合.Count);
    }

    [Fact]
    public void 动作与上下文_默认值与校验()
    {
        var 长按动作 = 输入动作.长按("视图_帧选", "输入.视图_帧选", 400, false,
            输入绑定.鼠标键绑定(枚举_鼠标键.中键));
        Assert.Equal(枚举_触发方式.长按, 长按动作.触发方式);
        Assert.Equal(400, 长按动作.长按间隔毫秒);
        Assert.False(长按动作.若重复);
        Assert.False(长按动作.若在文本输入中生效);
        Assert.Single(长按动作.默认绑定);

        var 上下文 = new 输入上下文("建模", 10, new[] { 长按动作 });
        Assert.Equal("建模", 上下文.标识);
        Assert.Equal(10, 上下文.优先级);
        Assert.Single(上下文.动作集);

        Assert.Throws<ArgumentException>(() => 输入动作.抬起(" ", "输入.转义"));
        Assert.Throws<ArgumentException>(() => new 输入上下文(" ", 0, new[] { 长按动作 }));
        Assert.Throws<ArgumentException>(() => new 输入上下文("建模", 0, Array.Empty<输入动作>()));
    }

    [Fact]
    public void 存储_空字典回落到默认绑定()
    {
        var 动作 = 创建删除动作();
        var 字典 = new Dictionary<string, string>();

        IReadOnlyList<输入绑定> 绑定集 = 输入绑定存储.取绑定(动作, 字典);

        Assert.Equal(2, 绑定集.Count);
        Assert.Equal("Delete", 绑定集[0].转文本());
        Assert.Equal("X", 绑定集[1].转文本());
    }

    [Fact]
    public void 存储_保存为默认集合则字典不留条目()
    {
        var 动作 = 创建删除动作();
        var 字典 = new Dictionary<string, string> { [动作.标识] = "Shift+W" };

        输入绑定存储.保存绑定(动作, new[]
        {
            输入绑定.物理键绑定(PhysicalKey.X),
            输入绑定.物理键绑定(PhysicalKey.Delete),
        }, 字典);

        Assert.Empty(字典);
        Assert.Equal(2, 输入绑定存储.取绑定(动作, 字典).Count);
    }

    [Fact]
    public void 存储_保存为非默认集合则写入并回读()
    {
        var 动作 = 创建删除动作();
        var 字典 = new Dictionary<string, string>();

        输入绑定存储.保存绑定(动作, new[] { 输入绑定.物理键绑定(PhysicalKey.X) }, 字典);

        Assert.Equal("X", 字典[动作.标识]);

        IReadOnlyList<输入绑定> 绑定集 = 输入绑定存储.取绑定(动作, 字典);
        Assert.Single(绑定集);
        Assert.Equal("X", 绑定集[0].转文本());
    }

    [Fact]
    public void 存储_未知动作标识保存后仍保留()
    {
        var 字典 = new Dictionary<string, string> { ["已卸载的动作"] = "Shift+Q" };

        输入绑定存储.保存绑定(创建删除动作(), new[]
        {
            输入绑定.物理键绑定(PhysicalKey.Delete),
            输入绑定.物理键绑定(PhysicalKey.X),
        }, 字典);

        Assert.Equal("Shift+Q", 字典["已卸载的动作"]);
        Assert.Single(字典);
    }

    [Fact]
    public void 存储_坏条目跳过且其余生效()
    {
        var 动作 = 创建删除动作();
        var 字典 = new Dictionary<string, string> { [动作.标识] = "X;这不是键" };

        IReadOnlyList<输入绑定> 绑定集 = 输入绑定存储.取绑定(动作, 字典);

        Assert.Single(绑定集);
        Assert.Equal("X", 绑定集[0].转文本());
    }

    private static 输入动作 创建删除动作()
    {
        return 输入动作.按下("编辑_删除", "输入.编辑_删除",
            输入绑定.物理键绑定(PhysicalKey.Delete),
            输入绑定.物理键绑定(PhysicalKey.X));
    }
}
