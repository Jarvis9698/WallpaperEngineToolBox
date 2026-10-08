using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.本地化文本;

namespace _壁纸引擎工具箱演示.页面;

/// <summary>
/// 文本展示页视图模型：可框选文本的两种形态（基础件《可选文本块》与封装件《对话框文本块》）
/// <para>「允许框选」开关同时驱动两者，便于对照；文本一律由《本地化》标记扩展或可观察文本自动刷新</para>
/// </summary>
[视图定位器注册视图(typeof(文本展示视图))]
internal partial class 文本展示视图模型 : ObservableObject
{
    /// <summary>是否允许框选（驱动本页两个示例）</summary>
    [ObservableProperty]
    private bool _若允许框选 = true;

    /// <summary>对话框文本块所用模型（消息文本随语言自动刷新）</summary>
    public 对话框文本块模型 文本块模型 { get; } = new()
    {
        消息文本 = 本地化管理器.可观察文本(本地化键_演示.通用组件_对话框文本块示例),
    };

    partial void On若允许框选Changed(bool value) => 文本块模型.若允许框选 = value;
}
