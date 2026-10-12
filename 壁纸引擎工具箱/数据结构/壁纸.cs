using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Serialization;

namespace _壁纸引擎工具箱.数据结构;

/// <summary>
/// 壁纸 —— 对应一个壁纸目录及其 <c>project.json</c>
/// <para>字段名与 project.json 一一对应（小写英文 → 中文属性），未知字段自动忽略</para>
/// </summary>
public class 壁纸
{
    /// <summary>目录 ID（壁纸唯一标识；解包仓库的目录名要去掉 <c>_unpack</c> 后缀）</summary>
    [JsonPropertyName("id")]
    public string 标识 { get; set; } = string.Empty;

    /// <summary>壁纸名称 ⬅ project.json → title</summary>
    [JsonPropertyName("title")]
    public string 名称 { get; set; } = string.Empty;

    /// <summary>年龄分级原文 ⬅ project.json → contentrating（Everyone / Questionable / Mature，可能缺失）</summary>
    [JsonPropertyName("contentrating")]
    public string 年龄分级 { get; set; } = string.Empty;

    /// <summary>壁纸类型 ⬅ project.json → type（video / scene / web / …，可能缺失）</summary>
    [JsonPropertyName("type")]
    public string 类型 { get; set; } = string.Empty;

    /// <summary>预览图文件名 ⬅ project.json → preview（缺失时由解析工具按候选名探测）</summary>
    [JsonPropertyName("preview")]
    public string 预览图文件名 { get; set; } = string.Empty;

    /// <summary>壁纸目录路径（末尾带分隔符）</summary>
    public string 目录路径 { get; set; } = string.Empty;

    /// <summary>壁纸所属仓库</summary>
    public 枚举_壁纸仓库 仓库 { get; set; }

    /// <summary>目录大小（字节）；**加载完才在后台补算**，界面在《已统计大小》为假时显示「统计中…」</summary>
    public long 目录大小 { get; set; }

    /// <summary>目录大小是否已统计（大小不进加载主流程：进页面先出卡片，统计在后台跑；见《功能/壁纸加载器》）</summary>
    public bool 已统计大小 { get; set; }

    /// <summary>project.json 的最后修改时间（差异比对依据）</summary>
    public DateTime 最后修改时间 { get; set; }

    /// <summary>预览图完整路径（文件名缺失时为空串）</summary>
    public string 预览图完整路径
        => string.IsNullOrEmpty(预览图文件名) ? string.Empty : Path.Combine(目录路径, 预览图文件名);

    /// <summary>
    /// 类型显示文本：统一成「首字母大写」的词 —— project.json 里的 <c>type</c> 大小写不统一（web / Web / WEB），
    /// 界面上统一成「Web」这种看着舒服的写法；缺失时给占位符「—」
    /// <para>多个词的（极少见）按空格拆开，各自首字母大写、其余小写</para>
    /// </summary>
    public string 类型显示文本
    {
        get
        {
            if (string.IsNullOrWhiteSpace(类型))
                return "—";

            List<string> 规范词 = new();

            foreach (string 词 in 类型.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries))
                规范词.Add(词.Length == 1 ? 词.ToUpperInvariant() : char.ToUpperInvariant(词[0]) + 词[1..].ToLowerInvariant());

            return string.Join(" ", 规范词);
        }
    }

    /// <summary>
    /// 目录大小文本，自带单位（B / KB / MB / GB），保留一位小数
    /// <para>与旧版的差异：旧版用 1000 判断、1024 换算（1000~1023 字节会显示成 1000.0B），这里统一按 1024 判断与换算</para>
    /// </summary>
    public string 获取大小文本()
    {
        double 尺寸 = 目录大小;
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
