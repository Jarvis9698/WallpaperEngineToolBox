using System;
using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 主页视图模型：项目简介与使用说明
/// <para>文本一律由《本地化》标记扩展与可观察文本流绑定自动刷新，本类不订阅《当语言更新后事件》</para>
/// </summary>
[视图定位器注册视图(typeof(主页视图))]
internal sealed class 主页视图模型
{
    /// <summary>
    /// 版本（带插值参数：随语言自动刷新）
    /// </summary>
    public IObservable<string?> 版本 => 本地化管理器.可观察文本(本地化键_工具箱.主页_版本, 全局变量.当前版本);
}
