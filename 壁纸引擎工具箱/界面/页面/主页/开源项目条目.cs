namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 主页「引用的开源项目」里的一行：名称 / 版本 / 许可
/// <para>项目名、版本号、许可证标识都是专有名词，不走本地化</para>
/// </summary>
/// <param name="名称">项目名（与 README 的表格一致）</param>
/// <param name="版本">本项目使用的版本</param>
/// <param name="许可">许可证标识（MIT / BSD-3-Clause / Apache-2.0）</param>
internal sealed record 开源项目条目(string 名称, string 版本, string 许可)
{
    /// <summary>展示文本：名称 版本 · 许可</summary>
    public string 展示文本 => 名称 + " " + 版本 + " · " + 许可;
}