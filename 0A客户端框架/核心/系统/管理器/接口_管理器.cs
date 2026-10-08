using System.Threading.Tasks;

namespace _壁纸引擎工具箱.核心.管理器
{
    /// <summary>
    /// 管理器统一契约（异构面）：启动系统与诊断等消费方按它统一处理管理器，不关心具体类型
    /// </summary>
    public interface 接口_管理器
    {
        /// <summary>管理器名称（启动清单与日志展示用；全框架唯一）</summary>
        string 名称 { get; }

        /// <summary>启动层级：越小越先（同层视为互不依赖）</summary>
        int 启动层级 { get; }

        /// <summary>是否已完成初始化</summary>
        bool 若初始化完成 { get; }

        /// <summary>初始化（统一为 Task 形态；纯同步的初始化返回已完成任务）</summary>
        Task 初始化_异步();
    }

    /// <summary>
    /// 管理器统一契约（泛型面）：把"必须有实例"落成编译期约束
    /// <para>用法：管理器声明为 接口_管理器&lt;自身类型&gt;，并以公开静态属性 实例 实现</para>
    /// </summary>
    public interface 接口_管理器<TSelf> : 接口_管理器
        where TSelf : 接口_管理器<TSelf>
    {
        /// <summary>管理器唯一实例（统一接口锚点与登记句柄）</summary>
        static abstract TSelf 实例 { get; }
    }
}
