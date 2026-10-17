using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using 本地化文本导表工具.核心;

namespace 本地化文本导表工具
{
    /// <summary>
    /// 导表工具入口
    /// <para>流程：定位仓库 → 读取表格 → 校验 → 生成代码 → 输出报表</para>
    /// <para>退出码：0 成功 / 1 校验失败 / 2 环境错误</para>
    /// </summary>
    internal sealed class 程序
    {
        private const int 退出码_成功 = 0;
        private const int 退出码_校验失败 = 1;
        private const int 退出码_环境错误 = 2;

        /// <summary>
        /// 程序入口
        /// </summary>
        /// <param name="参数">可选：仓库根目录（留空则自动向上查找）</param>
        public static int Main(string[] 参数)
        {
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
            catch
            {
            }

            var 报表行 = new List<string>();
            var 错误列表 = new List<string>();
            var 警告列表 = new List<string>();

            报表行.Add("═══════════════════════════════════════════════════════");
            报表行.Add("  本地化文本导表工具");
            报表行.Add("═══════════════════════════════════════════════════════");
            报表行.Add("");

            string 指定根目录 = 参数.Length > 0 ? 参数[0] : "";

            if (!导表配置.定位仓库根目录(指定根目录))
            {
                报表行.Add("【错误】未找到仓库根目录（向上查找含「本地化文本」目录的层级失败）");
                报表行.Add($"       程序目录：{AppContext.BaseDirectory}");
                报表行.Add("       可在命令行显式传入仓库根目录。");
                return 输出并退出(报表行, 退出码_环境错误);
            }

            报表行.Add($"【仓库】{导表配置.仓库根目录}");
            报表行.Add("");

            List<表格数据> 表格列表 = 表格读取.读取全部(导表配置.表格目录, 错误列表);

            foreach (表格数据 表格 in 表格列表)
                报表行.Add($"【读取】{取相对路径(表格.文件路径)}    {表格.条目列表.Count} 条");
            报表行.Add("");

            bool 若通过 = 表格校验.校验(表格列表, 错误列表, 警告列表);

            报表行.Add("【校验】");
            if (错误列表.Count == 0 && 警告列表.Count == 0)
                报表行.Add("  ✅ 全部通过");
            foreach (string 错误 in 错误列表)
                报表行.Add($"  ❌ {错误}");
            foreach (string 警告 in 警告列表)
                报表行.Add($"  ⚠️ {警告}");
            报表行.Add("");

            if (!若通过)
            {
                报表行.Add("═══════════════════════════════════════════════════════");
                报表行.Add($"  结果：失败（{错误列表.Count} 处错误），未生成代码");
                报表行.Add("═══════════════════════════════════════════════════════");
                return 输出并退出(报表行, 退出码_校验失败);
            }

            var 生成物列表 = new (string 路径, string 内容)[]
            {
                (导表配置.生成文件路径, 代码生成.生成(表格列表)),
                (导表配置.键文件路径, 代码生成.生成键类(表格列表)),
            };

            foreach (var 生成物 in 生成物列表)
            {
                // 统一行尾为 LF：与仓库 .gitattributes（* text=auto eol=lf）策略一致，避免生成物造成行尾抖动
                string 新内容 = 生成物.内容.Replace("\r\n", "\n");
                string 旧内容 = File.Exists(生成物.路径) ? File.ReadAllText(生成物.路径, Encoding.UTF8) : "";

                报表行.Add($"【生成】{取相对路径(生成物.路径)}");

                if (旧内容 == 新内容)
                {
                    报表行.Add("  → 内容与上次一致，已跳过写盘");
                }
                else
                {
                    写文件(生成物.路径, 新内容);
                    报表行.Add("  → 已写入");
                }
            }

            报表行.Add("");
            报表行.Add("═══════════════════════════════════════════════════════");
            报表行.Add("  结果：成功");
            报表行.Add("═══════════════════════════════════════════════════════");

            return 输出并退出(报表行, 退出码_成功);
        }

        /// <summary>
        /// 输出报表（控制台 + 结果文件）并返回退出码
        /// </summary>
        private static int 输出并退出(List<string> 报表行, int 退出码)
        {
            string 报表 = string.Join(Environment.NewLine, 报表行);

            Console.WriteLine(报表);
            Console.WriteLine();

            if (!string.IsNullOrWhiteSpace(导表配置.仓库根目录) && Directory.Exists(导表配置.仓库根目录))
                写文件(导表配置.结果文件路径, 报表);

            return 退出码;
        }

        /// <summary>
        /// 写文件（UTF-8 带 BOM，自动建目录）
        /// </summary>
        private static void 写文件(string 路径, string 内容)
        {
            string 目录 = Path.GetDirectoryName(路径) ?? "";
            if (!string.IsNullOrEmpty(目录) && !Directory.Exists(目录))
                Directory.CreateDirectory(目录);

            // 统一行尾为 LF：与仓库 .gitattributes（* text=auto eol=lf）策略一致
            File.WriteAllText(路径, 内容.Replace("\r\n", "\n"), new UTF8Encoding(true));
        }

        /// <summary>
        /// 取相对仓库根目录的展示路径
        /// </summary>
        private static string 取相对路径(string 完整路径)
        {
            if (完整路径.StartsWith(导表配置.仓库根目录, StringComparison.Ordinal))
                return 完整路径[导表配置.仓库根目录.Length..].TrimStart('\\', '/');

            return 完整路径;
        }
    }
}
