using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 解包壁纸管理视图模型：占位页
/// <para>解包产物仓库：壁纸墙 + 详情面板 + 批量操作（删除；产物已解包，不提供「解包」按钮）</para>
/// <para>页面骨架（标题 + 说明 + 建设中提示 + 计划清单）已就位，功能按《开发计划》逐项接入</para>
/// </summary>
[视图定位器注册视图(typeof(解包壁纸管理视图))]
internal sealed class 解包壁纸管理视图模型 : ObservableObject
{
}
