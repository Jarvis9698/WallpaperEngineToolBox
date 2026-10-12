using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 清理白名单：用户在《目录清理》页点过「保留」的目录（仓库 + 目录名）
/// <para>**不是免死金牌**：默认从候选列隐藏，页面上的「包含已保留项」筛选打开后照常显示、可勾选删除</para>
/// <para>存在本地设置里（字段《清理白名单》）；改动即落盘（同一把闸门串行，避免两次保存交错把旧值盖回去）</para>
/// </summary>
public static class 清理白名单
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();
    private static readonly SemaphoreSlim 保存闸门 = new(1, 1);

    /// <summary>当前白名单（直接读本地设置里的列表）</summary>
    public static System.Collections.Generic.IReadOnlyList<清理白名单项> 读取()
        => 本地设置管理器.当前本地设置.清理白名单;

    /// <summary>这一项在白名单里吗</summary>
    public static bool 若已保留(枚举_壁纸仓库 仓库, string 目录名)
        => 读取().Any(项 => 项.仓库 == 仓库 && string.Equals(项.目录名, 目录名, StringComparison.OrdinalIgnoreCase));

    /// <summary>保留：加进白名单并落盘（已在里面则什么都不做）</summary>
    public static async Task< bool> 保留_异步(枚举_壁纸仓库 仓库, string 目录名)
    {
        if (若已保留(仓库, 目录名))
            return false;

        本地设置管理器.当前本地设置.清理白名单.Add(new 清理白名单项(仓库, 目录名, DateTime.Now));
        await 保存_异步();
        日志.记录($"目录清理：保留 <{仓库}/{目录名}>（加入白名单，之后扫描默认不再显示）。");
        return true;
    }

    /// <summary>移出白名单并落盘（不在里面则什么都不做）</summary>
    public static async Task<bool> 移出_异步(枚举_壁纸仓库 仓库, string 目录名)
    {
        int 移除数 = 本地设置管理器.当前本地设置.清理白名单
            .RemoveAll(项 => 项.仓库 == 仓库 && string.Equals(项.目录名, 目录名, StringComparison.OrdinalIgnoreCase));

        if (移除数 == 0)
            return false;

        await 保存_异步();
        日志.记录($"目录清理：把 <{仓库}/{目录名}> 移出白名单（下次扫描重新作为候选出现）。");
        return true;
    }

    /// <summary>
    /// 剔除失效条目：白名单里目录已经不存在的（用户自己删了 / 换了目录设置）——静默清掉并记日志，不弹错
    /// </summary>
    public static async Task 剔除失效_异步()
    {
        int 剔除数 = 本地设置管理器.当前本地设置.清理白名单.RemoveAll(项 =>
        {
            string 目录 = 壁纸管理器.实例.取加载器(项.仓库).目录;

            return string.IsNullOrWhiteSpace(目录)
                || !System.IO.Directory.Exists(System.IO.Path.Combine(目录, 项.目录名));
        });

        if (剔除数 == 0)
            return;

        await 保存_异步();
        日志.记录($"目录清理：白名单里剔除了 {剔除数} 个已不存在的目录。");
    }

    private static async Task 保存_异步()
    {
        await 保存闸门.WaitAsync();

        try
        {
            await 本地设置管理器.保存设置_异步();
        }
        finally
        {
            保存闸门.Release();
        }
    }
}