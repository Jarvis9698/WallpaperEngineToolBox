using System;
using System.Runtime.InteropServices;

namespace _壁纸引擎工具箱.核心;

/// <summary>
/// 回收站用的 Shell COM 互操作（IFileOperation / IShellItem）
/// <para>为什么不用 SHFileOperation：那是老 API，拿不到逐项结果、长路径与 Shell 集成也差（见《开发文档/后端设计》§3.4 决策 1）</para>
/// <para>铁律：IFileOperation 必须在 **STA 线程**上创建与执行（见《文件工具》里的 STA 工作线程）</para>
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "CA1416:验证平台兼容性",
    Justification = "COM 组件的创建集中在 新建操作()，且唯一调用方《文件工具.删除到回收站_异步》已用 OperatingSystem.IsWindows() 判断；其余平台走「回收站只有 Windows 支持」的失败分支，不会调到这里")]
internal static class 回收站互操作
{
    /// <summary>CLSID_FileOperation</summary>
    internal static readonly Guid FileOperation类标识 = new("3ad05575-8857-4850-9277-11b85bdb8e09");

    /// <summary>IID_IShellItem</summary>
    internal static readonly Guid ShellItem接口标识 = new("43826d1e-e718-42ee-bc55-a1e261c37bfe");

    /// <summary>FOF_ALLOWUNDO：允许撤销 —— 删除时即「进回收站」而不是永久删除</summary>
    internal const uint 允许撤销 = 0x0040;

    /// <summary>FOF_NOCONFIRMATION：不问系统再弹一次确认（我们自己会先跟用户确认）</summary>
    internal const uint 不弹确认 = 0x0010;

    /// <summary>FOF_SILENT：不显示进度对话框</summary>
    internal const uint 静默 = 0x0004;

    /// <summary>FOF_NOERRORUI：出错也不弹系统 UI（失败详情由我们逐项返回）</summary>
    internal const uint 不弹错误界面 = 0x0400;

    /// <summary>FOFX_EARLYFAILURE：遇到第一个错误立即失败（拿得到明确原因，而不是默默跳过）</summary>
    internal const uint 提前失败 = 0x00100000;

    /// <summary>默认操作标志：进回收站 + 不弹任何系统 UI + 错误提前失败</summary>
    internal const uint 默认标志 = 允许撤销 | 不弹确认 | 静默 | 不弹错误界面 | 提前失败;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void SHCreateItemFromParsingName(
        [MarshalAs(UnmanagedType.LPWStr)] string 路径,
        nint 绑定上下文,
        ref Guid 接口标识,
        [MarshalAs(UnmanagedType.Interface)] out IShellItem 项);

    /// <summary>按路径取 Shell 项（找不到 / 不合法时抛 <see cref="COMException"/>）</summary>
    internal static IShellItem 取项(string 路径)
    {
        Guid 接口 = ShellItem接口标识;
        SHCreateItemFromParsingName(路径, 0, ref 接口, out IShellItem 项);
        return 项;
    }

    /// <summary>新建一个 IFileOperation 实例（**必须在 STA 线程上调用**）</summary>
    internal static IFileOperation 新建操作()
    {
        Type 类型 = Type.GetTypeFromCLSID(FileOperation类标识)
            ?? throw new InvalidOperationException("系统没有提供 IFileOperation 的 COM 组件。");
        object 实例 = Activator.CreateInstance(类型)
            ?? throw new InvalidOperationException("创建 IFileOperation 失败。");
        return (IFileOperation)实例;
    }
}

/// <summary>Shell 项（顺序即 vtable 顺序，不能改）</summary>
[ComImport]
[Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellItem
{
    void BindToHandler(nint 绑定上下文, ref Guid 处理程序标识, ref Guid 接口标识, out nint 结果);
    void GetParent([MarshalAs(UnmanagedType.Interface)] out IShellItem 父项);
    void GetDisplayName(uint 名称类型, [MarshalAs(UnmanagedType.LPWStr)] out string 名称);
    void GetAttributes(uint 掩码, out uint 属性);
    void Compare([MarshalAs(UnmanagedType.Interface)] IShellItem 项, uint 提示, out int 顺序);
}

/// <summary>IFileOperation（顺序即 vtable 顺序，不能改；本项目只用 SetOperationFlags / DeleteItem / PerformOperations）</summary>
[ComImport]
[Guid("947aab5f-0a5c-4c13-b4d6-4bf7836fc9f8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IFileOperation
{
    void Advise([MarshalAs(UnmanagedType.Interface)] object? 进度接收器, out uint 凭据);
    void Unadvise(uint 凭据);
    void SetOperationFlags(uint 标志);
    void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string? 消息);
    void SetProgressDialog([MarshalAs(UnmanagedType.Interface)] object? 进度对话框);
    void SetProperties([MarshalAs(UnmanagedType.Interface)] object? 属性数组);
    void SetOwnerWindow(nint 窗口句柄);
    void ApplyPropertiesToItem([MarshalAs(UnmanagedType.Interface)] IShellItem 项);
    void ApplyPropertiesToItems([MarshalAs(UnmanagedType.Interface)] object? 项集合);
    void RenameItem([MarshalAs(UnmanagedType.Interface)] IShellItem 项, [MarshalAs(UnmanagedType.LPWStr)] string? 新名称, [MarshalAs(UnmanagedType.Interface)] object? 进度接收器);
    void RenameItems([MarshalAs(UnmanagedType.Interface)] object? 项集合, [MarshalAs(UnmanagedType.LPWStr)] string? 新名称);
    void MoveItem([MarshalAs(UnmanagedType.Interface)] IShellItem 项, [MarshalAs(UnmanagedType.Interface)] IShellItem 目标目录, [MarshalAs(UnmanagedType.LPWStr)] string? 新名称, [MarshalAs(UnmanagedType.Interface)] object? 进度接收器);
    void MoveItems([MarshalAs(UnmanagedType.Interface)] object? 项集合, [MarshalAs(UnmanagedType.Interface)] IShellItem 目标目录);
    void CopyItem([MarshalAs(UnmanagedType.Interface)] IShellItem 项, [MarshalAs(UnmanagedType.Interface)] IShellItem 目标目录, [MarshalAs(UnmanagedType.LPWStr)] string? 新名称, [MarshalAs(UnmanagedType.Interface)] object? 进度接收器);
    void CopyItems([MarshalAs(UnmanagedType.Interface)] object? 项集合, [MarshalAs(UnmanagedType.Interface)] IShellItem 目标目录);
    void DeleteItem([MarshalAs(UnmanagedType.Interface)] IShellItem 项, [MarshalAs(UnmanagedType.Interface)] object? 进度接收器);
    void DeleteItems([MarshalAs(UnmanagedType.Interface)] object? 项集合);
    void NewItem([MarshalAs(UnmanagedType.Interface)] IShellItem 目标目录, uint 文件属性, [MarshalAs(UnmanagedType.LPWStr)] string? 名称, [MarshalAs(UnmanagedType.LPWStr)] string? 模板名, [MarshalAs(UnmanagedType.Interface)] object? 进度接收器);
    [PreserveSig] int PerformOperations();
    [PreserveSig] int GetAnyOperationsAborted(out bool 是否被中止);
}