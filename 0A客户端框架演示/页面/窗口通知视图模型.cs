using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.扩展.界面;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.本地化文本;

namespace _壁纸引擎工具箱演示.页面;

/// <summary>
/// 窗口通知视图模型：四类预设 + 连发多条 + 长文本（通知是右上角的瞬时卡片，非模态）
/// <para>说明与按钮文本由《本地化》标记扩展自动刷新；通知内容在发送时按当前语言取值，故本类不订阅《当语言更新后事件》</para>
/// </summary>
[视图定位器注册视图(typeof(窗口通知视图))]
internal sealed class 窗口通知视图模型
{
    public IRelayCommand 发送信息通知命令 { get; }
    public IRelayCommand 发送成功通知命令 { get; }
    public IRelayCommand 发送警告通知命令 { get; }
    public IRelayCommand 发送报错通知命令 { get; }
    public IRelayCommand 连发通知命令 { get; }
    public IRelayCommand 长文本通知命令 { get; }

    public 窗口通知视图模型()
    {
        发送信息通知命令 = new RelayCommand(发送信息通知);
        发送成功通知命令 = new RelayCommand(发送成功通知);
        发送警告通知命令 = new RelayCommand(发送警告通知);
        发送报错通知命令 = new RelayCommand(发送报错通知);
        连发通知命令 = new RelayCommand(连发通知);
        长文本通知命令 = new RelayCommand(长文本通知);
    }

    private static void 发送信息通知()
    {
        窗口通知.信息_高亮(
            本地化管理器.获取本地化文本(本地化键_演示.通知_示例标题),
            本地化管理器.获取本地化文本(本地化键_演示.通知_示例内容));
    }

    private static void 发送成功通知()
    {
        窗口通知.成功_高亮(
            本地化管理器.获取本地化文本(本地化键_演示.通知_示例标题),
            本地化管理器.获取本地化文本(本地化键_演示.通知_示例内容));
    }

    private static void 发送警告通知()
    {
        窗口通知.警告_高亮(
            本地化管理器.获取本地化文本(本地化键_演示.通知_示例标题),
            本地化管理器.获取本地化文本(本地化键_演示.通知_示例内容));
    }

    private static void 发送报错通知()
    {
        窗口通知.报错_高亮(
            本地化管理器.获取本地化文本(本地化键_演示.通知_示例标题),
            本地化管理器.获取本地化文本(本地化键_演示.通知_示例内容));
    }

    /// <summary>连发三条：观察右上角的堆叠与队列行为</summary>
    private static void 连发通知()
    {
        发送信息通知();
        发送成功通知();
        发送警告通知();
    }

    /// <summary>长文本：观察换行与最大宽度</summary>
    private static void 长文本通知()
    {
        窗口通知.报错_高亮(
            本地化管理器.获取本地化文本(本地化键_演示.通知_长文本标题),
            本地化管理器.获取本地化文本(本地化键_演示.通知_长文本内容));
    }
}
