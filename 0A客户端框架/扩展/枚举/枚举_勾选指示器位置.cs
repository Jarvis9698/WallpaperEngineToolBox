namespace _壁纸引擎工具箱.扩展;

/// <summary>
/// 勾选指示器位置（图文按钮）
/// <para>四角为「图片内」，浮在图片上；「图片外*」贴文本一侧、参与布局占位（横向行里即行最左 / 最右）</para>
/// </summary>
public enum 枚举_勾选指示器位置
{
    /// <summary>图片右下（默认，旧行为）</summary>
    右下,

    /// <summary>图片右上</summary>
    右上,

    /// <summary>图片左上</summary>
    左上,

    /// <summary>图片左下</summary>
    左下,

    /// <summary>图片外左侧（文本一侧的外缘）</summary>
    图片外左,

    /// <summary>图片外右侧（文本一侧的外缘）</summary>
    图片外右,
}
