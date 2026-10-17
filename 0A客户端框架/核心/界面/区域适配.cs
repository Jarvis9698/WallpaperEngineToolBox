using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using NLog;
using Semi.Avalonia;
using Ursa.Themes.Semi;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.核心.界面;

/// <summary>
/// 区域适配：语言切换时把「主题内置文案」与「.NET 区域格式化」一并跟上
/// <para>① Semi / Ursa 主题的 OverrideLocaleResources —— 内置控件文案（右键菜单、分页、日期时间选择器、主题切换提示）</para>
/// <para>② CultureInfo.CurrentCulture / CurrentUICulture —— 日期、数字、排序等格式化</para>
/// <para>③ 日文主题文案覆盖 —— Ursa 2.2.0 无 ja-JP 语言字典，回退基准区域后套用框架自带《主题语言字典_ja》，切离时移除</para>
/// <para>框架只负责把两者设对，不替使用者做格式化决策</para>
/// </summary>
public static class 区域适配
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();
    private static bool _若已初始化;

    /// <summary>框架自带日文字典的编译期资源地址</summary>
    private const string 日文字典地址 = "avares://壁纸引擎工具箱/0A客户端框架/核心/资源字典/主题语言字典_ja.axaml";

    private static ResourceDictionary? _日文字典;
    private static bool _若已套用日文覆盖;

    /// <summary>
    /// 主题内置文案支持的区域清单（镜像 Ursa.Themes.Semi 2.2.0：7 种，尚无 ja-JP / ko-KR）
    /// <para>不在清单内的语言会被主题静默忽略，这里统一回退基准区域，避免主题文案停在"上一次成功套用的语言"这种跟历史有关的状态</para>
    /// <para>ja-JP 例外：回退基准区域后套用框架自带的《主题语言字典_ja》（见 套用日文覆盖），不再记警告</para>
    /// <para>升级 Ursa 后须复核本清单（其较新源码已含 ko-KR / ja-JP；若已自带 ja-JP，删除《主题语言字典_ja》与覆盖逻辑即可）</para>
    /// </summary>
    private static readonly HashSet<string> 主题支持的区域名 = new(StringComparer.OrdinalIgnoreCase)
    {
        "zh-CN", "en-US", "de-DE", "fr-FR", "ru-RU", "pl-PL", "cs-CZ",
    };

    /// <summary>
    /// 初始化：订阅语言变更，并立即按当前语言套用一次
    /// <para>立即套用是必需的：「启动套用语言」（启动层级 20）可能早于本方法订阅，只订阅会漏掉那一次</para>
    /// <para>须在 Avalonia 应用与主题样式就绪后调用（见《框架说明》启动流程）</para>
    /// </summary>
    public static void 初始化()
    {
        if (_若已初始化)
            return;

        _若已初始化 = true;

        本地化管理器.当语言更新后事件.订阅(套用);
        套用(本地化管理器.当前语言);
    }

    private static void 套用(枚举_语言 语言)
    {
        var 区域 = 语言区域.获取(语言);

        if (Application.Current is { } 应用)
        {
            if (_若已套用日文覆盖)
                移除日文覆盖(应用);

            var 主题区域 = 区域;
            if (!主题支持的区域名.Contains(区域.Name))
            {
                主题区域 = 本地化管理器.基准区域;

                if (语言 == 枚举_语言.日文)
                    日志.记录($"主题内置文案不含区域<{区域.Name}>，已回退基准区域并改用框架自带《主题语言字典_ja》覆盖。");
                else
                    日志.警告($"主题内置文案尚不支持区域<{区域.Name}>，本次回退基准区域<{主题区域.Name}>（见《本地化系统》已知限制）。");
            }

            SemiTheme.OverrideLocaleResources(应用, 主题区域);
            UrsaSemiTheme.OverrideLocaleResources(应用, 主题区域);

            if (语言 == 枚举_语言.日文)
                套用日文覆盖(应用);
        }

        CultureInfo.CurrentCulture = 区域;
        CultureInfo.CurrentUICulture = 区域;

        日志.记录($"区域适配完成：语言<{语言}>，区域<{区域.Name}>，主题内置文案与当前区域均已跟随。");
    }

    /// <summary>
    /// 套用框架自带日文字典：把主题全部 49 条 `STRING_*` 日文文案写入应用资源，覆盖已回退的基准区域文案
/// <para>覆盖范围按「中文下枚举应用资源得到的 `STRING_*` 键清单」对齐；升级 Ursa 后须复核该清单（见《本地化系统》）</para>
    /// </summary>
    private static void 套用日文覆盖(Application 应用)
    {
        if (应用.Resources is not ResourceDictionary 资源字典)
            return;

        try
        {
            if (_日文字典 is null)
            {
                var 地址 = new Uri(日文字典地址);
                _日文字典 = (ResourceDictionary)new ResourceInclude(地址) { Source = 地址 }.Loaded;
            }
        }
        catch (Exception 异常)
        {
            日志.报错($"框架自带日文字典加载失败，日文主题文案将沿用基准区域。异常信息如下:" + $"\n{异常}");
            return;
        }

        foreach (var 项 in _日文字典)
            资源字典[项.Key] = 项.Value;

        _若已套用日文覆盖 = true;
    }

    /// <summary>
    /// 移除框架自带日文字典的覆盖（切离日文时执行，此后由 OverrideLocaleResources 正常写入）
    /// </summary>
    private static void 移除日文覆盖(Application 应用)
    {
        if (_日文字典 is not null && 应用.Resources is ResourceDictionary 资源字典)
        {
            foreach (var 键 in _日文字典.Keys)
                资源字典.Remove(键);
        }

        _若已套用日文覆盖 = false;
    }
}
