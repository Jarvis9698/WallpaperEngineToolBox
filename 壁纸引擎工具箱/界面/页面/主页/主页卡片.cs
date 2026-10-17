using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 主页的页入口卡片：图标 + 标题 + 说明 + 「打开」按钮（点了切到对应页面）
/// <para>标题与说明都是可观察流（语言切换自动刷新）；图标从应用资源取，取不到就留空</para>
/// </summary>
internal sealed class 主页卡片
{
    /// <param name="标题词条键">卡片标题（一般用导航词条）</param>
    /// <param name="说明词条键">卡片说明（一般用该页的说明词条）</param>
    /// <param name="图标键">Semi 图标资源键</param>
    /// <param name="目标页词条键">点击后要打开的页面（导航词条键）</param>
    public 主页卡片(string 标题词条键, string 说明词条键, string 图标键, string 目标页词条键)
    {
        标题 = 本地化管理器.可观察文本(标题词条键);
        说明 = 本地化管理器.可观察文本(说明词条键);
        this.目标页词条键 = 目标页词条键;

        图标 = Application.Current?.TryFindResource(图标键, out object? 资源) == true && 资源 is Geometry 几何
            ? 几何
            : null;
    }

    /// <summary>标题（随语言刷新）</summary>
    public IObservable<string?> 标题 { get; }

    /// <summary>说明（随语言刷新）</summary>
    public IObservable<string?> 说明 { get; }

    /// <summary>图标几何（可为空）</summary>
    public Geometry? 图标 { get; }

    /// <summary>目标页的导航词条键</summary>
    public string 目标页词条键 { get; }
}
