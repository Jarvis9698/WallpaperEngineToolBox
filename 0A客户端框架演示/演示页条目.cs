using System;
using System.Collections.ObjectModel;
using Avalonia.Media;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱演示;

/// <summary>
/// 演示页条目：左侧导航的一项（叶子=页面，分组=带《子条目集》的父项）
/// <para>标题按词条键随语言刷新；叶子项持有页面视图模型工厂，首次访问时创建并缓存；分组项没有页面</para>
/// </summary>
internal sealed class 演示页条目
{
    private readonly Func<object>? _创建视图模型;
    private object? _视图模型缓存;

    /// <summary>标题所在词条键</summary>
    public string 词条键 { get; }

    /// <summary>导航图标几何（可为空；由《TwoTonePathIcon》渲染，见 演示根视图.axaml）</summary>
    public Geometry? 图标 { get; }

    /// <summary>子条目（分组用；叶子为空集）</summary>
    public ObservableCollection<演示页条目> 子条目集 { get; } = new();

    /// <summary>是否为分组（没有页面，只负责收纳子条目）</summary>
    public bool 若为分组 => _创建视图模型 == null;

    /// <summary>标题（按《词条键》随语言自动刷新，供导航流绑定）</summary>
    public IObservable<string?> 标题 => 本地化管理器.可观察文本(词条键);

    /// <summary>叶子项构造</summary>
    /// <param name="词条键">标题词条键</param>
    /// <param name="创建视图模型">页面视图模型工厂</param>
    /// <param name="图标">导航图标</param>
    public 演示页条目(string 词条键, Func<object> 创建视图模型, Geometry? 图标 = null)
    {
        this.词条键 = 词条键;
        this.图标 = 图标;
        _创建视图模型 = 创建视图模型;
    }

    /// <summary>分组项构造（无页面）</summary>
    /// <param name="词条键">标题词条键</param>
    /// <param name="图标">导航图标</param>
    public 演示页条目(string 词条键, Geometry? 图标 = null)
    {
        this.词条键 = 词条键;
        this.图标 = 图标;
    }

    /// <summary>
    /// 获取页面视图模型(首次调用时创建，之后复用)；分组项返回空
    /// </summary>
    public object? 获取视图模型()
    {
        if (_创建视图模型 == null)
            return null;

        return _视图模型缓存 ??= _创建视图模型();
    }
}
