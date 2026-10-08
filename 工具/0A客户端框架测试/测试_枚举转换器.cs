using System.Text.Json;
using System.Text.Json.Serialization;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地设置系统;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 《转换器_枚举字符串》回归：写出枚举名称、读入非法值回落零值且不抛异常
/// </summary>
public class 测试_枚举转换器
{
    private sealed class 样例
    {
        [JsonConverter(typeof(转换器_枚举字符串<枚举_关窗行为>))]
        public 枚举_关窗行为 关窗行为 { get; set; }
    }

    [Fact]
    public async Task 枚举名往返_应保持原值()
    {
        var (写成功, 原文, 写报错) = await 工具.序列化Json(new 样例 { 关窗行为 = 枚举_关窗行为.隐藏到托盘 });
        Assert.True(写成功, 写报错);
        Assert.Contains("隐藏到托盘", 原文);

        var (读成功, 读回, 读报错) = await 工具.反序列化Json<样例>(原文, TestContext.Current.CancellationToken);
        Assert.True(读成功, 读报错);
        Assert.Equal(枚举_关窗行为.隐藏到托盘, 读回.关窗行为);
    }

    [Fact]
    public void 非法枚举名_应回落零值()
    {
        样例? 读回 = JsonSerializer.Deserialize<样例>("{\"关窗行为\":\"乱写的名字\"}");
        Assert.NotNull(读回);
        Assert.Equal(枚举_关窗行为.每次询问, 读回!.关窗行为);
    }

    [Fact]
    public void 数字与对象_应回落零值且不抛()
    {
        样例? 数字 = JsonSerializer.Deserialize<样例>("{\"关窗行为\":3}");
        样例? 对象 = JsonSerializer.Deserialize<样例>("{\"关窗行为\":{\"嵌套\":1}}");
        Assert.Equal(枚举_关窗行为.每次询问, 数字!.关窗行为);
        Assert.Equal(枚举_关窗行为.每次询问, 对象!.关窗行为);
    }
}
