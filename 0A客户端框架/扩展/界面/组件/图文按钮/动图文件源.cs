using System;
using System.IO;
using Avalonia;
using Avalonia.Labs.Gif;
using Avalonia.Platform;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 动图文件源：每次取流都重新打开资源，可安全地被多张卡片共享
/// <para>《Avalonia.Labs.Gif》的 GifStreamSource 包住的是**一个**流：被读过就推进（读到末尾后二次解码直接抛 InvalidGifStreamException: Not a GIF stream），
/// 因此同一个 GifStreamSource 实例只能供一个消费方使用；共享源请用本类型，或每张卡片各建一个源</para>
/// </summary>
public sealed class 动图文件源 : IGifSource
{
    private readonly Uri _资源地址;

    private PixelSize? _尺寸;

    /// <summary>
    /// 构造
    /// </summary>
    /// <param name="资源路径">资源绝对路径，如 avares://程序集名/目录/文件.gif</param>
    public 动图文件源(string 资源路径)
    {
        _资源地址 = new Uri(资源路径);
    }

    /// <summary>
    /// 取流（每次调用都新开；按接口约定不释放——由解码器持有）
    /// </summary>
    public Stream GetStream() => AssetLoader.Open(_资源地址);

    /// <summary>
    /// 动图尺寸（读 GIF 头，结果缓存）
    /// </summary>
    public PixelSize Size => _尺寸 ??= 读取尺寸();

    private PixelSize 读取尺寸()
    {
        using var 流 = GetStream();
        var 头 = new byte[10];

        if (流.Read(头, 0, 头.Length) < 头.Length || 头[0] != (byte)'G' || 头[1] != (byte)'I' || 头[2] != (byte)'F')
            return default;

        return new PixelSize(头[6] | 头[7] << 8, 头[8] | 头[9] << 8);
    }
}
