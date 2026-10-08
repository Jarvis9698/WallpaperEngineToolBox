using System;
using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱演示.页面;

namespace _壁纸引擎工具箱演示;

/// <summary>
/// 演示根视图模型：左侧页面导航(Ursa NavMenu) + 右侧内容区
/// <para>由 演示注册 在模块初始化时创建并交给主框架；框架侧只认工厂，不认识本类</para>
/// </summary>
[视图定位器注册视图(typeof(演示根视图))]
internal partial class 演示根视图模型 : ObservableObject
{
    [ObservableProperty]
    private 演示页条目? _当前页条目;

    [ObservableProperty]
    private object? _当前页面视图模型;

    public ObservableCollection<演示页条目> 页条目集 { get; } = new();

    public 演示根视图模型()
    {
        页条目集.Add(new 演示页条目(本地化键_演示.页_首页, () => new 首页视图模型(), 获取图标("SemiIconHome")));

        var 框架能力 = new 演示页条目(本地化键_演示.组_框架能力, 获取图标("SemiIconApps"));
        框架能力.子条目集.Add(new 演示页条目(本地化键_演示.页_主题, () => new 主题视图模型(), 获取图标("SemiIconColorPalette")));
        框架能力.子条目集.Add(new 演示页条目(本地化键_演示.页_本地化, () => new 本地化视图模型(), 获取图标("SemiIconLanguage")));
        框架能力.子条目集.Add(new 演示页条目(本地化键_演示.页_本地设置, () => new 本地设置视图模型(), 获取图标("SemiIconSetting")));
        页条目集.Add(框架能力);

        var 组件 = new 演示页条目(本地化键_演示.组_组件, 获取图标("SemiIconBox"));

        var 遮罩类 = new 演示页条目(本地化键_演示.组_遮罩类, 获取图标("SemiIconLayers"));
        遮罩类.子条目集.Add(new 演示页条目(本地化键_演示.页_对话框, () => new 对话框视图模型(), 获取图标("SemiIconModalStroked")));
        遮罩类.子条目集.Add(new 演示页条目(本地化键_演示.页_进度条对话框, () => new 进度条对话框视图模型(), 获取图标("SemiIconLoading")));
        遮罩类.子条目集.Add(new 演示页条目(本地化键_演示.页_窗口通知, () => new 窗口通知视图模型(), 获取图标("SemiIconBell")));
        组件.子条目集.Add(遮罩类);

        var 内容类 = new 演示页条目(本地化键_演示.组_内容类, 获取图标("SemiIconArticle"));
        内容类.子条目集.Add(new 演示页条目(本地化键_演示.页_图文按钮, () => new 图文按钮视图模型(), 获取图标("SemiIconImage")));
        内容类.子条目集.Add(new 演示页条目(本地化键_演示.页_文本展示, () => new 文本展示视图模型(), 获取图标("SemiIconText")));
        组件.子条目集.Add(内容类);

        页条目集.Add(组件);

        当前页条目 = 页条目集[0];
    }

    /// <summary>
    /// 从主题资源获取 Semi 图标几何；获取不到时返回空
    /// <para>导航图标由《TwoTonePathIcon》渲染（尺寸 / 双色填充与描边由模板控制，见 演示根视图.axaml）</para>
    /// </summary>
    private static Geometry? 获取图标(string 资源键)
    {
        return Application.Current?.TryFindResource(资源键, out var 资源) == true && 资源 is Geometry 几何
            ? 几何
            : null;
    }

    /// <summary>
    /// 当前页条目变化时，把对应页面视图模型接到内容区（分组项没有页面，内容区保持为空）
    /// </summary>
    partial void On当前页条目Changed(演示页条目? value)
    {
        当前页面视图模型 = value?.获取视图模型();
    }
}
