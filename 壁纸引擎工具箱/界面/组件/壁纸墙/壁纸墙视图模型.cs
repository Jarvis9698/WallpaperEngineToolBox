using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Labs.Gif;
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
/// 壁纸墙视图模型：一个仓库的壁纸墙（工具条 + 卡片墙 + 详情面板），三个管理页共用
/// <para>数据来自《壁纸管理器》对应仓库的《壁纸加载器》；筛选与排序走《壁纸取用条件》（纯函数，不碰界面）</para>
/// <para>交互照旧版：左键选择、右键勾选、Shift+右键范围勾选、Ctrl+右键范围取消、双击打开目录；
/// 「全选」按「已选数 == 总数」翻转；筛选 / 排序 / 重新读取后清空勾选</para>
/// <para>缩略图按需解码：卡片进入视口才请求，进入页面时预热首屏（见《功能/缩略图加载器》）</para>
/// </summary>
internal sealed partial class 壁纸墙视图模型 : ObservableObject
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>进入页面时预热的张数（首屏）</summary>
    private const int 首屏预热张数 = 24;

    /// <summary>卡片进入视口后顺带预热的相邻张数（近似「视口上下各一屏」）</summary>
    private const int 相邻预热张数 = 12;

    /// <summary>详情面板的预览图目标宽</summary>
    private const int 详情目标宽 = 180;

    private readonly 壁纸加载器 _加载器;
    private readonly 可观察文本 _合计文本;
    private readonly 可观察文本 _已选文本;
    private readonly 可观察文本 _空态文本;
    private readonly 可观察文本 _详情分级文本;
    private readonly 进度条对话框模型 _加载框;

    private int _上次勾选下标 = -1;
    private CancellationTokenSource? _本页取消;

    /// <summary>
    /// 构造：绑定仓库（加载器由《壁纸管理器》提供）
    /// </summary>
    /// <param name="仓库">本墙对应的仓库</param>
    public 壁纸墙视图模型(枚举_壁纸仓库 仓库)
    {
        this.仓库 = 仓库;
        遮罩宿主 = $"壁纸墙内容层级_{仓库}";
        _加载器 = 壁纸管理器.实例.取加载器(仓库);
        _加载框 = new 进度条对话框模型(宿主: 遮罩宿主);

        _合计文本 = new 可观察文本(() => 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_合计, 条目集.Count));
        _已选文本 = new 可观察文本(() => 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_已选, 已选数));
        _空态文本 = new 可观察文本(取空态文本);
        _详情分级文本 = new 可观察文本(() => 当前详情条目 is null ? "" : 本地化管理器.获取本地化文本(当前详情条目.分级词条键));

        壁纸管理器.实例.当仓库内容变化.订阅(当仓库内容变化);
        壁纸墙动图.当开关变化.订阅(当动图开关变化);
        _加载器.当状态变化.订阅(当加载状态变化);
        _加载器.当进度变化.订阅(当进度变化);
        _加载器.当大小统计完成.订阅(当大小统计完成);
        _加载器.当统计进度变化.订阅(当统计进度变化);
    }

    /// <summary>本墙对应的仓库</summary>
    public 枚举_壁纸仓库 仓库 { get; }

    /// <summary>
    /// 加载遮罩的宿主标识：**每页一个**（<c>壁纸墙内容层级_仓库名</c>）
    /// <para>Ursa 的《OverlayDialogHost》按 HostId 注册，同名宿主只有先注册的那一个生效（后注册的会被丢掉），
    /// 而四个仓库管理页的墙会同时挂在视觉树里（换页只切可见性、不卸载），共用标识会让所有遮罩都落到最先挂上的那张墙上——
    /// 别的页面加载时看不到自己的进度弹窗（2026-10-11 用户反馈）。标识带上仓库，页面之间就互不影响了</para>
    /// </summary>
    public string 遮罩宿主 { get; }

    /// <summary>
    /// 卡片集（内容 = 过滤 + 排序后的视图结果）
    /// <para>**整体替换**：重建时赋一个新集合，而不是逐条 Add —— 几百张卡片逐条加会在界面线程上刷几百次集合通知
    /// （实测订阅仓库 398 张时一次重建最大停顿 125ms），一次替换只让面板做一次 Reset（2026-10-12 巡检）</para>
    /// </summary>
    [ObservableProperty]
    private ObservableCollection<壁纸墙条目> _条目集 = new();

    /// <summary>排序选项（框架《可选项》，标题随语言刷新）</summary>
    public IReadOnlyList<可选项<枚举_排序类型>> 排序选项 { get; } = 枚举选项.构建<枚举_排序类型>(排序常量.转换为词条键);

    /// <summary>合计文本（控件标题随语言刷新）</summary>
    public IObservable<string?> 合计文本 => _合计文本;

    /// <summary>已选文本</summary>
    public IObservable<string?> 已选文本 => _已选文本;

    /// <summary>空态文本（未配置目录 / 空目录 / 加载失败）</summary>
    public IObservable<string?> 空态文本 => _空态文本;


    /// <summary>详情面板：分级行</summary>
    public IObservable<string?> 详情分级文本 => _详情分级文本;

    /// <summary>分级开关：含大众级</summary>
    [ObservableProperty]
    private bool _含大众级 = true;

    /// <summary>分级开关：含 13+（默认关，2026-10-10 用户决策：默认只看大众级）</summary>
    [ObservableProperty]
    private bool _含限制级;

    /// <summary>分级开关：含 18+（默认关）</summary>
    [ObservableProperty]
    private bool _含成人级;

    /// <summary>卡片墙的列数（由视图按可用宽度算好写回；Ursa 的虚拟化网格要求固定列数且必须为正）</summary>
    [ObservableProperty]
    private int _列数 = 4;

    /// <summary>当前排序类型</summary>
    [ObservableProperty]
    private 枚举_排序类型 _选中排序 = 枚举_排序类型.无排序;

    /// <summary>当前详情条目（详情面板显示的对象）</summary>
    [ObservableProperty]
    private 壁纸墙条目? _当前详情条目;

    /// <summary>详情面板的静态预览图（GIF 时为空，改用《动图源》）</summary>
    [ObservableProperty]
    private Bitmap? _详情缩略图;

    /// <summary>详情面板的动图源（壁纸的 preview.gif；为空表示用静态图）</summary>
    [ObservableProperty]
    private IGifSource? _详情动图源;

    /// <summary>详情面板当前是不是动图</summary>
    public bool 若详情有动图 => 详情动图源 is not null;

    /// <summary>加载进度（0~100，来自加载器的进度事件）</summary>
    [ObservableProperty]
    private double _进度值;

    /// <summary>是否正在读取</summary>
    [ObservableProperty]
    private bool _若加载中;

    /// <summary>是否显示卡片墙</summary>
    [ObservableProperty]
    private bool _若显示墙;

    /// <summary>是否显示空态</summary>
    [ObservableProperty]
    private bool _若显示空态;

    /// <summary>空态里是否给「去设置」入口（目录没配或不存在时给）</summary>
    [ObservableProperty]
    private bool _若空态需去设置;

    /// <summary>目录就绪：路径非空且目录存在（「有没有活可干」的前提）</summary>
    [ObservableProperty]
    private bool _若目录就绪;

    /// <summary>是否已选中某个壁纸（详情面板切换用）</summary>
    public bool 若已选详情 => 当前详情条目 is not null;

    /// <summary>
    /// 本页的配置能不能动：**目录就绪且没在读取**
    /// <para>工具条整条（分级三开关 / 排序 / 全选 / 重新读取 / 页面注入的操作按钮）都看它：
    /// ① 目录没配 = 没有数据可加载，读也白读；② 读取中 = 不许改路径与筛选条件（要改等读完）——见《功能/流程锁定》</para>
    /// </summary>
    public bool 若可操作 => 若目录就绪 && !若加载中;

    /// <summary>已勾选数量</summary>
    public int 已选数 => 条目集.Count(条目 => 条目.是否勾选);

    /// <summary>是否有勾选（页面操作按钮的可用性用）</summary>
    public bool 若有勾选 => 已选数 > 0;

    /// <summary>取已勾选的壁纸数据（页面把操作对象交给《批量操作服务》用）</summary>
    public IReadOnlyList<壁纸> 取已勾选数据()
    {
        return 条目集.Where(条目 => 条目.是否勾选).Select(条目 => 条目.数据).ToList();
    }

    /// <summary>
    /// 进入页面：确保加载器已读（幂等）→ 重建列表 → 预热首屏
    /// <para>由壁纸墙视图的 Loaded 调用；离开页面时调 <see cref="离开页面"/> 停掉预热</para>
    /// </summary>
    public async Task 进入页面_异步()
    {
        _本页取消?.Cancel();
        _本页取消?.Dispose();
        _本页取消 = new CancellationTokenSource();

        刷新状态();

        // 读取期间用遮罩封住页面内容（导航栏在外，仍可切页）
        if (_加载器.状态 != 枚举_加载状态.已加载)
        {
            开启加载框();

            try
            {
                await 界面绘制.等一帧_异步();     // 先把遮罩画出来，再开始干重活（见《核心/工具/界面绘制》）

                if (_加载器.状态 == 枚举_加载状态.加载中)
                    await 等待加载结束_异步(_本页取消.Token);
                else
                    await _加载器.加载_异步(_本页取消.Token);

                await 重建条目_异步();             // 列表重建（几百张卡片）也算加载的一部分：遮罩等它建完再收
            }
            finally
            {
                关闭加载框();
            }
        }
        else
        {
            await 重建条目_异步();
        }

        _ = 预热首屏_异步(_本页取消.Token);
    }

    /// <summary>离开页面：停掉仍在跑的预热与预览图请求</summary>
    public void 离开页面()
    {
        _本页取消?.Cancel();
        关闭加载框();     // 遮罩只服务本页：切走后立刻收起，别挡住别的页面
    }

    /// <summary>
    /// 重新读取（取消当前读取 → 清空 → 重读），完成后重建列表并预热首屏
    /// <para>顺序要紧：**先把遮罩画出来，再开始干重活**；收遮罩放在最后 —— 列表重建也算加载的一部分
    /// （2026-10-12 用户反馈：原先遮罩前的枚举 + 重建都在界面线程上跑，进度条要等这一串干完才画得出来）</para>
    /// </summary>
    [RelayCommand]
    private async Task 重新读取_异步()
    {
        CancellationToken 令牌 = _本页取消?.Token ?? default;

        刷新状态();
        开启加载框();

        try
        {
            await 界面绘制.等一帧_异步();     // 等遮罩真正画到屏幕上（见《核心/工具/界面绘制》）
            await _加载器.重新加载_异步(令牌);
            await 重建条目_异步();
        }
        finally
        {
            关闭加载框();
        }

        _ = 预热首屏_异步(令牌);
    }

    /// <summary>全选 / 取消全选：按「已选数 == 总数」翻转（照旧版）</summary>
    [RelayCommand]
    private void 全选()
    {
        bool 目标 = 已选数 < 条目集.Count;

        foreach (壁纸墙条目 条目 in 条目集)
            条目.是否勾选 = 目标;

        _上次勾选下标 = -1;
        刷新计数();
    }

    /// <summary>空态里的「去设置」入口（请求外壳切到设置页）</summary>
    [RelayCommand]
    private static void 去设置() => 界面导航.请求打开设置();

    /// <summary>左键：选中该项并在详情面板显示它</summary>
    /// <param name="条目">被点中的卡片</param>
    public void 单击卡片(壁纸墙条目 条目)
    {
        if (ReferenceEquals(当前详情条目, 条目))
            return;

        if (当前详情条目 is not null)
            当前详情条目.是否选中 = false;

        当前详情条目 = 条目;
        条目.是否选中 = true;
        _ = 加载详情图_异步(条目);
    }

    /// <summary>
    /// 右键：勾选 / 取消（照旧版）——Shift 从上次下标范围勾选、Ctrl 范围取消，其余为单项反转
    /// </summary>
    /// <param name="条目">被右键的卡片</param>
    /// <param name="含Shift">是否按住 Shift</param>
    /// <param name="含Ctrl">是否按住 Ctrl</param>
    public void 右键卡片(壁纸墙条目 条目, bool 含Shift, bool 含Ctrl)
    {
        if (含Shift && _上次勾选下标 >= 0)
        {
            范围勾选(_上次勾选下标, 条目.下标, true);
        }
        else if (含Ctrl && _上次勾选下标 >= 0)
        {
            范围勾选(_上次勾选下标, 条目.下标, false);
        }
        else
        {
            条目.是否勾选 = !条目.是否勾选;
            _上次勾选下标 = 条目.下标;
        }

        刷新计数();
    }

    /// <summary>双击：在资源管理器里打开该壁纸目录（目录不存在时给可操作提示）</summary>
    /// <param name="条目">目标卡片</param>
    public void 打开目录(壁纸墙条目 条目)
    {
        string 目录 = 条目.数据.目录路径;

        try
        {
            if (!Directory.Exists(目录))
            {
                窗口通知.警告_高亮(
                    本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_目录不存在标题),
                    本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_目录不存在内容, 目录));
                return;
            }

            Process.Start(new ProcessStartInfo { FileName = 目录, UseShellExecute = true });
            日志.记录($"已请求打开壁纸目录：<{目录}>");
        }
        catch (Exception 异常)
        {
            日志.警告($"打开壁纸目录失败（已忽略）。目录<{目录}>，异常信息如下:\n{异常.Message}");
        }
    }

    /// <summary>卡片进入视口：请求它的缩略图、挂上动图源（GIF 预览时），并顺带预热相邻的若干张</summary>
    /// <param name="条目">进入视口的卡片</param>
    public void 卡片进入视口(壁纸墙条目 条目)
    {
        _ = 取缩略图_异步(条目);
        _ = 预热相邻_异步(条目.下标);
        挂上动图(条目);
    }

    /// <summary>
    /// 卡片离开视口：**摘掉动图源**（连它缓存的那份 GIF 内容一起放掉）
    /// <para>为什么摘：动图源会把 preview.gif 的内容读进内存交给解码器，滚动一圈下来若一直挂着，
    /// 就是"看过多少张卡片就留多少份 GIF 内容"（订阅目录动图多，几百张的量级）——
    /// 只在可见期间挂着，内存与可见卡片数挂钩（2026-10-12 用户要求：不要长期占着这些文件）</para>
    /// <para>代价：滚回来时动图从头播（可接受）；缩略图（静态）不受影响，仍然缓存</para>
    /// </summary>
    /// <param name="条目">离开视口的卡片</param>
    public void 卡片离开视口(壁纸墙条目 条目) => 条目.卡片动图源 = null;

    /// <summary>
    /// 设置页改了《壁纸墙播放动图》：立刻调整已经挂上的动图源
    /// <para>关 → 全摘掉（马上省下来）；开 → 强制重建一次卡片集，让可见的卡片重新走《进入视口》按新设置挂上
    /// （重建在后台建行、界面一次换集合；设置页打开时墙在别的页面，重建不会被看见）</para>
    /// </summary>
    private void 当动图开关变化()
    {
        if (壁纸墙动图.若播放)
        {
            _强制重建 = true;
            _ = 重建条目_异步();
            return;
        }

        foreach (壁纸墙条目 条目 in 条目集)
            条目.卡片动图源 = null;
    }

    /// <summary>
    /// 给卡片挂动图源：只认 preview.gif（缺失 / 不是 GIF 就保持静态首帧）
    /// <para>《文件动图源》把文件读进内存后就关掉文件句柄，因此反复挂载 / 回收既不会锁住订阅目录里的文件，
    /// 也不会像上游 GifStreamSource 那样报「流已被读过」</para>
    /// </summary>
    private static void 挂上动图(壁纸墙条目 条目)
    {
        if (条目.卡片动图源 is not null || !壁纸墙动图.若播放)
            return;      // 设置里关掉了卡片动图：卡片只显示静态预览帧（壁纸信息里的动图不受影响）

        string 预览路径 = 条目.数据.预览图完整路径;

        if (!预览路径.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) || !File.Exists(预览路径))
            return;

        条目.卡片动图源 = new 文件动图源(预览路径);
    }

    /// <summary>打开遮罩式加载指示（标题 + 「正在读取『仓库』目录」+ 真实进度）</summary>
    private void 开启加载框()
    {
        _加载框.若显示进度 = true;
        _加载框.进度 = 进度值;
        _加载框.开启加载(
            本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_加载弹窗标题),
            本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_加载弹窗内容, 本地化管理器.获取本地化文本(壁纸仓库常量.转换为词条键(仓库))),
            若为无限进度: false);
    }

    /// <summary>收起遮罩（没开时无副作用）</summary>
    private void 关闭加载框()
    {
        if (_加载框.若正在加载)
            _加载框.Close();
    }

    /// <summary>等加载器离开「加载中」（进入页面时若别的入口已在读，就在这里等）</summary>
    private async Task 等待加载结束_异步(CancellationToken 令牌)
    {
        while (_加载器.状态 == 枚举_加载状态.加载中)
        {
            令牌.ThrowIfCancellationRequested();
            await Task.Delay(120, 令牌);
        }
    }

    private void 范围勾选(int 起点, int 终点, bool 勾选)
    {
        int 起始 = Math.Max(0, Math.Min(起点, 终点));
        int 结束 = Math.Min(条目集.Count - 1, Math.Max(起点, 终点));

        for (int 下标 = 起始; 下标 <= 结束; 下标++)
            条目集[下标].是否勾选 = 勾选;
    }

    private async Task 取缩略图_异步(壁纸墙条目 条目)
    {
        if (条目.缩略图 is not null)
            return;

        try
        {
            Bitmap? 图 = await 缩略图加载器.实例.取缩略图_异步(条目.数据, 令牌: _本页取消?.Token ?? default);
            if (图 is not null)
                条目.缩略图 = 图;
        }
        catch (OperationCanceledException)
        {
            // 页面已切走，忽略
        }
        catch (Exception 异常)
        {
            日志.调试($"取缩略图失败（已忽略）。壁纸<{条目.数据.标识}>，异常信息如下:\n{异常.Message}");
        }
    }

    private async Task 加载详情图_异步(壁纸墙条目 条目)
    {
        // 大小可能在后台还没补算到它：优先算这一个（算完在《当大小统计完成》里刷新「统计中…」）
        _ = 确保大小_异步(条目);

        try
        {
            详情缩略图 = null;
            详情动图源 = null;

            string 预览路径 = 条目.数据.预览图完整路径;

            // GIF 走《Avalonia.Labs.Gif》的动图源（详情面板是常驻元素，动图能正常播；虚拟化墙体里的卡片只显示首帧，见《页面/壁纸墙组件》）
            if (预览路径.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) && File.Exists(预览路径))
            {
                if (ReferenceEquals(当前详情条目, 条目))
                    详情动图源 = new 文件动图源(预览路径);

                return;
            }

            Bitmap? 图 = await 缩略图加载器.实例.取缩略图_异步(条目.数据, 详情目标宽, _本页取消?.Token ?? default);

            if (ReferenceEquals(当前详情条目, 条目))
                详情缩略图 = 图;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception 异常)
        {
            日志.调试($"取详情预览图失败（已忽略）。壁纸<{条目.数据.标识}>，异常信息如下:\n{异常.Message}");
        }
    }

    private Task 预热首屏_异步(CancellationToken 令牌)
    {
        return 预热_异步(条目集.Take(首屏预热张数), 令牌);
    }

    private Task 预热相邻_异步(int 下标)
    {
        return 预热_异步(条目集.Skip(下标 + 1).Take(相邻预热张数), _本页取消?.Token ?? default);
    }

    private static Task 预热_异步(IEnumerable<壁纸墙条目> 目标, CancellationToken 令牌)
    {
        List<壁纸> 列表 = 目标.Select(条目 => 条目.数据).ToList();
        return 列表.Count == 0 ? Task.CompletedTask : 缩略图加载器.实例.预热_异步(列表, 令牌: 令牌);
    }

    /// <summary>上次重建时的筛选 / 排序条件与数据版本（都相同就跳过重建，页面来回切换时卡片不必重建）</summary>
    private string _上次条件 = "";
    private int _上次数据版本 = -1;

    /// <summary>重建代次：连着来两次重建时（后台建行还没回来又来新请求）只认最后一次的结果</summary>
    private int _重建代次;

    /// <summary>下次重建忽略「条件与数据版本没变」的短路（动图开关变化时用：卡片对象本身要换一批，好让它们重新进视口挂动图）</summary>
    private bool _强制重建;

    /// <summary>
    /// 按当前开关与排序重建卡片集（勾选与范围锚点清空；详情尽可能保留）
    /// <para>条件与数据版本都没变时直接返回：切页回来不该重建卡片（重建会让虚拟化网格把所有卡片重新物化，
    /// 挂着调试器时能卡好几秒），勾选与详情也就能跨页面保留</para>
    /// </summary>
    private async Task 重建条目_异步()
    {
        string 条件 = $"{含大众级}|{含限制级}|{含成人级}|{选中排序}";

        // 按大小排序时，「大小补算完了没有」也是条件的一部分：算完必须重排一次，否则顺序停在一堆 0 上
        if (若需先补算(选中排序))
            条件 += $"|{_加载器.若统计完成}";

        bool 强制 = _强制重建;
        _强制重建 = false;

        if (!强制 && 条件 == _上次条件 && _加载器.数据版本 == _上次数据版本)
            return;

        _上次条件 = 条件;
        _上次数据版本 = _加载器.数据版本;

        int 本次代次 = ++_重建代次;
        IReadOnlyList<壁纸> 视图 = _加载器.取视图(new 壁纸取用条件(含大众级, 含限制级, 含成人级, 选中排序));
        string 详情标识 = 当前详情条目?.数据.标识 ?? "";

        // 行对象（几百个 + 各自的文本格式化）放后台线程建：界面线程只做一次「整体换集合」
        List<壁纸墙条目> 新集 = await Task.Run(
            () =>
            {
                List<壁纸墙条目> 列表 = new(视图.Count);
                int 下标 = 0;

                foreach (壁纸 数据 in 视图)
                    列表.Add(new 壁纸墙条目(数据, 下标++));

                return 列表;
            });

        if (本次代次 != _重建代次)
            return;      // 期间又要求重建：这次结果作废（等最后一次落地）

        if (当前详情条目 is not null)
            当前详情条目.是否选中 = false;

        当前详情条目 = null;
        详情缩略图 = null;
        详情动图源 = null;

        ObservableCollection<壁纸墙条目> 集合 = new(新集);
        条目集 = 集合;

        if (详情标识.Length > 0)
        {
            foreach (壁纸墙条目 条目 in 集合)
            {
                if (条目.数据.标识 != 详情标识)
                    continue;

                条目.是否选中 = true;
                当前详情条目 = 条目;
                break;
            }
        }

        _上次勾选下标 = -1;
        刷新计数();
        刷新状态();

        if (当前详情条目 is not null)
            _ = 加载详情图_异步(当前详情条目);
    }

    private void 刷新计数()
    {
        OnPropertyChanged(nameof(已选数));
        OnPropertyChanged(nameof(若有勾选));
        _已选文本.刷新();
        _合计文本.刷新();
    }

    private void 刷新状态()
    {
        若目录就绪 = 目录可用();

        若加载中 = _加载器.状态 == 枚举_加载状态.加载中;
        若显示墙 = 条目集.Count > 0;
        若显示空态 = !若加载中 && 条目集.Count == 0;
        若空态需去设置 = 若显示空态 && !若目录就绪 && _加载器.状态 != 枚举_加载状态.加载中;

        _空态文本.刷新();
        _合计文本.刷新();
        _已选文本.刷新();
    }

    private bool 目录可用()
    {
        return !string.IsNullOrWhiteSpace(_加载器.目录) && Directory.Exists(_加载器.目录);
    }

    private string 取空态文本()
    {
        if (_加载器.状态 == 枚举_加载状态.失败)
        {
            string 原因 = _加载器.最近失败原因;

            return string.IsNullOrWhiteSpace(原因)
                ? 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_加载失败)
                : 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_加载失败_带原因, 原因);
        }

        return 目录可用()
            ? 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_空目录)
            : 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_未配置);
    }

    partial void On若目录就绪Changed(bool value) => OnPropertyChanged(nameof(若可操作));

    partial void On若加载中Changed(bool value) => OnPropertyChanged(nameof(若可操作));

    partial void On含大众级Changed(bool value) => _ = 重建条目_异步();

    partial void On含限制级Changed(bool value) => _ = 重建条目_异步();

    partial void On含成人级Changed(bool value) => _ = 重建条目_异步();

    /// <summary>
    /// 排序变化：按大小排序时先等目录大小补算完（没算完就排会把一堆 0 当成大小，顺序是错的）
    /// <para>等的时候开遮罩说明原因，算完自动重建列表</para>
    /// </summary>
    partial void On选中排序Changed(枚举_排序类型 value)
    {
        if (若需先补算(value) && (_加载器.状态 == 枚举_加载状态.加载中 || !_加载器.若统计完成))
        {
            _ = 等补算再重建_异步();
            return;
        }

        _ = 重建条目_异步();
    }

    private static bool 若需先补算(枚举_排序类型 排序类型)
    {
        return 排序类型 is 枚举_排序类型.大小升序 or 枚举_排序类型.大小降序;
    }

    /// <summary>等目录大小补算完 → 重建列表（等的时候把遮罩立起来，说清在等什么）</summary>
    private async Task 等补算再重建_异步()
    {
        CancellationToken 令牌 = _本页取消?.Token ?? default;

        _加载框.若显示进度 = false;
        _加载框.开启加载(
            本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_统计弹窗标题),
            本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_统计弹窗内容),
            若为无限进度: true);

        try
        {
            await 等待加载结束_异步(令牌);      // 可能正好在重新读取：先等读完
            await _加载器.等待大小统计_异步(令牌);
        }
        catch (OperationCanceledException)
        {
            return;      // 页面切走了：回来时《进入页面》会重建
        }
        finally
        {
            关闭加载框();
        }

        await 重建条目_异步();
    }

    partial void On详情动图源Changed(IGifSource? value) => OnPropertyChanged(nameof(若详情有动图));

    partial void On当前详情条目Changed(壁纸墙条目? value)
    {
        OnPropertyChanged(nameof(若已选详情));
        _详情分级文本.刷新();
    }

    private void 当仓库内容变化(枚举_壁纸仓库 变化仓库)
    {
        if (变化仓库 != 仓库)
            return;

        切回界面线程(() => _ = 重建条目_异步());
    }

    /// <summary>补算好一个壁纸的目录大小 → 若正是详情面板上的那张，把「统计中…」换成真实大小</summary>
    private void 当大小统计完成(壁纸 目标)
    {
        切回界面线程(() =>
        {
            if (当前详情条目 is { } 条目 && ReferenceEquals(条目.数据, 目标))
                条目.刷新大小文本();

        });
    }

    /// <summary>
    /// 补算进度：正在按大小排序、而补算刚全部完成（比如重新读取之后）→ 重排一次，别让顺序停在「一堆 0」上
    /// <para>看《若统计完成》而不是逐条——它是在最后一笔算完时先置真再触发进度事件的（见《壁纸加载器》）</para>
    /// </summary>
    private void 当统计进度变化((int 已完成, int 总数) 进度)
    {
        切回界面线程(() =>
        {
            if (若需先补算(选中排序) && _加载器.若统计完成)
                _ = 重建条目_异步();
        });
    }

    /// <summary>让《壁纸管理器》优先补算这一张的目录大小（失败 / 取消都忽略：详情面板会一直显示「统计中…」）</summary>
    private async Task 确保大小_异步(壁纸墙条目 条目)
    {
        try
        {
            await _加载器.确保大小_异步(条目.数据, _本页取消?.Token ?? default);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception 异常)
        {
            日志.调试($"补算目录大小失败（已忽略）。壁纸<{条目.数据.标识}>，异常信息如下:\n{异常.Message}");
        }
    }

    private void 当加载状态变化(枚举_加载状态 状态)
    {
        切回界面线程(() =>
        {
            if (状态 == 枚举_加载状态.已加载)
                _ = 重建条目_异步();
            else
                刷新状态();
        });
    }

    private void 当进度变化((int 已完成, int 总数) 进度)
    {
        切回界面线程(() =>
        {
            进度值 = 进度.总数 <= 0 ? 0 : 进度.已完成 * 100.0 / 进度.总数;
            若加载中 = _加载器.状态 == 枚举_加载状态.加载中;

            if (_加载框.若正在加载)
            {
                _加载框.若显示进度 = true;
                _加载框.进度 = 进度值;
            }
        });
    }

    private static void 切回界面线程(Action 动作)
    {
        if (Dispatcher.UIThread.CheckAccess())
            动作();
        else
            Dispatcher.UIThread.Post(动作);
    }
}