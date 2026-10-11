using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 目录解析：壁纸目录 → 《壁纸》
/// <para>读取规则见《开发文档/后端设计》§3.1.2：JSON 靠解析（不用字符串抠字段）、
/// 未知字段忽略、缺字段回落、预览图"先认清单字段、再探测固定候选名"、坏数据跳过并记日志</para>
/// <para>注意：框架《工具》的 JSON 设置不含容错选项，故 project.json 用本类自己的读取设置（见类内《读取设置》）</para>
/// </summary>
public static class 目录解析
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>壁纸清单文件名</summary>
    public const string 清单文件名 = "project.json";

    /// <summary>预览图候选名（清单缺 preview 字段时按此顺序探测，不做目录全扫）</summary>
    private static readonly string[] 预览图候选名 = ["preview.jpg", "preview.png", "preview.gif", "preview.webp"];

    /// <summary>project.json 的读取设置：容错优先（大小写不敏感、允许注释与尾逗号、字符串数字也认）</summary>
    private static readonly JsonSerializerOptions 读取设置 = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    /// <summary>
    /// 解析一个壁纸目录（目录不存在 / 没有清单 / 清单坏掉时返回 null，并记日志；取消会抛 <see cref="OperationCanceledException"/>）
    /// </summary>
    /// <param name="壁纸目录路径">壁纸目录</param>
    /// <param name="规则">该仓库的规则（决定标识怎么来）</param>
    /// <param name="取消令牌">取消令牌</param>
    public static async Task<壁纸?> 解析_异步(string 壁纸目录路径, 接口_仓库规则 规则, CancellationToken 取消令牌 = default)
    {
        string 目录 = Path.TrimEndingDirectorySeparator(壁纸目录路径);
        string 清单路径 = Path.Combine(目录, 清单文件名);

        if (!File.Exists(清单路径))
        {
            日志.调试($"目录<{目录}>没有 {清单文件名}，已跳过。");
            return null;
        }

        壁纸? 结果;

        try
        {
            byte[] 内容 = await File.ReadAllBytesAsync(清单路径, 取消令牌);
            结果 = JsonSerializer.Deserialize<壁纸>(去掉BOM(内容), 读取设置);
        }
        catch (JsonException 异常)
        {
            日志.警告($"解析 {清单文件名} 失败（已跳过该壁纸）。目录<{目录}>，异常信息如下:\n{异常.Message}");
            return null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception 异常)
        {
            日志.警告($"读取 {清单文件名} 失败（已跳过该壁纸）。目录<{目录}>，异常信息如下:\n{异常.Message}");
            return null;
        }

        if (结果 is null)
        {
            日志.警告($"解析 {清单文件名} 得到空对象（已跳过该壁纸）。目录<{目录}>");
            return null;
        }

        结果.标识 = 规则.解析标识(目录);
        结果.仓库 = 规则.仓库;
        结果.目录路径 = 目录 + Path.DirectorySeparatorChar;
        结果.最后修改时间 = File.GetLastWriteTime(清单路径);
        结果.预览图文件名 = 定位预览图(目录, 结果.预览图文件名);   // 目录大小不在这里算：加载完由《壁纸加载器》后台补算（2026-10-11 起）

        if (string.IsNullOrWhiteSpace(结果.标识))
        {
            日志.警告($"目录<{目录}>解析出的标识为空（已跳过该壁纸）。");
            return null;
        }

        return 结果;
    }

    /// <summary>
    /// 去掉 UTF-8 BOM（System.Text.Json 对字节输入不跳 BOM，带 BOM 的清单会报 "'0xEF' is an invalid start of a value"）
    /// </summary>
    private static ReadOnlySpan<byte> 去掉BOM(byte[] 内容)
    {
        return 内容.Length >= 3 && 内容[0] == 0xEF && 内容[1] == 0xBB && 内容[2] == 0xBF
            ? 内容.AsSpan(3)
            : 内容.AsSpan();
    }

    /// <summary>
    /// 定位预览图：先认清单里的文件名，缺失时探测固定候选名，都没有返回空串
    /// </summary>
    /// <param name="壁纸目录路径">壁纸目录</param>
    /// <param name="清单里的预览图名">project.json 里的 preview 字段</param>
    public static string 定位预览图(string 壁纸目录路径, string? 清单里的预览图名)
    {
        if (!string.IsNullOrWhiteSpace(清单里的预览图名)
            && File.Exists(Path.Combine(壁纸目录路径, 清单里的预览图名)))
        {
            return 清单里的预览图名;
        }

        foreach (string 候选 in 预览图候选名)
        {
            if (File.Exists(Path.Combine(壁纸目录路径, 候选)))
                return 候选;
        }

        return string.Empty;
    }

    /// <summary>
    /// 统计目录大小（递归、可取消）：单个文件 / 子目录读不到就跳过，不中断整体
    /// </summary>
    /// <param name="目录路径">目录</param>
    /// <param name="取消令牌">取消令牌</param>
    public static long 统计目录大小(string 目录路径, CancellationToken 取消令牌 = default)
    {
        long 合计 = 0;
        var 待处理 = new Stack<string>();
        待处理.Push(目录路径);

        while (待处理.Count > 0)
        {
            取消令牌.ThrowIfCancellationRequested();
            string 当前 = 待处理.Pop();

            try
            {
                foreach (string 子目录 in Directory.EnumerateDirectories(当前))
                    待处理.Push(子目录);

                foreach (string 文件 in Directory.EnumerateFiles(当前))
                {
                    取消令牌.ThrowIfCancellationRequested();

                    try
                    {
                        合计 += new FileInfo(文件).Length;
                    }
                    catch (Exception)
                    {
                        // 单个文件读不到（权限 / 竞态）就跳过
                    }
                }
            }
            catch (Exception)
            {
                // 整个子目录枚举失败就跳过
            }
        }

        return 合计;
    }
}
