using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 目录清理的一列（三档各一列）；列表与《差异栏》同构，但行是《清理行》
/// <para>勾选只记在行上，栏负责合计 / 已选与「全选」；「建议清理」列在重建时默认全选（白名单项除外）</para>
/// </summary>
internal sealed partial class 清理栏视图模型 : ObservableObject
{
    /// <param name="分档">本列对应的分档</param>
    /// <param name="标题词条键">列标题词条（随语言刷新）</param>
    public 清理栏视图模型(枚举_清理分档 分档, string 标题词条键)
    {
        this.分档 = 分档;
        标题 = 本地化管理器.可观察文本(标题词条键);
        合计文本 = new 可观察文本(() => 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_合计, 条目集.Count));
        已选文本 = new 可观察文本(() => 本地化管理器.获取本地化文本(本地化键_工具箱.壁纸墙_已选, 已选数));
    }

    /// <summary>本列对应的分档</summary>
    public 枚举_清理分档 分档 { get; }

    /// <summary>列标题</summary>
    public IObservable<string?> 标题 { get; }

    /// <summary>合计</summary>
    public 可观察文本 合计文本 { get; }

    /// <summary>已选</summary>
    public 可观察文本 已选文本 { get; }

    /// <summary>本列的条目集</summary>
    public ObservableCollection<清理行> 条目集 { get; } = new();

    /// <summary>当前选中行（详情面板显示它）</summary>
    [ObservableProperty]
    private 清理行? _当前选中;

    /// <summary>勾选发生变化（页面据此刷新按钮可用性）</summary>
    public 事件 勾选发生变化 { get; } = new();

    /// <summary>已勾选数</summary>
    public int 已选数 => 条目集.Count(行 => 行.是否勾选);

    /// <summary>重建本列（默认全选只对「建议清理」列，且跳过白名单项）</summary>
    public void 重建(IReadOnlyList<无用目录候选> 候选集)
    {
        string? 选中名 = 当前选中?.名称;
        当前选中 = null;
        条目集.Clear();

        foreach (无用目录候选 候选 in 候选集)
        {
            清理行 行 = new(候选, 当勾选变化) { 是否勾选 = 分档 == 枚举_清理分档.建议清理 && !候选.若在白名单 };
            条目集.Add(行);

            if (选中名 is not null && 行.名称 == 选中名)
                当前选中 = 行;
        }

        刷新文本();
    }

    /// <summary>全选 / 取消全选：没选满就全选，选满了就全清</summary>
    [RelayCommand]
    private void 全选()
    {
        bool 目标 = 已选数 < 条目集.Count;

        foreach (清理行 行 in 条目集)
            行.是否勾选 = 目标;

        当勾选变化();
    }

    /// <summary>取已勾选的候选（交给《清理操作》用）</summary>
    public IReadOnlyList<无用目录候选> 取已勾选()
        => 条目集.Where(行 => 行.是否勾选).Select(行 => 行.候选).ToList();

    /// <summary>语言变化后刷新行的徽标文本</summary>
    public void 刷新徽标()
    {
        foreach (清理行 行 in 条目集)
            行.刷新徽标();
    }

    private void 当勾选变化()
    {
        刷新文本();
        勾选发生变化.触发();
    }

    private void 刷新文本()
    {
        合计文本.刷新();
        已选文本.刷新();
        OnPropertyChanged(nameof(已选数));
    }
}