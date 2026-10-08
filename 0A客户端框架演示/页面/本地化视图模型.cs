using System;
using CommunityToolkit.Mvvm.Input;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱演示.页面;

/// <summary>
/// 本地化视图模型：语言切换与实时刷新示例
/// <para>说明与示例文本由《本地化》标记扩展自动刷新；当前语言文本按新语言动态取值，故本类不订阅《当语言更新后事件》</para>
/// </summary>
[视图定位器注册视图(typeof(本地化视图))]
internal sealed class 本地化视图模型
{
    /// <summary>
    /// 当前语言（插值参数在每次语言变更后重新求值）
    /// </summary>
    public IObservable<string?> 当前语言 => 本地化管理器.可观察文本(
        () => 本地化管理器.获取本地化文本(本地化键_演示.本地化_当前语言, 语言显示名.获取(本地化管理器.当前语言)));

    public IRelayCommand 切换中文命令 { get; }
    public IRelayCommand 切换英文命令 { get; }
    public IRelayCommand 切换日文命令 { get; }

    public 本地化视图模型()
    {
        切换中文命令 = new RelayCommand(切换到中文);
        切换英文命令 = new RelayCommand(切换到英文);
        切换日文命令 = new RelayCommand(切换到日文);
    }

    private void 切换到中文()
    {
        本地化管理器.切换语言(枚举_语言.中文);
    }

    private void 切换到英文()
    {
        本地化管理器.切换语言(枚举_语言.英文);
    }

    private void 切换到日文()
    {
        本地化管理器.切换语言(枚举_语言.日文);
    }
}
