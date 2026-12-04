namespace _壁纸引擎工具箱.扩展;

/// <summary>
/// 勾选触发（图文按钮里哪个键翻转勾选）
/// <para>合一模式下翻转的是「选中 / 勾选」合并状态；分离模式下只翻转《是否勾选》，不碰《是否选中》</para>
/// <para>《启用选择》为假时装控件不自动翻转任何状态</para>
/// </summary>
public enum 枚举_勾选触发
{
    /// <summary>左键点击翻转（默认，旧行为）</summary>
    左键,

    /// <summary>右键点击翻转（左键仍照常抛 Click，可用于「查看」）</summary>
    右键,

    /// <summary>不自动翻转：两个状态都由使用方设置</summary>
    无,
}
