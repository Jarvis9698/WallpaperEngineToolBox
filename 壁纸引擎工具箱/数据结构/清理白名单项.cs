using System;

namespace _壁纸引擎工具箱.数据结构;

/// <summary>
/// 清理白名单里的一项（用户在《目录清理》页点过「保留」的目录）
/// <para>键 = 仓库 + 目录名：同一标识可能两个仓库都有（实测 3026605859 订阅仓与本地备份仓都有），
/// 而用完整路径的话用户一改目录设置就失效 —— 仓库 + 目录名与目录设置无关</para>
/// </summary>
/// <param name="仓库">所在仓库</param>
/// <param name="目录名">目录名</param>
/// <param name="加入时间">加入白名单的时间（页面上显示「什么时候保留的」）</param>
public sealed record 清理白名单项(枚举_壁纸仓库 仓库, string 目录名, DateTime 加入时间);