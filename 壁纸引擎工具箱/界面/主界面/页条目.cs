using System;
using Avalonia.Media;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 页条目：左侧功能导航的一项
/// <para>标题按《词条键》随语言自动刷新；页面视图模型首次访问时创建并缓存，之后复用</para>
/// </summary>
internal sealed class 页条目
{
    private readonly Func<object> _创建视图模型;
    private object? _视图模型缓存;

    /// <summary>标题所在词条键</summary>
    public string 词条键 { get; }

    /// <summary>导航图标几何（可为空；由《TwoTonePathIcon》渲染，见 工具箱根视图.axaml）</summary>
    public Geometry? 图标 { get; }

    /// <summary>标题（按《词条键》随语言自动刷新，供导航流绑定）</summary>
    public IObservable<string?> 标题 => 本地化管理器.可观察文本(词条键);

    /// <summary>
    /// 构造页条目
    /// </summary>
    /// <param name="词条键">标题词条键</param>
    /// <param name="创建视图模型">页面视图模型工厂</param>
    /// <param name="图标">导航图标</param>
    public 页条目(string 词条键, Func<object> 创建视图模型, Geometry? 图标 = null)
    {
        this.词条键 = 词条键;
        this.图标 = 图标;
        _创建视图模型 = 创建视图模型;
    }

    /// <summary>
    /// 获取页面视图模型（首次调用时创建，之后复用）
    /// </summary>
    public object 获取视图模型()
    {
        return _视图模型缓存 ??= _创建视图模型();
    }
}
