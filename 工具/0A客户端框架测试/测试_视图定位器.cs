using Avalonia.Headless.XUnit;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱演示;

namespace _壁纸引擎工具箱测试;

/// <summary>《视图定位器》：自动扫描注册后，模型能解析出对应视图</summary>
public class 测试_视图定位器
{
    [AvaloniaFact]
    public void 自动扫描注册_应能解析演示根视图()
    {
        视图定位器.自动扫描注册();

        var 定位器 = new 视图定位器();
        var 模型 = new 演示根视图模型();

        Assert.True(定位器.Match(模型));

        var 视图 = 定位器.Build(模型);

        Assert.IsType<演示根视图>(视图);
    }
}
