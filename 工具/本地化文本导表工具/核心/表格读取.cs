using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace 本地化文本导表工具.核心
{
    /// <summary>
    /// 表格读取
    /// <para>解析 CSV：UTF-8，// 开头为注释行，支持双引号包裹含逗号的字段</para>
    /// <para>以 _ 开头的文件视为模板，不参与导表</para>
    /// <para>字段里写 \n（反斜杠 + n）表示换行：读取时转成真正的换行符，生成物里落成 C# 的 \n 转义</para>
    /// </summary>
    internal static class 表格读取
    {
        /// <summary>
        /// 递归读取表格目录下的全部表格
        /// </summary>
        /// <param name="表格目录">表格根目录</param>
        /// <param name="错误列表">错误收集</param>
        /// <returns>表格列表</returns>
        public static List<表格数据> 读取全部(string 表格目录, List<string> 错误列表)
        {
            var 结果 = new List<表格数据>();

            if (!Directory.Exists(表格目录))
            {
                错误列表.Add($"表格目录不存在：{表格目录}");
                return 结果;
            }

            string[] 文件列表 = Directory.GetFiles(表格目录, "*.csv", SearchOption.AllDirectories);
            Array.Sort(文件列表, StringComparer.Ordinal);

            foreach (string 文件路径 in 文件列表)
            {
                if (Path.GetFileName(文件路径).StartsWith("_"))
                    continue;

                表格数据? 表格 = 读取单个(文件路径, 错误列表);
                if (表格 != null)
                    结果.Add(表格);
            }

            return 结果;
        }

        /// <summary>
        /// 读取单个表格文件
        /// </summary>
        private static 表格数据? 读取单个(string 文件路径, List<string> 错误列表)
        {
            string 表格名 = Path.GetFileNameWithoutExtension(文件路径);
            string[] 行列表;

            try
            {
                行列表 = File.ReadAllLines(文件路径, Encoding.UTF8);
            }
            catch (Exception 异常)
            {
                错误列表.Add($"{表格名}：文件读取失败，{异常.Message}");
                return null;
            }

            var 表头 = new List<string>();
            var 条目列表 = new List<文本条目>();
            bool 若已解析表头 = false;

            for (int i = 0; i < 行列表.Length; i++)
            {
                string 行 = 行列表[i];

                if (string.IsNullOrWhiteSpace(行))
                    continue;

                if (行.TrimStart().StartsWith("//"))
                    continue;

                List<string> 字段列表 = 切分一行(行);

                if (!若已解析表头)
                {
                    表头 = 字段列表;
                    若已解析表头 = true;
                    continue;
                }

                string 文本标识 = 字段列表.Count > 0 ? 字段列表[0].Trim() : "";
                if (string.IsNullOrWhiteSpace(文本标识))
                    continue;

                if (字段列表.Count != 表头.Count)
                {
                    错误列表.Add($"{表格名}：第 {i + 1} 行有 {字段列表.Count} 列，表头为 {表头.Count} 列 —— 常见原因是字段里的半角逗号没有用双引号包裹（见《本地化系统》表格格式）");
                    continue;
                }

                var 各语言文本 = new Dictionary<string, string>(StringComparer.Ordinal);
                for (int j = 1; j < 表头.Count; j++)
                {
                    string 列名 = 表头[j].Trim();
                    if (列名 == 导表配置.备注列名)
                        continue;

                    string 文本 = j < 字段列表.Count ? 字段列表[j] : "";
                    各语言文本[列名] = 文本.Replace("\\n", "\n");
                }

                条目列表.Add(new 文本条目
                {
                    行号 = i + 1,
                    文本标识 = 文本标识,
                    各语言文本 = 各语言文本,
                });
            }

            if (!若已解析表头)
            {
                错误列表.Add($"{表格名}：没有任何有效内容（缺少表头）");
                return null;
            }

            var 数据 = new 表格数据
            {
                文件路径 = 文件路径,
                表格名 = 表格名,
                条目列表 = 条目列表,
            };

            foreach (string 列 in 表头)
                数据.表头列.Add(列.Trim());

            for (int j = 1; j < 表头.Count; j++)
            {
                string 列名 = 表头[j].Trim();
                if (列名 != 导表配置.备注列名)
                    数据.语言列.Add(列名);
            }

            return 数据;
        }

        /// <summary>
        /// 切分一行 CSV 字段
        /// </summary>
        private static List<string> 切分一行(string 行)
        {
            var 结果 = new List<string>();
            var 当前字段 = new StringBuilder();
            bool 若在引号内 = false;

            for (int i = 0; i < 行.Length; i++)
            {
                char 字符 = 行[i];

                if (若在引号内)
                {
                    if (字符 == '"')
                    {
                        if (i + 1 < 行.Length && 行[i + 1] == '"')
                        {
                            当前字段.Append('"');
                            i++;
                        }
                        else
                        {
                            若在引号内 = false;
                        }
                    }
                    else
                    {
                        当前字段.Append(字符);
                    }
                }
                else
                {
                    if (字符 == '"')
                        若在引号内 = true;
                    else if (字符 == ',')
                    {
                        结果.Add(当前字段.ToString());
                        当前字段.Clear();
                    }
                    else
                        当前字段.Append(字符);
                }
            }

            结果.Add(当前字段.ToString());
            return 结果;
        }
    }
}
