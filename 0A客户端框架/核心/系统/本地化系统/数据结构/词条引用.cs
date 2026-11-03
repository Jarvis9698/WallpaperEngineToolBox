using System;

namespace _壁纸引擎工具箱.核心.本地化系统
{
    /// <summary>
    /// 词条引用：把一个「词条」当作参数传给《本地化管理器.获取本地化文本》
    /// <para>用于组合句——父词条的 {0} {1} 等占位符由其他词条填充；解析发生在每次取文本时，语言切换后整句（含子词条）按新语言一致更新</para>
    /// <para>子词条可再带自己的参数（普通值或《词条引用》），解析时递归展开；成环与过深由管理器兜底为错误占位</para>
    /// </summary>
    /// <example>
    /// <code>
    /// 本地化管理器.获取本地化文本(本地化键_演示.对话框_询问内容,
    ///     new 词条引用(本地化键_演示.对话框_删除对象));
    /// </code>
    /// </example>
    public readonly struct 词条引用
    {
        /// <summary>
        /// 完整文本标识，格式为「字典名:文本标识」（可直接用《本地化键》常量）
        /// </summary>
        public string 文本标识 { get; }

        /// <summary>
        /// 传给子词条的插值参数（可为空；元素可为普通值或《词条引用》）
        /// </summary>
        public object[]? 参数 { get; }

        /// <summary>
        /// 构造
        /// </summary>
        /// <param name="文本标识">完整文本标识，格式为「字典名:文本标识」</param>
        /// <param name="参数">传给子词条的插值参数（普通值或《词条引用》，可省略）</param>
        /// <exception cref="ArgumentException">文本标识为空</exception>
        public 词条引用(string 文本标识, params object[]? 参数)
        {
            if (string.IsNullOrWhiteSpace(文本标识))
                throw new ArgumentException("词条引用的文本标识不能为空。", nameof(文本标识));

            this.文本标识 = 文本标识;
            this.参数 = 参数;
        }
    }
}
