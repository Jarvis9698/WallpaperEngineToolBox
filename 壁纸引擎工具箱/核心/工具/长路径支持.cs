using System;
using System.Runtime.CompilerServices;
using Microsoft.Win32;
using NLog;
using _壁纸引擎工具箱.核心.启动;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 长路径支持：Windows 传统路径上限（260 字符 / MAX_PATH）的根除方案（见《开发文档/后端设计》§7）
/// <para>三块：① 应用侧 —— <c>app.manifest</c> 声明 <c>longPathAware</c>（已声明；声明后 .NET 的 IO 全面支持长路径）；
/// ② 系统侧 —— <c>HKLM\SYSTEM\CurrentControlSet\Control\FileSystem</c> 的 <c>LongPathsEnabled</c>（本类**只读检测**，
/// 不代替用户改注册表；未开启时由设置页给引导）；③ 自身约定 —— 能短就短 + 操作前长度预检（给《文件工具》用）</para>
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