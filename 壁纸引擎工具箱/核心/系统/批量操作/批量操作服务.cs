using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using _壁纸引擎工具箱.扩展;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 批量操作结果
/// </summary>
/// <param name="成功数">成功条数</param>
/// <param name="总数">本次目标总条数</param>
/// <param name="若已取消">是否被取消（取消时只处理了一部分）</param>
/// <param name="失败项">失败的（壁纸, 原因）清单</param>
public sealed record 批量操作结果(int 成功数, int 总数, bool 若已取消, IReadOnlyList<(壁纸 壁纸, string 原因)> 失败项);

/// <summary>
/// 批量操作通用壳子（阶段三 3-2）
/// <para>固定流程：确认对话框 → 锁目标仓库 → 进度条对话框 + 逐个执行（可取消）→ 结果汇总通知（失败明细落日志）→ 相关仓库重新加载 → 释放锁</para>
/// <para>单项执行体由调用方给（删除 / 备份到官方 / 解包各写一行）；壳子只负责确认、进度、锁、结果与刷新</para>
/// <para>要在 UI 线程调用（弹对话框与通知）；单项执行体自己决定要不要落到后台线程</para>
/// </summary>
public static class 批量操作服务
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>
    /// 执行一批操作（带确认对话框）
    /// </summary>
    /// <param name="目标">要处理的壁纸</param>
    /// <param name="仓库">目标仓库（执行期间锁住它的设置行）</param>
    /// <param name="操作名称">已本地化的操作名（如「删除」，兼作确认与通知标题）</param>
    /// <param name="确认内容">已本地化、已带数量的确认正文</param>
    /// <param name="单项执行">单项执行体：返回是否成功 + 失败原因</param>
    /// <param name="受影响仓库">操作完成后要重新加载的仓库（默认只加载目标仓库；解包这类会多带一个）</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<批量操作结果> 执行_异步(
        IReadOnlyList<壁纸> 目标,
        枚举_壁纸仓库 仓库,
        string 操作名称,
        string 确认内容,
        Func<壁纸, CancellationToken, Task<(bool 若成功, string 报错)>> 单项执行,
        IReadOnlyList<枚举_壁纸仓库>? 受影响仓库 = null,
        CancellationToken 令牌 = default)
    {
        if (目标.Count == 0)
            return new 批量操作结果(0, 0, false, []);

        // ① 确认（对话框返回值恒为 null，用标记位判定结果）
        bool 已确认 = false;

        await 对话框.弹出文本通知对话框_覆盖式_异步(
            操作名称,
            确认内容,
            确定回调: () => { 已确认 = true; return true; },
            取消回调: () => 已确认 = false,
            图标类型: 枚举_图标类型.询问,
            按钮结构: 枚举_对话框按钮结构.双按钮);

        if (!已确认)
        {
            日志.记录($"批量操作「{操作名称}」未确认，已放弃（{目标.Count} 条未处理）。");
            return new 批量操作结果(0, 目标.Count, true, []);
        }

        return await 执行已确认_异步(目标, 仓库, 操作名称, 单项执行, 受影响仓库, 令牌);
    }

    /// <summary>
    /// 执行一批操作（**已确认**：不含确认对话框，供 3-3/3-4/3-5 与需要复用的场景直接调用）
    /// </summary>
    /// <param name="目标">要处理的壁纸</param>
    /// <param name="仓库">目标仓库（执行期间锁住它的设置行）</param>
    /// <param name="操作名称">已本地化的操作名（兼作进度与通知标题）</param>
    /// <param name="单项执行">单项执行体：返回是否成功 + 失败原因</param>
    /// <param name="受影响仓库">操作完成后要重新加载的仓库（默认只加载目标仓库）</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<批量操作结果> 执行已确认_异步(
        IReadOnlyList<壁纸> 目标,
        枚举_壁纸仓库 仓库,
        string 操作名称,
        Func<壁纸, CancellationToken, Task<(bool 若成功, string 报错)>> 单项执行,
        IReadOnlyList<枚举_壁纸仓库>? 受影响仓库 = null,
        CancellationToken 令牌 = default)
    {
        var 失败项 = new List<(壁纸, string)>();
        int 成功数 = 0;
        int 已完成 = 0;
        bool 若已取消 = false;

        var 进度框 = new 进度条对话框模型();
        进度框.若显示进度 = true;
        进度框.进度 = 0;
        进度框.开启加载(
            操作名称,
            本地化管理器.获取本地化文本(本地化键_工具箱.操作_进度内容, 0, 目标.Count),
            若为无限进度: false);

        try
        {
            // ② 锁目标仓库：设置页对应的目录行在这期间是禁用的
            using (仓库路径锁.锁定(仓库))
            {
                foreach (壁纸 条目 in 目标)
                {
                    if (令牌.IsCancellationRequested)
                    {
                        若已取消 = true;
                        break;
                    }

                    try
                    {
                        (bool 若成功, string 报错) = await 单项执行(条目, 令牌);

                        if (若成功)
                            成功数++;
                        else
                            失败项.Add((条目, 报错));
                    }
                    catch (OperationCanceledException)
                    {
                        若已取消 = true;
                        break;
                    }
                    catch (Exception 异常)
                    {
                        失败项.Add((条目, 异常.Message));
                        日志.警告($"批量操作「{操作名称}」单项失败：壁纸<{条目.标识}>，原因：{异常.Message}");
                    }

                    已完成++;
                    进度框.进度 = 已完成 * 100.0 / 目标.Count;
                    进度框.内容文本 = 本地化管理器.获取本地化文本(本地化键_工具箱.操作_进度内容, 已完成, 目标.Count);
                }
            }
        }
        finally
        {
            // ③ 进度框一定收起（异常 / 取消都会走到）
            进度框.Close();
        }

        日志.记录($"批量操作「{操作名称}」结束：成功 {成功数} / 共 {目标.Count}，失败 {失败项.Count}，取消 {若已取消}。");

        // ④ 汇总通知：失败明细逐条落日志，界面上给一条可操作的汇总
        foreach ((壁纸 条目, string 原因) in 失败项)
            日志.警告($"批量操作「{操作名称}」失败明细：壁纸<{条目.标识}>（{条目.目录路径}）→ {原因}");

        if (若已取消)
        {
            窗口通知.警告_高亮(取结果标题(操作名称, 本地化键_工具箱.操作_取消标题), 本地化管理器.获取本地化文本(本地化键_工具箱.操作_取消内容, 已完成, 目标.Count));
        }
        else if (失败项.Count == 0)
        {
            窗口通知.成功_高亮(取结果标题(操作名称, 本地化键_工具箱.操作_成功标题), 本地化管理器.获取本地化文本(本地化键_工具箱.操作_完成内容, 成功数, 0));
        }
        else
        {
            窗口通知.警告_高亮(取结果标题(操作名称, 本地化键_工具箱.操作_失败标题), 本地化管理器.获取本地化文本(本地化键_工具箱.操作_完成内容, 成功数, 失败项.Count));
        }

        // ⑤ 相关仓库重新加载（页面靠《当仓库内容变化》自动刷新）
        foreach (枚举_壁纸仓库 受影响 in 受影响仓库 ?? [仓库])
        {
            try
            {
                await 壁纸管理器.实例.重新加载_异步(受影响);
            }
            catch (Exception 异常)
            {
                日志.警告($"批量操作「{操作名称}」后重新加载仓库<{受影响}>失败：{异常.Message}");
            }
        }

        return new 批量操作结果(成功数, 目标.Count, 若已取消, 失败项);
    }

    /// <summary>
    /// 结果通知标题：把「操作名 + 结果」拼出来（如「删除成功」/「删除失败」/「删除已取消」）——
    /// 光拿「删除」当标题时，成功和失败看起来一模一样（2026-10-12 用户反馈）
    /// </summary>
    /// <param name="操作名称">已本地化的操作名（如「删除」）</param>
    /// <param name="标题词条键">结果词条键（成功 / 失败 / 取消）</param>
    private static string 取结果标题(string 操作名称, string 标题词条键)
        => 本地化管理器.获取本地化文本(标题词条键, 操作名称);
}