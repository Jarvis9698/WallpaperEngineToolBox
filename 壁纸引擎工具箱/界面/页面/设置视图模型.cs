using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NLog;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 设置视图模型：四个核心目录的配置与持久化（本地设置 partial 扩展字段）
/// <para>路径改动即写回本地设置并保存；「自动识别」从运行中的 Wallpaper Engine 进程定位官方备份目录</para>
/// </summary>
[视图定位器注册视图(typeof(设置视图))]
internal sealed partial class 设置视图模型 : ObservableObject
{
    /// <summary>Wallpaper Engine 的进程名（官方备份目录自动识别用）</summary>
    private const string 壁纸引擎进程名 = "wallpaper32";

    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    private static 本地设置 当前设置 => 本地设置管理器.当前本地设置;

    #region 四个目录

    /// <summary>订阅壁纸目录（创意工坊壁纸的存放目录）</summary>
    public string 订阅壁纸目录
    {
        get => 当前设置.订阅壁纸目录;
        set => 写入路径(value, () => 当前设置.订阅壁纸目录, 路径值 => 当前设置.订阅壁纸目录 = 路径值,
            nameof(订阅壁纸目录), nameof(若订阅目录缺失));
    }

    /// <summary>本地备份壁纸目录</summary>
    public string 本地备份目录
    {
        get => 当前设置.本地备份目录;
        set => 写入路径(value, () => 当前设置.本地备份目录, 路径值 => 当前设置.本地备份目录 = 路径值,
            nameof(本地备份目录), nameof(若本地备份目录缺失));
    }

    /// <summary>官方备份壁纸目录</summary>
    public string 官方备份目录
    {
        get => 当前设置.官方备份目录;
        set => 写入路径(value, () => 当前设置.官方备份目录, 路径值 => 当前设置.官方备份目录 = 路径值,
            nameof(官方备份目录), nameof(若官方备份目录缺失));
    }

    /// <summary>解包导出目录</summary>
    public string 解包目录
    {
        get => 当前设置.解包目录;
        set => 写入路径(value, () => 当前设置.解包目录, 路径值 => 当前设置.解包目录 = 路径值,
            nameof(解包目录), nameof(若解包目录缺失));
    }

    /// <summary>订阅壁纸目录不存在（页面给出提示）</summary>
    public bool 若订阅目录缺失 => 判断目录缺失(订阅壁纸目录);

    /// <summary>本地备份目录不存在</summary>
    public bool 若本地备份目录缺失 => 判断目录缺失(本地备份目录);

    /// <summary>官方备份目录不存在</summary>
    public bool 若官方备份目录缺失 => 判断目录缺失(官方备份目录);

    /// <summary>解包目录不存在</summary>
    public bool 若解包目录缺失 => 判断目录缺失(解包目录);

    #endregion 四个目录

    /// <summary>
    /// 从运行中的 Wallpaper Engine 进程定位官方备份目录（进程目录 + projects\backup），并写入设置
    /// </summary>
    [RelayCommand]
    private void 自动识别官方备份目录()
    {
        string 标题 = 本地化管理器.获取本地化文本(本地化键_工具箱.设置_识别失败标题);

        try
        {
            Process[] 进程列表 = Process.GetProcessesByName(壁纸引擎进程名);
            if (进程列表.Length == 0)
            {
                窗口通知.警告_高亮(标题, 本地化管理器.获取本地化文本(本地化键_工具箱.设置_识别失败_无进程));
                return;
            }

            string? 程序路径 = 进程列表[0].MainModule?.FileName;
            if (string.IsNullOrWhiteSpace(程序路径))
            {
                窗口通知.警告_高亮(标题, 本地化管理器.获取本地化文本(本地化键_工具箱.设置_识别失败_异常));
                return;
            }

            string 备份目录 = Path.Combine(Path.GetDirectoryName(程序路径)!, "projects", "backup");
            Directory.CreateDirectory(备份目录);
            官方备份目录 = 备份目录;

            窗口通知.成功_高亮(
                本地化管理器.获取本地化文本(本地化键_工具箱.设置_识别成功标题),
                本地化管理器.获取本地化文本(本地化键_工具箱.设置_识别成功内容, 备份目录));
        }
        catch (Exception 异常)
        {
            日志.报错($"自动识别官方备份目录失败: {异常}");
            窗口通知.报错_高亮(标题, 本地化管理器.获取本地化文本(本地化键_工具箱.设置_识别失败_异常));
        }
    }

    /// <summary>
    /// 写入路径：写回本地设置、通知界面并保存（值未变化时不做任何事）
    /// </summary>
    private void 写入路径(string? 新路径, Func<string> 读取, Action<string> 写入, string 路径属性名, string 缺失属性名)
    {
        string 路径值 = 新路径 ?? string.Empty;
        if (读取() == 路径值)
            return;

        写入(路径值);
        OnPropertyChanged(路径属性名);
        OnPropertyChanged(缺失属性名);

        _ = 保存_异步();
    }

    /// <summary>
    /// 保存本地设置（失败时弹常驻报错通知）
    /// </summary>
    private async Task 保存_异步()
    {
        bool 已保存 = await 本地设置管理器.保存设置_异步();
        if (已保存)
            return;

        窗口通知.报错_高亮(
            本地化管理器.获取本地化文本(本地化键_工具箱.设置_保存失败标题),
            本地化管理器.获取本地化文本(本地化键_工具箱.设置_保存失败内容));
    }

    /// <summary>路径非空但目录不存在</summary>
    private static bool 判断目录缺失(string 路径)
    {
        return !string.IsNullOrEmpty(路径) && !Directory.Exists(路径);
    }
}
