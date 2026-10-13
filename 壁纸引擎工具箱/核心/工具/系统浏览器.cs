using System;
using System.Diagnostics;
using NLog;

namespace _壁纸引擎工具箱.核心;

/// <summary>系统浏览器：把网址交给系统默认浏览器打开</summary>
public static class 系统浏览器
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>打开网址；失败记日志并返回假（调用方自行决定怎么提示）</summary>
    /// <param name="地址">要打开的网址</param>
    public static bool 打开(string? 地址)
    {
        if (string.IsNullOrWhiteSpace(地址))
            return false;

        try
        {
            Process.Start(new ProcessStartInfo { FileName = 地址, UseShellExecute = true });
            return true;
        }
        catch (Exception 异常)
        {
            日志.警告($"打开网址失败（已忽略）。地址<{地址}>，异常信息如下:\n{异常.Message}");
            return false;
        }
    }
}
