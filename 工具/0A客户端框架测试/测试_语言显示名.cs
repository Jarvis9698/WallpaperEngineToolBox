using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱测试;

/// <summary>《语言显示名》：一律显示自名，短名与全名各自成表</summary>
public class 测试_语言显示名
{
    [Theory]
    [InlineData(枚举_语言.中文, "中", "中文")]
    [InlineData(枚举_语言.英文, "EN", "English")]
    [InlineData(枚举_语言.日文, "日", "日本語")]
    public void 短名与全名_应为自名(枚举_语言 语言, string 期望短名, string 期望全名)
    {
        Assert.Equal(期望短名, 语言显示名.获取短名(语言));
        Assert.Equal(期望全名, 语言显示名.获取(语言));
    }
}
