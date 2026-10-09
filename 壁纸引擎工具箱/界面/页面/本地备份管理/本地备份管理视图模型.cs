using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 本地备份管理视图模型：占位页
/// <para>自建备份仓库：壁纸墙 + 详情面板 + 批量操作（解包 / 删除 / 添加到官方备份）；差异变更已独立成页</para>
/// <para>页面骨架（标题 + 说明 + 建设中提示 + 计划清单）已就位，功能按《开发计划》逐项接入</para>
/// </summary>
[视图定位器注册视图(typeof(本地备份管理视图))]
internal sealed class 本地备份管理视图模型 : ObservableObject
{
}
