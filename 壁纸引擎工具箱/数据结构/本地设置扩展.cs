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

    /// <summary>上次运行时的电脑名称（跨环境重置用）</summary>
    public string 电脑名称 { get; set; } = "";
}
