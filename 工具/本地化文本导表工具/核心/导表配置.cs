using System;
using System.Collections.Generic;
using System.IO;

namespace 本地化文本导表工具.核心
{
    /// <summary>
    /// 导表配置
    /// <para>集中定义路径与语言清单</para>
    /// </summary>
    internal static class 导表配置
    {
        /// <summary>
        /// 基准语言：固定「中文」，由表格语言列首列承载（导表期强制校验；并写入生成物供运行时使用）
        /// </summary>
        public const string 基准语言 = "中文";

        /// <summary>
        /// 备注列列名：所有表格必须包含，且必须位于表头最后一列（内容纯注释，不参与导表）
        /// </summary>
        public const string 备注列名 = "备注";

        /// <summary>
        /// 解析语言清单：由各表格表头推导（须与 枚举_语言 一致，导表期校验），校验阶段填充
        /// <para>语言列首列必须是 基准语言，其余顺序随意</para>
        /// </summary>
        public static IReadOnlyList<string> 语言清单 { get; private set; } = Array.Empty<string>();

        /// <summary>
        /// 设置解析出的语言清单（由导表流程在校验阶段填充）
        /// </summary>
        /// <param name="清单">语言清单</param>
        public static void 设置语言清单(IReadOnlyList<string> 清单)
        {
            语言清单 = 清单;
        }

        /// <summary>
        /// 数据目录名（位于仓库根目录下）
        /// </summary>
        public const string 数据目录名 = "本地化文本";

        /// <summary>
        /// 仓库根目录
        /// </summary>
        public static string 仓库根目录 { get; private set; } = "";

        /// <summary>
        /// 表格目录
        /// </summary>
        public static string 表格目录 => Path.Combine(仓库根目录, 数据目录名, "表格");

        /// <summary>
        /// 生成文件路径
        /// </summary>
        public static string 生成文件路径 => Path.Combine(仓库根目录, 数据目录名, "数据类", "本地化文本库.cs");

        /// <summary>
        /// 键文件路径（本地化键常量类）
        /// </summary>
        public static string 键文件路径 => Path.Combine(仓库根目录, 数据目录名, "数据类", "本地化键.cs");

        /// <summary>
        /// 结果文件路径
        /// </summary>
        public static string 结果文件路径 => Path.Combine(仓库根目录, "工具", "本地化文本导表工具", "临时文件", "导表结果.txt");

        /// <summary>
        /// 定位仓库根目录：自程序目录逐级向上，找到含数据目录的层级
        /// <para>向上查找而非写死相对层级，避免工具挪位置后失效</para>
        /// </summary>
        /// <param name="指定根目录">命令行显式指定的根目录，留空则自动查找</param>
        /// <returns>是否定位成功</returns>
        public static bool 定位仓库根目录(string 指定根目录)
        {
            if (!string.IsNullOrWhiteSpace(指定根目录))
            {
                仓库根目录 = Path.GetFullPath(指定根目录);
                return Directory.Exists(Path.Combine(仓库根目录, 数据目录名));
            }

            var 当前目录 = new DirectoryInfo(AppContext.BaseDirectory);
            while (当前目录 != null)
            {
                if (Directory.Exists(Path.Combine(当前目录.FullName, 数据目录名)))
                {
                    仓库根目录 = 当前目录.FullName;
                    return true;
                }
                当前目录 = 当前目录.Parent;
            }

            return false;
        }
    }
}
