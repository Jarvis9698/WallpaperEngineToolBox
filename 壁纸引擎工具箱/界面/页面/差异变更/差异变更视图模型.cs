using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 差异变更视图模型：占位页
/// <para>页面骨架（标题 + 说明 + 建设中提示 + 计划清单）已就位，功能按《开发计划》逐项接入；
/// 落地时把对应需求的数据、加载器与界面接进本类与视图即可</para>
/// </summary>
[视图定位器注册视图(typeof(差异变更视图))]
internal sealed class 差异变更视图模型 : ObservableObject
{
}
