using System.IO;
using System.Text.Json;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.本地设置系统;

namespace _壁纸引擎工具箱测试;

/// <summary>
/// 《本地设置》序列化约定（枚举按名称、版本按字符串）与《工具》JSON 读写（原子写入、坏文件不抛）
/// </summary>
public class 测试_本地设置存储
{
    private static readonly JsonSerializerOptions _选项 = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    [Fact]
    public void 本地设置序列化_枚举按名称且字段齐全()
    {
        var 设置 = new 本地设置
        {
            客户端版本 = new Version(0, 1, 0, 2),
            语言 = 枚举_语言.日文,
            浅色主题 = false,
            关窗行为 = 枚举_关窗行为.隐藏到托盘,
        };

        string json = JsonSerializer.Serialize(设置, _选项);

        Assert.Contains("\"客户端版本\":\"0.1.0.2\"", json);
        Assert.Contains("\"语言\":\"日文\"", json);
        Assert.Contains("\"浅色主题\":false", json);
        Assert.Contains("\"关窗行为\":\"隐藏到托盘\"", json);
    }

    [Fact]
    public async Task 旧版本设置_缺字段应回落默认值()
    {
        var (若成功, 读取值, 报错) = await 工具.反序列化Json<本地设置>(
            "{\"客户端版本\":\"0.0.0.0\",\"语言\":\"乱写\"}", TestContext.Current.CancellationToken);

        Assert.True(若成功, 报错);
        Assert.Equal(new Version(0, 0, 0, 0), 读取值.客户端版本);
        Assert.Equal(枚举_语言.中文, 读取值.语言);
        Assert.Equal(枚举_关窗行为.每次询问, 读取值.关窗行为);
        Assert.Null(读取值.浅色主题);
    }

    [Fact]
    public async Task JSON写入与读取_往返一致()
    {
        string 目录 = Path.Combine(Path.GetTempPath(), "0A客户端框架测试_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(目录);

        try
        {
            string 路径 = Path.Combine(目录, "客户端设置.json");
            var 原设置 = new 本地设置
            {
                客户端版本 = new Version(0, 1, 0, 2),
                语言 = 枚举_语言.英文,
                关窗行为 = 枚举_关窗行为.直接关闭,
            };

            var (写成功, 写报错) = await 工具.写入Json文件_异步(路径, 原设置, TestContext.Current.CancellationToken);
            Assert.True(写成功, 写报错);
            Assert.True(File.Exists(路径));

            var (读成功, 读回值, 读报错) = await 工具.读取Json文件并反序列化_异步<本地设置>(路径, TestContext.Current.CancellationToken);
            Assert.True(读成功, 读报错);
            Assert.Equal(枚举_语言.英文, 读回值.语言);
            Assert.Equal(枚举_关窗行为.直接关闭, 读回值.关窗行为);
            Assert.Equal(new Version(0, 1, 0, 2), 读回值.客户端版本);
        }
        finally
        {
            Directory.Delete(目录, true);
        }
    }

    [Fact]
    public async Task 读取损坏JSON_应返回失败而非抛出()
    {
        string 目录 = Path.Combine(Path.GetTempPath(), "0A客户端框架测试_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(目录);

        try
        {
            string 路径 = Path.Combine(目录, "坏文件.json");
            await File.WriteAllTextAsync(路径, "{ 这不是合法 JSON ", TestContext.Current.CancellationToken);

            var (若成功, _, 报错) = await 工具.读取Json文件并反序列化_异步<本地设置>(路径, TestContext.Current.CancellationToken);

            Assert.False(若成功);
            Assert.False(string.IsNullOrWhiteSpace(报错));
        }
        finally
        {
            Directory.Delete(目录, true);
        }
    }
}
