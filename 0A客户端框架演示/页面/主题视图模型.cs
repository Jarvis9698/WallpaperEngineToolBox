using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.主题系统;

namespace _壁纸引擎工具箱演示.页面;

/// <summary>
/// 主题页视图模型：切换界面主题（跟随系统 / 浅色 / 深色）
/// <para>切换统一走《主题管理器》：多实例联动（标题栏与浮现条按钮同步）与本地设置持久化都由它负责，演示页只发指令</para>
/// </summary>
[视图定位器注册视图(typeof(主题视图))]
internal sealed class 主题视图模型
{
    public IRelayCommand 切浅色命令 { get; }
    public IRelayCommand 切深色命令 { get; }
    public IRelayCommand 跟随系统命令 { get; }

    public 主题视图模型()
    {
        切浅色命令 = new RelayCommand(() => 主题管理器.切换主题(true));
        切深色命令 = new RelayCommand(() => 主题管理器.切换主题(false));
        跟随系统命令 = new RelayCommand(() => 主题管理器.切换主题(null));
    }
}
