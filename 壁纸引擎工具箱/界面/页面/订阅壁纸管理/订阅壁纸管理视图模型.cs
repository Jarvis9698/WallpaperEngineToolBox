using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 订阅壁纸管理视图模型：占位页
/// <para>创意工坊订阅壁纸仓库（Wallpaper Engine 的 myprojects）：壁纸墙 + 详情面板 + 批量操作（解包 / 删除 / 添加到官方备份）</para>
/// <para>页面骨架（标题 + 说明 + 建设中提示 + 计划清单）已就位，功能按《开发计划》逐项接入</para>
/// </summary>
[视图定位器注册视图(typeof(订阅壁纸管理视图))]
internal sealed class 订阅壁纸管理视图模型 : ObservableObject
{
}
