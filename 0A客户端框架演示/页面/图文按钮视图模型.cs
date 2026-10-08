using System;
using System.Runtime.InteropServices;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.扩展;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.本地化文本;
using Avalonia.Labs.Gif;

namespace _壁纸引擎工具箱演示.页面;

/// <summary>
/// 图文按钮视图模型：组件示例（形状 / 徽章 / 双模式）+ 壁纸墙场景（虚拟化 + 异步预览 + 勾选 + 详情）
/// <para>壁纸墙用《Ursa 虚拟化均一网格》承载 300 张卡片：预览图在被实现时才异步加载，滚出视口即回收</para>
/// </summary>
[视图定位器注册视图(typeof(图文按钮视图))]
internal partial class 图文按钮视图模型 : ObservableObject
{
    /// <summary>壁纸总数（虚拟化演示规模）</summary>
    public const int 壁纸总数 = 300;

    /// <summary>预览变体数：300 张卡片共用 16 张运行时生成的预览图（演示「加载一次、全体复用」）</summary>
    private const int 预览变体数 = 16;

    private readonly Task<IImage?>?[] _预览任务 = new Task<IImage?>?[预览变体数];

    private readonly 可观察文本 _指标实现;
    private readonly 可观察文本 _指标预览;
    private readonly 可观察文本 _指标已选;
    private readonly 可观察文本 _详情名称;

    public ObservableCollection<壁纸条目> 壁纸列表 { get; } = new();

    /// <summary>共享动图源（示例 GIF；每次取流重新打开，可被多张卡片共享）</summary>
    public IGifSource 共享动图 { get; } = new 动图文件源("avares://壁纸引擎工具箱/资源/示例图/动图示例.gif");

    /// <summary>示例区静态图（运行时生成）</summary>
    public IImage 示例图一 { get; }
    public IImage 示例图二 { get; }
    public IImage 示例图三 { get; }

    /// <summary>当前实现的卡片数（虚拟化指标）</summary>
    [ObservableProperty]
    private int _当前实现卡片数;

    /// <summary>已生成的预览变体数</summary>
    [ObservableProperty]
    private int _已生成预览数;

    /// <summary>已勾选张数</summary>
    [ObservableProperty]
    private int _已选中数;

    /// <summary>详情面板当前条目</summary>
    [ObservableProperty]
    private 壁纸条目? _当前详情条目;

    [ObservableProperty]
    private string _详情分辨率 = "";

    [ObservableProperty]
    private string _详情大小 = "";

    [ObservableProperty]
    private bool _若显示详情;

    [ObservableProperty]
    private bool _若显示提示 = true;

    /// <summary>缩略图指标（虚拟化实时读数）</summary>
    public IObservable<string?> 指标_实现观察 => _指标实现;

    /// <summary>预览加载指标</summary>
    public IObservable<string?> 指标_预览观察 => _指标预览;

    /// <summary>已选指标</summary>
    public IObservable<string?> 指标_已选观察 => _指标已选;

    /// <summary>详情名称（随语言刷新）</summary>
    public IObservable<string?> 详情名称观察 => _详情名称;

    public 图文按钮视图模型()
    {
        _指标实现 = new 可观察文本(() => 本地化管理器.获取本地化文本(本地化键_演示.图文按钮_指标_实现, 当前实现卡片数, 壁纸总数));
        _指标预览 = new 可观察文本(() => 本地化管理器.获取本地化文本(本地化键_演示.图文按钮_指标_预览, 已生成预览数, 预览变体数));
        _指标已选 = new 可观察文本(() => 本地化管理器.获取本地化文本(本地化键_演示.图文按钮_已选, 已选中数));
        _详情名称 = new 可观察文本(() => 当前详情条目 == null
            ? null
            : 本地化管理器.获取本地化文本(本地化键_演示.图文按钮_壁纸名, 当前详情条目.序号 + 1));

        示例图一 = 生成预览(0);
        示例图二 = 生成预览(3);
        示例图三 = 生成预览(6);

        for (int 序号 = 0; 序号 < 壁纸总数; 序号++)
            壁纸列表.Add(new 壁纸条目(this, 序号));
    }

    /// <summary>
    /// 取某序号的预览图（共享变体缓存；模拟异步读取——首次出图有短延迟）
    /// </summary>
    /// <param name="序号">壁纸序号</param>
    internal async Task<IImage?> 取预览_异步(int 序号)
    {
        int 变体 = 序号 % 预览变体数;
        _预览任务[变体] ??= 生成预览_异步(变体);
        return await _预览任务[变体]!;
    }

