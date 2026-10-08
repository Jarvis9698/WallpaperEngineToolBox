using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.本地设置系统;

namespace _壁纸引擎工具箱演示.页面;

/// <summary>
/// 本地设置视图模型：两条设置通道（文件 / 系统存储）的读取、保存、重置与清空示例
/// <para>说明与按钮文本由《本地化》标记扩展自动刷新；当前值文本随语言自动刷新，并在每次读写后调用《可观察文本.刷新》重新取值，故本类不订阅《当语言更新后事件》</para>
/// </summary>
[视图定位器注册视图(typeof(本地设置视图))]
internal partial class 本地设置视图模型 : ObservableObject
{
    private readonly 可观察文本 _当前文件值文本;
    private readonly 可观察文本 _当前系统值文本;

    [ObservableProperty]
    private string _状态信息 = string.Empty;

    [ObservableProperty]
    private bool _若每次询问;

    [ObservableProperty]
    private bool _若直接关闭;

    [ObservableProperty]
    private bool _若隐藏到托盘;

    [ObservableProperty]
    private string _演示文本 = string.Empty;

    [ObservableProperty]
    private string _演示标记 = string.Empty;

    /// <summary>
    /// 本地设置文件路径（随语言自动刷新）
    /// </summary>
    public IObservable<string?> 文件路径文本 => 本地化管理器.可观察文本(
        () => 本地化管理器.获取本地化文本(本地化键_演示.本地设置_文件路径, 本地设置管理器.本地设置文件路径));

    /// <summary>
    /// 系统存储位置（随语言自动刷新）
    /// </summary>
    public IObservable<string?> 系统存储文本 => 本地化管理器.可观察文本(
        () => 本地化管理器.获取本地化文本(
            本地化键_演示.本地设置_系统位置,
            本地设置管理器.若系统存储可用
                ? 本地设置管理器.系统存储位置
                : 本地化管理器.获取本地化文本(本地化键_演示.本地设置_系统不可用)));

    /// <summary>
    /// 当前文件值（随语言自动刷新，读写后由《刷新当前值》推送）
    /// </summary>
    public IObservable<string?> 当前文件值 => _当前文件值文本;

    /// <summary>
    /// 当前系统值（随语言自动刷新，读写后由《刷新当前值》推送）
    /// </summary>
    public IObservable<string?> 当前系统值 => _当前系统值文本;

    public IAsyncRelayCommand 保存文件命令 { get; }
    public IAsyncRelayCommand 重置文件命令 { get; }
    public IAsyncRelayCommand 读取快照命令 { get; }
    public IRelayCommand 保存系统命令 { get; }
    public IRelayCommand 读取系统命令 { get; }
    public IRelayCommand 清空系统命令 { get; }

    public 本地设置视图模型()
    {
        保存文件命令 = new AsyncRelayCommand(保存文件_异步);
        重置文件命令 = new AsyncRelayCommand(重置文件_异步);
        读取快照命令 = new AsyncRelayCommand(读取快照_异步);
        保存系统命令 = new RelayCommand(保存系统);
        读取系统命令 = new RelayCommand(读取系统);
        清空系统命令 = new RelayCommand(清空系统);

        _当前文件值文本 = new 可观察文本(() => 本地化管理器.获取本地化文本(
            本地化键_演示.本地设置_当前值, 本地设置管理器.当前本地设置.演示文本));
        _当前系统值文本 = new 可观察文本(() => 本地化管理器.获取本地化文本(
            本地化键_演示.本地设置_当前值,
            本地设置管理器.若系统存储可用 ? 本地设置管理器.读取系统设置().演示标记 : ""));

        刷新当前值();
        同步关窗行为选择();
    }

    /// <summary>
    /// 关窗行为：三档单选（切换即保存，见《本地设置系统》；未传参时按当前设置同步）
    /// </summary>
    private void 同步关窗行为选择(枚举_关窗行为? 行为 = null)
    {
        行为 ??= 本地设置管理器.当前本地设置.关窗行为;
        若每次询问 = 行为 == 枚举_关窗行为.每次询问;
        若直接关闭 = 行为 == 枚举_关窗行为.直接关闭;
        若隐藏到托盘 = 行为 == 枚举_关窗行为.隐藏到托盘;
    }

    partial void On若每次询问Changed(bool value)
    {
        if (value)
            应用关窗行为(枚举_关窗行为.每次询问);
    }

    partial void On若直接关闭Changed(bool value)
    {
        if (value)
            应用关窗行为(枚举_关窗行为.直接关闭);
    }

    partial void On若隐藏到托盘Changed(bool value)
    {
        if (value)
            应用关窗行为(枚举_关窗行为.隐藏到托盘);
    }

    private void 应用关窗行为(枚举_关窗行为 行为)
    {
        本地设置管理器.设置关窗行为(行为);
        同步关窗行为选择(行为);
    }

    private async Task 保存文件_异步()
    {
        本地设置管理器.当前本地设置.演示文本 = 演示文本;
        bool 若成功 = await 本地设置管理器.保存设置_异步();
        状态信息 = 本地化管理器.获取本地化文本(
            若成功 ? 本地化键_演示.本地设置_已保存文件 : 本地化键_演示.本地设置_保存失败);
        刷新当前值();
    }

    private async Task 重置文件_异步()
    {
        await 本地设置管理器.重置设置_异步();
        状态信息 = 本地化管理器.获取本地化文本(本地化键_演示.本地设置_已重置);
        刷新当前值();
    }

    private async Task 读取快照_异步()
    {
        var 快照 = await 本地设置管理器.读取设置_异步();
        状态信息 = 本地化管理器.获取本地化文本(本地化键_演示.本地设置_快照结果, 快照.演示文本);
    }

    private void 保存系统()
    {
        if (!本地设置管理器.若系统存储可用)
        {
            状态信息 = 本地化管理器.获取本地化文本(本地化键_演示.本地设置_系统不可用);
            return;
        }

        var 系统设置 = 本地设置管理器.读取系统设置();
        系统设置.演示标记 = 演示标记;
        bool 若成功 = 本地设置管理器.保存系统设置(系统设置);
        状态信息 = 本地化管理器.获取本地化文本(
            若成功 ? 本地化键_演示.本地设置_已保存系统 : 本地化键_演示.本地设置_保存失败);
        刷新当前值();
    }

    private void 读取系统()
    {
        if (!本地设置管理器.若系统存储可用)
        {
            状态信息 = 本地化管理器.获取本地化文本(本地化键_演示.本地设置_系统不可用);
            return;
        }

        状态信息 = 本地化管理器.获取本地化文本(
            本地化键_演示.本地设置_已读取系统, 本地设置管理器.读取系统设置().演示标记);
        刷新当前值();
    }

    private void 清空系统()
    {
        bool 若成功 = 本地设置管理器.清空系统设置();
        状态信息 = 本地化管理器.获取本地化文本(
            若成功 ? 本地化键_演示.本地设置_已清空系统 : 本地化键_演示.本地设置_系统不可用);
        刷新当前值();
    }

    private void 刷新当前值()
    {
        _当前文件值文本.刷新();
        _当前系统值文本.刷新();

        演示文本 = 本地设置管理器.当前本地设置.演示文本;
        演示标记 = 本地设置管理器.若系统存储可用 ? 本地设置管理器.读取系统设置().演示标记 : "";
    }
}
