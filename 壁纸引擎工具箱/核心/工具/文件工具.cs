using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using NLog;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 文件操作结果：成功数 + 逐项失败原因
/// <para>失败**不中断整批**（《开发文档/后端设计》决策 7：跳过并汇总，调用方把明细给用户看）</para>
/// </summary>
/// <param name="成功数">成功条数</param>
/// <param name="失败项">失败的（路径, 原因）清单</param>
public sealed record 文件操作结果(int 成功数, IReadOnlyList<(string 路径, string 原因)> 失败项);

/// <summary>
/// 文件工具：删除到回收站、复制目录、路径长度预检（阶段三 3-1）
/// <para>删除走 Shell 的 <c>IFileOperation</c>（现代 API：可撤销=进回收站、能拿逐项结果、长路径与 Shell 集成更好），
/// **必须在 STA 线程上执行** —— 本类内部用专门的 STA 工作线程包装，调用方不必操心</para>
/// <para>复制用 .NET 递归复制；**目标已存在时先把目标移入回收站**，绝不永久删除（决策 1）</para>
/// <para>超长路径：复制前对每个目标文件做长度预检（<see cref="长路径支持.预检阈值"/>），过长就条条失败并给出可操作原因，避免拷到一半失败</para>
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "CA1416:验证平台兼容性",
    Justification = "Marshal 释放与 STA 线程都是回收站路径的一部分：删除到回收站_异步 开头就有 OperatingSystem.IsWindows() 判断，非 Windows 直接返回「回收站只有 Windows 支持」的失败结果")]
