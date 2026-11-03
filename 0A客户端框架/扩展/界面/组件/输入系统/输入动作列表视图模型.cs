using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.核心.输入系统;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 输入动作列表视图模型：把一个输入上下文的动作集变成「动作行 + 绑定槽」列表，并提供槽位级改绑
/// <para>命令：追加绑定（先进入捕获，捕获到绑定后再追加）、移除槽位、恢复默认、刷新</para>
/// <para>《应用捕获结果》是槽位改绑与追加的统一入口（槽位为 null 表示追加），《应用改绑结果》只落冲突提示</para>
/// <para>本类不订阅《输入管理器》的静态事件：捕获完成后由调用方刷新，绑定变更后由视图订阅《当绑定更新后事件》转调《刷新》</para>
/// </summary>
public sealed class 输入动作列表视图模型 : ObservableObject
{
    private 输入阻断? _追加捕获令牌;

    /// <summary>
    /// 构造动作列表视图模型
    /// </summary>
    /// <param name="动作集">该上下文的动作集（须已用《输入管理器.注册上下文》登记）</param>
    /// <param name="上下文标识">动作集所属的输入上下文标识</param>
    public 输入动作列表视图模型(IReadOnlyList<输入动作> 动作集, string 上下文标识)
    {
        ArgumentNullException.ThrowIfNull(动作集);

        this.上下文标识 = 上下文标识 ?? string.Empty;

        追加绑定命令 = new RelayCommand<string>(执行追加绑定);
        移除槽位命令 = new RelayCommand<输入绑定槽行>(执行移除槽位);
        恢复默认命令 = new RelayCommand<string>(执行恢复默认);

        foreach (输入动作 动作 in 动作集)
            行集.Add(new 输入动作行(动作, this));
    }

    /// <summary>动作集所属的输入上下文标识</summary>
    public string 上下文标识 { get; }

    /// <summary>动作行集合（顺序即动作集顺序）</summary>
    public ObservableCollection<输入动作行> 行集 { get; } = new();

    /// <summary>追加绑定命令：参数为动作标识，先进入捕获态，捕获到绑定后追加</summary>
    public IRelayCommand<string> 追加绑定命令 { get; }

    /// <summary>移除槽位命令：参数为绑定槽行</summary>
    public IRelayCommand<输入绑定槽行> 移除槽位命令 { get; }

    /// <summary>恢复默认命令：参数为动作标识</summary>
    public IRelayCommand<string> 恢复默认命令 { get; }

    /// <summary>
    /// 按动作标识取动作行
    /// </summary>
    /// <param name="动作标识">动作唯一标识</param>
    /// <returns>对应的动作行，未找到时为 null</returns>
    public 输入动作行? 取行(string 动作标识)
    {
        return 行集.FirstOrDefault(行 => string.Equals(行.动作标识, 动作标识, StringComparison.Ordinal));
    }

    /// <summary>
    /// 统一处理一次捕获结果：槽位为 null 表示追加，绑定为 null 表示捕获被取消
    /// <para>槽位替换走《改绑槽位》；成功即刷新行集合，失败则把《输入改绑结果.说明》写入该行的冲突提示</para>
    /// </summary>
    /// <param name="动作标识">动作唯一标识</param>
    /// <param name="槽位索引">槽位下标；null 表示追加</param>
    /// <param name="绑定">捕获到的绑定；null 表示取消</param>
    /// <returns>改绑结果；动作标识为空或捕获被取消时为 null</returns>
    public 输入改绑结果? 应用捕获结果(string 动作标识, int? 槽位索引, 输入绑定? 绑定)
    {
        if (string.IsNullOrWhiteSpace(动作标识))
            return null;

        输入动作行? 行 = 取行(动作标识);

        if (!绑定.HasValue)
        {
            if (行 != null)
                行.冲突提示 = string.Empty;

            return null;
        }

        输入改绑结果 结果 = 槽位索引.HasValue
            ? 输入管理器.改绑槽位(动作标识, 槽位索引.Value, 绑定.Value)
            : 输入管理器.追加绑定(动作标识, 绑定.Value);

        if (结果.若成功)
        {
            刷新();
            return 结果;
        }

        if (行 != null)
            行.冲突提示 = 结果.说明;

        return 结果;
    }

    /// <summary>
    /// 落一次改绑结果的冲突提示（供《快捷键编辑框.当改绑结果》转达）：成功不提示，刷新交给绑定事件的订阅方
    /// </summary>
    /// <param name="动作标识">动作唯一标识</param>
    /// <param name="结果">改绑结果</param>
    public void 应用改绑结果(string 动作标识, 输入改绑结果 结果)
    {
        ArgumentNullException.ThrowIfNull(结果);

        if (结果.若成功 || string.IsNullOrWhiteSpace(动作标识))
            return;

        输入动作行? 行 = 取行(动作标识);
        if (行 != null)
            行.冲突提示 = 结果.说明;
    }

    /// <summary>
    /// 刷新全部动作行（重建绑定槽集合；由视图在《当绑定更新后事件》时转调）
    /// </summary>
    public void 刷新()
    {
        foreach (输入动作行 行 in 行集)
            行.刷新();
    }

    private void 执行追加绑定(string? 动作标识)
    {
        if (string.IsNullOrWhiteSpace(动作标识))
            return;

        if (_追加捕获令牌 != null)
        {
            _追加捕获令牌.Dispose();
            _追加捕获令牌 = null;
            return;
        }

        if (输入管理器.若捕获)
            return;

        _追加捕获令牌 = 输入管理器.推入捕获(绑定 => 追加捕获结束(动作标识, 绑定));
    }

    private void 追加捕获结束(string 动作标识, 输入绑定? 绑定)
    {
        _追加捕获令牌 = null;
        应用捕获结果(动作标识, null, 绑定);
    }

    private void 执行移除槽位(输入绑定槽行? 槽行)
    {
        if (槽行 == null)
            return;

        输入改绑结果 结果 = 输入管理器.移除绑定(槽行.动作标识, 槽行.槽位索引);
        if (结果.若成功)
        {
            刷新();
            return;
        }

        输入动作行? 行 = 取行(槽行.动作标识);
        if (行 != null)
            行.冲突提示 = 结果.说明;
    }

    private void 执行恢复默认(string? 动作标识)
    {
        if (string.IsNullOrWhiteSpace(动作标识))
            return;

        输入管理器.恢复默认(动作标识);
        刷新();
    }
}
