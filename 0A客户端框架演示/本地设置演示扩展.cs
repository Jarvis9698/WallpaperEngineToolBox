namespace _壁纸引擎工具箱.核心.本地设置系统
{
    /// <summary>
    /// 演示侧扩展：给两个设置容器各挂一个演示字段（partial 扩展示例）
    /// <para>随「0A客户端框架演示」目录整体删除而消失；设置文件 / 注册表中的残留键会被自动忽略</para>
    /// </summary>
    public partial class 本地设置
    {
        public string 演示文本 { get; set; } = "";
    }

    public partial class 本地设置_系统
    {
        public string 演示标记 { get; set; } = "";
    }
}
