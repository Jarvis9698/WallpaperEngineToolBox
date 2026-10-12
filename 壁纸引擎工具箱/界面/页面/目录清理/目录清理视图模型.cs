using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NLog;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 目录清理页视图模型：三列（建议清理 / 待确认 / 只提示）+ 右侧详情 + 工具条
/// <para>扫描只读（《无用目录扫描》）；系统不主动删任何东西 —— 删除永远是「用户勾选 → 移入回收站」</para>
/// <para>白名单是筛选条件：默认隐藏已保留项，勾上「包含已保留项」就能看到并照常清理</para>
/// </summary>
[视图定位器注册视图(typeof(目录清理视图))]
internal sealed partial class 目录清理视图模型 : ObservableObject, 接口_页面生命周期
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>扫描遮罩的宿主标识（与 目录清理视图.axaml 里 OverlayDialogHost 的 HostId 一致）</summary>
    private const string 遮罩宿主 = "目录清理内容层级";

    private static readonly IReadOnlyList<枚举_壁纸仓库> 四仓库 =
        [枚举_壁纸仓库.订阅, 枚举_壁纸仓库.本地备份, 枚举_壁纸仓库.官方备份, 枚举_壁纸仓库.解包];

    private readonly 进度条对话框模型 _扫描框 = new(宿主: 遮罩宿主);
    private readonly 可观察文本 _详情路径文本;
    private readonly 可观察文本 _详情内容文本;
    private readonly 可观察文本 _详情文件数文本;
    private readonly 可观察文本 _详情最大文件文本;
    private readonly 可观察文本 _详情时间文本;
    private readonly 可观察文本 _详情保留文本;
    private CancellationTokenSource? _本页取消;
    private 无用目录扫描结果? _上次结果;

    public 目录清理视图模型()
    {
        _详情路径文本 = new 可观察文本(() => 当前详情 is null ? "" : 本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_详情_路径, 当前详情.候选.目录路径));
        _详情内容文本 = new 可观察文本(() => 当前详情 is null ? "" : 本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_详情_内容, 当前详情.候选.内容摘要.Length == 0 ? 本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_空) : 当前详情.候选.内容摘要));
        _详情文件数文本 = new 可观察文本(() => 当前详情 is null ? "" : 本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_详情_文件数, 当前详情.候选.文件数));
        _详情最大文件文本 = new 可观察文本(() => 当前详情 is null ? "" : 本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_详情_最大文件, 当前详情.候选.最大文件));
        _详情时间文本 = new 可观察文本(() => 当前详情 is null ? "" : 本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_详情_时间, 当前详情.候选.时间文本));
        _详情保留文本 = new 可观察文本(() => 当前详情 is null ? "" : 本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_详情_已保留, 当前详情.候选.若在白名单));

        foreach (清理栏视图模型 栏 in 三栏)
        {
            栏.PropertyChanged += 当栏变化;
            栏.勾选发生变化.订阅(刷新可用性);
        }

        本地化管理器.当语言更新后事件.订阅(当语言更新时);
    }

    /// <summary>三列（顺序 = 分档顺序）</summary>
    public IReadOnlyList<清理栏视图模型> 三栏 { get; } =
    [
        new(枚举_清理分档.建议清理, 本地化键_工具箱.目录清理_列_建议清理),
        new(枚举_清理分档.待确认, 本地化键_工具箱.目录清理_列_待确认),
        new(枚举_清理分档.只提示, 本地化键_工具箱.目录清理_列_只提示),
    ];

    /// <summary>仓库筛选选项（null = 全部）</summary>
    public IReadOnlyList<可选项<枚举_壁纸仓库?>> 仓库选项 { get; } =
    [
        new(本地化管理器.可观察文本(本地化键_工具箱.目录清理_仓库_全部), null),
        new(本地化管理器.可观察文本(壁纸仓库常量.转换为词条键(枚举_壁纸仓库.订阅)), 枚举_壁纸仓库.订阅),
        new(本地化管理器.可观察文本(壁纸仓库常量.转换为词条键(枚举_壁纸仓库.本地备份)), 枚举_壁纸仓库.本地备份),
        new(本地化管理器.可观察文本(壁纸仓库常量.转换为词条键(枚举_壁纸仓库.官方备份)), 枚举_壁纸仓库.官方备份),
        new(本地化管理器.可观察文本(壁纸仓库常量.转换为词条键(枚举_壁纸仓库.解包)), 枚举_壁纸仓库.解包),
    ];

    /// <summary>仓库筛选（null = 全部）</summary>
    [ObservableProperty]
    private 枚举_壁纸仓库? _选中仓库;

    /// <summary>是否包含已保留项（白名单是筛选条件，不是免死金牌）</summary>
    [ObservableProperty]
    private bool _若包含已保留;

    /// <summary>是否正在扫描</summary>
    [ObservableProperty]
    private bool _若扫描中;

    /// <summary>是否没有任何候选</summary>
    [ObservableProperty]
    private bool _若没有候选;

    /// <summary>容器目录警告文本（空 = 不显示）</summary>
    [ObservableProperty]
    private string _容器警告文本 = "";

    /// <summary>是否显示容器目录警告条</summary>
    [ObservableProperty]
    private bool _若容器警告;

    /// <summary>详情面板当前显示的目录行</summary>
    [ObservableProperty]
    private 清理行? _当前详情;

    /// <summary>有勾选（工具条按钮的可用性）</summary>
    [ObservableProperty]
    private bool _若有勾选;

    /// <summary>详情：路径</summary>
    public IObservable<string?> 详情路径文本 => _详情路径文本;

    /// <summary>详情：内容摘要</summary>
    public IObservable<string?> 详情内容文本 => _详情内容文本;

    /// <summary>详情：文件数</summary>
    public IObservable<string?> 详情文件数文本 => _详情文件数文本;

    /// <summary>详情：最大文件</summary>
    public IObservable<string?> 详情最大文件文本 => _详情最大文件文本;

    /// <summary>详情：最后修改</summary>
    public IObservable<string?> 详情时间文本 => _详情时间文本;

    /// <summary>详情：是否已保留</summary>
    public IObservable<string?> 详情保留文本 => _详情保留文本;

    /// <summary>进入页面：第一次进来扫一次；之后只按当前筛选重建（不重复扫）</summary>
    public async Task 当页面显示_异步()
    {
        _本页取消?.Cancel();
        _本页取消?.Dispose();
        _本页取消 = new CancellationTokenSource();

        if (_上次结果 is null)
        {
            await 扫描_异步();
            return;
        }

        应用筛选();
    }

    /// <summary>离开页面：停掉还在跑的扫描并收起遮罩</summary>
    public void 当页面隐藏()
    {
        _本页取消?.Cancel();
        关闭扫描框();
        若扫描中 = false;
    }

    /// <summary>重新扫描（只读）</summary>
    [RelayCommand]
    private async Task 重新扫描_异步() => await 扫描_异步();

    /// <summary>保留所选：加进白名单（之后扫描默认不再显示；「包含已保留项」里还能找回）</summary>
    [RelayCommand]
    private async Task 保留所选_异步()
    {
        List<无用目录候选> 目标 = 取已勾选();

        if (目标.Count == 0)
            return;

        foreach (无用目录候选 候选 in 目标)
            await 清理白名单.保留_异步(候选.仓库, 候选.名称);

        窗口通知.成功_高亮(
            本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_保留所选),
            本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_保留成功, 目标.Count));

        应用筛选();
    }

    /// <summary>移出白名单（移出后重新作为候选出现）</summary>
    [RelayCommand]
    private async Task 移出白名单_异步()
    {
        List<无用目录候选> 目标 = 取已勾选();
        int 移出数 = 0;

        foreach (无用目录候选 候选 in 目标)
        {
            if (await 清理白名单.移出_异步(候选.仓库, 候选.名称))
                移出数++;
        }

        if (移出数 > 0)
            应用筛选();
    }

    /// <summary>移入回收站（确认后执行；只进回收站，可从回收站还原）</summary>
    [RelayCommand]
    private async Task 移入回收站_异步()
    {
        List<无用目录候选> 目标 = 取已勾选();

        if (目标.Count == 0)
            return;

        目录清理结果 结果 = await 清理操作.移入回收站_异步(目标, _本页取消?.Token ?? default);

        if (结果.成功数 > 0)
            await 扫描_异步();
    }

    /// <summary>「去设置」（容器目录警告旁边用）</summary>
    [RelayCommand]
    private static void 去设置() => 界面导航.请求打开设置();

    /// <summary>打开目录（详情面板 / 双击行）</summary>
    /// <param name="行">要打开的目录行</param>
    public void 打开目录(清理行 行)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = 行.候选.目录路径,
                UseShellExecute = true,
            });
        }
        catch (Exception 异常)
        {
            日志.警告($"打开目录失败（已忽略）。目录<{行.候选.目录路径}>，异常信息如下:\n{异常.Message}");
        }
    }

    /// <summary>打开详情面板里那个目录</summary>
    [RelayCommand]
    private void 打开所选目录()
    {
        if (当前详情 is not null)
            打开目录(当前详情);
    }

    /// <summary>取一行的缩略图（有预览图才取；由视图在行进入视口时调用）</summary>
    /// <param name="行">目标行</param>
    public async Task 取缩略图_异步(清理行 行)
    {
        if (行.已试过缩略图 || 行.候选.预览图路径.Length == 0)
            return;

        行.已试过缩略图 = true;

        try
        {
            壁纸 垫片 = new()
            {
                目录路径 = 行.候选.目录路径 + System.IO.Path.DirectorySeparatorChar,
                预览图文件名 = System.IO.Path.GetFileName(行.候选.预览图路径),
            };

            Bitmap? 图 = await 缩略图加载器.实例.取缩略图_异步(垫片, 96, _本页取消?.Token ?? default);

            if (图 is not null)
                行.缩略图 = 图;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception 异常)
        {
            日志.调试($"目录清理取缩略图失败（已忽略）。目录<{行.候选.目录路径}>，异常信息如下:\n{异常.Message}");
        }
    }

    private async Task 扫描_异步()
    {
        若扫描中 = true;
        开启扫描框();

        try
        {
            await 界面绘制.等一帧_异步();     // 先把扫描遮罩画出来，再开始扫（见《核心/工具/界面绘制》）

            await 清理白名单.剔除失效_异步();

            _上次结果 = await 无用目录扫描.扫描_异步(
                四仓库,
                进度 => 更新扫描进度(进度.已完成, 进度.总数),
                _本页取消?.Token ?? default);

            应用筛选();                        // 建三列的列表也算扫描的一部分：遮罩等它建完再收
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception 异常)
        {
            日志.报错($"目录清理扫描失败。异常信息如下:\n{异常}");
            窗口通知.报错_高亮(
                本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_扫描中标题),
                本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_加载失败));
        }
        finally
        {
            关闭扫描框();
            若扫描中 = false;
        }
    }

    /// <summary>按当前筛选把候选分到三列（白名单项默认不显示）</summary>
    private void 应用筛选()
    {
        // 候选里的《若在白名单》是扫描那一刻的快照：本页刚「保留 / 移出」过的项要对当前白名单重算，否则筛选跟不上用户操作
        List<无用目录候选> 全部 = (_上次结果?.候选 ?? [])
            .Select(项 => 项 with { 若在白名单 = 清理白名单.若已保留(项.仓库, 项.名称) })
            .ToList();

        if (选中仓库 is 枚举_壁纸仓库 仓库)
            全部 = 全部.Where(项 => 项.仓库 == 仓库).ToList();

        if (!若包含已保留)
            全部 = 全部.Where(项 => !项.若在白名单).ToList();

        若没有候选 = 全部.Count == 0;

        List<string> 容器目录 = _上次结果?.疑似容器目录.ToList() ?? [];

        if (选中仓库 is 枚举_壁纸仓库 过滤仓库)
        {
            string 根 = 壁纸管理器.实例.取加载器(过滤仓库).目录;

            if (根.Length > 0)
                容器目录 = 容器目录.Where(项 => 项.StartsWith(根, StringComparison.OrdinalIgnoreCase)).ToList();
            else
                容器目录 = [];
        }

        若容器警告 = 容器目录.Count > 0;
        容器警告文本 = 若容器警告
            ? 本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_容器警告, string.Join("、", 容器目录))
            : "";

        foreach (清理栏视图模型 栏 in 三栏)
            栏.重建(全部.Where(项 => 项.分档 == 栏.分档).ToList());

        当前详情 = 三栏.Select(栏 => 栏.当前选中).FirstOrDefault(行 => 行 is not null);
        刷新可用性();
    }

    private List<无用目录候选> 取已勾选() => 三栏.SelectMany(栏 => 栏.取已勾选()).ToList();

    private void 当栏变化(object? 发送者, System.ComponentModel.PropertyChangedEventArgs 参数)
    {
        if (参数.PropertyName != nameof(清理栏视图模型.当前选中))
            return;

        if (发送者 is 清理栏视图模型 栏 && 栏.当前选中 is { } 行)
            当前详情 = 行;
    }

    private void 刷新可用性() => 若有勾选 = 三栏.Sum(栏 => 栏.已选数) > 0;

    private void 当语言更新时(枚举_语言 语言) => 应用筛选();

    private void 开启扫描框()
    {
        _扫描框.若显示进度 = true;
        _扫描框.进度 = 0;
        _扫描框.开启加载(
            本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_扫描中标题),
            本地化管理器.获取本地化文本(本地化键_工具箱.目录清理_扫描中内容),
            若为无限进度: false);
    }

    private void 关闭扫描框()
    {
        if (_扫描框.若正在加载)
            _扫描框.Close();
    }

    private void 更新扫描进度(int 已完成, int 总数)
    {
        void 应用()
        {
            if (!_扫描框.若正在加载)
                return;

            _扫描框.进度 = 总数 <= 0 ? 100 : 已完成 * 100.0 / 总数;
            _扫描框.内容文本 = 本地化管理器.获取本地化文本(本地化键_工具箱.操作_进度内容, 已完成, 总数);
        }

        if (Dispatcher.UIThread.CheckAccess())
            应用();
        else
            Dispatcher.UIThread.Post(应用);
    }

    partial void On选中仓库Changed(枚举_壁纸仓库? value) => 应用筛选();

    partial void On若包含已保留Changed(bool value) => 应用筛选();

    partial void On当前详情Changed(清理行? value)
    {
        _详情路径文本.刷新();
        _详情内容文本.刷新();
        _详情文件数文本.刷新();
        _详情最大文件文本.刷新();
        _详情时间文本.刷新();
        _详情保留文本.刷新();
    }
}