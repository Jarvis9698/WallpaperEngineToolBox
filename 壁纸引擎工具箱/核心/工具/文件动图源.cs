using System;
using System.IO;
using Avalonia;
using Avalonia.Labs.Gif;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 文件动图源：把磁盘上的 GIF 包成《Avalonia.Labs.Gif》的 <see cref="IGifSource"/>
/// <para>与框架《动图文件源》（资源路径版）同理：**每次取流都重新打开文件**——
/// 上游的 GifStreamSource 包住的是一个流、被读过就推进，复用同一实例会报 InvalidGifStreamException</para>
/// <para>用途：详情面板展示壁纸预览图（壁纸的 preview.gif 在磁盘上，不是应用资源）</para>
/// </summary>
public sealed class 文件动图源 : IGifSource
{
    private readonly string _文件路径;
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
    /// 取流（每次调用都新开；按接口约定不释放——由解码器持有）
    /// <para>**共享方式要给足**（ReadWrite + Delete）：解码器会长期持有这个流（卡片 / 详情面板的动图一直在播），
    /// 用 `File.OpenRead`（只共享读）会把文件锁成「别人不能写、不能删」——
    /// 于是「重新解包同一张（覆盖 preview.gif）」「删除这张壁纸」都会报文件被占用（2026-10-12 用户实测：
    /// 解包复制 preview.gif 抛 IOException 0x80070020、删除抛 0x80270028）</para>
    /// </summary>
    public Stream GetStream() => new FileStream(_文件路径, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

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