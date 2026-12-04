using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NLog;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.数据结构;
using _壁纸引擎工具箱.扩展.界面;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 差异变更视图模型（阶段四 4-2）：三栏（新增 / 变更 / 已删除）+ 详情 + 分级开关 + 重新读取
/// <para>数据来自《壁纸变更管理器》；每栏勾选按标识保存，重建列表时不丢；同步 / 回滚在 4-3 / 4-4 接</para>
/// <para>旧版这页「同步完不刷新、要点一下分级开关」的病靠数据绑定根治：集合变更直接驱动界面</para>
/// </summary>
[视图定位器注册视图(typeof(差异变更视图))]
internal sealed partial class 差异变更视图模型 : ObservableObject
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>比对遮罩的宿主标识（与 差异变更视图.axaml 里 OverlayDialogHost 的 HostId 一致）</summary>
    private const string 遮罩宿主 = "差异变更内容层级";

    /// <summary>详情面板的预览图目标宽</summary>
    private const int 详情目标宽 = 180;

    private readonly 进度条对话框模型 _比对框 = new(宿主: 遮罩宿主);
    private readonly 可观察文本 _未就绪文本;
    private readonly 可观察文本 _详情来源文本;
    private readonly 可观察文本 _详情时间文本;
    private readonly 可观察文本 _详情分级文本;
    private CancellationTokenSource? _本页取消;

    public 差异变更视图模型()
    {
        _详情来源文本 = new 可观察文本(() => 详情条目 is null
            ? ""
            : 本地化管理器.获取本地化文本(本地化键_工具箱.差异变更_来源, 详情条目.来源文本));

        _详情时间文本 = new 可观察文本(() => 详情条目 is null
            ? ""
            : 本地化管理器.获取本地化文本(本地化键_工具箱.差异变更_最后更新, 详情条目.时间文本));

        _详情分级文本 = new 可观察文本(() => 详情条目 is null
            ? ""
            : 本地化管理器.获取本地化文本(年龄分级常量.转换为词条键(详情条目.差异.壁纸.年龄分级)));

        _未就绪文本 = new 可观察文本(取未就绪文本);

        壁纸变更管理器.实例.当比对进度变化.订阅(当比对进度变化);

        新增栏.PropertyChanged += 当栏变化;
        变更栏.PropertyChanged += 当栏变化;
        已删除栏.PropertyChanged += 当栏变化;

        新增栏.勾选发生变化.订阅(当勾选变化);
        变更栏.勾选发生变化.订阅(当勾选变化);
        已删除栏.勾选发生变化.订阅(当勾选变化);
    }

    /// <summary>新增栏（源里有、本地备份没有）</summary>
    public 差异栏视图模型 新增栏 { get; } = new(枚举_差异类型.新增, 本地化键_工具箱.差异变更_列_新增);

    /// <summary>变更栏（源比本地备份新）</summary>
    public 差异栏视图模型 变更栏 { get; } = new(枚举_差异类型.变更, 本地化键_工具箱.差异变更_列_变更);

    /// <summary>已删除栏（本地备份里有、源都没有）</summary>
    public 差异栏视图模型 已删除栏 { get; } = new(枚举_差异类型.已删除, 本地化键_工具箱.差异变更_列_已删除);

    /// <summary>分级开关：含大众级（三栏共用一套，照旧版）</summary>
    [ObservableProperty]
    private bool _含大众级 = true;

    /// <summary>分级开关：含 13+（默认关，与壁纸墙一致）</summary>
    [ObservableProperty]
    private bool _含限制级;

    /// <summary>分级开关：含 18+（默认关）</summary>
    [ObservableProperty]
    private bool _含成人级;

    /// <summary>详情面板：当前查看的差异行</summary>
    [ObservableProperty]
    private 差异栏条目? _详情条目;

    /// <summary>详情面板：预览图（静态图）</summary>
    [ObservableProperty]
    private Bitmap? _详情缩略图;

    /// <summary>详情面板：是否已有选中项</summary>
    public bool 若已选详情 => 详情条目 is not null;

    /// <summary>详情：来源（订阅 / 官方备份 / 本地备份）</summary>
    public IObservable<string?> 详情来源文本 => _详情来源文本;

    /// <summary>详情：最后更新时间</summary>
    public IObservable<string?> 详情时间文本 => _详情时间文本;

    /// <summary>详情：分级</summary>
    public IObservable<string?> 详情分级文本 => _详情分级文本;


    /// <summary>详情：目录大小</summary>
    public string 详情大小文本
    {
        get
        {
            if (详情条目?.差异.壁纸 is not { } 壁纸)
                return "";

            return 壁纸.已统计大小
                ? 壁纸.获取大小文本()
                : 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_大小统计中);
        }
    }

    /// <summary>三栏已勾选总数</summary>
    public int 已选总数 => 新增栏.已选标识.Count + 变更栏.已选标识.Count + 已删除栏.已选标识.Count;

    /// <summary>
    /// 目录就绪：订阅 / 官方备份 / 本地备份 **三个目录都配好且存在**
    /// <para>差异变更是三源比对（订阅 + 官方备份 对 本地备份），少任何一个都没有可比性 —— 整页锁住不给用，见《功能/流程锁定》</para>
    /// </summary>
    [ObservableProperty]
    private bool _若目录就绪;

    /// <summary>未就绪提示文本（列出缺哪几个目录，随语言刷新）</summary>
    public IObservable<string?> 未就绪文本 => _未就绪文本;

    /// <summary>本页的表格与工具条能不能动（目录就绪且没在比对）</summary>
    public bool 若可调整 => 若目录就绪 && !若比对中;

    /// <summary>同步 / 撤销按钮是否可用（目录就绪、没在比对，且三栏里任意一项被勾选）</summary>
    public bool 是否可操作 => 若可调整 && 已选总数 > 0;

    /// <summary>是否正在比对（工具栏按钮用）</summary>
    [ObservableProperty]
    private bool _若比对中;

    /// <summary>进入页面：第一次进来先比对一次；之后的进入只按当前数据刷新三栏（切页不重复比对）</summary>
    public async Task 进入页面_异步()
    {
        _本页取消?.Cancel();
        _本页取消?.Dispose();
        _本页取消 = new CancellationTokenSource();

        刷新目录就绪();

        if (!若目录就绪)
        {
            清空三栏();      // 三个目录没配全：没有可比的数据，三栏留空并给提示
            return;
        }

        if (壁纸变更管理器.实例.上次比对时间 == DateTime.MinValue)
            await 比对_异步();
        else
            刷新三栏();
    }

    /// <summary>离开页面：停掉仍在跑的比对</summary>
    public void 离开页面()
    {
        _本页取消?.Cancel();
        关闭比对框();
        若比对中 = false;
    }

    /// <summary>重新读取：三源比对（先确保三个加载器已读），完成后刷新三栏</summary>
    [RelayCommand]
    private async Task 重新读取_异步() => await 比对_异步();

    /// <summary>
    /// 同步（4-3）：把三栏勾选的差异项落到本地备份目录，完成后重新比对刷新三栏
    /// </summary>
    [RelayCommand]
    private async Task 同步_异步()
    {
        if (!若可调整)
            return;

        IReadOnlyList<壁纸差异项> 目标 = 取已勾选();
        if (目标.Count == 0)
            return;

        await 同步操作.同步_异步(目标);

        // 壳子已重载本地备份仓库；这里再比一次，让三栏数据与文件系统对齐
        await 比对_异步();
    }

    /// <summary>
    /// 撤销更改（4-4）：把本地备份的状态还原回两个源目录，完成后重新比对刷新三栏
    /// </summary>
    [RelayCommand]
    private async Task 撤销_异步()
    {
        if (!若可调整)
            return;

        IReadOnlyList<壁纸差异项> 目标 = 取已勾选();
        if (目标.Count == 0)
            return;

        await 回滚操作.撤销_异步(目标);

        await 比对_异步();
    }

    /// <summary>三栏勾选项合并（同一标识只会出现在一栏里）</summary>
    private IReadOnlyList<壁纸差异项> 取已勾选()
    {
        List<壁纸差异项> 目标 = new();
        目标.AddRange(新增栏.取已勾选());
        目标.AddRange(变更栏.取已勾选());
        目标.AddRange(已删除栏.取已勾选());
        return 目标;
    }

    /// <summary>任意一栏的勾选变化 → 刷新「同步 / 撤销」按钮的可用性</summary>
    private void 当勾选变化()
    {
        OnPropertyChanged(nameof(已选总数));
        刷新可用性();
    }

    /// <summary>目录就绪 / 比对中 / 勾选数变化 → 刷新按钮可用性</summary>
    private void 刷新可用性()
    {
        OnPropertyChanged(nameof(若可调整));
        OnPropertyChanged(nameof(是否可操作));
    }

    private async Task 比对_异步()
    {
        刷新目录就绪();

        if (!若目录就绪)
        {
            清空三栏();
            窗口通知.警告_高亮(
                本地化管理器.获取本地化文本(本地化键_工具箱.差异变更_标题),
                取未就绪文本());
            return;
        }

        若比对中 = true;
        开启比对框();

        try
        {
            await 界面绘制.等一帧_异步();     // 先把比对遮罩画出来，再开始比对（见《核心/工具/界面绘制》）

            await 壁纸变更管理器.实例.比对_异步(_本页取消?.Token ?? default);

            刷新三栏();                        // 重建三栏（每栏几百行）也算比对的一部分：遮罩等它建完再收
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception 异常)
        {
            日志.报错($"三源比对失败。异常信息如下:\n{异常}");
            窗口通知.报错_高亮(
                本地化管理器.获取本地化文本(本地化键_工具箱.差异变更_标题),
                本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_加载失败));
        }
        finally
        {
            关闭比对框();
            若比对中 = false;
        }
    }

    /// <summary>三栏清空（目录没配全时用：不留旧数据，免得看着像能用）</summary>
    private void 清空三栏()
    {
        IReadOnlyList<壁纸差异项> 空 = Array.Empty<壁纸差异项>();

        新增栏.重建(空, 含大众级, 含限制级, 含成人级);
        变更栏.重建(空, 含大众级, 含限制级, 含成人级);
        已删除栏.重建(空, 含大众级, 含限制级, 含成人级);
        详情条目 = null;
    }

    /// <summary>刷新「三个目录配全了没有」与未就绪提示</summary>
    private void 刷新目录就绪()
    {
        若目录就绪 = 缺目录列表().Count == 0;
        _未就绪文本.刷新();
    }

    /// <summary>还缺哪些目录（三个都得配好；顺序：订阅、官方备份、本地备份）</summary>
    private static List<string> 缺目录列表()
    {
        本地设置 设置 = 本地设置管理器.当前本地设置;
        List<string> 缺 = new();

        if (!目录就绪(设置.订阅壁纸目录))
            缺.Add(仓库名(枚举_壁纸仓库.订阅));

        if (!目录就绪(设置.官方备份目录))
            缺.Add(仓库名(枚举_壁纸仓库.官方备份));

        if (!目录就绪(设置.本地备份目录))
            缺.Add(仓库名(枚举_壁纸仓库.本地备份));

        return 缺;
    }

    private static string 仓库名(枚举_壁纸仓库 仓库) => 本地化管理器.获取本地化文本(壁纸仓库常量.转换为词条键(仓库));

    /// <summary>路径非空且目录真的在</summary>
    private static bool 目录就绪(string 路径) => !string.IsNullOrWhiteSpace(路径) && Directory.Exists(路径);

    private string 取未就绪文本()
    {
        List<string> 缺 = 缺目录列表();

        return 缺.Count == 0
            ? string.Empty
            : 本地化管理器.获取本地化文本(本地化键_工具箱.差异变更_目录未就绪, string.Join("、", 缺));
    }

    /// <summary>空态里的「去设置」入口（请求外壳切到设置页）</summary>
    [RelayCommand]
    private static void 去设置() => 界面导航.请求打开设置();

    /// <summary>按当前分级开关重建三栏（勾选按标识保留）</summary>
    private void 刷新三栏()
    {
        新增栏.重建(壁纸变更管理器.实例.新增, 含大众级, 含限制级, 含成人级);
        变更栏.重建(壁纸变更管理器.实例.变更, 含大众级, 含限制级, 含成人级);
        已删除栏.重建(壁纸变更管理器.实例.已删除, 含大众级, 含限制级, 含成人级);
    }

    partial void On若目录就绪Changed(bool value) => 刷新可用性();

    partial void On若比对中Changed(bool value) => 刷新可用性();

    partial void On含大众级Changed(bool value) => 刷新三栏();

    partial void On含限制级Changed(bool value) => 刷新三栏();

    partial void On含成人级Changed(bool value) => 刷新三栏();

    partial void On详情条目Changed(差异栏条目? value)
    {
        OnPropertyChanged(nameof(若已选详情));
        _ = 确保详情大小_异步(value);
        OnPropertyChanged(nameof(详情大小文本));
        _详情来源文本.刷新();
        _详情时间文本.刷新();
        _详情分级文本.刷新();
        _ = 加载详情图_异步(value);
    }

    /// <summary>三栏中任意一栏的选中项变化 → 详情面板显示它（以最近点选的那一栏为准）</summary>
    private void 当栏变化(object? 发送者, PropertyChangedEventArgs 事件参数)
    {
        if (事件参数.PropertyName != nameof(差异栏视图模型.当前选中))
            return;

        if (发送者 is not 差异栏视图模型 栏 || 栏.当前选中 is not { } 条目)
            return;

        详情条目 = 条目;

        // 其余两栏的选中清掉（与目录清理页同一个坑，2026-11-03）：不清的话点回原来那栏的同一行时，
        // 那栏的 ListBox 选中项没变、不会再触发变化，详情面板就停在另一栏的那条上
        foreach (差异栏视图模型 其他栏 in new[] { 新增栏, 变更栏, 已删除栏 })
        {
            if (!ReferenceEquals(其他栏, 栏) && 其他栏.当前选中 is not null)
                其他栏.当前选中 = null;
        }
    }

    /// <summary>详情那一张的目录大小没补算过就补一次（补完在《当大小统计完成》里刷新「统计中…」）</summary>
    private async Task 确保详情大小_异步(差异栏条目? 条目)
    {
        if (条目 is null || 条目.差异.壁纸.已统计大小)
            return;

        try
        {
            await 壁纸管理器.实例.取加载器(条目.差异.壁纸.仓库)
                .确保大小_异步(条目.差异.壁纸, _本页取消?.Token ?? default);

            OnPropertyChanged(nameof(详情大小文本));
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception 异常)
        {
            日志.调试($"补算目录大小失败（已忽略）。壁纸<{条目.差异.壁纸.标识}>，异常信息如下:\n{异常.Message}");
        }
    }

    private async Task 加载详情图_异步(差异栏条目? 条目)
    {
        详情缩略图 = null;

        if (条目 is null)
            return;

        try
        {
            Bitmap? 图 = await 缩略图加载器.实例.取缩略图_异步(条目.差异.壁纸, 详情目标宽, _本页取消?.Token ?? default);

            if (ReferenceEquals(详情条目, 条目))
                详情缩略图 = 图;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception 异常)
        {
            日志.调试($"差异详情取图失败（已忽略）。壁纸<{条目.标识}>，异常信息如下:\n{异常.Message}");
        }
    }

    /// <summary>打开比对遮罩：显示具体进度（加载三仓库 0~60、比对 60~70、刷新三栏 70~100）</summary>
    private void 开启比对框()
    {
        _比对框.若显示进度 = true;
        _比对框.进度 = 0;
        _比对框.开启加载(
            本地化管理器.获取本地化文本(本地化键_工具箱.差异变更_标题),
            阶段文本(枚举_比对阶段.读取仓库),
            若为无限进度: false);
    }

    /// <summary>比对进度变化：刷新进度与阶段文案（事件可能来自后台线程，切回界面线程再动界面属性）</summary>
    private void 当比对进度变化((枚举_比对阶段 阶段, double 百分比) 进度)
    {
        切回界面线程(() =>
        {
            if (!_比对框.若正在加载)
                return;      // 遮罩已经收了（比如页面切走）：别再动它

            _比对框.若显示进度 = true;

            // 单调保护：并行读取时上报次序偶尔会差一笔（实测 1062 个点里回落 1 次、幅度 <0.1%），别让进度圈往回跳
            if (进度.百分比 > _比对框.进度)
                _比对框.进度 = 进度.百分比;

            _比对框.内容文本 = 阶段文本(进度.阶段);
        });
    }

    /// <summary>阶段 → 文案（遮罩里的那行字）</summary>
    private static string 阶段文本(枚举_比对阶段 阶段)
    {
        return 阶段 switch
        {
            枚举_比对阶段.读取仓库 => 本地化管理器.获取本地化文本(本地化键_工具箱.差异变更_阶段_读取),
            枚举_比对阶段.比对 => 本地化管理器.获取本地化文本(本地化键_工具箱.差异变更_比对中),
            _ => 本地化管理器.获取本地化文本(本地化键_工具箱.差异变更_阶段_刷新),
        };
    }

    /// <summary>切回界面线程再执行（进度事件可能来自后台线程）</summary>
    private static void 切回界面线程(Action 动作)
    {
        if (Dispatcher.UIThread.CheckAccess())
            动作();
        else
            Dispatcher.UIThread.Post(动作);
    }

    private void 关闭比对框()
    {
        if (_比对框.若正在加载)
            _比对框.Close();
    }
}