using System.Threading.Tasks;
using Avalonia.Controls;

namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 差异变更视图（阶段四 4-2）：三栏（新增 / 变更 / 已删除）+ 详情 + 分级开关 + 重新读取
/// <para>进入 / 离开走《接口_页面生命周期》（外壳缓存页面视图，Loaded / Unloaded 只在第一次来）</para>
/// </summary>
public partial class 差异变更视图 : UserControl, 接口_页面生命周期
{
    /// <summary>构造：加载 XAML</summary>
    public 差异变更视图()
    {
        InitializeComponent();
    }

    private 差异变更视图模型? 模型 => DataContext as 差异变更视图模型;

    /// <inheritdoc />
    public Task 当页面显示_异步() => 模型 is { } 视图模型 ? 视图模型.进入页面_异步() : Task.CompletedTask;

    /// <inheritdoc />
    public void 当页面隐藏() => 模型?.离开页面();
}
