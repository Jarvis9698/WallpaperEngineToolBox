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

/// <summary>目录清理的结果</summary>
/// <param name="成功数">成功移入回收站的目录数</param>
/// <param name="总数">本次目标总数</param>
/// <param name="若已取消">是否被取消（取消时只处理了一部分）</param>
/// <param name="失败项">失败的（候选, 原因）清单</param>
public sealed record 目录清理结果(int 成功数, int 总数, bool 若已取消, IReadOnlyList<(无用目录候选 候选, string 原因)> 失败项);

/// <summary>
/// 清理操作（目录清理的执行体）：把用户勾选的候选目录**移入回收站**
/// <para>流程与《批量操作服务》同体验：确认对话框（带数量）→ 进度条（可取消）→ 汇总通知（失败明细落日志）→ 相关仓库重新加载 → 白名单里失效条目一并清掉</para>
/// <para>为什么不用《批量操作服务》：它的对象是《壁纸》（要有标识/清单），而这里的候选很多连清单都没有 —— 所以单独一份薄实现</para>
/// <para>要在 UI 线程调用（弹对话框与通知）</para>
/// </summary>
public static class 清理操作
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>
    /// 移入回收站（带确认对话框）
    /// </summary>
    /// <param name="目标">要清理的候选目录</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<目录清理结果> 移入回收站_异步(IReadOnlyList<无用目录候选> 目标, CancellationToken 令牌 = default)
    {
        if (目标.Count == 0)
            return new 目录清理结果(0, 0, false, []);

        string 操作名称 = 本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_操作_移入回收站);
        bool 已确认 = false;

        await 对话框.弹出文本通知对话框_覆盖式_异步(
            操作名称,
            本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_确认内容, 目标.Count),
            确定回调: () => { 已确认 = true; return true; },
            取消回调: () => 已确认 = false,
            图标类型: 枚举_图标类型.询问,
            按钮结构: 枚举_对话框按钮结构.双按钮);

        if (!已确认)
        {
            日志.记录($"目录清理未确认，已放弃（{目标.Count} 个目录未处理）。");
            return new 目录清理结果(0, 目标.Count, true, []);
        }

        return await 移入回收站已确认_异步(目标, 操作名称, 令牌);
    }

    /// <summary>移入回收站（**已确认**：不含确认对话框）</summary>
    /// <param name="目标">要清理的候选目录</param>
    /// <param name="操作名称">已本地化的操作名（兼作进度与通知标题）</param>
    /// <param name="令牌">取消令牌</param>
    public static async Task<目录清理结果> 移入回收站已确认_异步(
        IReadOnlyList<无用目录候选> 目标,
        string 操作名称,
        CancellationToken 令牌 = default)
    {
        List<(无用目录候选, string)> 失败项 = new();
        HashSet<string> 失败目录 = new(StringComparer.OrdinalIgnoreCase);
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
            var 按仓库分组 = 目标.GroupBy(项 => 项.仓库);

            foreach (var 一组 in 按仓库分组)
            {
                using (仓库路径锁.锁定(一组.Key))
                {
                    foreach (无用目录候选 候选 in 一组)
                    {
                        if (令牌.IsCancellationRequested)
                        {
                            若已取消 = true;
                            break;
                        }

                        try
                        {
                            文件操作结果 结果 = await 文件工具.删除到回收站_异步([候选.目录路径], 令牌: 令牌);

                            if (结果.成功数 > 0)
                                成功数++;
                            else
                            {
                                string 原因 = 结果.失败项.Count > 0 ? 结果.失败项[0].原因 : "";
                                失败项.Add((候选, 原因));
                                失败目录.Add(候选.目录路径);
                            }
                        }
                        catch (OperationCanceledException)
                        {
                            若已取消 = true;
                            break;
                        }
                        catch (Exception 异常)
                        {
                            失败项.Add((候选, 异常.Message));
                            失败目录.Add(候选.目录路径);
                            日志.警告($"目录清理单项失败：<{候选.目录路径}>，原因：{异常.Message}");
                        }

                        已完成++;
                        进度框.进度 = 已完成 * 100.0 / 目标.Count;
                        进度框.内容文本 = 本地化管理器.获取本地化文本(本地化键_工具箱.操作_进度内容, 已完成, 目标.Count);
                    }
                }

                if (若已取消)
                    break;
            }
        }
        finally
        {
            进度框.Close();
        }

        日志.记录($"目录清理「{操作名称}」结束：成功 {成功数} / 共 {目标.Count}，失败 {失败项.Count}，取消 {若已取消}。");

        foreach ((无用目录候选 候选, string 原因) in 失败项)
            日志.警告($"目录清理失败明细：<{候选.目录路径}> → {原因}");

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

        // 白名单里失效条目（刚才删掉的 / 早就没了）一并清掉
        await 清理白名单.剔除失效_异步();

        // 相关仓库重新加载（壁纸墙靠《当仓库内容变化》自动刷新）
        foreach (枚举_壁纸仓库 受影响 in 目标.Select(项 => 项.仓库).Distinct())
        {
            try
            {
                await 壁纸管理器.实例.重新加载_异步(受影响);
            }
            catch (Exception 异常)
            {
                日志.警告($"目录清理后重新加载仓库<{受影响}>失败：{异常.Message}");
            }
        }

        return new 目录清理结果(成功数, 目标.Count, 若已取消, 失败项);
    }

    /// <summary>
    /// 结果通知标题：把「操作名 + 结果」拼出来（如「移入回收站成功」）——光一个操作名当标题时，成功与失败看不出区别
    /// </summary>
    /// <param name="操作名称">已本地化的操作名</param>
    /// <param name="标题词条键">结果词条键（成功 / 失败 / 取消）</param>
    private static string 取结果标题(string 操作名称, string 标题词条键)
        => 本地化管理器.获取本地化文本(标题词条键, 操作名称);
}