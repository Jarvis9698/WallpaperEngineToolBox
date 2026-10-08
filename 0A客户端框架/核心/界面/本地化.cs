using System;
using Avalonia.Data;
using Avalonia.Markup.Xaml;
using Avalonia.Metadata;
using _壁纸引擎工具箱.核心.本地化系统;

[assembly: XmlnsDefinition("https://github.com/avaloniaui", "_壁纸引擎工具箱.核心.界面")]

namespace _壁纸引擎工具箱.核心.界面;

/// <summary>
/// XAML 本地化标记扩展：<c>Text="{本地化 框架:浅色模式}"</c>
/// <para>内部把《本地化管理器.可观察文本》包成流绑定 —— 语言切换时界面自动刷新，视图模型既不需要订阅事件、也不需要刷新方法</para>
/// <para>已通过 XmlnsDefinition 注册进 Avalonia 标准命名空间，XAML 无需额外声明 xmlns</para>
/// </summary>
public sealed class 本地化 : MarkupExtension
{
    public 本地化()
    {
    }

    public 本地化(string 文本标识)
    {
        this.文本标识 = 文本标识;
    }

    /// <summary>完整文本标识，格式为「字典名:文本标识」</summary>
    [ConstructorArgument("文本标识")]
    public string 文本标识 { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider 服务提供者)
    {
        return new Binding("文本^") { Source = new 文本宿主(本地化管理器.可观察文本(文本标识)) };
    }

    internal sealed class 文本宿主
    {
        public 文本宿主(IObservable<string?> 文本)
        {
            this.文本 = 文本;
        }

        public IObservable<string?> 文本 { get; }
    }
}
