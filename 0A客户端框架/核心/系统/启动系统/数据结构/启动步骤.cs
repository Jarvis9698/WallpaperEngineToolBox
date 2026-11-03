using System;
using System.Threading.Tasks;

namespace _壁纸引擎工具箱.核心.启动;

/// <summary>
/// 一条启动步骤
/// <para>由各管理器在自己的文件里登记（见《启动系统》）；登记时校验名称唯一与层级非负，冲突即拒绝</para>
/// </summary>
public sealed class 启动步骤
{
    private 启动步骤(string 名称, int 层级, Func<Task> 动作, bool 若关键)
    {
        this.名称 = 名称;
        this.层级 = 层级;
        this.动作 = 动作;
        this.若关键 = 若关键;
    }

    /// <summary>唯一名称：重名登记会被拒绝，不会静默覆盖</summary>
    public string 名称 { get; }

    /// <summary>启动层级：越小越先；同一层视为无依赖，并行执行</summary>
    public int 层级 { get; }

    /// <summary>步骤动作（同步与异步统一为 Task）</summary>
    public Func<Task> 动作 { get; }

    /// <summary>是否关键步骤：关键步骤失败会中止后续层级</summary>
    public bool 若关键 { get; }

    /// <summary>
    /// 创建一个同步步骤
    /// </summary>
    /// <param name="名称">唯一名称</param>
    /// <param name="层级">启动层级</param>
    /// <param name="动作">同步动作</param>
    /// <param name="若关键">是否关键步骤</param>
    /// <returns>启动步骤</returns>
    public static 启动步骤 同步(string 名称, int 层级, Action 动作, bool 若关键 = true)
    {
        return new 启动步骤(名称, 层级, () =>
        {
            动作();
            return Task.CompletedTask;
        }, 若关键);
    }

    /// <summary>
    /// 创建一个异步步骤
    /// </summary>
    /// <param name="名称">唯一名称</param>
    /// <param name="层级">启动层级</param>
    /// <param name="动作">异步动作</param>
    /// <param name="若关键">是否关键步骤</param>
    /// <returns>启动步骤</returns>
    public static 启动步骤 异步(string 名称, int 层级, Func<Task> 动作, bool 若关键 = true)
    {
        return new 启动步骤(名称, 层级, 动作, 若关键);
    }
}
