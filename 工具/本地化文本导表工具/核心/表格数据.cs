using System.Collections.Generic;

namespace 本地化文本导表工具.核心
{
    /// <summary>
    /// 表格数据
    /// </summary>
    internal sealed class 表格数据
    {
        /// <summary>
        /// 文件路径
        /// </summary>
        public string 文件路径 { get; init; } = "";

        /// <summary>
        /// 表格名（文件名去扩展名），同时是字典名
        /// </summary>
        public string 表格名 { get; init; } = "";

        /// <summary>
        /// 表头声明的语言列（按出现顺序；不含备注列）
        /// </summary>
        public List<string> 语言列 { get; init; } = new();

        /// <summary>
        /// 完整表头列（按出现顺序，含首列与备注列；供表头校验使用）
        /// </summary>
        public List<string> 表头列 { get; init; } = new();

        /// <summary>
        /// 文本条目
        /// </summary>
        public List<文本条目> 条目列表 { get; init; } = new();
    }

    /// <summary>
    /// 文本条目
    /// </summary>
    internal sealed class 文本条目
    {
        /// <summary>
        /// 源文件行号（1 起，便于定位）
        /// </summary>
        public int 行号 { get; init; }

        /// <summary>
        /// 完整文本标识（字典名:文本标识）
        /// </summary>
        public string 文本标识 { get; init; } = "";

        /// <summary>
        /// 各语言文本；空字符串表示未翻译
        /// </summary>
        public Dictionary<string, string> 各语言文本 { get; init; } = new();

        /// <summary>
        /// 未翻译的语言清单
        /// </summary>
        public List<string> 未翻译语言 { get; init; } = new();
    }
}
