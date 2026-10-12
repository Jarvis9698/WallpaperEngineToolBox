using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地设置系统;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 工具箱根视图模型：左侧功能导航 + 右侧内容区
/// <para>接入点（核心/界面/窗口/主窗口视图模型）在启动完成后接入本视图模型</para>
/// <para>新增页面：在《页条目集》里追加一项即可（词条键见 本地化文本/表格/工具箱.csv）</para>
/// <para>设置页不进《页条目集》：它固定在导航栏底部的《NavMenu.Footer》里，由《打开设置》命令切换</para>
/// </summary>
[视图定位器注册视图(typeof(工具箱根视图))]
internal partial class 工具箱根视图模型 : ObservableObject
{
    [ObservableProperty]
    private 页条目? _当前页条目;

    [ObservableProperty]
    private object? _当前页面视图模型;

    /// <summary>是否正在显示设置页（供底部入口显示选中态）</summary>
    [ObservableProperty]
    private bool _若在设置页;

    /// <summary>导航栏是否向左收纳（只显示图标；改动即落盘，重启保持上次状态）</summary>
    [ObservableProperty]
    private bool _若导航收纳 = 本地设置管理器.当前本地设置.导航收纳;

    /// <summary>左侧导航的页条目集（不含设置页）</summary>
    public ObservableCollection<页条目> 页条目集 { get; } = new();

    /// <summary>设置页条目：由导航栏底部的固定入口打开</summary>
    private readonly 页条目 _设置条目 = new(本地化键_工具箱.导航_设置, () => new 设置视图模型(), 获取图标("SemiIconSetting"));

    public 工具箱根视图模型()
    {
        页条目集.Add(new 页条目(本地化键_工具箱.导航_主页, () => new 主页视图模型(), 获取图标("SemiIconHome")));
        页条目集.Add(new 页条目(本地化键_工具箱.导航_订阅壁纸管理, () => new 订阅壁纸管理视图模型(), 获取图标("SemiIconImage")));
        页条目集.Add(new 页条目(本地化键_工具箱.导航_本地备份管理, () => new 本地备份管理视图模型(), 获取图标("SemiIconArchive")));
        页条目集.Add(new 页条目(本地化键_工具箱.导航_官方备份管理, () => new 官方备份管理视图模型(), 获取图标("SemiIconCloud")));
        页条目集.Add(new 页条目(本地化键_工具箱.导航_解包壁纸管理, () => new 解包壁纸管理视图模型(), 获取图标("SemiIconBox")));
        页条目集.Add(new 页条目(本地化键_工具箱.导航_差异变更, () => new 差异变更视图模型(), 获取图标("SemiIconSync")));
        页条目集.Add(new 页条目(本地化键_工具箱.导航_目录清理, () => new 目录清理视图模型(), 获取图标("SemiIconDelete")));

        当前页条目 = 页条目集[0];

        // 页面里的入口（空态的「去设置」、主页的页卡片）不直接引用外壳：走《界面导航》的全局请求
        界面导航.当请求打开设置.订阅(() => 打开设置());
        界面导航.当请求打开页面.订阅(打开页面);
    }

    /// <summary>
    /// 打开设置页（导航栏底部入口）
    /// </summary>
    [RelayCommand]
    private void 打开设置()
    {
        当前页条目 = null;
        若在设置页 = true;

        var 设置页 = (设置视图模型)_设置条目.获取视图模型();
        设置页.刷新();                       // 回读当前值（关闭询问层等外部入口可能改过设置）
        当前页面视图模型 = 设置页;
    }

    /// <summary>
    /// 收纳状态变化时写入本地设置（导航栏上的收纳按钮切换后即时落盘）
    /// <para>写盘失败由《本地设置管理器》记报错，不打断界面交互</para>
    /// </summary>
    partial void On若导航收纳Changed(bool value)
    {
        本地设置 设置 = 本地设置管理器.当前本地设置;
        if (设置.导航收纳 == value)
            return;

        设置.导航收纳 = value;
        _ = 保存收纳状态_异步();
    }

    /// <summary>
    /// 串行落盘：连续切换时两次保存不重叠
    /// <para>写盘是「写临时文件 + 原子替换」，两次保存交错会让先发起的那次把旧值盖回去</para>
    /// </summary>
    private static async Task 保存收纳状态_异步()
    {
        await 保存闸门.WaitAsync();
        try
        {
            await 本地设置管理器.保存设置_异步();
        }
        finally
        {
            保存闸门.Release();
        }
    }

    /// <summary>本地设置写盘闸门（同一时刻只允许一次保存）</summary>
    private static readonly SemaphoreSlim 保存闸门 = new(1, 1);

    /// <summary>
    /// 打开指定页面（主页的页入口卡片用）：按导航词条键匹配；设置页不在页条目集里，走底部入口那条路
    /// </summary>
    private void 打开页面(string 页面词条键)
    {
        if (页面词条键 == 本地化键_工具箱.导航_设置)
        {
            打开设置();
            return;
        }

        foreach (页条目 条目 in 页条目集)
        {
            if (条目.词条键 == 页面词条键)
            {
                当前页条目 = 条目;
                return;
            }
        }
    }

    /// <summary>
    /// 从主题资源获取 Semi 图标几何；获取不到时返回空
    /// </summary>
    private static Geometry? 获取图标(string 资源键)
    {
        return Application.Current?.TryFindResource(资源键, out var 资源) == true && 资源 is Geometry 几何
            ? 几何
            : null;
    }

    /// <summary>
    /// 当前页条目变化时，把对应页面视图模型接到内容区
    /// </summary>
    partial void On当前页条目Changed(页条目? value)
    {
        if (value == null)
            return;                     // 置空只用于清掉导航高亮（设置页不在导航列表里），内容区保持不动

        若在设置页 = false;
        当前页面视图模型 = value.获取视图模型();
    }
}