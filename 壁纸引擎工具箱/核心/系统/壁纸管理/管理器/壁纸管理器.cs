using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.核心.管理器;
using _壁纸引擎工具箱.核心.启动;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 壁纸管理器：四个仓库《壁纸加载器》的装配台与调度者（全进程唯一）
/// <para>职责：启动时按设置挂载四个仓库的目录；路径改动时取消旧任务并重挂、广播内容变化；
/// 向页面按仓库分发加载器（页面之间零耦合）</para>
/// <para>不做什么：不直接读写壁纸数据（都经加载器）、不做跨仓库比对（属《壁纸变更管理器》）</para>
/// <para>按仓库单例的理由与隔离机制见《开发文档/后端设计》§2.1 / §2.2</para>
/// </summary>
public sealed class 壁纸管理器 : 接口_管理器<壁纸管理器>
{
    private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

    /// <summary>四个仓库（固定顺序：订阅 / 本地备份 / 官方备份 / 解包）</summary>
    private static readonly 枚举_壁纸仓库[] 全部仓库 =
    [
        枚举_壁纸仓库.订阅,
        枚举_壁纸仓库.本地备份,
        枚举_壁纸仓库.官方备份,
        枚举_壁纸仓库.解包,
    ];

    private readonly Dictionary<枚举_壁纸仓库, 壁纸加载器> _加载器表 = new();
    private readonly 事件<枚举_壁纸仓库> _当仓库内容变化 = new();

    private static bool _若初始化完成;

    /// <summary>管理器唯一实例（统一接口锚点与登记句柄）</summary>
    public static 壁纸管理器 实例 { get; } = new();

    private 壁纸管理器()
    {
        // 四个加载器在构造时就建好（很便宜），数据仍是懒加载：页面进入才读
        foreach (枚举_壁纸仓库 仓库 in 全部仓库)
            _加载器表[仓库] = new 壁纸加载器(仓库);
    }

    /// <summary>登记启动步骤（模块初始化时执行；层级排在《本地设置》之后）</summary>
    [ModuleInitializer]
    internal static void 注册启动步骤()
    {
        启动系统.注册管理器<壁纸管理器>();
    }

    /// <summary>某个仓库的数据源或内容发生变化（路径改动、重新加载完成），页面据此刷新</summary>
    public 接口_只读事件<枚举_壁纸仓库> 当仓库内容变化 => _当仓库内容变化;

    /// <summary>
    /// 取某个仓库的加载器（页面按需取用；取不到抛 <see cref="KeyNotFoundException"/>）
    /// </summary>
    /// <param name="仓库">仓库类型</param>
    public 壁纸加载器 取加载器(枚举_壁纸仓库 仓库)
    {
        if (_加载器表.TryGetValue(仓库, out 壁纸加载器? 加载器))
            return 加载器;

        throw new KeyNotFoundException($"没有仓库<{仓库}>对应的加载器。");
    }

    /// <summary>
    /// 把设置里的四个目录同步到加载器：目录真的变了才取消旧任务、清空数据并重挂；
    /// 改动前已加载过的仓库立即重新加载（用户正在看的数据保持可用），未加载过的维持懒加载
    /// <para>由设置页在路径写入后调用（本地设置管理器没有"设置变化"事件，故走这一显式入口）</para>
    /// </summary>
    public void 同步路径()
    {
        foreach (枚举_壁纸仓库 仓库 in 全部仓库)
        {
            壁纸加载器 加载器 = _加载器表[仓库];
            string 新目录 = 取设置目录(仓库);

            if (加载器.目录 == 新目录)
                continue;

            bool 若此前已加载 = 加载器.状态 == 枚举_加载状态.已加载;

            加载器.设置目录(新目录);
            日志.记录($"仓库<{仓库}>的目录已变更为<{新目录}>，旧数据已卸载（此前已加载：{若此前已加载}）。");
            广播内容变化(仓库);

            if (若此前已加载)
                _ = 重新加载_异步(仓库);
        }
    }

    /// <summary>
    /// 重新加载某个仓库（给批量操作完成后的刷新用）并广播内容变化
    /// </summary>
    /// <param name="仓库">要重新加载的仓库</param>
    /// <param name="令牌">取消令牌</param>
    public async Task 重新加载_异步(枚举_壁纸仓库 仓库, CancellationToken 令牌 = default)
    {
        await 取加载器(仓库).重新加载_异步(令牌);
        广播内容变化(仓库);
    }

    /// <summary>取某个仓库当前应使用的目录（来自本地设置）</summary>
    private static string 取设置目录(枚举_壁纸仓库 仓库)
    {
        本地设置 设置 = 本地设置管理器.当前本地设置;

        return 仓库 switch
        {
            枚举_壁纸仓库.订阅 => 设置.订阅壁纸目录,
            枚举_壁纸仓库.本地备份 => 设置.本地备份目录,
            枚举_壁纸仓库.官方备份 => 设置.官方备份目录,
            枚举_壁纸仓库.解包 => 设置.解包目录,
            _ => "",
        };
    }

    private void 广播内容变化(枚举_壁纸仓库 仓库)
        => _当仓库内容变化.触发(仓库);

    #region 管理器统一接口

    /// <summary>管理器名称（启动清单与日志展示用）</summary>
    public string 名称 => "壁纸管理器";

    /// <summary>启动层级：越小越先（同层视为互不依赖）——排在《本地设置》(20) 与《视图定位器》(30) 之后</summary>
    public int 启动层级 => 40;

    /// <summary>是否已完成初始化</summary>
    public bool 若初始化完成 => _若初始化完成;

    /// <summary>
    /// 初始化：从本地设置读四个目录挂到加载器上（不预加载数据）
    /// </summary>
    public Task 初始化_异步()
    {
        日志.记录("壁纸管理器开始初始化：按设置挂载四个仓库的目录。");

        foreach (枚举_壁纸仓库 仓库 in 全部仓库)
        {
            string 目录 = 取设置目录(仓库);
            _加载器表[仓库].设置目录(目录);
            日志.记录($"仓库<{仓库}>挂载目录<{目录}>（空表示尚未配置）。");
        }

        _若初始化完成 = true;
        日志.记录("壁纸管理器初始化完成（四个仓库的加载器已就绪，数据仍按页面进入懒加载）。");

        return Task.CompletedTask;
    }

    #endregion 管理器统一接口
}
