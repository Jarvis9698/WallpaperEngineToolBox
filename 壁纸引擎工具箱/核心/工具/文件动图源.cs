using System;
using System.IO;
using Avalonia;
using Avalonia.Labs.Gif;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 文件动图源：把磁盘上的 GIF 包成《Avalonia.Labs.Gif》的 <see cref="IGifSource"/>
/// <para>与框架《动图文件源》（资源路径版）同理：**每次取流都重新打开文件**——
/// 上游的 GifStreamSource 包住的是一个流、被读过就推进，复用同一实例会报 InvalidGifStreamException</para>
/// <para>用途：卡片 / 详情面板展示壁纸的 preview.gif（在磁盘上，不是应用资源）</para>
/// <para>**读到需要的就关文件（2026-10-12 用户要求）**：先把文件整份读进内存、**立刻关掉文件句柄**，再把内存流交给解码器 ——
/// 解码器会长期持有这个流（动图一直在播），而订阅目录里的文件**别的软件（Steam / 资源管理器）也要用**：
/// 我们占着不放，别人写不了、删不了，我们自己也覆盖不了（2026-10-12 解包崩溃与删除失败的共同病根）</para>
/// <para>内存流可随机访问（上游需要）；内容缓存在本实例上，实例随卡片行一起被丢弃（卡片离开视口就摘掉，见《壁纸墙视图模型》）</para>
/// </summary>
public sealed class 文件动图源 : IGifSource
{
    private readonly string _文件路径;
    private byte[]? _内容;
    private PixelSize? _尺寸;

    /// <summary>
    /// 构造
    /// </summary>
    /// <param name="文件路径">GIF 文件的完整路径</param>
    public 文件动图源(string 文件路径)
    {
        _文件路径 = 文件路径;
    }

    /// <summary>
    /// 取流：文件读进内存后**马上关掉**，交给解码器的是内存流（每个消费方一份；按接口约定不释放——由解码器持有）
    /// </summary>
    public Stream GetStream()
    {
        _内容 ??= 读取内容();

        return new MemoryStream(_内容, writable: false);
    }

    /// <summary>把文件整份读进内存（打开期间也允许别人写 / 删：共享方式给足），读完即关</summary>
    private byte[] 读取内容()
    {
        using FileStream 文件 = new(_文件路径, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using MemoryStream 内存 = new();

        文件.CopyTo(内存);

        return 内存.ToArray();
    }

    /// <summary>动图尺寸（读 GIF 头，结果缓存）</summary>
    public PixelSize Size => _尺寸 ??= 读取尺寸();

    private PixelSize 读取尺寸()
    {
        try
        {
            using Stream 流 = GetStream();
            var 头 = new byte[10];

            if (流.Read(头, 0, 头.Length) < 头.Length || 头[0] != (byte)'G' || 头[1] != (byte)'I' || 头[2] != (byte)'F')
                return default;

            return new PixelSize(头[6] | 头[7] << 8, 头[8] | 头[9] << 8);
        }
        catch (Exception)
        {
            return default;
        }
    }
}