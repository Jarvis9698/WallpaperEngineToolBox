using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using NLog;

namespace _壁纸引擎工具箱.核心
{
    /// <summary>
    /// JSON 枚举字符串转换器：读写均以枚举名称进行；读取遇非法值（未知名称、数字、null、对象/数组等）时回落默认值（枚举零值）并记一条警告日志。
    /// 用法：[JsonConverter(typeof(转换器_枚举字符串<枚举_语言>))]；约定：使用该转换器的枚举，零值即兜底值。
    /// </summary>
    public class 转换器_枚举字符串<T枚举> : JsonConverter<T枚举>
        where T枚举 : struct, Enum
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        public override bool HandleNull => true;

        public override T枚举 Read(ref Utf8JsonReader 读取器, Type 类型, JsonSerializerOptions 选项)
        {
            string? 文本 = 读取器.TokenType == JsonTokenType.String ? 读取器.GetString() : null;
            if (!string.IsNullOrWhiteSpace(文本) && Enum.IsDefined(typeof(T枚举), 文本))
            {
                return Enum.Parse<T枚举>(文本);
            }

            JsonTokenType 令牌类型 = 读取器.TokenType;
            if (令牌类型 is JsonTokenType.StartObject or JsonTokenType.StartArray)
            {
                读取器.Skip();
            }

            日志.警告(文本 is null
                ? $"枚举值（JSON 类型 {令牌类型}）无法解析为 {typeof(T枚举).Name} 名称，已回落默认值<{default(T枚举)}>。"
                : $"枚举名称<{文本}>非法，已回落默认值<{default(T枚举)}>。");
            return default;
        }

        public override void Write(Utf8JsonWriter 写入器, T枚举 值, JsonSerializerOptions 选项)
        {
            写入器.WriteStringValue(值.ToString());
        }
    }
}