public static class 文件工具
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>
    /// 删除到回收站（可恢复）；逐项返回结果，不中断整批
    /// </summary>
    /// <param name="路径列表">要删除的文件 / 目录</param>
    /// <param name="进度">进度回调（已完成, 总数），可为空</param>
    /// <param name="令牌">取消令牌</param>
    public static Task<文件操作结果> 删除到回收站_异步(
        IReadOnlyList<string> 路径列表,
        IProgress<(int 已完成, int 总数)>? 进度 = null,
        CancellationToken 令牌 = default)
    {
        return Task.Run(() =>
        {
            var 失败项 = new List<(string 路径, string 原因)>();
            int 成功数 = 0;
            int 已完成 = 0;

            if (!OperatingSystem.IsWindows())
            {
                return new 文件操作结果(0, 路径列表.Select(路径 => (路径, "回收站只有 Windows 支持（跨平台在 1.0 之后评估）。")).ToList());
            }

            try
            {
                在STA线程(() =>
                {
                    foreach (string 路径 in 路径列表)
                    {
                        令牌.ThrowIfCancellationRequested();

                        try
                        {
                            删除单项带重试(路径);
                            成功数++;
                            日志.记录($"已移入回收站：<{路径}>");
                        }
                        catch (Exception 异常)
                        {
                            string 原因 = 异常 is COMException 通讯异常
                                ? 取回收站失败原因(通讯异常)
                                : 异常.Message;

                            失败项.Add((路径, 原因));
                            日志.警告($"移入回收站失败：<{路径}>，原因：{原因}");
                        }
                        finally
                        {
                            进度?.Report((++已完成, 路径列表.Count));
                        }
                    }
                });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception 异常)
            {
                日志.报错($"回收站批处理异常（已按失败处理）：{异常}");
                foreach (string 路径 in 路径列表.Skip(成功数 + 失败项.Count))
                    失败项.Add((路径, 异常.Message));
            }

            return new 文件操作结果(成功数, 失败项);
        }, 令牌);
    }

    /// <summary>文件被短暂占用时的重试次数与间隔（复制 / 回收站删除共用）</summary>
    private const int 重试次数 = 3;
    private const int 重试间隔毫秒 = 150;

    /// <summary>
    /// 这个失败值不值得重试：只重试「文件被占用」这一类（共享冲突 / 锁冲突 / 回收站被占用），
    /// 权限、路径、磁盘满之类重试多少次都一样，别白等
    /// </summary>
    /// <param name="异常">失败原因</param>
    private static bool 若值得重试(Exception 异常)
        => 异常.HResult is unchecked((int)0x80070020) or unchecked((int)0x80070021) or unchecked((int)0x80270028);

    /// <summary>删除单项（占用类失败自动重试几次；其它失败立刻抛给调用方）</summary>
    /// <param name="路径">要删除的路径</param>
    private static void 删除单项带重试(string 路径)
    {
        for (int 次 = 1; ; 次++)
        {
            try
            {
                删除单项(路径);
                return;
            }
            catch (Exception 异常) when (次 < 重试次数 && 若值得重试(异常))
            {
                Thread.Sleep(重试间隔毫秒);
            }
        }
    }

    /// <summary>复制单个文件（占用类失败自动重试几次）</summary>
    /// <param name="源文件">源文件</param>
    /// <param name="目标文件">目标文件</param>
    private static void 带重试复制(string 源文件, string 目标文件)
    {
        for (int 次 = 1; ; 次++)
        {
            try
            {
                File.Copy(源文件, 目标文件, overwrite: true);
                return;
            }
            catch (Exception 异常) when (次 < 重试次数 && 若值得重试(异常))
            {
                Thread.Sleep(重试间隔毫秒);
            }
        }
    }

    /// <summary>
    /// 把回收站失败的 HRESULT 翻成人能看懂的一句话（认不出就把原始码原样写出来，别吞掉线索）
    /// </summary>
    /// <param name="异常">回收站操作抛出的 COM 异常</param>
    private static string 取回收站失败原因(COMException 异常)
    {
        string 说明 = 异常.HResult switch
        {
            unchecked((int)0x80070020) => "文件正被占用（可能被本程序的动图 / 预览图，或资源管理器占着）",
            unchecked((int)0x80070005) => "没有权限（目标只读，或需要管理员）",
            unchecked((int)0x80070003) => "路径不存在（可能刚被别处删掉 / 改名）",
            unchecked((int)0x80270028) => "系统拒绝了这次回收站操作（最常见原因：目标被占用；其次：该盘的回收站不可用）",
            _ => "",
        };

        return 说明.Length == 0
            ? $"回收站操作失败（HRESULT 0x{异常.HResult:X8}）：{异常.Message}"
            : $"回收站操作失败：{说明}（HRESULT 0x{异常.HResult:X8}）";
    }

    /// <summary>
    /// 复制目录：目标已存在时**先把目标移入回收站**，再递归复制源目录
    /// </summary>
    /// <param name="源目录">源（末尾分隔符可有可无）</param>
    /// <param name="目标目录">目标（末尾分隔符可有可无）</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<文件操作结果> 复制目录_异步(string 源目录, string 目标目录, CancellationToken 令牌 = default)
    {
        string 源 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(源目录));
        string 目标 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(目标目录));

        if (!Directory.Exists(源))
            return new 文件操作结果(0, [(目标, $"源目录不存在：<{源}>")]);

        if (Directory.Exists(目标))
        {
            文件操作结果 回收结果 = await 删除到回收站_异步([目标], null, 令牌);
            if (回收结果.失败项.Count > 0)
                return new 文件操作结果(0, 回收结果.失败项.Select(项 => (项.路径, $"覆盖前先移入回收站失败：{项.原因}")).ToList());
        }

        try
        {
            return await Task.Run(() => 递归复制(源, 目标, 令牌), 令牌);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception 异常)
        {
            日志.警告($"复制目录失败：<{源}> → <{目标}>，原因：{异常.Message}");
            return new 文件操作结果(0, [(目标, 异常.Message)]);
        }
    }

    /// <summary>
    /// 路径长度预检：返回第一条超过《预检阈值》的完整路径（没有则返回 null）
    /// <para>给批量操作在动手前提示用（先提示，别等拷到一半才失败）</para>
    /// </summary>
    /// <param name="完整路径集合">要检查的完整路径</param>
    public static string? 找过长路径(IEnumerable<string> 完整路径)
    {
        return 完整路径.FirstOrDefault(长路径支持.若路径过长);
    }

    /// <summary>删除单项：IFileOperation + FOF_ALLOWUNDO（进回收站）；失败抛异常（调用方逐项记录）</summary>
    private static void 删除单项(string 路径)
    {
        // 先归一化路径：设置里可能存着正斜杠或混合分隔符（其余功能照常，但 Shell 的解析名要求规范路径，
        // 否则 PerformOperations 会以 E_INVALIDARG「Value does not fall within the expected range」失败）
        路径 = Path.GetFullPath(路径);

        IFileOperation 操作 = 回收站互操作.新建操作();

        try
        {
            操作.SetOperationFlags(回收站互操作.默认标志);
            IShellItem 项 = 回收站互操作.取项(路径);
            操作.DeleteItem(项, null);

            int 结果码 = 操作.PerformOperations();
            if (结果码 != 0)
                Marshal.ThrowExceptionForHR(结果码);
        }
        finally
        {
            Marshal.ReleaseComObject(操作);
        }
    }

    /// <summary>递归复制（含子目录；目标已由调用方处理）</summary>
    private static 文件操作结果 递归复制(string 源, string 目标, CancellationToken 令牌)
    {
        var 失败项 = new List<(string 路径, string 原因)>();
        int 成功数 = 0;

        Directory.CreateDirectory(目标);

        foreach (string 文件 in Directory.EnumerateFiles(源))
        {
            令牌.ThrowIfCancellationRequested();

            string 目标文件 = Path.Combine(目标, Path.GetFileName(文件));
            if (长路径支持.若路径过长(目标文件))
            {
                失败项.Add((目标文件, $"目标路径过长（{目标文件.Length} 字符 ≥ 预检阈值 {长路径支持.预检阈值}）：请在系统里开启长路径支持后重试。"));
                continue;
            }

            try
            {
                带重试复制(文件, 目标文件);
                成功数++;
            }
            catch (Exception 异常)
            {
                失败项.Add((目标文件, 异常.Message));
            }
        }

        foreach (string 子目录 in Directory.EnumerateDirectories(源))
        {
            令牌.ThrowIfCancellationRequested();

            文件操作结果 子结果 = 递归复制(子目录, Path.Combine(目标, Path.GetFileName(子目录)), 令牌);
            成功数 += 子结果.成功数;
            失败项.AddRange(子结果.失败项);
        }

        return new 文件操作结果(成功数, 失败项);
    }

    /// <summary>
    /// 在专门的 STA 线程上执行（IFileOperation 的硬要求）：阻塞等待完成，异常原样抛回
    /// </summary>
    private static void 在STA线程(Action 动作)
    {
        Exception? 异常 = null;

        Thread 线程 = new(() =>
        {
            try
            {
                动作();
            }
            catch (Exception 执行异常)
            {
                异常 = 执行异常;
            }
        })
        {
            IsBackground = true,
            Name = "文件工具·STA",
        };

        线程.SetApartmentState(ApartmentState.STA);
        线程.Start();
        线程.Join();

        if (异常 is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(异常).Throw();
    }
}