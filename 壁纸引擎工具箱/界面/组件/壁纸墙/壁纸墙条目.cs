using Avalonia.Labs.Gif;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 壁纸墙里的一张卡片：壁纸数据 + 勾选 / 选中状态 + 缩略图
/// <para>缩略图由《缩略图加载器》按需解码（卡片进入视口才请求），未就绪时为 null（界面显示占位块）</para>
/// </summary>
internal sealed partial class 壁纸墙条目 : ObservableObject
{
    /// <summary>
    /// 构造：绑定壁纸数据与它在《取视图》结果里的下标
    /// </summary>
    /// <param name="数据">壁纸数据</param>
    /// <param name="下标">在视图结果里的下标（Shift / Ctrl 右键范围勾选用）</param>
    public 壁纸墙条目(壁纸 数据, int 下标)
    {
        this.数据 = 数据;
        this.下标 = 下标;
    }

    /// <summary>壁纸数据</summary>
    public 壁纸 数据 { get; }

    /// <summary>在视图结果里的下标</summary>
    public int 下标 { get; }

    /// <summary>卡片文本（名称为空时退化为标识）</summary>
    public string 名称 => string.IsNullOrWhiteSpace(数据.名称) ? 数据.标识 : 数据.名称;

    /// <summary>目录大小文本（详情面板用；还没补算完时显示「统计中…」）</summary>
    public string 大小文本 => 数据.已统计大小
        ? 数据.获取大小文本()
        : 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_大小统计中);

    /// <summary>大小补算完成后刷新文本（由《壁纸墙视图模型》在《当大小统计完成》里调）</summary>
    public void 刷新大小文本() => OnPropertyChanged(nameof(大小文本));

    /// <summary>分级词条键（详情面板用）</summary>
    public string 分级词条键 => 年龄分级常量.转换为词条键(数据.年龄分级);

    /// <summary>类型文本（缺失时显示占位符；真实数据的 type 大小写不统一，这里统一小写显示）</summary>
    public string 类型文本 => string.IsNullOrWhiteSpace(数据.类型) ? "—" : 数据.类型.Trim().ToLowerInvariant();

    /// <summary>是否勾选（批量操作的对象；右键切换）</summary>
    [ObservableProperty]
    private bool _是否勾选;

    /// <summary>
    /// 给《图文按钮》选择模式用的**影子**选中态：由《是否勾选》同步而来
    /// <para>为什么分开：选择模式会在点击时自己翻这个值——左键只该查看，不能真勾上；
    /// 把它单独放一份，翻错了只要重新同步一次就恢复，不会污染真实勾选</para>
    /// </summary>
    [ObservableProperty]
    private bool _框架是否选中;

    /// <summary>把《是否勾选》同步到卡片的选择视觉（勾选状态任何变化后都要调一次）</summary>
    public void 同步选择视觉()
    {
        框架是否选中 = 是否勾选;
    }

    /// <summary>是否选中（详情面板显示的对象；左键切换，全局唯一。卡片不再据此上色——2026-10-10 定稿「A+D」，见《页面/壁纸墙组件》）</summary>
    [ObservableProperty]
    private bool _是否选中;

    /// <summary>缩略图（解码完回填；null = 未就绪或没有预览图）</summary>
    [ObservableProperty]
    private Bitmap? _缩略图;

    /// <summary>
    /// 卡片上的动图源（壁纸的 preview.gif；不是 GIF 时保持 null，卡片显示静态首帧）
    /// <para>**首次进入视口时挂上**，之后常挂：与框架《图文按钮》演示同一策略（源每次取流都重开文件，
    /// 滚动挂载会触发上游库的解码异常，由《动图日志降噪》静音）</para>
    /// </summary>
    [ObservableProperty]
    private IGifSource? _卡片动图源;
}