using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.输入系统;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 输入动作的一个绑定槽行：槽位索引、绑定本体、可观察的绑定文本与「是否可移除」
/// <para>《绑定》与《快捷键编辑框.绑定》双向对接：改绑成功后编辑框回写，绑定文本随之刷新</para>
/// <para>只剩一条绑定时《若可移除》为假（核心不允许移除动作的最后一个绑定）</para>
/// </summary>
public sealed partial class 输入绑定槽行 : ObservableObject
{
    [ObservableProperty]
    private 输入绑定? _绑定;

    [ObservableProperty]
    private string _绑定文本 = string.Empty;

    [ObservableProperty]
    private bool _若可移除;

    /// <summary>
    /// 构造绑定槽行
    /// </summary>
    /// <param name="动作标识">所属动作标识</param>
    /// <param name="槽位索引">槽位下标（从 0 起）</param>
    /// <param name="绑定">当前绑定</param>
    /// <param name="若可移除">是否允许移除本槽位</param>
    /// <param name="列表视图模型">所属动作列表视图模型（移除命令的落点）</param>
    public 输入绑定槽行(string 动作标识, int 槽位索引, 输入绑定 绑定, bool 若可移除,
        输入动作列表视图模型 列表视图模型)
    {
        ArgumentNullException.ThrowIfNull(列表视图模型);

        this.动作标识 = 动作标识;
        this.槽位索引 = 槽位索引;
        this.绑定 = 绑定;
        this.若可移除 = 若可移除;
        绑定文本 = 绑定.转文本();

        移除槽位命令 = new RelayCommand(() => 列表视图模型.移除槽位命令.Execute(this));
    }

    /// <summary>所属动作标识</summary>
    public string 动作标识 { get; }

    /// <summary>槽位下标（从 0 起，按《输入管理器.取绑定》的顺序）</summary>
    public int 槽位索引 { get; }

    /// <summary>移除本槽位的命令（只剩一条绑定时可执行但仍会被核心拒绝）</summary>
    public IRelayCommand 移除槽位命令 { get; }

    /// <summary>
    /// 绑定变化后同步绑定文本
    /// </summary>
    /// <param name="value">新的绑定</param>
    partial void On绑定Changed(输入绑定? value)
    {
        绑定文本 = value?.转文本() ?? string.Empty;
    }
}

/// <summary>
/// 输入动作行：动作标识、可观察显示名、绑定槽集合、冲突提示与刷新
/// <para>显示名来自《输入动作.显示名词条键》的可观察文本，随语言切换自动刷新；绑定槽集由《刷新》按当前生效绑定重建</para>
/// </summary>
public sealed partial class 输入动作行 : ObservableObject
{
    private readonly 输入动作列表视图模型 _列表视图模型;

    [ObservableProperty]
    private string _冲突提示 = string.Empty;

    /// <summary>
    /// 构造动作行
    /// </summary>
    /// <param name="动作">动作定义（标识、显示名词条键与默认绑定都取自此处）</param>
    /// <param name="列表视图模型">所属动作列表视图模型（命令的落点）</param>
    public 输入动作行(输入动作 动作, 输入动作列表视图模型 列表视图模型)
    {
        ArgumentNullException.ThrowIfNull(动作);
        ArgumentNullException.ThrowIfNull(列表视图模型);

        this.动作 = 动作;
        _列表视图模型 = 列表视图模型;
        显示名 = 本地化管理器.可观察文本(动作.显示名词条键);
        追加绑定命令 = new RelayCommand(() => 列表视图模型.追加绑定命令.Execute(动作.标识));
        恢复默认命令 = new RelayCommand(() => 列表视图模型.恢复默认命令.Execute(动作.标识));

        刷新();
    }

    /// <summary>动作定义</summary>
    public 输入动作 动作 { get; }

    /// <summary>动作标识</summary>
    public string 动作标识 => 动作.标识;

    /// <summary>动作显示名（随语言自动刷新）</summary>
    public IObservable<string?> 显示名 { get; }

    /// <summary>绑定槽集合（顺序即槽位顺序）</summary>
    public ObservableCollection<输入绑定槽行> 绑定槽集 { get; } = new();

    /// <summary>追加绑定命令：进入捕获态，捕获到绑定后追加到本动作</summary>
    public IRelayCommand 追加绑定命令 { get; }

    /// <summary>恢复默认命令：把本动作恢复为默认绑定</summary>
    public IRelayCommand 恢复默认命令 { get; }

    /// <summary>
    /// 刷新：按《输入管理器.取绑定》重建绑定槽集合，并重算每个槽位是否可移除
    /// </summary>
    public void 刷新()
    {
        IReadOnlyList<输入绑定> 绑定集 = 输入管理器.取绑定(动作.标识);
        bool 若可移除 = 绑定集.Count > 1;

        绑定槽集.Clear();
        for (int 槽位索引 = 0; 槽位索引 < 绑定集.Count; 槽位索引++)
            绑定槽集.Add(new 输入绑定槽行(动作.标识, 槽位索引, 绑定集[槽位索引], 若可移除, _列表视图模型));
    }
}
