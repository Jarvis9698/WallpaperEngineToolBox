using System.Collections.Generic;
using _壁纸引擎工具箱.数据结构;

namespace _壁纸引擎工具箱.核心.本地设置系统;

/// <summary>
/// 壁纸引擎工具箱的设置字段（《本地设置》partial 扩展）
/// <para>属性名即存储键名（客户端设置.json 的 JSON 键）；新增字段无需迁移，旧文件读不到时保持默认值</para>
/// </summary>
public partial class 本地设置
{
    /// <summary>创意工坊订阅壁纸目录</summary>
    public string 订阅壁纸目录 { get; set; } = "";

    /// <summary>本地备份壁纸目录</summary>
    public string 本地备份目录 { get; set; } = "";

    /// <summary>官方备份壁纸目录（Wallpaper Engine 的 projects\backup）</summary>
    public string 官方备份目录 { get; set; } = "";

    /// <summary>壁纸解包导出目录</summary>
    public string 解包目录 { get; set; } = "";

    /// <summary>壁纸加载的并行线程数**上限**（0 = 自动，取 min(4, CPU 核数)；具体数字实际开 min(值, 核数)）</summary>
    public int 加载线程数 { get; set; }

    /// <summary>左侧导航是否收纳（true = 只显示图标；界面上的收纳按钮切换后即时落盘，重启保持上次状态）</summary>
    public bool 导航收纳 { get; set; }

    /// <summary>启动时自动检测更新（每次启动后台查一次仓库标签；只在发现新版本时提醒。默认开）</summary>
    public bool 自动检测更新 { get; set; } = true;

    /// <summary>
    /// 壁纸墙卡片是否播动图（默认**播**；关掉后卡片显示静态预览帧，用来省内存 / 省 CPU）
    /// <para>只影响卡片墙（滑动框里的《图文按钮》）；右侧壁纸信息里的动图照常播（就一张，占比不大）</para>
    /// </summary>
    public bool 壁纸墙播放动图 { get; set; } = true;

    /// <summary>
    /// 目录清理的白名单（用户点过「保留」的目录；键 = 仓库 + 目录名）
    /// <para>默认从候选列隐藏，页面上的「包含已保留项」筛选打开后照常显示、可勾选删除（不是免死金牌）</para>
    /// </summary>
    public List<清理白名单项> 清理白名单 { get; set; } = new();
}
