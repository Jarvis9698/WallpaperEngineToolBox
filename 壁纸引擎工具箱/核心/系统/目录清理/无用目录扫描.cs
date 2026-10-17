using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>扫描结果：候选清单 + 疑似容器目录（页头警告用，不进候选列）</summary>
/// <param name="候选">候选目录（已按分档、徽标排好序）</param>
/// <param name="疑似容器目录">疑似「配错目录」的目录（候选里含 ≥2 个像壁纸的子目录）</param>
public sealed record 无用目录扫描结果(IReadOnlyList<无用目录候选> 候选, IReadOnlyList<string> 疑似容器目录);

/// <summary>
/// 无用目录扫描（目录清理的核心）：把仓库根目录下的**原始子目录**逐个分类成候选
/// <para>只读、可取消、带进度；**不删任何东西**（删除由《清理操作》在用户勾选后执行）</para>
/// <para>规则见《项目管理/功能需求_清理无用目录》§三：清单状态 + 内容指纹 + 元信息（+ 订阅仓的 Steam 清单徽标）</para>
/// </summary>
public static class 无用目录扫描
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>「大文件」阈值：出现这么大的单个文件就倾向「疑似非壁纸」</summary>
    private const long 大文件阈值 = 50L * 1024 * 1024;

    private static readonly string[] 系统文件名集 = ["desktop.ini", "Thumbs.db", ".DS_Store"];
    private static readonly string[] 压缩包后缀集 = [".zip", ".7z", ".rar", ".001", ".002", ".003"];
    private static readonly string[] 预览候选名集 = ["preview.jpg", "preview.png", "preview.gif", "preview.webp"];

    /// <summary>
    /// 扫描（按仓库列表依次扫 —— 页面上的「重新扫描」一次扫四个仓库）
    /// </summary>
    /// <param name="仓库集">要扫的仓库</param>
    /// <param name="当进度">进度回调（已完成 / 总数）；可能从后台线程触发，界面自行切回 UI 线程</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<无用目录扫描结果> 扫描_异步(
        IReadOnlyList<枚举_壁纸仓库> 仓库集,
        Action<(int 已完成, int 总数)>? 当进度 = null,
        CancellationToken 令牌 = default)
    {
        return await Task.Run(() => 扫描(仓库集, 当进度, 令牌), 令牌);
    }

    private static 无用目录扫描结果 扫描(
        IReadOnlyList<枚举_壁纸仓库> 仓库集,
        Action<(int 已完成, int 总数)>? 当进度,
        CancellationToken 令牌)
    {
        List<(枚举_壁纸仓库 仓库, string 根, string 目录)> 待看 = new();
        Dictionary<枚举_壁纸仓库, string> 仓库根 = new();

        foreach (枚举_壁纸仓库 仓库 in 仓库集)
        {
            string 根 = 壁纸管理器.实例.取加载器(仓库).目录;
            仓库根[仓库] = 根;

            if (string.IsNullOrWhiteSpace(根) || !Directory.Exists(根))
                continue;

            foreach (string 子目录 in Directory.EnumerateDirectories(根))
                待看.Add((仓库, 根, 子目录));
        }

        int 总数 = 待看.Count;
        当进度?.Invoke((0, 总数));

        IReadOnlySet<string>? 订阅已安装集 = null;
        List<无用目录候选> 候选 = new();
        List<string> 容器目录集 = new();
        int 已完成 = 0;

        foreach ((枚举_壁纸仓库 仓库, string 根, string 目录) in 待看)
        {
            令牌.ThrowIfCancellationRequested();

            if (仓库 == 枚举_壁纸仓库.订阅 && 订阅已安装集 is null && 仓库根.TryGetValue(仓库, out string? 订阅根))
                订阅已安装集 = Steam清单信号.读取已安装集(订阅根);

            无用目录候选? 一个 = 看一个(仓库, 目录, 订阅已安装集, 容器目录集, 令牌);

            if (一个 is not null)
                候选.Add(一个);

            已完成++;
            当进度?.Invoke((已完成, 总数));
        }

        候选.Sort(排序比较);

        日志.记录($"目录清理：扫描完成，四个仓库共 {总数} 个子目录，候选 {候选.Count} 个（疑似容器目录 {容器目录集.Count} 个）。");

        return new 无用目录扫描结果(候选, 容器目录集);
    }

    private static int 排序比较(无用目录候选 a, 无用目录候选 b)
    {
        int 比 = a.分档.CompareTo(b.分档);

        if (比 != 0)
            return 比;

        bool 甲 = a.徽标.HasFlag(枚举_清理徽标.疑似非壁纸);
        bool 乙 = b.徽标.HasFlag(枚举_清理徽标.疑似非壁纸);

        if (甲 != 乙)
            return 甲 ? 1 : -1;      // 疑似非壁纸排最后（设计稿 §三）

        return string.Compare(a.名称, b.名称, StringComparison.OrdinalIgnoreCase);
    }

    private static 无用目录候选? 看一个(
        枚举_壁纸仓库 仓库,
        string 目录,
        IReadOnlySet<string>? 订阅已安装集,
        List<string> 容器目录集,
        CancellationToken 令牌)
    {
        string 名称 = Path.GetFileName(目录);
        string 清单 = Path.Combine(目录, "project.json");
        bool 有清单 = File.Exists(清单);
        枚举_清理分档 分档;
        枚举_清理徽标 徽标 = 枚举_清理徽标.无;

        if (有清单)
        {
            if (清单能解析(清单))
                return null;             // 正常壁纸：不是候选

            分档 = 枚举_清理分档.只提示;      // 坏清单：只提示，本功能不清理（设计稿 §五）
        }
        else if (仓库 == 枚举_壁纸仓库.解包 && !名称.EndsWith("_unpack", StringComparison.OrdinalIgnoreCase))
        {
            分档 = 枚举_清理分档.只提示;      // 解包仓名称不合规
        }
        else
        {
            int 像壁纸子目录数 = Directory.EnumerateDirectories(目录)
                .Count(子 => File.Exists(Path.Combine(子, "project.json")));

            if (像壁纸子目录数 >= 2)
            {
                容器目录集.Add(目录);        // 疑似容器目录：不进候选列（勾它一次会删掉几十个壁纸）
                return null;
            }

            分档 = 枚举_清理分档.待确认;
        }

        // 指纹（递归；读不到的文件/子目录跳过）
        int 文件数 = 0;
        long 大小 = 0;
        string 最大文件 = "";
        long 最大大小 = 0;
        string 顶层摘要 = "";
        List<string> 顶层项 = new();

        递归统计(目录, 令牌, ref 文件数, ref 大小, ref 最大文件, ref 最大大小, 顶层项);

        string 预览图 = 顶层项.FirstOrDefault(项 => 预览候选名集.Contains(项, StringComparer.OrdinalIgnoreCase)) ?? "";

        if (!有清单 && 分档 == 枚举_清理分档.待确认)
        {
            List<string> 有效项 = 顶层项.Where(项 => !系统文件名集.Contains(项, StringComparer.OrdinalIgnoreCase)).ToList();

            if (有效项.Count == 0)
                分档 = 枚举_清理分档.建议清理;          // 空 / 只有系统文件
            else if (有效项.Count == 1 && 有效项[0] == "shaders")
                分档 = 枚举_清理分档.建议清理;          // 只有 WE 编译的着色器缓存
            else
                徽标 |= 判徽标(目录, 顶层项, 文件数, 最大大小, 预览图);
        }

        顶层摘要 = 顶层项.Count == 0 ? "" : string.Join("、", 顶层项.Take(6)) + (顶层项.Count > 6 ? "…" : "");

        if (仓库 == 枚举_壁纸仓库.订阅)
            徽标 |= 订阅已安装集 is null || 订阅已安装集.Contains(名称)
                ? 枚举_清理徽标.Steam认为已安装
                : 枚举_清理徽标.Steam未跟踪;

        return new 无用目录候选(
            仓库,
            名称,
            目录,
            分档,
            徽标,
            文件数,
            大小,
            SafeLastWrite(目录),
            顶层摘要,
            最大文件.Length == 0 ? "" : $"{最大文件}（{换算大小(最大大小)}）",
            预览图.Length == 0 ? "" : Path.Combine(目录, 预览图),
            清理白名单.若已保留(仓库, 名称));
    }

    private static 枚举_清理徽标 判徽标(string 目录, List<string> 顶层项, int 文件数, long 最大大小, string 预览图)
    {
        枚举_清理徽标 徽标 = 枚举_清理徽标.无;

        // 只剩预览图：递归里只有一张预览图
        if (文件数 == 1 && 预览图.Length > 0)
            徽标 |= 枚举_清理徽标.只剩预览图;

        // 疑似非壁纸：压缩包 / 大文件 / Unity、RPG Maker 特征
        bool 有压缩包 = 顶层项.Any(项 => 压缩包后缀集.Contains(Path.GetExtension(项), StringComparer.OrdinalIgnoreCase));
        bool 有特征名 = 顶层项.Any(项 =>
            string.Equals(项, "MonoBleedingEdge", StringComparison.OrdinalIgnoreCase)
            || 项.EndsWith("_Data", StringComparison.OrdinalIgnoreCase)
            || string.Equals(项, "SaveData", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Path.GetExtension(项), ".rpgsave", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Path.GetExtension(项), ".sav", StringComparison.OrdinalIgnoreCase));

        if (有压缩包 || 有特征名 || 最大大小 >= 大文件阈值)
            徽标 |= 枚举_清理徽标.疑似非壁纸;

        return 徽标;
    }

    private static void 递归统计(
        string 目录,
        CancellationToken 令牌,
        ref int 文件数,
        ref long 大小,
        ref string 最大文件,
        ref long 最大大小,
        List<string> 顶层项)
    {
        Stack<string> 待处理 = new();
        待处理.Push(目录);

        bool 第一层 = true;

        while (待处理.Count > 0)
        {
            令牌.ThrowIfCancellationRequested();
            string 当前 = 待处理.Pop();

            try
            {
                foreach (string 子目录 in Directory.EnumerateDirectories(当前))
                {
                    if (第一层)
                        顶层项.Add(Path.GetFileName(子目录));

                    待处理.Push(子目录);
                }

                foreach (string 文件 in Directory.EnumerateFiles(当前))
                {
                    if (第一层)
                        顶层项.Add(Path.GetFileName(文件));

                    try
                    {
                        long 长度 = new FileInfo(文件).Length;
                        文件数++;
                        大小 += 长度;

                        if (长度 > 最大大小)
                        {
                            最大大小 = 长度;
                            最大文件 = Path.GetFileName(文件);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            catch (Exception)
            {
            }

            第一层 = false;
        }
    }

    private static bool 清单能解析(string 清单路径)
    {
        try
        {
            byte[] 内容 = File.ReadAllBytes(清单路径);
            JsonDocumentOptions 选项 = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

            ReadOnlySpan<byte> 正文 = 去BOM(内容);

            Utf8JsonReader 读取器 = new(正文);

            if (JsonDocument.TryParseValue(ref 读取器, out JsonDocument? 文档))
            {
                文档?.Dispose();
                return true;
            }

            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static ReadOnlySpan<byte> 去BOM(byte[] 内容)
        => 内容.Length >= 3 && 内容[0] == 0xEF && 内容[1] == 0xBB && 内容[2] == 0xBF
            ? 内容.AsSpan(3)
            : 内容.AsSpan();

    private static DateTime SafeLastWrite(string 目录)
    {
        try
        {
            return Directory.GetLastWriteTime(目录);
        }
        catch (Exception)
        {
            return DateTime.MinValue;
        }
    }

    internal static string 换算大小(long 字节)
    {
        double 尺寸 = 字节;
        int 单位级 = 0;

        while (尺寸 >= 1024 && 单位级 < 3)
        {
            尺寸 /= 1024;
            单位级++;
        }

        string 单位 = 单位级 switch { 1 => "KB", 2 => "MB", 3 => "GB", _ => "B" };
        return 尺寸.ToString("0.0") + 单位;
    }
}