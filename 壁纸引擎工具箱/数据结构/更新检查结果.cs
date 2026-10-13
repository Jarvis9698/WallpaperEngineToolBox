using System;

namespace _壁纸引擎工具箱.数据结构;

/// <summary>更新检查结果</summary>
/// <param name="状态">结果状态</param>
/// <param name="最近版本">远端最新版本（未找到 / 失败时为空）</param>
/// <param name="来源">命中的来源名（Gitee / GitHub）</param>
public sealed record 更新检查结果(枚举_更新检查状态 状态, Version? 最近版本 = null, string 来源 = "");
