using System;
using System.Collections.Generic;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 差异栏条目：差异列表里的一行（勾选框 + 缩略图 + 名称 + 标识 + 最后更新）
/// <para>勾选变化由所属《差异栏视图模型》回调统一处理（不在每行上挂 PropertyChanged 订阅）</para>
/// </summary>
internal sealed partial class 差异栏条目 : ObservableObject
{
    private readonly Action _当勾选变化;

    /// <param name="差异">对应的差异记录</param>
    /// <param name="下标">在栏内序号</param>
    /// <param name="当勾选变化">勾选变化后的回调</param>
    public 差异栏条目(壁纸差异项 差异, int 下标, Action 当勾选变化)
    {
        this.差异 = 差异;
        this.下标 = 下标;
        _当勾选变化 = 当勾选变化;

        时间文本 = 差异.壁纸.最后修改时间.ToString("yyyy-MM-dd HH:mm");
        附加信息 = new[] { 时间文本 };
    }

    /// <summary>对应的差异记录（同步 / 回滚要交回《壁纸变更管理器》）</summary>
    public 壁纸差异项 差异 { get; }

    /// <summary>在栏内序号</summary>
    public int 下标 { get; }

    /// <summary>壁纸标识</summary>
    public string 标识 => 差异.壁纸.标识;

    /// <summary>壁纸名称</summary>
    public string 名称 => 差异.壁纸.名称;

    /// <summary>壁纸类型显示文本（首字母大写，缺失给占位符；见《壁纸.类型显示文本》）</summary>
    public string 类型文本 => 差异.壁纸.类型显示文本;

    /// <summary>类型标签配色（一种类型一种颜色；给 XAML 的条件类用）</summary>
    public bool 若类型蓝 => 类型配色.若蓝(差异.壁纸.类型);

    /// <inheritdoc cref="若类型蓝" />
    public bool 若类型绿 => 类型配色.若绿(差异.壁纸.类型);

    /// <inheritdoc cref="若类型蓝" />
    public bool 若类型橙 => 类型配色.若橙(差异.壁纸.类型);

    /// <inheritdoc cref="若类型蓝" />
    public bool 若类型紫 => 类型配色.若紫(差异.壁纸.类型);

    /// <inheritdoc cref="若类型蓝" />
    public bool 若类型灰 => 类型配色.若灰(差异.壁纸.类型);

    /// <summary>
    /// 来源文字（订阅 / 官方备份 / 本地备份）
    /// <para>**每次读时按当前语言解析**：以前在构造函数里取好存成字段，切语言后这块就停在旧语言（2026-10-17 用户反馈：
    /// 英文模式下差异变更页右侧壁纸信息里「来源」还是中文，切页再回来才正常——因为那时行对象重建了）</para>
    /// </summary>
    public string 来源文本 => 本地化管理器.获取本地化文本(壁纸仓库常量.转换为词条键(差异.来源));

    /// <summary>最后更新时间（取 project.json 写入时间，与比对口径一致）</summary>
    public string 时间文本 { get; }

    /// <summary>行里第三段起（《图文按钮》的《副文本集》）：时间；顺序 = 名称 → 标识 → 时间</summary>
    public IReadOnlyList<string?> 附加信息 { get; }

    /// <summary>缩略图（行进入视口才请求）</summary>
    [ObservableProperty]
    private Bitmap? _缩略图;

    /// <summary>是否勾选（勾选的就是同步 / 回滚要处理的目标）</summary>
    [ObservableProperty]
    private bool _是否勾选;

    partial void On是否勾选Changed(bool value) => _当勾选变化();
}
