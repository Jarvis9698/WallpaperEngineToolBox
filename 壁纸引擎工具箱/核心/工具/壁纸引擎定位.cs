using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using NLog;
using _壁纸引擎工具箱.核心.本地设置系统;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 壁纸引擎定位：多个来源互为托底，按开销从低到高依次尝试，命中即停
/// <para>来源顺序：1 记忆（设置里配过的官方备份目录反推）→ 2 Steam 卸载项 → 3 服务命令行 → 4 Steam 库清单 → 5 运行进程</para>
/// <para>每个来源的结果都要过《校验安装目录》（目录存在且含特征文件），不合格就降级到下一个来源</para>
/// <para>不依赖进程名：64 位系统进程是 wallpaper64、32 位是 wallpaper32，进程只作为最后的兜底来源</para>
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "CA1416:验证平台兼容性",
    Justification = "注册表读取集中在取注册表字符串/取注册表子键名称里，且已有 OperatingSystem.IsWindows() 判断；其余平台一律返回 null")]
public static class 壁纸引擎定位
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>Wallpaper Engine 的 Steam 应用标识（Steam 库里的清单名为 appmanifest_431960.acf）</summary>
    private const string 应用标识 = "431960";

    /// <summary>安装目录的特征文件：命中任一个即认定是安装目录（比目录名可靠）</summary>
    private static readonly string[] 特征文件 = ["wallpaper64.exe", "wallpaper32.exe", @"bin\wallpaperui.exe"];

    /// <summary>可能的进程名，按优先级排列</summary>
    private static readonly string[] 进程名列表 = ["wallpaper64", "wallpaper32"];

    /// <summary>WE 的服务名（其 ImagePath 的命令行里带着安装目录）</summary>
    private const string 服务名 = "Wallpaper Engine Service";

    /// <summary>Steam 库里的默认安装目录名（清单里 installdir 缺省时使用）</summary>
    private const string 默认安装目录名 = "wallpaper_engine";

    /// <summary>注册表两个视图（Steam 卸载项、服务项可能只写在其中一个视图里）</summary>
    private static readonly RegistryView[] 注册表视图列表 = [RegistryView.Registry64, RegistryView.Registry32];

    /// <summary>
    /// 定位安装目录：多来源依次尝试，命中即停（全部失败返回 null）
    /// </summary>
    public static string? 定位安装目录()
    {
        return 依次尝试(
            ("记忆", 从记忆定位),
            ("Steam 卸载项", 从卸载项定位),
            ("服务命令行", 从服务定位),
            ("Steam 库", 从Steam库定位),
            ("运行进程", 从进程定位));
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
    /// 定位订阅壁纸目录：**优先 Steam 工坊内容目录**（<c>&lt;Steam 库&gt;\steamapps\workshop\content\431960</c>，这才是 Steam 实际下载订阅壁纸的地方），
    /// 找不到时回落《定位创意工坊目录》（<c>&lt;安装目录&gt;\projects\myprojects</c>，即「我的项目」）
    /// <para>两个来源都不存在时返回 null（例如全新安装、还没订阅过任何壁纸）</para>
    /// </summary>
    public static string? 定位订阅壁纸目录()
    {
        foreach (string 库目录 in 枚举已知库目录())
        {
            string 工坊目录 = Path.Combine(库目录, "steamapps", "workshop", "content", 应用标识);
            if (Directory.Exists(工坊目录))
            {
                日志.记录($"订阅壁纸目录已定位：来源<Steam 工坊内容目录>，目录<{工坊目录}>");
                return 工坊目录;
            }
        }

        return 定位创意工坊目录();
    }

    /// <summary>
    /// 枚举已知的 Steam 库目录：Steam 注册表登记的库 + 由 Wallpaper Engine 安装目录反推出来的库（去重）
    /// </summary>
    private static IEnumerable<string> 枚举已知库目录()
    {
        var 已给 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (取注册表字符串(RegistryHive.CurrentUser, RegistryView.Registry64, @"Software\Valve\Steam", "SteamPath") is string Steam目录
            && Directory.Exists(Steam目录))
        {
            foreach (string 库目录 in 枚举库目录(Path.GetFullPath(Steam目录)))
            {
                if (已给.Add(库目录))
                    yield return 库目录;
            }
        }

        // 安装目录形如 <库>\steamapps\common\wallpaper_engine，上跳两级即库根
        if (定位安装目录() is string 安装目录)
        {
            string? 公共目录 = Path.GetDirectoryName(Path.GetDirectoryName(安装目录));
            string? 库根 = 公共目录 is null ? null : Path.GetDirectoryName(公共目录);

            if (库根 is not null && Directory.Exists(库根) && 已给.Add(库根))
                yield return 库根;
        }
    }

    /// <summary>
    /// 定位创意工坊目录（订阅壁纸，安装目录\projects\myprojects）
    /// <para>校验只到"安装目录下的 projects 存在"这一层：用户还没订阅过壁纸时 myprojects 尚未创建，
    /// 但路径仍然是正确路径，是否提示目录不存在交给设置页的缺失提示</para>
    /// </summary>
    public static string? 定位创意工坊目录()
    {
        string? 安装目录 = 定位安装目录();
        if (安装目录 is null)
            return null;

        string 项目目录 = Path.Combine(安装目录, "projects");
        return Directory.Exists(项目目录) ? Path.Combine(项目目录, "myprojects") : null;
    }

    /// <summary>
    /// 依次尝试各来源：第一个通过《校验安装目录》的胜出，并记一条日志（便于排查到底是谁命中的）
    /// </summary>
    private static string? 依次尝试(params (string 来源, Func<string?> 取值)[] 来源列表)
    {
        foreach ((string 来源, Func<string?> 取值) in 来源列表)
        {
            try
            {
                if (取值() is not string 目录)
                    continue;

                日志.记录($"壁纸引擎安装目录已定位：来源<{来源}>，目录<{目录}>");
                return 目录;
            }
            catch (Exception 异常)
            {
                日志.警告($"来源<{来源}>定位壁纸引擎安装目录异常（已跳过）。异常信息如下:\n{异常}");
            }
        }

        return null;
    }

    /// <summary>
    /// 来源一（开销最低）：记忆——设置里已配过的官方备份目录反推安装目录（…\projects\backup 上跳两级）
    /// </summary>
    private static string? 从记忆定位()
    {
        string 备份目录 = 本地设置管理器.当前本地设置.官方备份目录;
        if (string.IsNullOrWhiteSpace(备份目录))
            return null;

        string? 项目目录 = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(备份目录));
        string? 安装目录 = 项目目录 is null ? null : Path.GetDirectoryName(项目目录);
        return 安装目录 is not null && 校验安装目录(安装目录) ? 安装目录 : null;
    }

    /// <summary>
    /// 来源二：Steam 卸载项（HKLM 两个视图）—— 一次注册表读取，由 Steam 自己维护，无需 Steam 运行
    /// </summary>
    private static string? 从卸载项定位()
    {
        string 子键 = $@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App {应用标识}";

        foreach (RegistryView 视图 in 注册表视图列表)
        {
            string? 目录 = 取注册表字符串(RegistryHive.LocalMachine, 视图, 子键, "InstallLocation");
            if (目录 is not null && 校验安装目录(目录))
                return 目录;
        }

        return null;
    }

    /// <summary>
    /// 来源三：WE 服务的 ImagePath —— 命令行形如 "C:\WINDOWS\SysWOW64\wallpaperservice32.exe" -p "…\wallpaper64.exe"
    /// <para>先按已知服务名读，读不到再扫服务列表（扫描开销大，排在已知名之后）；服务程序本身被拷到 System32/SysWOW64，不能取它所在目录</para>
    /// </summary>
    private static string? 从服务定位()
    {
        foreach (RegistryView 视图 in 注册表视图列表)
        {
            string 子键 = $@"SYSTEM\CurrentControlSet\Services\{服务名}";
            if (取注册表字符串(RegistryHive.LocalMachine, 视图, 子键, "ImagePath") is string 命令行
                && 从命令行取安装目录(命令行) is string 目录)
            {
                return 目录;
            }
        }

        string 服务根键 = @"SYSTEM\CurrentControlSet\Services";
        foreach (string 子键名 in 取注册表子键名称(RegistryHive.LocalMachine, RegistryView.Registry64, 服务根键))
        {
            if (!子键名.Contains("wallpaper", StringComparison.OrdinalIgnoreCase))
                continue;

            string 子键 = $@"{服务根键}\{子键名}";
            if (取注册表字符串(RegistryHive.LocalMachine, RegistryView.Registry64, 子键, "ImagePath") is string 命令行
                && 从命令行取安装目录(命令行) is string 目录)
            {
                return 目录;
            }
        }

        return null;
    }

    /// <summary>
    /// 从命令行取安装目录：在引号片段里找 wallpaper32.exe / wallpaper64.exe，取它所在目录
    /// </summary>
    private static string? 从命令行取安装目录(string 命令行)
    {
        string 展开后 = Environment.ExpandEnvironmentVariables(命令行);

        foreach (string 片段 in 取引号片段(展开后))
        {
            string 文件名 = Path.GetFileName(片段);
            if (!文件名.Equals("wallpaper32.exe", StringComparison.OrdinalIgnoreCase)
                && !文件名.Equals("wallpaper64.exe", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? 目录 = Path.GetDirectoryName(片段);
            if (目录 is not null && 校验安装目录(目录))
                return 目录;
        }

        return null;
    }

    /// <summary>
    /// 来源四：Steam 库清单 —— SteamPath（注册表）→ libraryfolders.vdf 的所有库 → appmanifest_431960.acf 的 installdir
    /// </summary>
    private static string? 从Steam库定位()
    {
        string? Steam目录 = 取注册表字符串(RegistryHive.CurrentUser, RegistryView.Registry64, @"Software\Valve\Steam", "SteamPath");
        if (string.IsNullOrWhiteSpace(Steam目录) || !Directory.Exists(Steam目录))
            return null;

        foreach (string 库目录 in 枚举库目录(Path.GetFullPath(Steam目录)))
        {
            string 安装目录 = 取库内安装目录(库目录);
            if (校验安装目录(安装目录))
                return 安装目录;
        }

        return null;
    }

    /// <summary>
    /// 来源五（最后兜底）：运行中的进程 —— 取主模块所在目录（进程已退出 / 权限不足则跳过）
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
                    if (目录 is not null && 校验安装目录(目录))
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

    /// <summary>
    /// 校验候选目录：目录存在，且含《特征文件》里任一个（挡掉陈旧路径、误命中的同名目录）
    /// </summary>
    private static bool 校验安装目录(string 目录)
    {
        if (!Directory.Exists(目录))
            return false;

        foreach (string 特征 in 特征文件)
        {
            if (File.Exists(Path.Combine(目录, 特征)))
                return true;
        }

        return false;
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

    /// <summary>
    /// 取字符串里所有双引号片段（Windows 命令行参数用）
    /// </summary>
    private static IEnumerable<string> 取引号片段(string 内容)
    {
        int 位置 = 0;
        while (位置 < 内容.Length)
        {
            int 起始 = 内容.IndexOf('"', 位置);
            if (起始 < 0)
                yield break;

            int 结束 = 内容.IndexOf('"', 起始 + 1);
            if (结束 < 0)
                yield break;

            yield return 内容[(起始 + 1)..结束];
            位置 = 结束 + 1;
        }
    }

    /// <summary>
    /// 读注册表字符串值（非 Windows 或读取失败一律返回 null，不抛异常）
    /// </summary>
    private static string? 取注册表字符串(RegistryHive 主键, RegistryView 视图, string 子键路径, string 值名称)
    {
        if (!OperatingSystem.IsWindows())
            return null;

        try
        {
            using RegistryKey 主键对象 = RegistryKey.OpenBaseKey(主键, 视图);
            using RegistryKey? 子键 = 主键对象.OpenSubKey(子键路径);
            return 子键?.GetValue(值名称)?.ToString();
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// 枚举注册表子键名称（非 Windows 或读取失败返回空）
    /// </summary>
    private static IEnumerable<string> 取注册表子键名称(RegistryHive 主键, RegistryView 视图, string 子键路径)
    {
        if (!OperatingSystem.IsWindows())
            yield break;

        RegistryKey? 子键 = null;
        try
        {
            子键 = RegistryKey.OpenBaseKey(主键, 视图).OpenSubKey(子键路径);
        }
        catch (Exception)
        {
            子键 = null;
        }

        if (子键 is null)
            yield break;

        using (子键)
        {
            foreach (string 名称 in 子键.GetSubKeyNames())
                yield return 名称;
        }
    }
}
