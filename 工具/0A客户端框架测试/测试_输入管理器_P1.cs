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
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.输入系统;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 《输入管理器》P1 headless 回归：捕获态（按键 / 鼠标中键 / 滚轮 / Esc / 释放与卸载取消）、
/// 槽位级改绑与整体替换、冲突拒绝与交换、上下文栈与切换事件、视图定位器接入
/// <para>每个用例结束时统一 输入管理器.重置() 与 输入管理器.卸载(窗口)，用例之间互不影响</para>
/// </summary>
public class 测试_输入管理器_P1
{
    [AvaloniaFact]
    public void 捕获_按键回调收到绑定且动作不触发()
    {
        using var 记录器 = new 事件记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_捕获W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_捕获", 10, 动作);

            bool? 事件已处理 = null;
            窗口.AddHandler(InputElement.KeyDownEvent, (发送者, 参数) => 事件已处理 = 参数.Handled, RoutingStrategies.Bubble, true);

            输入绑定? 捕获结果 = null;
            int 回调次数 = 0;

            using (输入管理器.推入捕获(绑定 =>
                   {
                       捕获结果 = 绑定;
                       回调次数++;
                   }))
            {
                Assert.True(输入管理器.若捕获);

                窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();

                Assert.True(事件已处理);
                Assert.False(输入管理器.若捕获);
            }

            Assert.Equal(1, 回调次数);
            Assert.True(捕获结果.HasValue);
            Assert.Equal("W", 捕获结果!.Value.转文本());
            Assert.Empty(记录器.动作触发);
            Assert.False(输入管理器.若按下("测试动作_捕获W"));

            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 捕获_按Esc回调收到空()
    {
        using var 记录器 = new 事件记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_捕获Esc", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.Escape));
            注册并激活("测试上下文_捕获Esc", 10, 动作);

            输入绑定? 捕获结果 = 输入绑定.物理键绑定(PhysicalKey.Q);
            int 回调次数 = 0;

            using (输入管理器.推入捕获(绑定 =>
                   {
                       捕获结果 = 绑定;
                       回调次数++;
                   }))
            {
                窗口.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(1, 回调次数);
                Assert.False(捕获结果.HasValue);
                Assert.False(输入管理器.若捕获);
            }

            Assert.Equal(1, 回调次数);
            Assert.Empty(记录器.动作触发);

            窗口.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 捕获_释放与卸载都取消且只回调一次()
    {
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            输入绑定? 释放结果 = 输入绑定.物理键绑定(PhysicalKey.Q);
            int 释放次数 = 0;

            var 令牌 = 输入管理器.推入捕获(绑定 =>
            {
                释放结果 = 绑定;
                释放次数++;
            });

            Assert.True(输入管理器.若捕获);

            令牌.Dispose();
            Assert.False(释放结果.HasValue);
            Assert.Equal(1, 释放次数);
            Assert.False(输入管理器.若捕获);

            令牌.Dispose();
            Assert.Equal(1, 释放次数);

            输入绑定? 卸载结果 = 输入绑定.物理键绑定(PhysicalKey.Q);
            输入管理器.推入捕获(绑定 => 卸载结果 = 绑定);
            Assert.True(输入管理器.若捕获);

            输入管理器.卸载(窗口);
            Assert.False(卸载结果.HasValue);
            Assert.False(输入管理器.若捕获);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 捕获_鼠标中键与滚轮也被消费()
    {
        using var 记录器 = new 事件记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 中键动作 = 输入动作.按下("测试动作_捕获中键", "输入.测试动作",
                输入绑定.鼠标键绑定(枚举_鼠标键.中键));
            var 滚轮动作 = 输入动作.按下("测试动作_捕获滚轮", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_捕获指针", 10, 中键动作, 滚轮动作);

            var 位置 = new Point(120, 120);

            输入绑定? 鼠标结果 = null;
            using (输入管理器.推入捕获(绑定 => 鼠标结果 = 绑定))
            {
                窗口.MouseDown(位置, MouseButton.Middle, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
            }

            Assert.True(鼠标结果.HasValue);
            Assert.Equal("鼠标中键", 鼠标结果!.Value.转文本());
            窗口.MouseUp(位置, MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            输入绑定? 滚轮结果 = null;
            using (输入管理器.推入捕获(绑定 => 滚轮结果 = 绑定))
            {
                窗口.MouseWheel(位置, new Vector(0, 1), RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
            }

            Assert.True(滚轮结果.HasValue);
            Assert.Equal("滚轮上", 滚轮结果!.Value.转文本());
            Assert.Empty(记录器.动作触发);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 捕获_嵌套时只有最内层收到按键()
    {
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            输入绑定? 外层结果 = null;
            输入绑定? 内层结果 = null;

            using (输入管理器.推入捕获(绑定 => 外层结果 = 绑定))
            {
                using (输入管理器.推入捕获(绑定 => 内层结果 = 绑定))
                {
                    Assert.True(输入管理器.若捕获);

                    窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);

                    Assert.True(内层结果.HasValue);
                    Assert.Equal("W", 内层结果!.Value.转文本());
                    Assert.False(外层结果.HasValue);
                    Assert.True(输入管理器.若捕获);

                    窗口.KeyPressQwerty(PhysicalKey.Q, RawInputModifiers.Shift);
                    Dispatcher.UIThread.RunJobs();
                    窗口.KeyReleaseQwerty(PhysicalKey.Q, RawInputModifiers.Shift);
                }
            }

            Assert.True(外层结果.HasValue);
            Assert.Equal("Shift+Q", 外层结果!.Value.转文本());
            Assert.False(输入管理器.若捕获);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 改绑槽位_取绑定与索引一致且旧键失效()
    {
        using var 记录器 = new 事件记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 动作 = 输入动作.按下("测试动作_槽位", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W), 输入绑定.物理键绑定(PhysicalKey.Q));
            注册并激活("测试上下文_槽位", 10, 动作);

            var 结果 = 输入管理器.改绑槽位("测试动作_槽位", 1, 输入绑定.物理键绑定(PhysicalKey.X));

            Assert.True(结果.若成功);
            Assert.Single(记录器.绑定更新);
            Assert.Equal("测试动作_槽位", 记录器.绑定更新[0]);

            var 绑定集 = 输入管理器.取绑定("测试动作_槽位");
            Assert.Equal(2, 绑定集.Count);
            Assert.Equal("W", 绑定集[0].转文本());
            Assert.Equal("X", 绑定集[1].转文本());

            窗口.KeyPressQwerty(PhysicalKey.X, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);
            Assert.Equal("X", 记录器.动作触发[0].绑定.转文本());
            窗口.KeyReleaseQwerty(PhysicalKey.X, RawInputModifiers.None);

            窗口.KeyPressQwerty(PhysicalKey.Q, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);
            窗口.KeyReleaseQwerty(PhysicalKey.Q, RawInputModifiers.None);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, 记录器.动作触发.Count);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);

            var 越界结果 = 输入管理器.改绑槽位("测试动作_槽位", 5, 输入绑定.物理键绑定(PhysicalKey.R));
            Assert.False(越界结果.若成功);
            Assert.Contains("越界", 越界结果.说明);

            var 未注册结果 = 输入管理器.改绑槽位("测试动作_从未注册", 0, 输入绑定.物理键绑定(PhysicalKey.R));
            Assert.False(未注册结果.若成功);
            Assert.Null(未注册结果.冲突动作标识);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 追加与移除绑定_条数与顺序正确()
    {
        using var 记录器 = new 事件记录器();
        try
        {
            var 动作 = 输入动作.按下("测试动作_追加", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_追加", 10, 动作);

            Assert.True(输入管理器.追加绑定("测试动作_追加", 输入绑定.物理键绑定(PhysicalKey.E)).若成功);
            Assert.True(输入管理器.追加绑定("测试动作_追加", 输入绑定.物理键绑定(PhysicalKey.R)).若成功);

            var 追加后 = 输入管理器.取绑定("测试动作_追加");
            Assert.Equal(3, 追加后.Count);
            Assert.Equal("W", 追加后[0].转文本());
            Assert.Equal("E", 追加后[1].转文本());
            Assert.Equal("R", 追加后[2].转文本());

            Assert.True(输入管理器.移除绑定("测试动作_追加", 1).若成功);

            var 移除后 = 输入管理器.取绑定("测试动作_追加");
            Assert.Equal(2, 移除后.Count);
            Assert.Equal("W", 移除后[0].转文本());
            Assert.Equal("R", 移除后[1].转文本());

            var 越界结果 = 输入管理器.移除绑定("测试动作_追加", 9);
            Assert.False(越界结果.若成功);
            Assert.Contains("越界", 越界结果.说明);

            Assert.True(输入管理器.移除绑定("测试动作_追加", 1).若成功);
            Assert.Single(输入管理器.取绑定("测试动作_追加"));

            var 最后一个结果 = 输入管理器.移除绑定("测试动作_追加", 0);
            Assert.False(最后一个结果.若成功);
            Assert.Single(输入管理器.取绑定("测试动作_追加"));

            var 空集结果 = 输入管理器.替换绑定集("测试动作_追加", Array.Empty<输入绑定>());
            Assert.False(空集结果.若成功);
            Assert.Equal(4, 记录器.绑定更新.Count);
        }
        finally
        {
            输入管理器.重置();
        }
    }

    [AvaloniaFact]
    public void 冲突拒绝_返回冲突标识且绑定不变()
    {
        using var 记录器 = new 事件记录器();
        try
        {
            var 甲动作 = 输入动作.按下("测试动作_拒绝甲", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 乙动作 = 输入动作.按下("测试动作_拒绝乙", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.E));
            注册并激活("测试上下文_拒绝", 10, 甲动作, 乙动作);

            Assert.Equal(枚举_冲突策略.拒绝, 输入管理器.冲突策略);

            var 槽位结果 = 输入管理器.改绑槽位("测试动作_拒绝乙", 0, 输入绑定.物理键绑定(PhysicalKey.W));

            Assert.False(槽位结果.若成功);
            Assert.Equal("测试动作_拒绝甲", 槽位结果.冲突动作标识);
            Assert.NotEmpty(槽位结果.说明);

            var 追加结果 = 输入管理器.追加绑定("测试动作_拒绝乙", 输入绑定.物理键绑定(PhysicalKey.W));

            Assert.False(追加结果.若成功);
            Assert.Equal("测试动作_拒绝甲", 追加结果.冲突动作标识);

            var 替换结果 = 输入管理器.替换绑定集("测试动作_拒绝乙", new[] { 输入绑定.物理键绑定(PhysicalKey.W) });

            Assert.False(替换结果.若成功);
            Assert.Equal("测试动作_拒绝甲", 替换结果.冲突动作标识);

            Assert.Equal("E", 输入管理器.取绑定("测试动作_拒绝乙")[0].转文本());
            Assert.Equal("W", 输入管理器.取绑定("测试动作_拒绝甲")[0].转文本());
            Assert.Empty(记录器.绑定更新);
        }
        finally
        {
            输入管理器.重置();
        }
    }

    [AvaloniaFact]
    public void 冲突交换_两动作绑定互换()
    {
        using var 记录器 = new 事件记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 甲动作 = 输入动作.按下("测试动作_交换甲", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 乙动作 = 输入动作.按下("测试动作_交换乙", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.E));
            注册并激活("测试上下文_交换", 10, 甲动作, 乙动作);

            输入管理器.设置冲突策略(枚举_冲突策略.交换);
            Assert.Equal(枚举_冲突策略.交换, 输入管理器.冲突策略);

            var 结果 = 输入管理器.改绑槽位("测试动作_交换乙", 0, 输入绑定.物理键绑定(PhysicalKey.W));

            Assert.True(结果.若成功);
            Assert.Null(结果.冲突动作标识);
            Assert.Equal("W", 输入管理器.取绑定("测试动作_交换乙")[0].转文本());
            Assert.Equal("E", 输入管理器.取绑定("测试动作_交换甲")[0].转文本());
            Assert.Equal(2, 记录器.绑定更新.Count);
            Assert.Contains("测试动作_交换甲", 记录器.绑定更新);
            Assert.Contains("测试动作_交换乙", 记录器.绑定更新);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_交换乙", 记录器.动作触发[0].动作.标识);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);

            窗口.KeyPressQwerty(PhysicalKey.E, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, 记录器.动作触发.Count);
            Assert.Equal("测试动作_交换甲", 记录器.动作触发[1].动作.标识);
            窗口.KeyReleaseQwerty(PhysicalKey.E, RawInputModifiers.None);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 冲突交换_追加时对方该绑定被移除()
    {
        using var 记录器 = new 事件记录器();
        try
        {
            var 甲动作 = 输入动作.按下("测试动作_交换移甲", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W), 输入绑定.物理键绑定(PhysicalKey.Q));
            var 乙动作 = 输入动作.按下("测试动作_交换移乙", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.R));
            注册并激活("测试上下文_交换移除", 10, 甲动作, 乙动作);

            输入管理器.设置冲突策略(枚举_冲突策略.交换);

            var 结果 = 输入管理器.追加绑定("测试动作_交换移乙", 输入绑定.物理键绑定(PhysicalKey.W));

            Assert.True(结果.若成功);

            var 甲绑定集 = 输入管理器.取绑定("测试动作_交换移甲");
            Assert.Single(甲绑定集);
            Assert.Equal("Q", 甲绑定集[0].转文本());

            var 乙绑定集 = 输入管理器.取绑定("测试动作_交换移乙");
            Assert.Equal(2, 乙绑定集.Count);
            Assert.Equal("R", 乙绑定集[0].转文本());
            Assert.Equal("W", 乙绑定集[1].转文本());
            Assert.Equal(2, 记录器.绑定更新.Count);
        }
        finally
        {
            输入管理器.重置();
        }
    }

    [AvaloniaFact]
    public void 上下文栈_推入弹出切换当前上下文并广播()
    {
        using var 记录器 = new 事件记录器();
        Window? 窗口 = null;
        try
        {
            窗口 = 创建窗口(new Panel());
            输入管理器.安装(窗口);

            var 甲动作 = 输入动作.按下("测试动作_栈甲W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 乙动作 = 输入动作.按下("测试动作_栈乙E", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.E));
            输入管理器.注册上下文(new 输入上下文("测试上下文_栈甲", 10, new[] { 甲动作 }));
            输入管理器.注册上下文(new 输入上下文("测试上下文_栈乙", 20, new[] { 乙动作 }));

            Assert.Equal(string.Empty, 输入管理器.当前上下文标识);
            Assert.Equal(0, 输入管理器.上下文栈深度);

            输入阻断 甲令牌 = 输入管理器.推入上下文("测试上下文_栈甲", "测试_甲页面");

            Assert.Equal("测试上下文_栈甲", 输入管理器.当前上下文标识);
            Assert.Equal(1, 输入管理器.上下文栈深度);
            Assert.Equal(new[] { "测试上下文_栈甲" }, 输入管理器.上下文栈);
            Assert.Equal(new[] { "测试上下文_栈甲" }, 记录器.上下文切换);

            输入阻断 乙令牌 = 输入管理器.推入上下文("测试上下文_栈乙", "测试_乙页面");

            Assert.Equal("测试上下文_栈乙", 输入管理器.当前上下文标识);
            Assert.Equal(new[] { "测试上下文_栈甲", "测试上下文_栈乙" }, 输入管理器.上下文栈);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(记录器.动作触发);
            Assert.Equal("测试动作_栈甲W", 记录器.动作触发[0].动作.标识);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);

            窗口.KeyPressQwerty(PhysicalKey.E, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, 记录器.动作触发.Count);
            Assert.Equal("测试动作_栈乙E", 记录器.动作触发[1].动作.标识);
            窗口.KeyReleaseQwerty(PhysicalKey.E, RawInputModifiers.None);

            输入管理器.弹出上下文();

            Assert.Equal("测试上下文_栈甲", 输入管理器.当前上下文标识);
            Assert.Equal(1, 输入管理器.上下文栈深度);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(3, 记录器.动作触发.Count);
            Assert.Equal("测试动作_栈甲W", 记录器.动作触发[2].动作.标识);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);

            窗口.KeyPressQwerty(PhysicalKey.E, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(3, 记录器.动作触发.Count);
            窗口.KeyReleaseQwerty(PhysicalKey.E, RawInputModifiers.None);

            输入管理器.弹出上下文();

            Assert.Equal(string.Empty, 输入管理器.当前上下文标识);
            Assert.Equal(0, 输入管理器.上下文栈深度);
            Assert.Equal(new[] { "测试上下文_栈甲", "测试上下文_栈乙", "测试上下文_栈甲", string.Empty },
                记录器.上下文切换);

            窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(3, 记录器.动作触发.Count);
            窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);

            输入管理器.弹出上下文();
            Assert.Equal(string.Empty, 输入管理器.当前上下文标识);

            甲令牌.Dispose();
            乙令牌.Dispose();

            Assert.Equal(0, 输入管理器.上下文栈深度);
            Assert.Equal(4, 记录器.上下文切换.Count);
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public void 激活上下文_清空上下文栈()
    {
        try
        {
            var 甲动作 = 输入动作.按下("测试动作_清栈甲W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            var 乙动作 = 输入动作.按下("测试动作_清栈乙E", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.E));
            输入管理器.注册上下文(new 输入上下文("测试上下文_清栈甲", 10, new[] { 甲动作 }));
            输入管理器.注册上下文(new 输入上下文("测试上下文_清栈乙", 20, new[] { 乙动作 }));

            using var 甲令牌 = 输入管理器.推入上下文("测试上下文_清栈甲", "测试_甲页面");
            using var 乙令牌 = 输入管理器.推入上下文("测试上下文_清栈乙", "测试_乙页面");

            Assert.Equal(2, 输入管理器.上下文栈深度);

            输入管理器.激活上下文("测试上下文_清栈甲");

            Assert.Equal("测试上下文_清栈甲", 输入管理器.当前上下文标识);
            Assert.Equal(1, 输入管理器.上下文栈深度);

            输入管理器.注销上下文("测试上下文_清栈甲");

            Assert.Equal(string.Empty, 输入管理器.当前上下文标识);
            Assert.Equal(0, 输入管理器.上下文栈深度);
        }
        finally
        {
            输入管理器.重置();
        }
    }

    [AvaloniaFact]
    public void 视图定位器_声明输入上下文的页面切换后自动推弹()
    {
        try
        {
            var 动作 = 输入动作.按下("测试动作_定位器W", "输入.测试动作", 输入绑定.物理键绑定(PhysicalKey.W));
            输入管理器.注册上下文(new 输入上下文("测试上下文_定位器", 10, new[] { 动作 }));

            视图定位器.注册模型与视图(typeof(测试上下文视图模型), typeof(Panel));
            视图定位器.注册模型与视图(typeof(无上下文视图模型), typeof(Panel));

            var 定位器 = new 视图定位器();

            Assert.NotNull(定位器.Build(new 测试上下文视图模型()));
            Assert.Equal("测试上下文_定位器", 输入管理器.当前上下文标识);
            Assert.Equal(1, 输入管理器.上下文栈深度);

            Assert.NotNull(定位器.Build(new 测试上下文视图模型()));
            Assert.Equal(1, 输入管理器.上下文栈深度);

            Assert.NotNull(定位器.Build(new 无上下文视图模型()));
            Assert.Equal(string.Empty, 输入管理器.当前上下文标识);
            Assert.Equal(0, 输入管理器.上下文栈深度);

            Assert.NotNull(定位器.Build(new 测试上下文视图模型()));
            Assert.Equal("测试上下文_定位器", 输入管理器.当前上下文标识);

            Assert.Null(定位器.Build(null));
            Assert.Equal(string.Empty, 输入管理器.当前上下文标识);
            Assert.Equal(0, 输入管理器.上下文栈深度);
        }
        finally
        {
            输入管理器.重置();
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

    /// <summary>声明输入上下文的测试视图模型</summary>
    private sealed class 测试上下文视图模型 : 接口_声明输入上下文
    {
        public string 输入上下文标识 => "测试上下文_定位器";
    }

    /// <summary>不声明输入上下文的测试视图模型</summary>
    private sealed class 无上下文视图模型
    {
    }

    /// <summary>动作触发、绑定更新与上下文切换的收集器（订阅与退订成对，用例之间不串味）</summary>
    private sealed class 事件记录器 : IDisposable
    {
        public List<输入动作触发参数> 动作触发 { get; } = new();

        public List<string> 绑定更新 { get; } = new();

        public List<string> 上下文切换 { get; } = new();

        public 事件记录器()
        {
            输入管理器.当动作触发后事件.订阅(当动作触发);
            输入管理器.当绑定更新后事件.订阅(当绑定更新);
            输入管理器.当上下文切换后事件.订阅(当上下文切换);
        }

        public void Dispose()
        {
            输入管理器.当动作触发后事件.退订(当动作触发);
            输入管理器.当绑定更新后事件.退订(当绑定更新);
            输入管理器.当上下文切换后事件.退订(当上下文切换);
        }

        private void 当动作触发(输入动作触发参数 参数)
        {
            动作触发.Add(参数);
        }

        private void 当绑定更新(string 动作标识)
        {
            绑定更新.Add(动作标识);
        }

        private void 当上下文切换(string 上下文标识)
        {
            上下文切换.Add(上下文标识);
        }
    }
}
