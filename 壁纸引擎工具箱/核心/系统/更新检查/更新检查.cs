using System;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.数据结构;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.本地化文本;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 更新检查：查两个仓库的 git 标签，从标签名解析版本号，与本机版本比较
/// <para>来源顺序：Gitee 优先（国内快），Gitee 没有结果再查 GitHub；两个源都拿不到就是「未找到发布 / 失败」</para>
/// <para>标签命名按《发布流程》约定 v&lt;四段版本号&gt;；解析取标签名里最后一段版本号（兼容旧式前缀）</para>
/// <para>全程可后台调用；自动检测只在发现新版本时才提醒（见《启动后自动检测_异步》）</para>
/// </summary>
internal static class 更新检查
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>Gitee 标签接口（主源）</summary>
    private const string Gitee标签地址 = "https://gitee.com/api/v5/repos/Jarvis_9698/WallpaperEngineToolbox/tags?per_page=100";

    /// <summary>GitHub 标签接口（兜底源；由另一台设备发布，可能滞后）</summary>
    private const string GitHub标签地址 = "https://api.github.com/repos/Jarvis9698/WallpaperEngineToolBox/tags?per_page=100";

    /// <summary>下载页（发现新版本时点通知打开的地方）</summary>
    private const string 下载页地址 = "https://gitee.com/Jarvis_9698/WallpaperEngineToolbox/releases";

    /// <summary>版本号片段（取标签名里最后一段）</summary>
    private static readonly Regex 版本正则 = new(@"\d+(\.\d+){1,3}", RegexOptions.Compiled);

    private static readonly JsonSerializerOptions Json选项 = new() { PropertyNameCaseInsensitive = true };

    private static readonly Lazy<HttpClient> _客户端 = new(() =>
    {
        HttpClient 客户端 = new() { Timeout = TimeSpan.FromSeconds(8) };
        客户端.DefaultRequestHeaders.UserAgent.ParseAdd($"WallpaperEngineToolbox/{全局变量.当前版本}");
        return 客户端;
    });

    /// <summary>检测一次：先 Gitee 再 GitHub，「先拿到结果的源」为准</summary>
    /// <param name="令牌">取消令牌</param>
    /// <returns>检测结果（含远端最新版本与来源）</returns>
    public static async Task<更新检查结果> 检测_异步(CancellationToken 令牌 = default)
    {
        bool 所有源都请求失败 = true;

        foreach ((string 来源, string 地址) in new[] { ("Gitee", Gitee标签地址), ("GitHub", GitHub标签地址) })
        {
            (bool 若请求成功, Version? 最新版本) = await 取最新版本_异步(地址, 令牌);

            if (!若请求成功)
                continue;

            所有源都请求失败 = false;

            if (最新版本 is null)
                continue;

            if (最新版本 > 全局变量.当前版本)
                return new 更新检查结果(枚举_更新检查状态.发现新版本, 最新版本, 来源);

            return new 更新检查结果(枚举_更新检查状态.已是最新, 最新版本, 来源);
        }

        return new 更新检查结果(所有源都请求失败 ? 枚举_更新检查状态.失败 : 枚举_更新检查状态.未找到发布);
    }

    /// <summary>发现新版本时的常驻提醒（点击打开下载页）；自动与手动检测共用</summary>
    /// <param name="结果">检测结果</param>
    public static void 若发现新版本_提醒(更新检查结果 结果)
    {
        if (结果.状态 != 枚举_更新检查状态.发现新版本 || 结果.最近版本 is null)
            return;

        窗口通知.信息_高亮(
            本地化管理器.获取本地化文本(本地化键_工具箱.设置_更新_发现标题),
            本地化管理器.获取本地化文本(本地化键_工具箱.设置_更新_发现内容, 结果.最近版本, 全局变量.当前版本),
            持续时间: 0,
            点击回调: () => 系统浏览器.打开(下载页地址));
    }

    /// <summary>启动后自动检测（勾选了才被调用）：先等启动流程跑完，再联网；只有发现新版本时才提醒</summary>
    public static async Task 启动后自动检测_异步()
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(5));
            若发现新版本_提醒(await 检测_异步());
        }
        catch (Exception 异常)
        {
            日志.调试($"启动后自动检测更新失败（已忽略）。异常信息如下:\n{异常.Message}");
        }
    }

    private static async Task<(bool 若请求成功, Version? 最新版本)> 取最新版本_异步(string 地址, CancellationToken 令牌)
    {
        try
        {
            string 文本 = await _客户端.Value.GetStringAsync(地址, 令牌);
            标签项[]? 标签列表 = JsonSerializer.Deserialize<标签项[]>(文本, Json选项);
            Version? 最大版本 = null;

            foreach (标签项 项 in 标签列表 ?? [])
            {
                Version? 版本 = 解析版本(项.name);

                if (版本 is not null && (最大版本 is null || 版本 > 最大版本))
                    最大版本 = 版本;
            }

            return (true, 最大版本);
        }
        catch (OperationCanceledException) when (令牌.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception 异常)
        {
            日志.调试($"更新检查：来源请求失败（{地址}）。异常信息如下:\n{异常.Message}");
            return (false, null);
        }
    }

    /// <summary>从标签名解析版本（取最后一段版本号片段；归一化补足四段）</summary>
    private static Version? 解析版本(string? 标签名)
    {
        if (string.IsNullOrWhiteSpace(标签名))
            return null;

        MatchCollection 匹配集 = 版本正则.Matches(标签名);

        if (匹配集.Count == 0 || !Version.TryParse(匹配集[^1].Value, out Version? 版本))
            return null;

        return new Version(版本.Major, 版本.Minor, Math.Max(版本.Build, 0), Math.Max(版本.Revision, 0));
    }

    /// <summary>标签接口的条目（两个平台都返回 name 字段）</summary>
    private sealed record 标签项(string? name);
}
