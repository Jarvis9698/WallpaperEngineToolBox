using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 壁纸引擎定位：从运行中的进程或 Steam 库推断 Wallpaper Engine 的安装目录
/// <para>官方备份目录 = 安装目录下的 projects\backup</para>
/// <para>进程名随系统位数变化：64 位系统是 wallpaper64，32 位系统是 wallpaper32（旧版只认 wallpaper32）</para>
/// </summary>
public static class 壁纸引擎定位
{
    /// <summary>Wallpaper Engine 的 Steam 应用标识（Steam 库里的清单名为 appmanifest_431960.acf）</summary>
    private const string 应用标识 = "431960";

    /// <summary>可能的进程名，按优先级排列</summary>
    private static readonly string[] 进程名列表 = ["wallpaper64", "wallpaper32"];

    /// <summary>Steam 库里的默认安装目录名（清单里 installdir 缺省时使用）</summary>
    private const string 默认安装目录名 = "wallpaper_engine";

    /// <summary>
    /// 定位安装目录：先看运行中的进程，再从 Steam 库反查（两者都取不到时返回 null）
    /// </summary>
    public static string? 定位安装目录()
    {
        return 从进程定位() ?? 从Steam库定位();
    }

    /// <summary>
    /// 定位官方备份目录（安装目录\projects\backup）；取不到安装目录时返回 null
    /// <para>不负责创建目录，是否落盘由调用方决定</para>
    /// </summary>
    public static string? 定位官方备份目录()
    {
        string? 安装目录 = 定位安装目录();
        return 安装目录 is null ? null : Path.Combine(安装目录, "projects", "backup");
    }

    /// <summary>
    /// 从运行中的进程定位：取主模块所在目录（进程已退出或权限不足则跳过）
    /// </summary>
    private static string? 从进程定位()
    {
        foreach (string 进程名 in 进程名列表)
        {
            Process[] 进程列表;
            try
            {
                进程列表 = Process.GetProcessesByName(进程名);
            }
            catch (Exception)
            {
                continue;
            }

            try
            {
                foreach (Process 进程 in 进程列表)
                {
                    string? 程序路径 = 尝试取程序路径(进程);
                    string? 目录 = 程序路径 is null ? null : Path.GetDirectoryName(程序路径);
                    if (目录 is not null && Directory.Exists(目录))
                        return 目录;
                }
            }
            finally
            {
                foreach (Process 进程 in 进程列表)
                    进程.Dispose();
            }
        }

        return null;
    }

    private static string? 尝试取程序路径(Process 进程)
    {
        try
        {
            return 进程.MainModule?.FileName;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// 从 Steam 库定位：读注册表里的 Steam 目录，再按库清单找安装目录
    /// </summary>
    private static string? 从Steam库定位()
    {
        try
        {
            string? Steam目录 = 注册表工具.获取string值("SteamPath", @"Software\Valve\Steam");
            if (string.IsNullOrWhiteSpace(Steam目录) || !Directory.Exists(Steam目录))
                return null;

            foreach (string 库目录 in 枚举库目录(Path.GetFullPath(Steam目录)))
            {
                string 安装目录 = 取库内安装目录(库目录);
                if (Directory.Exists(安装目录))
                    return 安装目录;
            }
        }
        catch (Exception)
        {
            return null;
        }

        return null;
    }

    /// <summary>
    /// 枚举 Steam 库目录：Steam 自身 + libraryfolders.vdf 里登记的全部库
    /// </summary>
    private static IEnumerable<string> 枚举库目录(string Steam目录)
    {
        yield return Steam目录;

        string 库清单 = Path.Combine(Steam目录, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(库清单))
            yield break;

        foreach (string 行 in File.ReadLines(库清单))
        {
            if (取引号内容(行, "path") is not string 库路径)
                continue;

            // vdf 里路径的分隔符是转义后的反斜杠
            string 路径 = 库路径.Replace(@"\\", @"\");
            if (Directory.Exists(路径))
                yield return 路径;
        }
    }

    /// <summary>
    /// 取某个库里 Wallpaper Engine 的安装目录：清单里的 installdir 优先，缺省用默认目录名
    /// </summary>
    private static string 取库内安装目录(string 库目录)
    {
        string 清单文件 = Path.Combine(库目录, "steamapps", $"appmanifest_{应用标识}.acf");
        if (!File.Exists(清单文件))
            return Path.Combine(库目录, "steamapps", "common", 默认安装目录名);

        foreach (string 行 in File.ReadLines(清单文件))
        {
            if (取引号内容(行, "installdir") is string 目录名 && !string.IsNullOrWhiteSpace(目录名))
                return Path.Combine(库目录, "steamapps", "common", 目录名);
        }

        return Path.Combine(库目录, "steamapps", "common", 默认安装目录名);
    }

    /// <summary>
    /// 取一行里 <c>"键" "值"</c> 形式的值（vdf / acf 都是这种写法）
    /// </summary>
    private static string? 取引号内容(string 行, string 键)
    {
        int 键位置 = 行.IndexOf($"\"{键}\"", StringComparison.Ordinal);
        if (键位置 < 0)
            return null;

        int 起始 = 行.IndexOf('"', 键位置 + 键.Length + 2);
        if (起始 < 0)
            return null;

        int 结束 = 行.IndexOf('"', 起始 + 1);
        return 结束 < 0 ? null : 行[(起始 + 1)..结束];
    }
}
