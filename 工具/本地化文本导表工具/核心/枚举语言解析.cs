using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace 本地化文本导表工具.核心
{
    /// <summary>
    /// 枚举_语言 解析：按文件名在仓库内定位源码并提取成员名
    /// <para>把「语言清单」的唯一来源锁定为表格表头：枚举与表头的一致性在导表期双向校验</para>
    /// </summary>
    internal static class 枚举语言解析
    {
        private const string 枚举文件名 = "枚举_语言.cs";
        private static List<string>? _缓存;

        /// <summary>
        /// 解析枚举成员名（带缓存）
        /// </summary>
        /// <param name="错误列表">错误收集</param>
        /// <returns>成员名列表；失败返回 null（错误已入列表）</returns>
        public static List<string>? 解析(List<string> 错误列表)
        {
            if (_缓存 != null)
                return _缓存;

            string? 文件路径 = 查找枚举文件(错误列表);
            if (文件路径 == null)
                return null;

            string 源码;
            try
            {
                源码 = File.ReadAllText(文件路径, Encoding.UTF8);
            }
            catch (Exception 异常)
            {
                错误列表.Add($"读取 {枚举文件名} 失败（{文件路径}）：{异常.Message}");
                return null;
            }

            int 枚举位置 = 源码.IndexOf("enum 枚举_语言", StringComparison.Ordinal);
            if (枚举位置 < 0)
            {
                错误列表.Add($"{枚举文件名} 中未找到「enum 枚举_语言」声明：{文件路径}");
                return null;
            }

            int 左括号 = 源码.IndexOf('{', 枚举位置);
            int 右括号 = 左括号 >= 0 ? 源码.IndexOf('}', 左括号 + 1) : -1;
            if (左括号 < 0 || 右括号 < 0)
            {
                错误列表.Add($"{枚举文件名} 的枚举体无法解析：{文件路径}");
                return null;
            }

            var 成员 = new List<string>();
            string 枚举体 = 源码[(左括号 + 1)..右括号];
            foreach (string 原始行 in 枚举体.Split('\n'))
            {
                string 行 = 原始行;
                int 注释位置 = 行.IndexOf("//", StringComparison.Ordinal);
                if (注释位置 >= 0)
                    行 = 行[..注释位置];
                行 = 行.Trim();
                if (行.Length == 0 || 行.StartsWith("["))
                    continue;

                foreach (string 片段 in 行.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    string 名称 = 片段.Trim();
                    int 等号位置 = 名称.IndexOf('=');
                    if (等号位置 >= 0)
                        名称 = 名称[..等号位置].Trim();
                    if (若为简单标识符(名称))
                        成员.Add(名称);
                }
            }

            if (成员.Count == 0)
            {
                错误列表.Add($"{枚举文件名} 解析不出任何枚举成员：{文件路径}");
                return null;
            }

            _缓存 = 成员;
            return 成员;
        }

        /// <summary>
        /// 查找枚举文件：自仓库根目录递归（跳过 .git / bin / obj），要求恰好一个
        /// <para>按文件名搜索而非写死路径，兼容工程目录改名</para>
        /// </summary>
        private static string? 查找枚举文件(List<string> 错误列表)
        {
            var 命中 = new List<string>();
            收集候选(导表配置.仓库根目录, 命中);

            if (命中.Count == 1)
                return 命中[0];

            if (命中.Count == 0)
                错误列表.Add($"未找到 {枚举文件名}（工具按文件名在仓库内搜索，用于校验语言清单）");
            else
                错误列表.Add($"找到 {命中.Count} 个 {枚举文件名}，无法确定唯一目标：{string.Join("；", 命中)}");

            return null;
        }

        private static void 收集候选(string 目录, List<string> 命中)
        {
            try
            {
                foreach (string 子目录 in Directory.EnumerateDirectories(目录))
                {
                    string 名称 = Path.GetFileName(子目录);
                    if (名称 is ".git" or "bin" or "obj")
                        continue;

                    收集候选(子目录, 命中);
                }

                foreach (string 文件 in Directory.EnumerateFiles(目录, 枚举文件名))
                    命中.Add(文件);
            }
            catch
            {
                // 个别目录无权限等异常直接跳过
            }
        }

        private static bool 若为简单标识符(string 名称)
        {
            if (string.IsNullOrEmpty(名称) || !若为标识符首字符(名称[0]))
                return false;

            for (int i = 1; i < 名称.Length; i++)
            {
                if (!若为标识符可用字符(名称[i]))
                    return false;
            }

            return true;
        }

        private static bool 若为标识符首字符(char 字符) => char.IsLetter(字符) || 字符 == '_';

        private static bool 若为标识符可用字符(char 字符) => char.IsLetterOrDigit(字符) || 字符 == '_';
    }
}
