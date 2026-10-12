namespace _壁纸引擎工具箱.扩展;

/// <summary>
/// 文本位置（图文按钮里图片与文本的相对位置）
/// <para>左 / 右 即横向行（图片在左、文本在右 / 文本在左、图片在右）</para>
/// </summary>
public enum 枚举_文本位置
{
    /// <summary>图片在上、文本在下（默认，旧行为）</summary>
    下,

    /// <summary>文本在上、图片在下</summary>
    上,

    /// <summary>图片在左、文本在右（横向行）</summary>
    左,

    /// <summary>文本在左、图片在右（横向行）</summary>
    右,
}
