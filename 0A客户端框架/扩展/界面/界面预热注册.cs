using System.Runtime.CompilerServices;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱.扩展.界面;

/// <summary>
/// 界面预热注册：把扩展里的浮层视图报给《界面预热》（核心不反向引用扩展，故由扩展在模块初始化时自报）
/// <para>视图不带 DataContext：带了就会触发《视图定位器》去找「目标视图模型」的视图，预热用的临时模型没有视图，会白记一条错误日志；
/// 预热只关心视图自身的 XAML / 模板 / JIT，数据绑定的首次开销由真实使用路径承担。</para>
/// <para>删除本目录不影响框架：预热少做两项，功能照旧，只是首次弹出多花一次性开销。</para>
/// </summary>
internal static class 界面预热注册
{
    [ModuleInitializer]
    internal static void 注册浮层视图()
    {
        界面预热.登记附加视图(() => new 通用对话框());
        界面预热.登记附加视图(() => new 进度条对话框());
    }
}
