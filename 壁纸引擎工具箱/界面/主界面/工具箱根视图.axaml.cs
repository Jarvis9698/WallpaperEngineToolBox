using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.数据结构;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱.界面;

public partial class 工具箱根视图 : UserControl
{
    private readonly 视图定位器 _视图定位器 = new();
    private readonly Dictionary<object, Control> _页面视图缓存 = new();
    private 工具箱根视图模型? _已订阅模型;

    public 工具箱根视图()
    {
        InitializeComponent();
        DataContextChanged += 当数据上下文变化;
    }

    /// <summary>加载完成：勾了「启动时自动检测更新」就起一次后台检测（只有发现新版本时才会提醒）</summary>
    protected override void OnLoaded(RoutedEventArgs 事件参数)
    {
        base.OnLoaded(事件参数);

        if (本地设置管理器.当前本地设置.自动检测更新)
            _ = 更新检查.启动后自动检测_异步();
    }

    /// <summary>
    /// 导航收纳开关：点一下收纳 / 展开
    /// <para>状态经《NavMenu.IsHorizontalCollapsed》的双向绑定回到《若导航收纳》，由视图模型落盘到本地设置</para>
    /// </summary>
    private void 当导航开关点击(object? 发送者, RoutedEventArgs 事件参数)
    {
        导航菜单.IsHorizontalCollapsed = !导航菜单.IsHorizontalCollapsed;
    }

    private void 当数据上下文变化(object? 发送者, EventArgs 事件参数)
    {
        if (_已订阅模型 is not null)
            _已订阅模型.PropertyChanged -= 当模型属性变化;

        _已订阅模型 = DataContext as 工具箱根视图模型;

        if (_已订阅模型 is null)
            return;

        _已订阅模型.PropertyChanged += 当模型属性变化;
        切换页面(_已订阅模型.当前页面视图模型);
    }

    private void 当模型属性变化(object? 发送者, PropertyChangedEventArgs 事件参数)
    {
        if (事件参数.PropertyName != nameof(工具箱根视图模型.当前页面视图模型))
            return;

        切换页面((DataContext as 工具箱根视图模型)?.当前页面视图模型);
    }

    /// <summary>
    /// 切换内容区页面：视图建好后**缓存**在内容区里，只切换可见性
    /// <para>这样来回切页不会销毁再重建页面（壁纸墙这种卡片多的页面，重建会把几百个卡片控件全部重做，
    /// 挂着调试器时要卡好几秒）；页面组件通过《接口_页面生命周期》感知进入 / 离开</para>
    /// </summary>
    private void 切换页面(object? 视图模型)
    {
        Control? 上一个 = null;
        foreach (Control 已建视图 in 页面宿主.Children)
        {
            if (已建视图.IsVisible)
                上一个 = 已建视图;

            已建视图.IsVisible = false;
        }

        if (上一个 is not null)
            通知生命周期(上一个, 显示: false);

        if (视图模型 is null)
            return;

        if (_页面视图缓存.TryGetValue(视图模型, out Control? 视图))
        {
            视图.IsVisible = true;
            通知生命周期(视图, 显示: true);
            return;
        }

        视图 = _视图定位器.Build(视图模型);

        if (视图 is null)
            return;

        视图.DataContext = 视图模型;
        _页面视图缓存[视图模型] = 视图;
        页面宿主.Children.Add(视图);

        // 新视图此刻还没走模板，视觉树里找不到页面组件（如《壁纸墙》），等本次布局完成后再通知
        Dispatcher.UIThread.Post(
            () =>
            {
                if (视图.IsVisible)
                    通知生命周期(视图, 显示: true);
            },
            DispatcherPriority.Loaded);
    }

    /// <summary>
    /// 通知页面视图里的《接口_页面生命周期》组件（如《壁纸墙》）页面已显示 / 隐藏
    /// </summary>
    private static void 通知生命周期(Control 页面视图, bool 显示)
    {
        List<接口_页面生命周期> 组件集 = 页面视图.GetVisualDescendants().OfType<接口_页面生命周期>().ToList();

        if (页面视图 is 接口_页面生命周期 页面自身)
            组件集.Insert(0, 页面自身);

        foreach (var 组件 in 组件集)
        {
            if (显示)
                _ = 组件.当页面显示_异步();
            else
                组件.当页面隐藏();
        }
    }
}