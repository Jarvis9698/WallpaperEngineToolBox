using System;
using System.Collections.Generic;

namespace 本地化文本导表工具.核心
{
    /// <summary>
    /// 表格校验
    /// <para>错误会阻断导表；警告不阻断，仅提示</para>
    /// </summary>
    internal static class 表格校验
    {
        /// <summary>
        /// 校验全部表格
        /// </summary>
        /// <param name="表格列表">待校验表格</param>
        /// <param name="错误列表">错误收集（阻断导表）</param>
        /// <param name="警告列表">警告收集（不阻断）</param>
        /// <returns>是否通过</returns>
        public static bool 校验(List<表格数据> 表格列表, List<string> 错误列表, List<string> 警告列表)
        {
            if (表格列表.Count == 0)
                错误列表.Add("未找到任何表格：表格目录下没有非 _ 开头的 .csv 文件");

            List<string>? 枚举语言 = 枚举语言解析.解析(错误列表);

            // 语言清单（表头驱动）：取第一张表的语言列；校验未通过时也尽力给出，供后续检查与报错使用
            导表配置.设置语言清单(表格列表.Count > 0 && 表格列表[0].语言列.Count > 0
                ? 表格列表[0].语言列
                : (枚举语言 ?? new List<string>()));

            var 已见标识 = new HashSet<string>(StringComparer.Ordinal);
            int 未翻译条目数 = 0;

            foreach (表格数据 表格 in 表格列表)
            {
                校验表头(表格, 枚举语言, 错误列表);

                if (!若可作标识符(表格.表格名))
                    错误列表.Add($"{表格.表格名}：字典名不能作为 C# 类名（须以字母 / 下划线 / 中文开头，仅含字母、数字、下划线、中文）");

                foreach (文本条目 条目 in 表格.条目列表)
                {
                    校验标识(表格, 条目, 已见标识, 错误列表);

                    string 基准文本 = 条目.各语言文本.TryGetValue(导表配置.基准语言, out string? 值) ? 值 : "";
                    if (string.IsNullOrWhiteSpace(基准文本))
                        错误列表.Add($"{表格.表格名} 第 {条目.行号} 行：基准语言「{导表配置.基准语言}」文本为空");

                    foreach (string 语言 in 导表配置.语言清单)
                    {
                        if (语言 == 导表配置.基准语言)
                            continue;

                        string 文本 = 条目.各语言文本.TryGetValue(语言, out string? 值2) ? 值2 : "";
                        if (string.IsNullOrWhiteSpace(文本))
                            条目.未翻译语言.Add(语言);
                    }

                    if (条目.未翻译语言.Count > 0)
                        未翻译条目数++;
                }
            }

            if (未翻译条目数 > 0)
                警告列表.Add($"共 {未翻译条目数} 条未翻译，运行时将回退到「{导表配置.基准语言}」");

            return 错误列表.Count == 0;
        }

