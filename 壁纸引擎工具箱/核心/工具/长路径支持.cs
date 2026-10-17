using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.Win32;
using _壁纸引擎工具箱.数据结构;
using NLog;
using _壁纸引擎工具箱.核心.启动;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 长路径支持：Windows 传统路径上限（260 字符 / MAX_PATH）的根除方案（见《开发文档/后端设计》§7）
/// <para>三块：① 应用侧 —— <c>app.manifest</c> 声明 <c>longPathAware</c>（已声明；声明后 .NET 的 IO 全面支持长路径）；
/// ② 系统侧 —— <c>HKLM\SYSTEM\CurrentControlSet\Control\FileSystem</c> 的 <c>LongPathsEnabled</c>（检测见《若系统已开启》；
/// 未开启时设置页给引导，用户点了「一键开启」才走《尝试开启_异步》**在授权后**写入）；
/// ③ 自身约定 —— 能短就短 + 操作前长度预检（给《文件工具》用）</para>
/// <para>写入永远由用户点按钮触发（UAC 授权窗口即确认），启动时不碰系统设置</para>
/// <para>Shell / COM（如回收站用的 IFileOperation）要「清单声明 + 系统开关」齐备才完整支持长路径 —— 这也是系统开关必须引导用户开启的原因</para>
/// </summary>
public static class 长路径支持
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>路径长度预检阈值（小于 MAX_PATH 的 260，给目标路径与中间产物留余量）</summary>
    public const int 预检阈值 = 240;

    /// <summary>开启系统开关的命令（设置页展示与复制用；需要管理员权限，改完要重启系统）</summary>
    public const string 开启命令 =
        "reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Control\\FileSystem\" /v LongPathsEnabled /t REG_DWORD /d 1 /f";

    /// <summary>登记启动步骤：只读检测系统开关并记日志（不修改任何系统设置）</summary>
    [ModuleInitializer]
    internal static void 注册启动步骤()
    {
        启动系统.注册(启动步骤.同步("长路径检测", 100, 记录启动检测));
    }

    /// <summary>
    /// 系统是否已开启长路径支持（**只读**；非 Windows 或读取失败返回 null，调用方按「不提示」处理）
    /// </summary>
    public static bool? 若系统已开启()
    {
        if (!OperatingSystem.IsWindows())
            return null;

        try
        {
            using RegistryKey? 子键 = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)
                .OpenSubKey(@"SYSTEM\CurrentControlSet\Control\FileSystem");

            return 子键?.GetValue("LongPathsEnabled") is int 值 ? 值 != 0 : false;
        }
        catch (Exception 异常)
        {
            日志.警告($"读取系统长路径开关失败（按「不提示」处理）。异常信息如下:\n{异常}");
            return null;
        }
    }

    /// <summary>
    /// 一键开启：以管理员身份执行《开启命令》（弹 UAC 授权），跑完回读系统开关
    /// <para>授权由用户在 UAC 窗口里点；取消（错误码 1223）与执行失败都如实返回，绝不静默</para>
    /// <para>开关写进注册表后要**重启系统**才对程序生效，提示文案在设置页</para>
    /// </summary>
    public static async Task<枚举_长路径开启结果> 尝试开启_异步()
    {
        if (!OperatingSystem.IsWindows())
            return 枚举_长路径开启结果.失败;

        if (若系统已开启() == true)
            return 枚举_长路径开启结果.成功;

        (枚举_长路径开启结果 结果, int 退出码) = await 执行命令_异步(开启命令, 提权: true);

        if (结果 != 枚举_长路径开启结果.成功)
            return 结果;

        bool 已开启 = 若系统已开启() == true;
        日志.记录($"一键开启长路径支持：命令执行完成（退出码 {退出码}），回读系统开关 = {(已开启 ? "已开启" : "仍是关闭")}；重启系统后生效。");

        return 已开启 ? 枚举_长路径开启结果.成功 : 枚举_长路径开启结果.未生效;
    }

    /// <summary>
    /// 执行一条命令并取退出码（<paramref name="提权"/> 为真时经 ShellExecute 的 runas 走 UAC）
    /// <para>提权为假仅供验证手法与将来的复用：拿真实命令非提权跑一次，就能在不动系统设置的前提下
    /// 走通行「进程起得来、退出码读得到、失败判得出」这条路（见《开发文档/功能/排错与验证》）</para>
    /// </summary>
    /// <param name="命令">要执行的命令（经 cmd.exe /c 执行，与设置页展示给用户的那条一致）</param>
    /// <param name="提权">是否要求管理员权限</param>
    internal static async Task<(枚举_长路径开启结果 结果, int 退出码)> 执行命令_异步(string 命令, bool 提权)
    {
        try
        {
            ProcessStartInfo 启动信息 = new("cmd.exe", $"/c {命令}")
            {
                UseShellExecute = true,                      // 提权必须走 ShellExecute（runas 只在这条路上生效）
                WindowStyle = ProcessWindowStyle.Hidden,
            };

            if (提权)
                启动信息.Verb = "runas";

            using Process? 进程 = Process.Start(启动信息);

            if (进程 is null)
            {
                日志.警告($"长路径开关命令没能启动（提权={提权}）。");
                return (枚举_长路径开启结果.失败, -1);
            }

            await 进程.WaitForExitAsync();

            if (进程.ExitCode != 0)
            {
                日志.警告($"长路径开关命令退出码 {进程.ExitCode}（提权={提权}）：<{命令}>");
                return (枚举_长路径开启结果.失败, 进程.ExitCode);
            }

            return (枚举_长路径开启结果.成功, 0);
        }
        catch (Win32Exception 异常) when (异常.NativeErrorCode == 1223)
        {
            日志.记录("长路径开关命令：用户在授权窗口里取消了（没有改动系统设置）。");
            return (枚举_长路径开启结果.已取消, 1223);
        }
        catch (Exception 异常)
        {
            日志.警告($"长路径开关命令执行失败（提权={提权}）。异常信息如下:\n{异常}");
            return (枚举_长路径开启结果.失败, -1);
        }
    }

    /// <summary>
    /// 路径长度预检：达到《预检阈值》即认为需要提示（复制 / 删除 / 解包前调用，见阶段三 3-1《文件工具》）
    /// </summary>
    /// <param name="路径">完整路径</param>
    public static bool 若路径过长(string 路径) => 路径.Length >= 预检阈值;

    private static void 记录启动检测()
    {
        bool? 已开启 = 若系统已开启();

        if (已开启 is null)
            日志.记录("长路径检测：当前平台不需要该设置（非 Windows 或读取不到开关）。");
        else if (已开启 == true)
            日志.记录("长路径检测：系统已开启长路径支持（LongPathsEnabled = 1）；应用清单已声明 longPathAware。");
        else
            日志.记录("长路径检测：系统未开启长路径支持（LongPathsEnabled = 0）；应用清单已声明 longPathAware，深目录仍可能报「路径太长」——设置页已给出开启引导（只读检测，未改动系统设置）。");
    }
}