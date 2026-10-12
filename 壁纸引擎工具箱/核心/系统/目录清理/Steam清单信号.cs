using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NLog;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 订阅仓的 Steam 清单信号（设计稿里的 M1）：读 appworkshop_431960.acf 的 WorkshopItemsInstalled 段
/// <para>段里的 ID 就是「Steam 认为已安装」的壁纸；不在段里的 = Steam 不跟踪（订阅被移除后的残留，删了是纯清理）</para>
/// <para>acf 是 Valve KeyValues 文本（不是 JSON）；读不到 / 解析不出 → 返回 null，调用方按「Steam 认为已安装」保守处理</para>
/// </summary>
public static class Steam清单信号
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();
    private static readonly Regex 段内标识 = new("^\\s*\"(\\d{6,})\"", RegexOptions.Multiline | RegexOptions.Compiled);

    /// <summary>
    /// 读「Steam 认为已安装」的壁纸标识集（读不到返回 null）
    /// </summary>
    /// <param name="订阅目录">订阅壁纸目录（Steam 工坊 content\&lt;应用标识&gt;）</param>
    public static IReadOnlySet<string>? 读取已安装集(string 订阅目录)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(订阅目录))
                return null;

            string 标识目录 = Path.GetFileName(Path.TrimEndingDirectorySeparator(订阅目录));
            string? acf = 从上级找清单(订阅目录, 标识目录);

            if (acf is null)
            {
                日志.调试($"目录清理：没找到 Steam 清单<appworkshop_{标识目录}.acf>（已从<{订阅目录}>向上找 4 层），订阅仓候选按「Steam 认为已安装」保守处理。");
                return null;
            }

            string 内容 = File.ReadAllText(acf);
            int 段起 = 内容.IndexOf("\"WorkshopItemsInstalled\"", StringComparison.Ordinal);

            if (段起 < 0)
                return null;

            int 括号起 = 内容.IndexOf('{', 段起);

            if (括号起 < 0)
                return null;

            int 深度 = 0;
            int 括号终 = -1;

            for (int i = 括号起; i < 内容.Length; i++)
            {
                if (内容[i] == '{')
                    深度++;
                else if (内容[i] == '}')
                {
                    深度--;

                    if (深度 == 0)
                    {
                        括号终 = i;
                        break;
                    }
                }
            }

            if (括号终 < 0)
                return null;

            HashSet<string> 标识集 = new(StringComparer.OrdinalIgnoreCase);

            foreach (Match 匹配 in 段内标识.Matches(内容.Substring(括号起, 括号终 - 括号起)))
                标识集.Add(匹配.Groups[1].Value);

            return 标识集;
        }
        catch (Exception 异常)
        {
            日志.警告($"目录清理：读 Steam 清单失败（订阅仓候选按「Steam 认为已安装」保守处理）。异常信息如下:\n{异常.Message}");
            return null;
        }
    }

    /// <summary>
    /// 从订阅目录往上级找清单：工坊目录在不同 Steam 版本里位置不同（content 的同级或更上一级都可能），逐级找最稳
    /// </summary>
    /// <param name="订阅目录">订阅壁纸目录</param>
    /// <param name="标识目录">应用标识（如 431960）</param>
    private static string? 从上级找清单(string 订阅目录, string 标识目录)
    {
        string? 当前 = Path.TrimEndingDirectorySeparator(订阅目录);

        for (int 层 = 0; 层 < 4 && 当前 is not null; 层++)
        {
            当前 = Path.GetDirectoryName(当前);

            if (当前 is null)
                break;

            string 候选 = Path.Combine(当前, $"appworkshop_{标识目录}.acf");

            if (File.Exists(候选))
                return 候选;
        }

        return null;
    }
}