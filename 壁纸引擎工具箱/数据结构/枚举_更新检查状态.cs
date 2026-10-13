namespace _壁纸引擎工具箱.数据结构;

/// <summary>更新检查的结果状态</summary>
public enum 枚举_更新检查状态
{
    /// <summary>发现比本机更新的版本</summary>
    发现新版本,

    /// <summary>已是最新</summary>
    已是最新,

    /// <summary>两个源都请求成功，但都没有可解析的版本标签（多半是还没发过版）</summary>
    未找到发布,

    /// <summary>两个源都请求失败（网络不可用等）</summary>
    失败,
}
