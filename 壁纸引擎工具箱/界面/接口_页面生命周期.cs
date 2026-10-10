namespace _壁纸引擎工具箱.界面;

/// <summary>
/// 页面生命周期：外壳把页面视图缓存在内容区里（切页只切可见性、不销毁视图），用这两个方法代替 Loaded / Unloaded
/// <para>外壳切换时会在页面视图的视觉树里找实现了本接口的组件（如《壁纸墙》）逐个通知；
/// 首次挂进内容区也会通知一次"显示"，所以组件不需要再依赖 Loaded</para>
/// </summary>
public interface 接口_页面生命周期
{
    /// <summary>页面被显示（每次进入都调用）</summary>
    System.Threading.Tasks.Task 当页面显示_异步();

    /// <summary>页面被隐藏（每次离开都调用）</summary>
    void 当页面隐藏();
}
