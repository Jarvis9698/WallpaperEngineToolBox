using Avalonia;
using Avalonia.Headless;
using _壁纸引擎工具箱测试;

[assembly: AvaloniaTestApplication(typeof(测试环境))]

namespace _壁纸引擎工具箱测试;

/// <summary>
/// Headless 测试宿主：只提供一个空应用，不建主窗口、不注册启动步骤
/// <para>因此测试不会读写用户的本地设置，也不会拉起任务栏图标</para>
/// </summary>
public static class 测试环境
{
    /// <summary>
    /// Headless 平台自带字体与文本排版桩，够用且不依赖图形栈
    /// <para>关掉 UseHeadlessDrawing 需要额外的字体实现（Skia 不含 IFontManagerImpl），故保持默认</para>
    /// </summary>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<测试应用>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

/// <summary>测试用最小应用：无主题、无资源、无窗口</summary>
public sealed class 测试应用 : Application
{
}
