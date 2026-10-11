using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NLog;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.界面;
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
    private readonly 可观察文本 _详情来源文本;
    private readonly 可观察文本 _详情时间文本;
    private readonly 可观察文本 _详情分级文本;
    private readonly 可观察文本 _详情类型文本;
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

        _详情类型文本 = new 可观察文本(() => 详情条目 is null
            ? ""
            : 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_详情_类型, 详情条目.差异.壁纸.类型));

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

    /// <summary>详情：壁纸类型</summary>
    public IObservable<string?> 详情类型文本 => _详情类型文本;

    /// <summary>详情：目录大小</summary>
    public string 详情大小文本 => 详情条目?.差异.壁纸.获取大小文本() ?? "";

    /// <summary>三栏已勾选总数</summary>
    public int 已选总数 => 新增栏.已选标识.Count + 变更栏.已选标识.Count + 已删除栏.已选标识.Count;

    /// <summary>同步 / 撤销按钮是否可用（三栏里任意一项被勾选就可用）</summary>
    public bool 是否可操作 => 已选总数 > 0;

    /// <summary>是否正在比对（工具栏按钮用）</summary>
    [ObservableProperty]
    private bool _若比对中;

    /// <summary>进入页面：第一次进来先比对一次；之后的进入只按当前数据刷新三栏（切页不重复比对）</summary>
    public async Task 进入页面_异步()
    {
        _本页取消?.Cancel();
        _本页取消?.Dispose();
        _本页取消 = new CancellationTokenSource();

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
        OnPropertyChanged(nameof(是否可操作));
    }

    private async Task 比对_异步()
    {
        若比对中 = true;
        开启比对框();

        try
        {
            await 壁纸变更管理器.实例.比对_异步(_本页取消?.Token ?? default);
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

        刷新三栏();
    }

    /// <summary>按当前分级开关重建三栏（勾选按标识保留）</summary>
    private void 刷新三栏()
    {
        新增栏.重建(壁纸变更管理器.实例.新增, 含大众级, 含限制级, 含成人级);
        变更栏.重建(壁纸变更管理器.实例.变更, 含大众级, 含限制级, 含成人级);
        已删除栏.重建(壁纸变更管理器.实例.已删除, 含大众级, 含限制级, 含成人级);
    }

    partial void On含大众级Changed(bool value) => 刷新三栏();

    partial void On含限制级Changed(bool value) => 刷新三栏();

    partial void On含成人级Changed(bool value) => 刷新三栏();

    partial void On详情条目Changed(差异栏条目? value)
    {
        OnPropertyChanged(nameof(若已选详情));
        OnPropertyChanged(nameof(详情大小文本));
        _详情来源文本.刷新();
        _详情时间文本.刷新();
        _详情分级文本.刷新();
        _详情类型文本.刷新();
        _ = 加载详情图_异步(value);
    }

    /// <summary>三栏中任意一栏的选中项变化 → 详情面板显示它（以最近点选的那一栏为准）</summary>
    private void 当栏变化(object? 发送者, PropertyChangedEventArgs 事件参数)
    {
        if (事件参数.PropertyName != nameof(差异栏视图模型.当前选中))
            return;

        if (发送者 is 差异栏视图模型 栏 && 栏.当前选中 is { } 条目)
            详情条目 = 条目;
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

    private void 开启比对框()
    {
        _比对框.若显示进度 = false;
        _比对框.开启加载(
            本地化管理器.获取本地化文本(本地化键_工具箱.差异变更_标题),
            本地化管理器.获取本地化文本(本地化键_工具箱.差异变更_比对中),
            若为无限进度: true);
    }

    private void 关闭比对框()
    {
        if (_比对框.若正在加载)
            _比对框.Close();
    }
}