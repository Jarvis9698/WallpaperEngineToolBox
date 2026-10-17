using System;
using System.Collections.Generic;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.界面;

/// <summary>目录清理页的一行：候选 + 缩略图 + 勾选 / 选中 + 本地化徽标</summary>
internal sealed partial class 清理行 : ObservableObject
{
    private readonly Action _当勾选变化;

    /// <param name="候选">对应的候选目录</param>
    /// <param name="当勾选变化">勾选变化后的回调（交给所属栏统一处理）</param>
    public 清理行(无用目录候选 候选, Action 当勾选变化)
    {
        this.候选 = 候选;
        _当勾选变化 = 当勾选变化;
        徽标集 = 取徽标文本(候选.徽标);
    }

    /// <summary>对应的候选</summary>
    public 无用目录候选 候选 { get; }

    /// <summary>名称</summary>
    public string 名称 => 候选.名称;

    /// <summary>大小文本</summary>
    public string 大小文本 => 候选.大小文本;

    /// <summary>最后修改文本</summary>
    public string 时间文本 => 候选.时间文本;

    /// <summary>仓库名（随语言）</summary>
    public string 仓库文本 => 本地化管理器.获取本地化文本(壁纸仓库常量.转换为词条键(候选.仓库));

    /// <summary>徽标文本集（扫描 / 换语言时重建）</summary>
    public IReadOnlyList<string> 徽标集 { get; private set; }

    /// <summary>是否勾选（要移入回收站的）</summary>
    [ObservableProperty]
    private bool _是否勾选;

    /// <summary>是否选中（详情面板显示的）</summary>
    [ObservableProperty]
    private bool _是否选中;

    /// <summary>缩略图（有预览图才取；行进入视口时请求）</summary>
    [ObservableProperty]
    private Bitmap? _缩略图;

    /// <summary>是否已取过缩略图（没有预览图的就别反复尝试）</summary>
    public bool 已试过缩略图 { get; set; }

    partial void On是否勾选Changed(bool value) => _当勾选变化();

    /// <summary>换语言后重建徽标文本</summary>
    public void 刷新徽标()
    {
        徽标集 = 取徽标文本(候选.徽标);
        OnPropertyChanged(nameof(徽标集));
    }

    private static IReadOnlyList<string> 取徽标文本(枚举_清理徽标 徽标)
    {
        List<string> 文本集 = new();

        if (徽标.HasFlag(枚举_清理徽标.只剩预览图))
            文本集.Add(本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_徽标_只剩预览图));

        if (徽标.HasFlag(枚举_清理徽标.疑似非壁纸))
            文本集.Add(本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_徽标_疑似非壁纸));

        if (徽标.HasFlag(枚举_清理徽标.Steam未跟踪))
            文本集.Add(本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_徽标_Steam未跟踪));

        if (徽标.HasFlag(枚举_清理徽标.Steam认为已安装))
            文本集.Add(本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_徽标_Steam认为已安装));

        return 文本集;
    }
}