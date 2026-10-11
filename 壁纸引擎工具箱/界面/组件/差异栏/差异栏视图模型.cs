using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 差异栏视图模型：差异页的一栏（新增 / 变更 / 已删除）
/// <para>勾选以**标识集合**为准（重建列表时能恢复选中），行上的复选框是唯一交互入口</para>
/// </summary>
internal sealed partial class 差异栏视图模型 : ObservableObject
{
    /// <param name="类型">本栏的差异类型</param>
    /// <param name="标题词条键">栏标题词条（随语言刷新）</param>
    public 差异栏视图模型(枚举_差异类型 类型, string 标题词条键)
    {
        this.类型 = 类型;

        标题 = 本地化管理器.可观察文本(标题词条键);
        合计文本 = new 可观察文本(() => 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_合计, 条目集.Count));
        已选文本 = new 可观察文本(() => 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_已选, 已选标识.Count));
    }

    /// <summary>本栏的差异类型</summary>
    public 枚举_差异类型 类型 { get; }

    /// <summary>栏标题（控件标题随语言刷新）</summary>
    public IObservable<string?> 标题 { get; }

    /// <summary>合计：N</summary>
    public 可观察文本 合计文本 { get; }

    /// <summary>已选 M 个</summary>
    public 可观察文本 已选文本 { get; }

    /// <summary>本栏的条目集（界面绑定它，集合变更驱动刷新）</summary>
    public ObservableCollection<差异栏条目> 条目集 { get; } = new();

    /// <summary>已勾选的壁纸标识（同步 / 回滚按它取目标）</summary>
    public HashSet<string> 已选标识 { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>当前选中行（详情面板显示它）</summary>
    [ObservableProperty]
    private 差异栏条目? _当前选中;

    /// <summary>勾选集合发生变化（页面据此刷新「同步 / 撤销」按钮的可用性）</summary>
    public 事件 勾选发生变化 { get; } = new();

    /// <summary>
    /// 重建本栏：按分级开关过滤差异项后重建行；已有的勾选按标识恢复（已消失的自动丢掉）
    /// </summary>
    /// <param name="全部">本栏的全量差异项（来自《壁纸变更管理器》）</param>
    /// <param name="含大众级">是否包含大众级</param>
    /// <param name="含限制级">是否包含 13+</param>
    /// <param name="含成人级">是否包含 18+</param>
    public void 重建(IReadOnlyList<壁纸差异项> 全部, bool 含大众级, bool 含限制级, bool 含成人级)
    {
        List<壁纸差异项> 保留 = 全部
            .Where(项 => 年龄分级常量.若命中(项.壁纸.年龄分级, 含大众级, 含限制级, 含成人级))
            .ToList();

        HashSet<string> 有效标识 = 保留.Select(项 => 项.壁纸.标识).ToHashSet(StringComparer.OrdinalIgnoreCase);
        已选标识.RemoveWhere(标识 => !有效标识.Contains(标识));

        string? 选中标识 = 当前选中?.标识;
        当前选中 = null;
        条目集.Clear();

        int 下标 = 0;
        foreach (壁纸差异项 项 in 保留)
        {
            差异栏条目 条目 = new(项, 下标++, 当勾选变化) { 是否勾选 = 已选标识.Contains(项.壁纸.标识) };
            条目集.Add(条目);

            if (选中标识 is not null && 条目.标识 == 选中标识)
                当前选中 = 条目;
        }

        刷新文本();
    }

    /// <summary>全选 / 取消全选：已选数 == 总数就全清，否则全选</summary>
    [RelayCommand]
    private void 全选()
    {
        bool 目标 = 已选标识.Count < 条目集.Count;

        foreach (差异栏条目 条目 in 条目集)
            条目.是否勾选 = 目标;

        当勾选变化();
    }

    /// <summary>取已勾选的差异项（交给《批量操作服务》用）</summary>
    public IReadOnlyList<壁纸差异项> 取已勾选()
    {
        return 条目集.Where(条目 => 条目.是否勾选).Select(条目 => 条目.差异).ToList();
    }

    /// <summary>勾选变化（行的回调）：把行状态回写进标识集合并刷新计数</summary>
    private void 当勾选变化()
    {
        已选标识.Clear();

        foreach (差异栏条目 条目 in 条目集)
        {
            if (条目.是否勾选)
                已选标识.Add(条目.标识);
        }

        刷新文本();
        勾选发生变化.触发();
    }

    private void 刷新文本()
    {
        合计文本.刷新();
        已选文本.刷新();
    }
}
