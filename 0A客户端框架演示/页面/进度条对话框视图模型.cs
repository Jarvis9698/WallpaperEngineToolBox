using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.本地化文本;

namespace _壁纸引擎工具箱演示.页面;

/// <summary>
/// 进度条对话框视图模型：按需弹出的进度遮罩，演示两种宿主（整个窗口 / 页面内局部区域）
/// <para>不进页面不弹任何东西：必须点按钮才弹出（框架自身不做启动加载，需要时由使用方按本页套路接入）</para>
/// </summary>
[视图定位器注册视图(typeof(进度条对话框视图))]
internal sealed class 进度条对话框视图模型
{
    /// <summary>页面内局部宿主标识（须与视图里 OverlayDialogHost 的 HostId 一致）</summary>
    public const string 局部宿主 = "演示_进度条_局部";

    private readonly 进度条对话框模型 _全窗口 = new();
    private readonly 进度条对话框模型 _局部 = new(局部宿主);

    public IAsyncRelayCommand 覆盖整窗命令 { get; }
    public IAsyncRelayCommand 遮挡局部命令 { get; }
    public IAsyncRelayCommand 无限进度命令 { get; }
    public IRelayCommand 关闭命令 { get; }

    public 进度条对话框视图模型()
    {
        覆盖整窗命令 = new AsyncRelayCommand(() => 跑一遍_异步(_全窗口, 本地化键_演示.进度条对话框_加载标题, 本地化键_演示.进度条对话框_加载内容));
        遮挡局部命令 = new AsyncRelayCommand(() => 跑一遍_异步(_局部, 本地化键_演示.进度条对话框_加载标题, 本地化键_演示.进度条对话框_加载内容));
        无限进度命令 = new AsyncRelayCommand(无限进度_异步);
        关闭命令 = new RelayCommand(关闭);
    }

    /// <summary>有限进度：0 → 100% 后自动收尾</summary>
    private static async Task 跑一遍_异步(进度条对话框模型 模型, string 标题键, string 内容键)
    {
        if (模型.若正在加载)
            return;

        模型.若显示进度 = true;
        模型.进度 = 0;
        模型.开启加载(
            本地化管理器.获取本地化文本(标题键),
            本地化管理器.获取本地化文本(内容键),
            若为无限进度: false);

        try
        {
            for (int 百分比 = 0; 百分比 <= 100; 百分比 += 2)
            {
                模型.进度 = 百分比;
                await Task.Delay(30);
            }
        }
        finally
        {
            模型.Close();
        }
    }

    /// <summary>无限进度：不显示百分比，等演示超时或用户点关闭</summary>
    private async Task 无限进度_异步()
    {
        if (_全窗口.若正在加载)
            return;

        _全窗口.若显示进度 = false;
        _全窗口.开启加载(
            本地化管理器.获取本地化文本(本地化键_演示.进度条对话框_无限标题),
            本地化管理器.获取本地化文本(本地化键_演示.进度条对话框_无限内容),
            若为无限进度: true);

        await Task.Delay(6000);
        _全窗口.Close();
    }

    private void 关闭()
    {
        _全窗口.Close();
        _局部.Close();
    }
}
