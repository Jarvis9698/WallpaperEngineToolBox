namespace _壁纸引擎工具箱.扩展;

/// <summary>
/// 选中效果（图文按钮选择模式下的选中视觉）
/// </summary>
public enum 枚举_选中效果
{
    描边加背景,
    仅描边,
    仅背景,

    /// <summary>不画底也不描边（只显勾选指示器；旧写法是《选中颜色》传 null）</summary>
    无,
}
