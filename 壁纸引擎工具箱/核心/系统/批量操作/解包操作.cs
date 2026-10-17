using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using RePKG.Application.Package;
using RePKG.Application.Texture;
using RePKG.Core.Package;
using RePKG.Core.Package.Enums;
using RePKG.Core.Texture;
using RePKG.Application.Exceptions;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 解包（阶段三 3-5）：把已勾选的 scene 壁纸的 scene.pkg 解到 解包目录\&lt;标识&gt;_unpack（沿用旧版目录约定）
/// <para>走《批量操作服务》的通用壳子；单项执行体 = RePKG 的解包与转图（源码接入，见 第三方库/RePKG/来源与版本.md）</para>
/// <para>产物：包内条目按原路径落盘 + .tex 转图片（同目录留 .tex-json 说明）+ 复制 project.json 与预览图；
/// 完成后重载解包仓库与来源仓库（勾选随重建清零）</para>
/// <para>非 scene 项在执行前过滤掉（旧版一样：先提示"只能解包 scene，其余自动跳过"）；单项失败只记该张，不中断整批</para>
/// <para>要在 UI 线程调用（壳子要弹对话框与通知）</para>
/// </summary>
public static class 解包操作
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>scene 壁纸的场景包文件名（Wallpaper Engine 约定）</summary>
    private const string 包文件名 = "scene.pkg";

    /// <summary>目标文件被占用时的重试次数与间隔（占用多来自本程序正在播的动图 / 资源管理器）</summary>
    private const int 写重试次数 = 4;
    private const int 写重试间隔毫秒 = 150;

    /// <summary>
    /// 解包（带确认对话框）：解包目录未配置、或勾选项里没有 scene 时给通知并放弃
    /// </summary>
    /// <param name="来源仓库">勾选项的来源仓库（操作完成后一并重载，勾选清零）</param>
    /// <param name="目标">要解包的壁纸清单</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<批量操作结果?> 解包_异步(枚举_壁纸仓库 来源仓库, IReadOnlyList<壁纸> 目标, CancellationToken 令牌 = default)
    {
        string 操作名 = 本地化管理器.获取本地化文本(本地化键_工具箱.操作_解包);

        IReadOnlyList<壁纸>? 可解包 = 取可解包项(目标, 操作名);
        if (可解包 is null)
            return null;

        return await 批量操作服务.执行_异步(
            可解包,
            枚举_壁纸仓库.解包,
            操作名,
            本地化管理器.获取本地化文本(本地化键_工具箱.操作_解包_确认内容, 可解包.Count),
            单项执行_异步,
            受影响仓库: [枚举_壁纸仓库.解包, 来源仓库],
            令牌: 令牌);
    }

    /// <summary>
    /// 解包（跳过确认，供已确认流程与自动化验证使用）
    /// </summary>
    /// <param name="来源仓库">勾选项的来源仓库（操作完成后一并重载）</param>
    /// <param name="目标">要解包的壁纸清单</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<批量操作结果?> 解包已确认_异步(枚举_壁纸仓库 来源仓库, IReadOnlyList<壁纸> 目标, CancellationToken 令牌 = default)
    {
        string 操作名 = 本地化管理器.获取本地化文本(本地化键_工具箱.操作_解包);

        IReadOnlyList<壁纸>? 可解包 = 取可解包项(目标, 操作名);
        if (可解包 is null)
            return null;

        return await 批量操作服务.执行已确认_异步(
            可解包,
            枚举_壁纸仓库.解包,
            操作名,
            单项执行_异步,
            受影响仓库: [枚举_壁纸仓库.解包, 来源仓库],
            令牌: 令牌);
    }

    /// <summary>
    /// 前置检查 + 过滤：目录未配置 / 没有 scene 项时给通知并返回空
    /// </summary>
    private static IReadOnlyList<壁纸>? 取可解包项(IReadOnlyList<壁纸> 目标, string 操作名)
    {
        string 解包目录 = 本地设置管理器.当前本地设置.解包目录;

        if (string.IsNullOrWhiteSpace(解包目录))
        {
            窗口通知.警告_高亮(操作名, 本地化管理器.获取本地化文本(本地化键_工具箱.操作_解包_未配置内容));
            return null;
        }

        List<壁纸> 可解包 = new();

        foreach (壁纸 项 in 目标)
        {
            if (string.Equals(项.类型, "scene", StringComparison.OrdinalIgnoreCase))
                可解包.Add(项);
        }

        if (可解包.Count == 0)
        {
            窗口通知.警告_高亮(操作名, 本地化管理器.获取本地化文本(本地化键_工具箱.操作_解包_无场景));
            return null;
        }

        if (可解包.Count != 目标.Count)
            日志.记录($"解包前过滤：勾选 {目标.Count} 个，其中 scene {可解包.Count} 个（其余自动跳过）。");

        return 可解包;
    }

    /// <summary>单项执行体：解包一张壁纸（解包与转图在后台线程做，界面线程不卡）</summary>
    private static async Task<(bool 若成功, string 报错)> 单项执行_异步(壁纸 壁纸, CancellationToken 令牌)
    {
        string 源包 = Path.Combine(壁纸.目录路径, 包文件名);

        if (!File.Exists(源包))
            return (false, 本地化管理器.获取本地化文本(本地化键_工具箱.操作_解包_缺包));

        string 目标目录 = Path.Combine(本地设置管理器.当前本地设置.解包目录, 壁纸.标识 + 解包仓库规则.目录后缀);

        try
        {
            await Task.Run(() => 解包一张(源包, 目标目录, 壁纸), 令牌);
            return (true, "");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception 异常)
        {
            日志.警告($"解包壁纸<{壁纸.标识}>失败（已跳过该张）。异常信息如下:\n{异常}");
            return (false, 异常.Message);
        }
    }

    /// <summary>
    /// 解包单张：读包 → 条目按原路径落盘 → .tex 转图片（附 .tex-json）→ 复制 project.json 与预览图
    /// <para>已存在同名文件直接覆盖（旧版一样：重新解包覆盖），不做目录清空——中途失败时旧产物仍可用</para>
    /// </summary>
    private static void 解包一张(string 源包, string 目标目录, 壁纸 壁纸)
    {
        var 表 = System.Diagnostics.Stopwatch.StartNew();

        Package 包;
        using (FileStream 流 = File.OpenRead(源包))
        using (BinaryReader 读 = new(流))
        {
            包 = new PackageReader().ReadFrom(读);
        }

        var 转换器 = new TexToImageConverter();
        var tex说明生成器 = new TexJsonInfoGenerator();
        int 图片数 = 0;

        foreach (PackageEntry 条目 in 包.Entries)
        {
            string 相对路径 = 条目.FullPath.Replace('/', Path.DirectorySeparatorChar);

            if (相对路径.Contains("..", StringComparison.Ordinal))
            {
                日志.警告($"包内条目路径异常，已跳过：<{条目.FullPath}>（包<{源包}>）");
                continue;
            }

            string 落盘路径 = Path.Combine(目标目录, 相对路径);
            string? 所在目录 = Path.GetDirectoryName(落盘路径);

            if (!string.IsNullOrEmpty(所在目录))
                Directory.CreateDirectory(所在目录);

            带重试写(() => File.WriteAllBytes(落盘路径, 条目.Bytes), 落盘路径);

            if (条目.Type != EntryType.Tex)
                continue;

            图片数 += 转图片并落盘(条目, 落盘路径, 转换器, tex说明生成器);
        }

        string? 源目录 = Path.GetDirectoryName(源包);
        if (!string.IsNullOrEmpty(源目录))
            复制工程文件(源目录, 目标目录, 壁纸);

        Directory.CreateDirectory(目标目录);
        日志.记录($"解包完成：壁纸<{壁纸.标识}>，条目 {包.Entries.Count} 个（转图片 {图片数} 张），耗时 {表.ElapsedMilliseconds} ms，输出<{目标目录}>。");
    }

    /// <summary>
    /// 把一条 .tex 条目转成图片落盘（同时写一份 .tex-json 说明）；返回转出的图片数
    /// <para>认不出的 tex（版本 / 压缩格式不支持）只记调试日志，不影响其它条目与整张壁纸的结果</para>
    /// </summary>
    private static int 转图片并落盘(PackageEntry 条目, string 落盘路径, TexToImageConverter 转换器, TexJsonInfoGenerator 说明生成器)
    {
        string 无扩展名 = Path.Combine(Path.GetDirectoryName(落盘路径) ?? "", Path.GetFileNameWithoutExtension(落盘路径));

        try
        {
            using BinaryReader 读 = new(new MemoryStream(条目.Bytes), Encoding.UTF8);
            ITex tex = TexReader.Default.ReadFrom(读);

            ImageResult 图 = 转换器.ConvertToImage(tex);

            string 图片路径 = 无扩展名 + "." + 图.Format.GetFileExtension();

            带重试写(() => File.WriteAllBytes(图片路径, 图.Bytes), 图片路径);
            带重试写(() => File.WriteAllText(无扩展名 + ".tex-json", 说明生成器.GenerateInfo(tex)), 无扩展名 + ".tex-json");

            return 1;
        }
        catch (UnknownMagicException)
        {
            return 0;
        }
        catch (Exception 异常)
        {
            日志.调试($"转图片失败（保留原 .tex）。条目<{条目.FullPath}>，异常信息如下:\n{异常.Message}");
            return 0;
        }
    }

    /// <summary>把壁纸目录里的 project.json 与预览图复制到解包产物目录（解包仓库靠它们识别为一张壁纸）</summary>
    private static void 复制工程文件(string 源目录, string 目标目录, 壁纸 壁纸)
    {
        Directory.CreateDirectory(目标目录);

        string 源清单 = Path.Combine(源目录, "project.json");
        if (File.Exists(源清单))
            复制文件(源清单, Path.Combine(目标目录, "project.json"));

        string 源预览 = 壁纸.预览图完整路径;
        if (!string.IsNullOrWhiteSpace(源预览) && File.Exists(源预览))
            复制文件(源预览, Path.Combine(目标目录, Path.GetFileName(源预览)));
    }

    /// <summary>
    /// 覆盖复制一个文件：目标已存在且大小一样就跳过（重新解包同一张时预览图 / 清单没变，
    /// 既省一次写、也避开「目标正被页面上的动图占着」这个最常见的占用场景），否则带重试地覆盖
    /// </summary>
    /// <param name="源文件">源文件完整路径</param>
    /// <param name="目标文件">目标文件完整路径</param>
    private static void 复制文件(string 源文件, string 目标文件)
    {
        if (File.Exists(目标文件) && new FileInfo(目标文件).Length == new FileInfo(源文件).Length)
        {
            日志.调试($"解包：目标文件已存在且大小一致，跳过复制 <{目标文件}>");
            return;
        }

        带重试写(() => File.Copy(源文件, 目标文件, true), 目标文件);
    }

    /// <summary>
    /// 带重试地执行一次文件写入 / 复制：目标被别的进程（或本程序正在播的动图、资源管理器预览）短暂占用时重试几次；
    /// 几次都不行就抛一条**能看懂**的异常 —— 由《批量操作服务》记成这一张的失败原因，不影响同批其它壁纸
    /// </summary>
    /// <param name="动作">写入动作</param>
    /// <param name="目标路径">目标路径（只用于报错文案）</param>
    private static void 带重试写(Action 动作, string 目标路径)
    {
        for (int 次 = 1; ; 次++)
        {
            try
            {
                动作();
                return;
            }
            catch (Exception 异常) when (次 < 写重试次数 && 异常 is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(写重试间隔毫秒);
            }
            catch (Exception 异常)
            {
                throw new IOException(
                    本地化管理器.获取本地化文本(本地化键_工具箱.操作_文件被占用, 目标路径, 异常.Message),
                    异常);
            }
        }
    }
}
