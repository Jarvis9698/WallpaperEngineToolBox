using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NLog;
using _壁纸引擎工具箱.数据结构;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.核心.主题系统;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 设置视图模型：两个面板
/// <para>客户端设置：语言 / 主题 / 关窗行为（走框架的管理器，改动即持久化）</para>
/// <para>壁纸路径设置：四个核心目录（写入本地设置 partial 扩展字段，改动即保存）</para>
/// </summary>
[视图定位器注册视图(typeof(设置视图))]
internal sealed partial class 设置视图模型 : ObservableObject
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    private static 本地设置 当前设置 => 本地设置管理器.当前本地设置;

    public 设置视图模型()
    {
        // 外部入口（标题栏的主题/语言按钮、关闭询问层固化关窗行为）改动后，同步面板里的选中项
        本地化管理器.当语言更新后事件.订阅(当语言更新时);
        主题管理器.当主题更新后事件.订阅(当主题更新时);
        仓库路径锁.当锁定变化.订阅(当路径锁变化);
    }

    /// <summary>
    /// 回读全部设置项（页面每次打开时调用，保证显示的是当前值）
    /// </summary>
    public void 刷新()
    {
        OnPropertyChanged(nameof(选中语言));
        OnPropertyChanged(nameof(选中主题));
        OnPropertyChanged(nameof(选中关窗行为));
        OnPropertyChanged(nameof(选中加载线程数));
        OnPropertyChanged(nameof(若自动检测更新));
        OnPropertyChanged(nameof(若长路径已开启));
        OnPropertyChanged(nameof(若长路径未开启));
        OnPropertyChanged(nameof(若长路径就绪));
    }

    #region 客户端设置

    /// <summary>语言选项（显示语言自名，不随当前语言翻译 → 用《可选项.固定项》）</summary>
    public IReadOnlyList<可选项<枚举_语言>> 语言选项 { get; } =
    [
        可选项<枚举_语言>.固定项(语言显示名.获取(枚举_语言.中文), 枚举_语言.中文),
        可选项<枚举_语言>.固定项(语言显示名.获取(枚举_语言.英文), 枚举_语言.英文),
        可选项<枚举_语言>.固定项(语言显示名.获取(枚举_语言.日文), 枚举_语言.日文),
    ];

    /// <summary>界面语言（切换即保存，由本地设置管理器落盘）；暴露的是**值**，控件按值匹配选项</summary>
    public 枚举_语言 选中语言
    {
        get => 本地化管理器.当前语言;
        set
        {
            if (value != 本地化管理器.当前语言)
                本地化管理器.切换语言(value);
        }
    }

    /// <summary>主题选项（null = 跟随系统）</summary>
    public IReadOnlyList<可选项<bool?>> 主题选项 { get; } =
    [
        new(本地化键_框架.跟随系统, null),
        new(本地化键_框架.浅色模式, true),
        new(本地化键_框架.深色模式, false),
    ];

    /// <summary>界面主题（切换即保存，由本地设置管理器落盘）</summary>
    public bool? 选中主题
    {
        get => 主题管理器.当前主题状态;
        set
        {
            if (value != 主题管理器.当前主题状态)
                主题管理器.切换主题(value);
        }
    }

    /// <summary>关窗行为选项</summary>
    public IReadOnlyList<可选项<枚举_关窗行为>> 关窗行为选项 { get; } =
    [
        new(本地化键_框架.每次询问, 枚举_关窗行为.每次询问),
        new(本地化键_框架.直接关闭, 枚举_关窗行为.直接关闭),
        new(本地化键_框架.隐藏到托盘, 枚举_关窗行为.隐藏到托盘),
    ];

    /// <summary>关闭主窗口时的行为（改动即落盘）</summary>
    public 枚举_关窗行为 选中关窗行为
    {
        get => 当前设置.关窗行为;
        set
        {
            if (value != 当前设置.关窗行为)
                本地设置管理器.设置关窗行为(value);
        }
    }

    /// <summary>加载线程数选项（自动 = 0，取 min(4, CPU 核数)；其余 1 / 2 / 4——4 往上实测无收益，不再提供）</summary>
    public IReadOnlyList<可选项<int>> 加载线程数选项 { get; } =
    [
        new(本地化管理器.可观察文本(本地化键_工具箱.设置_线程数_自动), 0),
        new(本地化管理器.可观察文本(() => "1"), 1),
        new(本地化管理器.可观察文本(() => "2"), 2),
        new(本地化管理器.可观察文本(() => "4"), 4),
    ];

    /// <summary>加载线程数（改动即保存；设置文件里是表里没有的值时控件会显示为空选中）</summary>
    public int 选中加载线程数
    {
        get => 当前设置.加载线程数;
        set
        {
            if (value == 当前设置.加载线程数)
                return;

            当前设置.加载线程数 = value;
            OnPropertyChanged(nameof(选中加载线程数));
            _ = 保存_异步();
        }
    }

    /// <summary>壁纸墙卡片是否播动图（改动即保存；只影响卡片墙，壁纸信息里的动图照常播）</summary>
    public bool 若壁纸墙播放动图
    {
        get => 当前设置.壁纸墙播放动图;
        set
        {
            if (value == 当前设置.壁纸墙播放动图)
                return;

            当前设置.壁纸墙播放动图 = value;
            OnPropertyChanged(nameof(若壁纸墙播放动图));

            壁纸墙动图.通知变化();       // 各处墙立刻调整（关 = 摘掉已挂的动图源）
            _ = 保存_异步();
        }
    }

    private void 当语言更新时(枚举_语言 语言)
    {
        OnPropertyChanged(nameof(选中语言));
    }

    private void 当主题更新时(bool? 状态)
    {
        OnPropertyChanged(nameof(选中主题));
    }

    /// <summary>启动时自动检测更新（改动即保存）</summary>
    public bool 若自动检测更新
    {
        get => 当前设置.自动检测更新;
        set
        {
            if (value == 当前设置.自动检测更新)
                return;

            当前设置.自动检测更新 = value;
            OnPropertyChanged();
            _ = 保存_异步();
        }
    }

    /// <summary>是否正在检测更新（按钮防连点）</summary>
    [ObservableProperty]
    private bool _若检测中;

    /// <summary>更新检测的状态文本（空 = 还没测过）</summary>
    [ObservableProperty]
    private string _更新状态文本 = "";

    /// <summary>立即检测更新：结果写状态文本 + 通知（发现新版本时给可点击的下载页入口）</summary>
    [RelayCommand]
    private async Task 立即检测更新_异步()
    {
        if (若检测中)
            return;

        若检测中 = true;
        更新状态文本 = 本地化管理器.获取本地化文本(本地化键_工具箱.设置_更新_检测中);

        try
        {
            更新检查结果 结果 = await 更新检查.检测_异步();
            string 标题 = 本地化管理器.获取本地化文本(本地化键_工具箱.设置_更新);

            switch (结果.状态)
            {
                case 枚举_更新检查状态.发现新版本:
                    更新状态文本 = 本地化管理器.获取本地化文本(本地化键_工具箱.设置_更新_发现新版, 结果.最近版本!, 全局变量.当前版本);
                    更新检查.若发现新版本_提醒(结果);
                    break;

                case 枚举_更新检查状态.已是最新:
                    更新状态文本 = 本地化管理器.获取本地化文本(本地化键_工具箱.设置_更新_已最新, 全局变量.当前版本);
                    窗口通知.信息_高亮(标题, 更新状态文本);
                    break;

                case 枚举_更新检查状态.未找到发布:
                    更新状态文本 = 本地化管理器.获取本地化文本(本地化键_工具箱.设置_更新_无发布);
                    窗口通知.警告_高亮(标题, 更新状态文本);
                    break;

                default:
                    更新状态文本 = 本地化管理器.获取本地化文本(本地化键_工具箱.设置_更新_失败);
                    窗口通知.警告_高亮(标题, 更新状态文本);
                    break;
            }
        }
        finally
        {
            若检测中 = false;
        }
    }

    #endregion 客户端设置

    #region 壁纸路径设置

    /// <summary>订阅壁纸目录（创意工坊壁纸的存放目录）</summary>
    public string 订阅壁纸目录
    {
        get => 当前设置.订阅壁纸目录;
        set => 写入路径(value, 枚举_壁纸仓库.订阅, () => 当前设置.订阅壁纸目录, 路径值 => 当前设置.订阅壁纸目录 = 路径值,
            nameof(订阅壁纸目录), nameof(若订阅目录缺失));
    }

    /// <summary>本地备份壁纸目录</summary>
    public string 本地备份目录
    {
        get => 当前设置.本地备份目录;
        set => 写入路径(value, 枚举_壁纸仓库.本地备份, () => 当前设置.本地备份目录, 路径值 => 当前设置.本地备份目录 = 路径值,
            nameof(本地备份目录), nameof(若本地备份目录缺失));
    }

    /// <summary>官方备份壁纸目录</summary>
    public string 官方备份目录
    {
        get => 当前设置.官方备份目录;
        set => 写入路径(value, 枚举_壁纸仓库.官方备份, () => 当前设置.官方备份目录, 路径值 => 当前设置.官方备份目录 = 路径值,
            nameof(官方备份目录), nameof(若官方备份目录缺失));
    }

    /// <summary>解包导出目录</summary>
    public string 解包目录
    {
        get => 当前设置.解包目录;
        set => 写入路径(value, 枚举_壁纸仓库.解包, () => 当前设置.解包目录, 路径值 => 当前设置.解包目录 = 路径值,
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

    /// <summary>订阅壁纸仓库正在读取（锁住该行）</summary>
    public bool 若订阅壁纸锁定 => 仓库路径锁.若锁定(枚举_壁纸仓库.订阅);

    /// <summary>本地备份仓库正在读取</summary>
    public bool 若本地备份锁定 => 仓库路径锁.若锁定(枚举_壁纸仓库.本地备份);

    /// <summary>官方备份仓库正在读取</summary>
    public bool 若官方备份锁定 => 仓库路径锁.若锁定(枚举_壁纸仓库.官方备份);

    /// <summary>解包仓库正在读取</summary>
    public bool 若解包锁定 => 仓库路径锁.若锁定(枚举_壁纸仓库.解包);

    /// <summary>订阅壁纸目录可修改（未锁定）</summary>
    public bool 若订阅壁纸可改 => !若订阅壁纸锁定;

    /// <summary>本地备份目录可修改（未锁定）</summary>
    public bool 若本地备份可改 => !若本地备份锁定;

    /// <summary>官方备份目录可修改（未锁定）</summary>
    public bool 若官方备份可改 => !若官方备份锁定;

    /// <summary>解包目录可修改（未锁定）</summary>
    public bool 若解包可改 => !若解包锁定;

    /// <summary>
    /// 仓库锁定状态变化：切回 UI 线程刷新锁定态（锁定可能由后台线程的加载器发起）
    /// </summary>
    private void 当路径锁变化(枚举_壁纸仓库 仓库)
    {
        日志.调试($"仓库<{仓库}>的路径锁状态变化。");

        if (Dispatcher.UIThread.CheckAccess())
            刷新锁定状态();
        else
            Dispatcher.UIThread.Post(刷新锁定状态);
    }

    /// <summary>
    /// 通知界面重读四个目录的锁定态与可编辑态
    /// </summary>
    private void 刷新锁定状态()
    {
        OnPropertyChanged(nameof(若订阅壁纸锁定));
        OnPropertyChanged(nameof(若本地备份锁定));
        OnPropertyChanged(nameof(若官方备份锁定));
        OnPropertyChanged(nameof(若解包锁定));
        OnPropertyChanged(nameof(若订阅壁纸可改));
        OnPropertyChanged(nameof(若订阅可识别));
        OnPropertyChanged(nameof(若本地备份可改));
        OnPropertyChanged(nameof(若官方备份可改));
        OnPropertyChanged(nameof(若官方备份可识别));
        OnPropertyChanged(nameof(若解包可改));
    }

    /// <summary>
    /// 自动识别创意工坊目录（订阅壁纸，Wallpaper Engine 的 myprojects），并写入设置
    /// </summary>
    [RelayCommand]
    private async Task 自动识别创意工坊目录_异步()
    {
        await 识别并写入目录_异步(
            枚举_壁纸仓库.订阅,
            壁纸引擎定位.定位订阅壁纸目录,
            目录 => 订阅壁纸目录 = 目录,
            本地化键_工具箱.设置_识别成功_订阅标题,
            本地化键_工具箱.设置_识别失败_订阅);
    }

    /// <summary>
    /// 自动识别官方备份目录（安装目录 + projects\backup），并写入设置
    /// </summary>
    [RelayCommand]
    private async Task 自动识别官方备份目录_异步()
    {
        await 识别并写入目录_异步(
            枚举_壁纸仓库.官方备份,
            定位并创建官方备份目录,
            目录 => 官方备份目录 = 目录,
            本地化键_工具箱.设置_识别成功标题,
            本地化键_工具箱.设置_识别失败_未找到);
    }

    /// <summary>
    /// 识别目录并写入设置：成功弹提示；识别不到 / 读取出错时弹对应通知
    /// <para>**定位放后台线程**：定位链要读注册表、枚举进程、读 Steam 库清单（都是文件系统 / 系统调用），
    /// 属于「花时间的活」——放界面线程上跑，越是慢设备越像卡死（见 memory/FACT.md 的「界面线程只做界面的事」）</para>
    /// </summary>
    /// <param name="仓库">要识别的仓库（被锁住时直接拒绝）</param>
    /// <param name="定位">定位委托（取不到返回 null）</param>
    /// <param name="应用">写入设置（走统一写入链路，即改即存）</param>
    /// <param name="成功标题键">成功通知的标题词条键</param>
    /// <param name="失败内容键">失败通知的内容词条键</param>
    private async Task 识别并写入目录_异步(枚举_壁纸仓库 仓库, Func<string?> 定位, Action<string> 应用, string 成功标题键, string 失败内容键)
    {
        string 标题 = 本地化管理器.获取本地化文本(本地化键_工具箱.设置_识别失败标题);

        if (仓库路径锁.若锁定(仓库))
        {
            窗口通知.警告_高亮(标题, 本地化管理器.获取本地化文本(本地化键_工具箱.设置_路径锁定));
            return;
        }

        if (若识别中)
            return;      // 防连点：识别期间按钮已经置灰，这里再兜一道

        若识别中 = true;

        try
        {
            string? 目录 = await Task.Run(定位);

            if (目录 is not string 命中)
            {
                窗口通知.警告_高亮(标题, 本地化管理器.获取本地化文本(失败内容键));
                return;
            }

            应用(命中);

            窗口通知.成功_高亮(
                本地化管理器.获取本地化文本(成功标题键),
                本地化管理器.获取本地化文本(本地化键_工具箱.设置_识别成功内容, 命中));
        }
        catch (Exception 异常)
        {
            日志.报错($"自动识别目录失败（{成功标题键}）: {异常}");
            窗口通知.报错_高亮(标题, 本地化管理器.获取本地化文本(本地化键_工具箱.设置_识别失败_异常));
        }
        finally
        {
            若识别中 = false;
        }
    }

    /// <summary>是否正在自动识别（识别期间两个「自动识别」按钮置灰）</summary>
    [ObservableProperty]
    private bool _若识别中;

    /// <summary>订阅壁纸的「自动识别」可用（未锁定且没在识别）</summary>
    public bool 若订阅可识别 => 若订阅壁纸可改 && !若识别中;

    /// <summary>官方备份的「自动识别」可用（未锁定且没在识别）</summary>
    public bool 若官方备份可识别 => 若官方备份可改 && !若识别中;

    partial void On若识别中Changed(bool value)
    {
        OnPropertyChanged(nameof(若订阅可识别));
        OnPropertyChanged(nameof(若官方备份可识别));
    }

    /// <summary>
    /// 官方备份目录：识别后确保目录存在（后续要往里写备份）
    /// </summary>
    private static string? 定位并创建官方备份目录()
    {
        if (壁纸引擎定位.定位官方备份目录() is not string 备份目录)
            return null;

        Directory.CreateDirectory(备份目录);
        return 备份目录;
    }

    /// <summary>
    /// 写入路径：写回本地设置、通知界面并保存（值未变化、或该仓库正被锁住时不做任何事）
    /// </summary>
    private void 写入路径(string? 新路径, 枚举_壁纸仓库 仓库, Func<string> 读取, Action<string> 写入, string 路径属性名, string 缺失属性名)
    {
        if (仓库路径锁.若锁定(仓库))
        {
            日志.警告($"仓库<{仓库}>正在读取，已忽略对<{路径属性名}>的修改。");
            return;
        }

        string 路径值 = 新路径 ?? string.Empty;
        if (读取() == 路径值)
            return;

        写入(路径值);
        OnPropertyChanged(路径属性名);
        OnPropertyChanged(缺失属性名);

        // 让《壁纸管理器》按新路径重挂该仓库：目录真的变了才取消旧任务并清空数据，
        // 改动前已加载过的仓库会被重新加载，未加载过的维持懒加载
        壁纸管理器.实例.同步路径();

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

    /// <summary>系统是否已开启长路径支持（null = 非 Windows / 读不到；只读检测，不改系统设置）</summary>
    public bool? 若长路径已开启 => 长路径支持.若系统已开启();

    /// <summary>需要在页面上提示开启长路径（Windows 且检测到未开启）</summary>
    public bool 若长路径未开启 => 若长路径已开启 == false;

    /// <summary>长路径已就绪（页面上只留一行说明）</summary>
    public bool 若长路径就绪 => 若长路径已开启 == true;

    /// <summary>开启系统长路径支持的命令（只读展示，可复制）</summary>
    public string 长路径开启命令 => 长路径支持.开启命令;

    /// <summary>一键开启正在跑（跑的时候按钮禁用，免得连点弹两次授权）</summary>
    [ObservableProperty]
    private bool _若开启长路径中;

    /// <summary>
    /// 一键开启系统长路径开关：弹管理员授权（UAC）→ 执行《开启命令》→ 回读系统开关 → 给提示
    /// <para>成功了界面立刻变成「已开启」那行（开关已写进注册表，重启系统后才真正生效）</para>
    /// </summary>
    [RelayCommand]
    private async Task 一键开启长路径_异步()
    {
        if (若开启长路径中)
            return;

        若开启长路径中 = true;

        try
        {
            枚举_长路径开启结果 结果 = await 长路径支持.尝试开启_异步();

            switch (结果)
            {
                case 枚举_长路径开启结果.成功:
                    窗口通知.成功_高亮(
                        本地化管理器.获取本地化文本(本地化键_工具箱.设置_长路径_成功标题),
                        本地化管理器.获取本地化文本(本地化键_工具箱.设置_长路径_成功内容));
                    刷新();
                    break;

                case 枚举_长路径开启结果.已取消:
                    窗口通知.警告_高亮(
                        本地化管理器.获取本地化文本(本地化键_工具箱.设置_长路径_失败标题),
                        本地化管理器.获取本地化文本(本地化键_工具箱.设置_长路径_已取消));
                    break;

                case 枚举_长路径开启结果.未生效:
                    窗口通知.警告_高亮(
                        本地化管理器.获取本地化文本(本地化键_工具箱.设置_长路径_失败标题),
                        本地化管理器.获取本地化文本(本地化键_工具箱.设置_长路径_未生效));
                    break;

                default:
                    窗口通知.报错_高亮(
                        本地化管理器.获取本地化文本(本地化键_工具箱.设置_长路径_失败标题),
                        本地化管理器.获取本地化文本(本地化键_工具箱.设置_长路径_失败内容));
                    break;
            }
        }
        finally
        {
            若开启长路径中 = false;
        }
    }

    #endregion 壁纸路径设置
}