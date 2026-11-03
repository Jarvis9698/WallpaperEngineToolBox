using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.扩展.界面;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 《可选项》与《框架选项集》《选项列表》《选项下拉框》回归：
/// 标题随语言刷新、按值选中（含 null 值项）、切语言不丢选中态
/// </summary>
public class 测试_可选项
{
    private sealed class 文本收集器 : IObserver<string?>
    {
        public string? 最新 { get; private set; }

        public void OnCompleted() { }

        public void OnError(Exception 异常) { }

        public void OnNext(string? 值) => 最新 = 值;
    }

    /// <summary>
    /// 标题随语言刷新：切语言必须在界面线程上做，否则会跨线程写入其它用例遗留的本地化订阅（控件是线程亲和的）
    /// </summary>
    [AvaloniaFact]
    public void 标题随语言刷新()
    {
        本地化管理器.初始化();
        var 项 = new 可选项<string>(本地化键_框架.直接关闭, "值");
        var 收集器 = new 文本收集器();
        using (项.标题.Subscribe(收集器))
        {
            Assert.Equal("直接关闭", 收集器.最新);

            本地化管理器.切换语言(枚举_语言.英文);
            try
            {
                Assert.Equal("Close immediately", 收集器.最新);
            }
            finally
            {
                本地化管理器.切换语言(枚举_语言.中文);
            }

            Assert.Equal("直接关闭", 收集器.最新);
        }
    }

    private static string? 取当前标题(可选项 项)
    {
        var 收集器 = new 文本收集器();
        using (项.标题.Subscribe(收集器))
        {
        }

        return 收集器.最新;
    }

    [Fact]
    public void 框架选项集_三张表齐全()
    {
        Assert.Equal(3, 框架选项集.语言.Count);
        Assert.Equal(new[] { "中文", "English", "日本語" }, 框架选项集.语言.Select(项 => 取当前标题(项)));
        Assert.Equal(3, 框架选项集.关窗行为.Count);
        Assert.Equal(new[] { 枚举_关窗行为.每次询问, 枚举_关窗行为.直接关闭, 枚举_关窗行为.隐藏到托盘 }, 框架选项集.关窗行为.Select(项 => 项.值));
        Assert.Equal(3, 框架选项集.界面主题.Count);
        Assert.Null(框架选项集.界面主题[0].值);
        Assert.True(框架选项集.界面主题[1].值);
        Assert.False(框架选项集.界面主题[2].值);
    }

    [Fact]
    public void 按值_回读同一实例且支持null值项()
    {
        Assert.Same(框架选项集.关窗行为[1], 框架选项集.关窗行为.按值(枚举_关窗行为.直接关闭));
        Assert.Null(框架选项集.关窗行为.按值((枚举_关窗行为)99));
        Assert.Same(框架选项集.界面主题[0], 框架选项集.界面主题.按值(null));
    }

    [AvaloniaFact]
    public void 默认项模板_标题随语言刷新()
    {
        本地化管理器.初始化();
        本地化管理器.切换语言(枚举_语言.中文);

        var 项 = 框架选项集.关窗行为[0];
        var 文本 = (TextBlock)可选项选定器.创建默认项模板().Build(项)!;
        文本.DataContext = 项;
        var 窗口 = new Window { Content = 文本 };
        窗口.Show();
        Dispatcher.UIThread.RunJobs();

        测试等待.直到(() => 文本.Text == "每次询问", "默认项模板按中文显示标题", () => $"当前文本=<{文本.Text}>");
        Assert.Equal("每次询问", 文本.Text);

        本地化管理器.切换语言(枚举_语言.英文);
        try
        {
            Dispatcher.UIThread.RunJobs();
            测试等待.直到(() => 文本.Text == "Ask every time", "默认项模板的标题随语言切到英文",
                () => $"当前文本=<{文本.Text}>，当前语言={本地化管理器.当前语言}");
            Assert.Equal("Ask every time", 文本.Text);
        }
        finally
        {
            本地化管理器.切换语言(枚举_语言.中文);
            Dispatcher.UIThread.RunJobs();
        }

        测试等待.直到(() => 文本.Text == "每次询问", "默认项模板的标题随语言切回中文",
            () => $"当前文本=<{文本.Text}>，当前语言={本地化管理器.当前语言}");
        Assert.Equal("每次询问", 文本.Text);
        窗口.Close();
    }

    [AvaloniaFact]
    public void 选项列表_选中值双向()
    {
        var 列表 = new 选项列表 { ItemsSource = 框架选项集.关窗行为 };
        var 窗口 = new Window { Content = 列表 };
        窗口.Show();
        Dispatcher.UIThread.RunJobs();

        // 外部给值 → 选中项跟随（按值回读同一实例）
        列表.选中值 = 枚举_关窗行为.隐藏到托盘;
        Dispatcher.UIThread.RunJobs();
        Assert.Same(框架选项集.关窗行为[2], 列表.SelectedItem);

        // 选中项变化（等价用户点选）→ 值写回
        列表.SelectedItem = 框架选项集.关窗行为[0];
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(枚举_关窗行为.每次询问, 列表.选中值);

        // 表里没有的值 → 清空选中，不动值
        列表.选中值 = (枚举_关窗行为)99;
        Dispatcher.UIThread.RunJobs();
        Assert.Null(列表.SelectedItem);

        窗口.Close();
    }

    [AvaloniaFact]
    public void 选项下拉框_选中值双向且切语言不丢选中态()
    {
        var 下拉框 = new 选项下拉框 { ItemsSource = 框架选项集.关窗行为 };
        var 窗口 = new Window { Content = 下拉框 };
        窗口.Show();
        Dispatcher.UIThread.RunJobs();

        下拉框.选中值 = 枚举_关窗行为.直接关闭;
        Dispatcher.UIThread.RunJobs();
        Assert.Same(框架选项集.关窗行为[1], 下拉框.SelectedItem);

        本地化管理器.初始化();
        本地化管理器.切换语言(枚举_语言.英文);
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.Same(框架选项集.关窗行为[1], 下拉框.SelectedItem);
            Assert.Equal(枚举_关窗行为.直接关闭, 下拉框.选中值);
        }
        finally
        {
            本地化管理器.切换语言(枚举_语言.中文);
        }

        窗口.Close();
    }
}
