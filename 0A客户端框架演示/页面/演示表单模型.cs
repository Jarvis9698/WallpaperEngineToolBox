using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱演示.页面;

/// <summary>
/// 演示表单模型：对话框正文里的一个小表单（供《对话框》页演示「表单对话框 + 校验」）
/// <para>对话框正文由视图定位器按模型类型找视图，因此本模型必须挂《视图定位器注册视图》</para>
/// </summary>
[视图定位器注册视图(typeof(演示表单视图))]
internal partial class 演示表单模型 : ObservableObject
{
    [ObservableProperty]
    private string _名称 = string.Empty;

    [ObservableProperty]
    private string _备注 = string.Empty;

    /// <summary>校验提示（为空则不显示）</summary>
    [ObservableProperty]
    private string _校验提示 = string.Empty;
}
