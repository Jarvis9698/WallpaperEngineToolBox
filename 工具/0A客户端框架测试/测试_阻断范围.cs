using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Irihi.Avalonia.Shared.Contracts;
using Ursa.Controls;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.输入系统;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 阻断范围回归：阻断＝让范围内的输入无效（既不触发动作，也不继续传递）
/// <para>三种范围模式 × 指针 / 键盘：指针按事件源判定归属，键盘按当前焦点判定归属，焦点为空视为不在任何子树内</para>
/// <para>多个令牌取并集（任一令牌判为阻断即阻断），捕获态优先于阻断；每个用例结束时统一重置并卸载窗口</para>
/// </summary>
public class 测试_阻断范围
{
    /// <summary>宿主范围的弹层宿主标识（每个用例独占一个，避免与 Ursa 的宿主登记串味）</summary>
    private const string 宿主范围标识 = "测试弹层宿主_宿主范围";

    /// <summary>内容范围的弹层宿主标识</summary>
    private const string 内容范围标识 = "测试弹层宿主_内容范围";

    [AvaloniaFact]
    public void 范围内阻断_命中阻断区滚轮不触发且被吞_命中放行区照常触发()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_范围内滚轮上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_范围内滚轮", 10, 动作);

            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口, InputElement.PointerWheelChangedEvent);

            using (输入管理器.推入阻断("测试阻断_范围内", 枚举_阻断范围.范围内, 场景.阻断区))
            {
                Assert.True(输入管理器.若阻断);

                场景.滚轮(场景.阻断区位置);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
                Assert.True(顶层探针.若已消费);

                顶层探针.重置();
                场景.滚轮(场景.放行区位置);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.Equal("测试动作_范围内滚轮上", 记录器.动作触发[0].动作.标识);
                Assert.True(顶层探针.若已收到);
                Assert.False(顶层探针.若已消费);
            }

            Assert.False(输入管理器.若阻断);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 范围外阻断_命中放行区滚轮照常触发_命中阻断区被吞()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_范围外滚轮上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_范围外滚轮", 10, 动作);

            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口, InputElement.PointerWheelChangedEvent);

            using (输入管理器.推入阻断("测试阻断_范围外", 枚举_阻断范围.范围外, 场景.放行区))
            {
                场景.滚轮(场景.放行区位置);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
                Assert.False(顶层探针.若已消费);

                顶层探针.重置();
                场景.滚轮(场景.阻断区位置);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
                Assert.True(顶层探针.若已消费);
            }
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 全部阻断_键盘任意焦点都不触发且被吞()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_全部阻断W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_全部阻断", 10, 动作);

            var 顶层探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            using (输入管理器.推入阻断("测试阻断_全部"))
            {
                Assert.True(场景.阻断区按钮!.Focus());
                Dispatcher.UIThread.RunJobs();

                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
                Assert.True(顶层探针.若已消费);
                场景.松键(PhysicalKey.W);

                Assert.True(场景.放行区按钮!.Focus());
                Dispatcher.UIThread.RunJobs();
                顶层探针.重置();

                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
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
    public void 范围外阻断_键盘按焦点判定_焦点在放行区照常触发_焦点在阻断区被吞()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_范围外焦点W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_范围外焦点", 10, 动作);

            var 顶层探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            using (输入管理器.推入阻断("测试阻断_范围外焦点", 枚举_阻断范围.范围外, 场景.放行区))
            {
                Assert.True(场景.放行区按钮!.Focus());
                Dispatcher.UIThread.RunJobs();

                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();
                场景.松键(PhysicalKey.W);

                Assert.Single(记录器.动作触发);
                Assert.Equal("测试动作_范围外焦点W", 记录器.动作触发[0].动作.标识);

                Assert.True(场景.阻断区按钮!.Focus());
                Dispatcher.UIThread.RunJobs();
                顶层探针.重置();

                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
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
    public void 键盘无焦点_范围内不阻断_范围外阻断()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景(若含按钮: false);
            Assert.Null(场景.窗口.FocusManager?.GetFocusedElement());
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_无焦点W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_无焦点", 10, 动作);

            var 顶层探针 = new 事件探针<KeyEventArgs>(场景.窗口, InputElement.KeyDownEvent);

            using (输入管理器.推入阻断("测试阻断_无焦点范围内", 枚举_阻断范围.范围内, 场景.阻断区))
            {
                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();
                场景.松键(PhysicalKey.W);

                Assert.Single(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
                Assert.True(顶层探针.若已消费);
            }

            顶层探针.重置();

            using (输入管理器.推入阻断("测试阻断_无焦点范围外", 枚举_阻断范围.范围外, 场景.放行区))
            {
                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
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
    public void 令牌释放后恢复_不再阻断()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_释放恢复上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_释放恢复", 10, 动作);

            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口, InputElement.PointerWheelChangedEvent);

            输入阻断 令牌 = 输入管理器.推入阻断("测试阻断_释放恢复", 枚举_阻断范围.范围内, 场景.阻断区);

            场景.滚轮(场景.阻断区位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(记录器.动作触发);
            Assert.True(顶层探针.若已消费);

            令牌.Dispose();
            令牌.Dispose();
            Assert.False(输入管理器.若阻断);
            Assert.True(令牌.若已解除);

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
    public void 多个令牌取并集_范围层释放后仍被全局层阻断()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_并集上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_并集", 10, 动作);

            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口, InputElement.PointerWheelChangedEvent);

            using (输入管理器.推入阻断("测试阻断_并集_全局"))
            {
                输入阻断 范围令牌 = 输入管理器.推入阻断("测试阻断_并集_范围内", 枚举_阻断范围.范围内, 场景.阻断区);

                场景.滚轮(场景.阻断区位置);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.True(顶层探针.若已消费);

                范围令牌.Dispose();
                顶层探针.重置();

                场景.滚轮(场景.阻断区位置);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.True(顶层探针.若已收到);
                Assert.True(顶层探针.若已消费);
            }

            Assert.False(输入管理器.若阻断);

            顶层探针.重置();
            场景.滚轮(场景.阻断区位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.False(顶层探针.若已消费);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 捕获优先于阻断_捕获期间按键交给捕获回调()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_捕获优先W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_捕获优先", 10, 动作);

            输入绑定? 捕获结果 = null;

            using (输入管理器.推入阻断("测试阻断_捕获优先"))
            using (输入管理器.推入捕获(绑定 => 捕获结果 = 绑定))
            {
                Assert.True(场景.阻断区按钮!.Focus());
                Dispatcher.UIThread.RunJobs();

                场景.按键(PhysicalKey.W);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.NotNull(捕获结果);
                Assert.Equal("W", 捕获结果!.Value.转文本());
            }
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public void 阻断期间动作不触发且控件收不到事件()
    {
        using var 记录器 = new 触发记录器();
        分区场景? 场景 = null;
        try
        {
            场景 = new 分区场景();
            输入管理器.安装(场景.窗口);

            var 动作 = 输入动作.按下("测试动作_收不到事件上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_收不到事件", 10, 动作);
            var 控件探针 = new 事件探针<PointerWheelEventArgs>(场景.阻断区,
                InputElement.PointerWheelChangedEvent, 若含已处理: false);
            var 顶层探针 = new 事件探针<PointerWheelEventArgs>(场景.窗口,
                InputElement.PointerWheelChangedEvent);

            using (输入管理器.推入阻断("测试阻断_收不到事件", 枚举_阻断范围.范围内, 场景.阻断区))
            {
                场景.滚轮(场景.阻断区按钮位置);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.False(控件探针.若已收到);
                Assert.True(顶层探针.若已收到);
                Assert.True(顶层探针.若已消费);
            }

            控件探针.重置();
            顶层探针.重置();

            场景.滚轮(场景.阻断区按钮位置);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(记录器.动作触发);
            Assert.True(控件探针.若已收到);
            Assert.False(控件探针.若已消费);
        }
        finally
        {
            收尾(场景?.窗口);
        }
    }

    [AvaloniaFact]
    public async Task 以弹层宿主为范围_遮罩与弹层可交互而主内容被阻断()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            var 主内容按钮 = new Button { Content = "主内容", Width = 80, Height = 40 };
            var 主内容 = new Border
            {
                Background = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Child = 主内容按钮,
            };
            var 宿主 = new OverlayDialogHost { HostId = 宿主范围标识, IsAnimationDisabled = true };
            var 网格 = new Grid { Children = { 主内容, 宿主 } };

            窗口 = new Window { Width = 320, Height = 240, Content = 网格 };
            窗口.Styles.Add(new Semi.Avalonia.SemiTheme());
            窗口.Show();
            Dispatcher.UIThread.RunJobs();

            输入管理器.安装(窗口);

            var 滚轮动作 = 输入动作.按下("测试动作_宿主范围上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            var 按键动作 = 输入动作.按下("测试动作_宿主范围W", "输入.测试动作",
                输入绑定.物理键绑定(PhysicalKey.W));
            注册并激活("测试上下文_宿主范围", 10, 滚轮动作, 按键动作);

            var 滚轮探针 = new 事件探针<PointerWheelEventArgs>(窗口, InputElement.PointerWheelChangedEvent);
            var 键盘探针 = new 事件探针<KeyEventArgs>(窗口, InputElement.KeyDownEvent);
            var 遮罩探针 = new 事件探针<PointerReleasedEventArgs>(窗口, InputElement.PointerReleasedEvent);

            OverlayDialogHost? 弹层宿主 = 弹层宿主定位.取(宿主范围标识, 窗口);
            Assert.NotNull(弹层宿主);

            using (输入管理器.推入阻断("测试阻断_宿主范围", 枚举_阻断范围.范围外, 弹层宿主))
            {
                抛出滚轮(主内容, 窗口);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.True(滚轮探针.若已收到);
                Assert.True(滚轮探针.若已消费);

                var 模型 = new 测试弹层模型();
                Task<object?> 任务 = 弹出_异步(创建弹层视图(), 模型, 宿主范围标识);

                await 确认弹层仍在_异步(任务);
                Assert.False(任务.IsCompleted);
                Assert.Equal(0, 模型.请求关闭次数);

                Interactive? 遮罩 = 取遮罩(弹层宿主);
                Assert.NotNull(遮罩);

                滚轮探针.重置();
                抛出滚轮(遮罩, 窗口);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.Equal("测试动作_宿主范围上", 记录器.动作触发[0].动作.标识);
                Assert.True(滚轮探针.若已收到);
                Assert.False(滚轮探针.若已消费);

                Assert.True(主内容按钮.Focus());
                Dispatcher.UIThread.RunJobs();

                窗口.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();

                Assert.Single(记录器.动作触发);
                Assert.True(键盘探针.若已收到);
                Assert.True(键盘探针.若已消费);
                窗口.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.None);

                点遮罩(遮罩, 弹层宿主);
                await 等待弹层结束_异步(任务);

                Assert.True(任务.IsCompleted);
                Assert.Equal(1, 模型.请求关闭次数);
                Assert.True(遮罩探针.若已收到);
                Assert.False(遮罩探针.若已消费);
            }
        }
        finally
        {
            收尾(窗口);
        }
    }

    [AvaloniaFact]
    public async Task 以弹层内容为范围_遮罩上的滚轮被吞()
    {
        using var 记录器 = new 触发记录器();
        Window? 窗口 = null;
        try
        {
            var 弹层视图 = 创建弹层视图();
            var 宿主 = new OverlayDialogHost { HostId = 内容范围标识, IsAnimationDisabled = true };
            var 网格 = new Grid { Children = { 宿主 } };

            窗口 = new Window { Width = 320, Height = 240, Content = 网格 };
            窗口.Styles.Add(new Semi.Avalonia.SemiTheme());
            窗口.Show();
            Dispatcher.UIThread.RunJobs();

            输入管理器.安装(窗口);

            var 滚轮动作 = 输入动作.按下("测试动作_内容范围上", "输入.测试动作",
                输入绑定.滚轮绑定(枚举_滚轮方向.上));
            注册并激活("测试上下文_内容范围", 10, 滚轮动作);

            var 滚轮探针 = new 事件探针<PointerWheelEventArgs>(窗口, InputElement.PointerWheelChangedEvent);

            OverlayDialogHost? 弹层宿主 = 弹层宿主定位.取(内容范围标识, 窗口);
            Assert.NotNull(弹层宿主);

            using (输入管理器.推入阻断("测试阻断_内容范围", 枚举_阻断范围.范围外, 弹层视图))
            {
                var 模型 = new 测试弹层模型();
                Task<object?> 任务 = 弹出_异步(弹层视图, 模型, 内容范围标识);

                await 确认弹层仍在_异步(任务);
                Assert.False(任务.IsCompleted);

                Interactive? 遮罩 = 取遮罩(弹层宿主);
                Assert.NotNull(遮罩);

                抛出滚轮(遮罩, 窗口);
                Dispatcher.UIThread.RunJobs();

                Assert.Empty(记录器.动作触发);
                Assert.True(滚轮探针.若已收到);
                Assert.True(滚轮探针.若已消费);
                Assert.False(任务.IsCompleted);

                模型.Close();
                await 等待弹层结束_异步(任务);

                Assert.True(任务.IsCompleted);
            }
        }
        finally
        {
            收尾(窗口);
        }
    }

    private static UserControl 创建弹层视图()
    {
        return new UserControl
        {
            Width = 160,
            Height = 80,
            Content = new Border
            {
                Background = Brushes.White,
                Child = new TextBlock { Text = "弹层内容" },
            },
        };
    }

    private static Task<object?> 弹出_异步(Control 视图, 测试弹层模型 模型, string 宿主标识)
    {
        Task<object?> 任务 = OverlayDialog.ShowCustomAsync<object?>(
            视图,
            模型,
            宿主标识,
            new OverlayDialogOptions
            {
                HorizontalAnchor = HorizontalPosition.Center,
                VerticalAnchor = VerticalPosition.Center,
                CanLightDismiss = true,
                CanDragMove = false,
                IsCloseButtonVisible = true,
                CanResize = false,
            },
            null);

        Dispatcher.UIThread.RunJobs();

        return 任务;
    }

    /// <summary>
    /// 点弹层遮罩：在遮罩上抛出一次左键抬起事件
    /// <para>headless 的命中测试不覆盖弹层遮罩，故直接对遮罩元素抛出路由事件，路由仍从顶层走 Tunnel 再回 Bubble</para>
    /// </summary>
    /// <param name="遮罩">弹层遮罩元素</param>
    /// <param name="根">事件的视觉根（顶层窗口）</param>
    private static void 点遮罩(Interactive 遮罩, Visual 根)
    {
        var 按钮属性 = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);

        遮罩.RaiseEvent(new PointerReleasedEventArgs(遮罩, 创建指针(), 根, new Point(8, 8), 0, 按钮属性,
            KeyModifiers.None, MouseButton.Left));
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>
    /// 在指定元素上抛出一次滚轮事件（headless 的命中测试不覆盖弹层遮罩，遮罩上的输入只能这样制造）
    /// </summary>
    /// <param name="目标">事件源元素</param>
    /// <param name="根">事件的视觉根（顶层窗口）</param>
    private static void 抛出滚轮(Interactive 目标, Visual 根)
    {
        var 按钮属性 = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other);

        目标.RaiseEvent(new PointerWheelEventArgs(目标, 创建指针(), 根, new Point(8, 8), 0, 按钮属性,
            KeyModifiers.None, new Vector(0, 1)));
    }

    private static Pointer 创建指针()
    {
        return new Pointer(1, PointerType.Mouse, true);
    }

    private static Interactive? 取遮罩(OverlayDialogHost 弹层宿主)
    {
        foreach (Visual 视觉 in 弹层宿主.GetVisualChildren())
        {
            if (视觉 is Interactive 交互 && 视觉.GetType().Name == "PureRectangle")
                return 交互;
        }

        return null;
    }

    /// <summary>
    /// 等弹层任务结束；结束与否仍由用例自己断言，本方法只负责把界面队列跑到条件成立
    /// </summary>
    /// <param name="任务">弹层返回的任务</param>
    private static Task 等待弹层结束_异步(Task 任务)
    {
        return 测试等待.直到异步(() => 任务.IsCompleted, "弹层任务已结束", () => 弹层诊断(任务));
    }

    /// <summary>
    /// 在观察期内持续跑界面队列，并确认弹层任务始终没有结束（「不该提前完成」这类反证用）
    /// </summary>
    /// <param name="任务">弹层返回的任务</param>
    private static Task 确认弹层仍在_异步(Task 任务)
    {
        return 测试等待.保持异步(() => !任务.IsCompleted, "弹层任务仍在等待且未被提前结束", () => 弹层诊断(任务), 500);
    }

    private static string 弹层诊断(Task 任务)
    {
        return $"任务状态={任务.Status}，已完成={任务.IsCompleted}，已取消={任务.IsCanceled}，已失败={任务.IsFaulted}";
    }

    private static void 注册并激活(string 上下文标识, int 优先级, params 输入动作[] 动作集)
    {
        输入管理器.注册上下文(new 输入上下文(上下文标识, 优先级, 动作集));
        输入管理器.激活上下文(上下文标识);
    }

    private static void 收尾(Window? 窗口)
    {
        输入管理器.重置();
        弹层宿主定位.清空();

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
        public 分区场景(bool 若含按钮 = true)
        {
            阻断区 = 创建区(若含按钮, "阻断区", out Button? 阻断按钮);
            放行区 = 创建区(若含按钮, "放行区", out Button? 放行按钮);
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

        /// <summary>阻断区内的按钮（场景不带按钮时为 null，用于「键盘无焦点」用例）</summary>
        public Button? 阻断区按钮 { get; }

        /// <summary>放行区内的按钮（场景不带按钮时为 null）</summary>
        public Button? 放行区按钮 { get; }

        /// <summary>阻断区面板空白处（避开按钮）</summary>
        public Point 阻断区位置 => new(80, 60);

        /// <summary>放行区面板空白处（避开按钮）</summary>
        public Point 放行区位置 => new(240, 60);

        /// <summary>阻断区按钮上的一点</summary>
        public Point 阻断区按钮位置 => new(40, 220);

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

        private static Border 创建区(bool 若含按钮, string 文本, out Button? 按钮)
        {
            按钮 = 若含按钮
                ? new Button
                {
                    Content = 文本,
                    Width = 80,
                    Height = 40,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Bottom,
                }
                : null;

            return new Border
            {
                Background = Brushes.Transparent,
                Child = 按钮,
            };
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

    /// <summary>测试弹层模型：只为《IDialogContext.关闭》提供请求关闭通道并记录请求次数</summary>
    private sealed class 测试弹层模型 : IDialogContext
    {
        /// <summary>弹层请求关闭的次数（点遮罩取消时由宿主触发）</summary>
        public int 请求关闭次数 { get; private set; }

        public event EventHandler<object?>? RequestClose;

        public void Close()
        {
            请求关闭次数++;
            RequestClose?.Invoke(this, null);
        }
    }

    /// <summary>动作触发与绑定更新的收集器（订阅与退订成对，用例之间不串味）</summary>
    private sealed class 触发记录器 : IDisposable
    {
        public 触发记录器()
        {
            输入管理器.当动作触发后事件.订阅(当动作触发);
            输入管理器.当绑定更新后事件.订阅(当绑定更新);
        }

        public List<输入动作触发参数> 动作触发 { get; } = new();

        public List<string> 绑定更新 { get; } = new();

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