    /// <summary>
    /// 生成一张预览（同变体的并发请求合并到同一任务，只生成一次）
    /// </summary>
    private async Task<IImage?> 生成预览_异步(int 变体)
    {
        await Task.Delay(30 + 变体 % 5 * 12);

        var 像素 = await Task.Run(() => 生成像素(变体));
        var 图 = 打包位图(像素);
        已生成预览数++;
        return 图;
    }

    /// <summary>登记卡片的实现 / 回收（虚拟化指标）</summary>
    internal void 登记实现(bool 若实现) => 当前实现卡片数 += 若实现 ? 1 : -1;

    /// <summary>登记勾选变化（已选计数）</summary>
    internal void 登记选中(bool 若选中) => 已选中数 += 若选中 ? 1 : -1;

    partial void On当前详情条目Changed(壁纸条目? value)
    {
        详情分辨率 = value?.分辨率 ?? "";
        详情大小 = value?.大小 ?? "";
        若显示详情 = value != null;
        若显示提示 = value == null;
        _详情名称.刷新();
    }

    partial void On当前实现卡片数Changed(int value) => _指标实现.刷新();

    partial void On已生成预览数Changed(int value) => _指标预览.刷新();

    partial void On已选中数Changed(int value) => _指标已选.刷新();

    /// <summary>预览图尺寸</summary>
    private const int 预览宽 = 192;

    /// <summary>预览图高度</summary>
    private const int 预览高 = 108;

    /// <summary>
    /// 运行时生成预览图（按变体出色，确定性花纹）
    /// </summary>
    private static WriteableBitmap 生成预览(int 变体) => 打包位图(生成像素(变体));

    /// <summary>
    /// 生成预览像素（BGRA；纯 CPU 计算，可放后台线程）
    /// </summary>
    private static byte[] 生成像素(int 变体)
    {
        var 像素 = new byte[预览宽 * 预览高 * 4];
        double 色相 = 变体 / (double)预览变体数;

        var (红, 绿, 蓝) = 色相转颜色(色相, 0.62, 0.88);
        填充矩形(像素, 0, 0, 预览宽, 预览高, 红, 绿, 蓝, 1);

        var (带红, 带绿, 带蓝) = 色相转颜色((色相 + 0.08) % 1.0, 0.65, 0.66);
        填充矩形(像素, 0, 76, 预览宽, 32, 带红, 带绿, 带蓝, 1);

        填充矩形(像素, 16, 24, 74, 10, 1, 1, 1, 0.22);
        填充矩形(像素, 16, 42, 50, 8, 1, 1, 1, 0.16);
        填充圆(像素, 150, 30, 22, 1, 1, 1, 0.35);

        return 像素;
    }

    /// <summary>
    /// 打包为位图（界面线程：把 CPU 像素一次性拷进位图缓冲）
    /// </summary>
    private static WriteableBitmap 打包位图(byte[] 像素)
    {
        var 图 = new WriteableBitmap(new PixelSize(预览宽, 预览高), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);

        using (var 缓冲 = 图.Lock())
        {
            int 行字节 = 预览宽 * 4;

            for (int 行 = 0; 行 < 预览高; 行++)
                Marshal.Copy(像素, 行 * 行字节, 缓冲.Address + 行 * 缓冲.RowBytes, 行字节);
        }

        return 图;
    }

    /// <summary>
    /// 填充矩形（超出边界自动裁剪）
    /// </summary>
    private static void 填充矩形(byte[] 像素, int 左, int 上, int 宽, int 高, double 红, double 绿, double 蓝, double 不透明度)
    {
        for (int 行 = Math.Max(0, 上); 行 < Math.Min(上 + 高, 预览高); 行++)
        {
            for (int 列 = Math.Max(0, 左); 列 < Math.Min(左 + 宽, 预览宽); 列++)
                写入像素(像素, 行, 列, 红, 绿, 蓝, 不透明度);
        }
    }

    /// <summary>
    /// 填充圆（按半弦逐行铺像素）
    /// </summary>
    private static void 填充圆(byte[] 像素, int 圆心列, int 圆心行, int 半径, double 红, double 绿, double 蓝, double 不透明度)
    {
        for (int 行 = Math.Max(0, 圆心行 - 半径); 行 <= Math.Min(圆心行 + 半径, 预览高 - 1); 行++)
        {
            double 纵差 = 行 - 圆心行;
            double 半弦 = Math.Sqrt(Math.Max(0, (double)半径 * 半径 - 纵差 * 纵差));
            int 起 = (int)Math.Round(圆心列 - 半弦);
            int 止 = (int)Math.Round(圆心列 + 半弦);

            for (int 列 = Math.Max(0, 起); 列 <= Math.Min(止, 预览宽 - 1); 列++)
                写入像素(像素, 行, 列, 红, 绿, 蓝, 不透明度);
        }
    }