        /// <summary>
        /// 校验表头：第一列固定「文本标识」；语言列以基准语言开头、其余顺序随意；最后一列必须是备注列
        /// <para>语言列集合须与 枚举_语言 一致（缺列 / 多列 / 首列不是基准语言 / 备注列位置不对都报错）</para>
        /// </summary>
        private static void 校验表头(表格数据 表格, List<string>? 枚举语言, List<string> 错误列表)
        {
            List<string> 表头列 = 表格.表头列;
            if (表头列.Count == 0)
            {
                错误列表.Add($"{表格.表格名}：没有任何有效内容（缺少表头）");
                return;
            }

            if (表头列[0] != "文本标识")
                错误列表.Add($"{表格.表格名}：表头第一列必须是「文本标识」，当前为「{表头列[0]}」");

            int 备注位置 = -1;
            int 备注个数 = 0;
            for (int j = 1; j < 表头列.Count; j++)
            {
                if (表头列[j] == 导表配置.备注列名)
                {
                    备注个数++;
                    备注位置 = j;
                }
            }

            if (备注个数 == 0)
                错误列表.Add($"{表格.表格名}：缺少必需的「{导表配置.备注列名}」列（表头最后一列须为备注列）");
            else if (备注个数 > 1)
                错误列表.Add($"{表格.表格名}：「{导表配置.备注列名}」列重复（共 {备注个数} 个）");
            else if (备注位置 != 表头列.Count - 1)
                错误列表.Add($"{表格.表格名}：「{导表配置.备注列名}」列必须位于最后一列，当前在第 {备注位置 + 1} 列");

            if (表格.语言列.Count == 0)
            {
                错误列表.Add($"{表格.表格名}：表头除首列与备注列外没有语言列");
                return;
            }

            if (表格.语言列[0] != 导表配置.基准语言)
                错误列表.Add($"{表格.表格名}：语言列首列必须是基准语言「{导表配置.基准语言}」，当前为「{表格.语言列[0]}」");

            var 已见语言 = new HashSet<string>(StringComparer.Ordinal);
            foreach (string 语言 in 表格.语言列)
            {
                if (!已见语言.Add(语言))
                {
                    错误列表.Add($"{表格.表格名}：表头语言列「{语言}」重复");
                    continue;
                }

                if (枚举语言 != null && !枚举语言.Contains(语言))
                    错误列表.Add($"{表格.表格名}：表头列「{语言}」不是有效语言（枚举_语言 现有：{string.Join(" / ", 枚举语言)}）");
            }

            if (枚举语言 != null)
            {
                foreach (string 语言 in 枚举语言)
                {
                    if (!表格.语言列.Contains(语言))
                        错误列表.Add($"{表格.表格名}：语言列缺少「{语言}」（枚举_语言 已声明，但表头未提供）");
                }
            }
        }

        /// <summary>
        /// 校验文本标识：格式、前缀、唯一性
        /// </summary>
        private static void 校验标识(表格数据 表格, 文本条目 条目, HashSet<string> 已见标识, List<string> 错误列表)
        {
            int 分隔位置 = 条目.文本标识.IndexOf(':');

            if (分隔位置 <= 0)
            {
                错误列表.Add($"{表格.表格名} 第 {条目.行号} 行：文本标识「{条目.文本标识}」缺少「字典名:」前缀");
            }
            else
            {
                string 前缀 = 条目.文本标识[..分隔位置];
                if (前缀 != 表格.表格名)
                    错误列表.Add($"{表格.表格名} 第 {条目.行号} 行：标识前缀「{前缀}」与文件名「{表格.表格名}」不一致");

                string 标识片段 = 条目.文本标识[(分隔位置 + 1)..];
                if (!若可作标识符(标识片段))
                    错误列表.Add($"{表格.表格名} 第 {条目.行号} 行：标识「{条目.文本标识}」的标识片段不能作为 C# 常量名（须以字母 / 下划线 / 中文开头，仅含字母、数字、下划线、中文）");
            }

            if (!已见标识.Add(条目.文本标识))
                错误列表.Add($"{表格.表格名} 第 {条目.行号} 行：文本标识「{条目.文本标识}」重复");
        }

        /// <summary>
        /// 判断文本是否可作为 C# 标识符（字母 / 下划线 / 中文开头；其余为字母、数字、下划线、中文）
        /// </summary>
        private static bool 若可作标识符(string 文本)
        {
            if (string.IsNullOrEmpty(文本))
                return false;

            if (!若为标识符可用字符(文本[0]))
                return false;

            for (int i = 1; i < 文本.Length; i++)
            {
                if (!若为标识符可用字符(文本[i]) && !char.IsAsciiDigit(文本[i]))
                    return false;
            }

            return true;
        }

        private static bool 若为标识符可用字符(char 字符)
        {
            return char.IsAsciiLetter(字符)
                || 字符 == '_'
                || (字符 >= '\u4e00' && 字符 <= '\u9fff');
        }
    }
}