    /// <summary>
    /// 写入一个像素（BGRA 顺序，按不透明度与底色混合）
    /// </summary>
    private static void 写入像素(byte[] 像素, int 行, int 列, double 红, double 绿, double 蓝, double 不透明度)
    {
        int 偏移 = (行 * 预览宽 + 列) * 4;

        像素[偏移] = 混合(像素[偏移], 蓝, 不透明度);
        像素[偏移 + 1] = 混合(像素[偏移 + 1], 绿, 不透明度);
        像素[偏移 + 2] = 混合(像素[偏移 + 2], 红, 不透明度);
        像素[偏移 + 3] = 255;
    }

    /// <summary>
    /// 通道混合（通道值 0~1）
    /// </summary>
    private static byte 混合(byte 底色, double 通道, double 不透明度)
        => (byte)Math.Clamp(底色 * (1 - 不透明度) + 通道 * 不透明度 * 255, 0, 255);

    /// <summary>
    /// HSV 转颜色（色相 0~1，返回 0~1 的三通道）
    /// </summary>
    private static (double 红, double 绿, double 蓝) 色相转颜色(double 色相, double 饱和度, double 明度)
    {
        double h = 色相 * 6;
        int 段 = (int)h % 6;
        double f = h - Math.Floor(h);
        double p = 明度 * (1 - 饱和度);
        double q = 明度 * (1 - 饱和度 * f);
        double t = 明度 * (1 - 饱和度 * (1 - f));

        return 段 switch
        {
            0 => (明度, t, p),
            1 => (q, 明度, p),
            2 => (p, 明度, t),
            3 => (p, q, 明度),
            4 => (t, p, 明度),
            _ => (明度, p, q),
        };
    }
}

/// <summary>
/// 壁纸条目：壁纸墙里的一张卡片
/// <para>名称随语言刷新；预览图在被实现时异步加载（共享页级变体缓存）；勾选状态双向绑定到卡片</para>
/// <para>动图正常播放：滚动实现时挂载会触发上游库的解码异常（见《组件/图文按钮》「已知问题」），框架已用《动图日志降噪》静音，滚动实测无卡顿</para>
/// </summary>
internal partial class 壁纸条目 : ObservableObject
{
    private readonly 图文按钮视图模型 _页;

    /// <summary>序号（0 起）</summary>
    public int 序号 { get; }

    /// <summary>名称（随语言刷新）</summary>
    public IObservable<string?> 名称 { get; }

    /// <summary>按序号分布若干动图卡片（约每 37 张一张）</summary>
    public IGifSource? 动图源 => 序号 % 37 == 0 ? _页.共享动图 : null;

    /// <summary>徽章：约每 5 张显示一个数字徽章（演示数据）</summary>
    public 枚举_徽章类型 徽章类型 => 序号 % 5 == 0 ? 枚举_徽章类型.数字 : 枚举_徽章类型.无;

    /// <summary>徽章数值（演示数据）</summary>
    public int 徽章数值 => 序号 + 1;

    /// <summary>预览图（被实现时异步加载）</summary>
    [ObservableProperty]
    private IImage? _预览图;

    /// <summary>勾选状态</summary>
    [ObservableProperty]
    private bool _是否选中;

    /// <summary>分辨率（演示数据，按序号取档）</summary>
    public string 分辨率 => (序号 % 4) switch
    {
        0 => "3840 × 2160",
        1 => "2560 × 1440",
        2 => "1920 × 1080",
        _ => "1280 × 720",
    };

    /// <summary>文件大小（演示数据）</summary>
    public string 大小 => $"{1.2 + 序号 % 17 * 0.37:F1} MB";

    public 壁纸条目(图文按钮视图模型 页, int 序号)
    {
        _页 = 页;
        this.序号 = 序号;
        名称 = 本地化管理器.可观察文本(本地化键_演示.图文按钮_壁纸名, 序号 + 1);
    }

    /// <summary>
    /// 加载预览（首次实现时调用；已有则跳过）
    /// </summary>
    public async void 加载预览()
    {
        if (预览图 != null)
            return;

        预览图 = await _页.取预览_异步(序号);
    }

    partial void On是否选中Changed(bool value) => _页.登记选中(value);
}
