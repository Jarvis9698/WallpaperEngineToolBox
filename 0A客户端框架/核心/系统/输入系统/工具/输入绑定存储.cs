using System;
using System.Collections.Generic;
using NLog;
using _壁纸引擎工具箱.核心;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 《本地设置》绑定字典的存取
    /// <para>只存与默认绑定不同的项，默认键随版本升级自动生效；未知动作标识原样保留，不清理；坏条目忽略并记警告</para>
    /// </summary>
    internal static class 输入绑定存储
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// 取动作的当前绑定
        /// </summary>
        /// <param name="动作">目标动作</param>
        /// <param name="字典">《本地设置》的绑定字典（动作标识 → 分号分隔的绑定文本）</param>
        /// <returns>解析成功的绑定集；无条目或全部条目非法时回落动作的默认绑定</returns>
        public static IReadOnlyList<输入绑定> 取绑定(输入动作 动作, IDictionary<string, string> 字典)
        {
            ArgumentNullException.ThrowIfNull(动作);
            ArgumentNullException.ThrowIfNull(字典);

            if (!字典.TryGetValue(动作.标识, out string? 文本) || string.IsNullOrWhiteSpace(文本))
                return 动作.默认绑定;

            var 绑定集 = new List<输入绑定>();
            foreach (string 条目 in 文本.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (输入绑定.若可解析(条目, out 输入绑定 绑定))
                {
                    绑定集.Add(绑定);
                    continue;
                }

                日志.警告($"动作<{动作.标识}>的绑定文本<{条目}>无法解析，已忽略。");
            }

            return 绑定集.Count == 0 ? 动作.默认绑定 : 绑定集;
        }

        /// <summary>
        /// 保存动作的绑定
        /// </summary>
        /// <param name="动作">目标动作</param>
        /// <param name="新绑定集">新绑定集</param>
        /// <param name="字典">《本地设置》的绑定字典</param>
        public static void 保存绑定(输入动作 动作, IReadOnlyList<输入绑定> 新绑定集, IDictionary<string, string> 字典)
        {
            ArgumentNullException.ThrowIfNull(动作);
            ArgumentNullException.ThrowIfNull(新绑定集);
            ArgumentNullException.ThrowIfNull(字典);

            var 新文本集 = new HashSet<string>(StringComparer.Ordinal);
            var 新文本列表 = new List<string>();
            foreach (输入绑定 绑定 in 新绑定集)
            {
                string 文本 = 绑定.转文本();
                if (新文本集.Add(文本))
                    新文本列表.Add(文本);
            }

            var 默认文本集 = new HashSet<string>(StringComparer.Ordinal);
            foreach (输入绑定 绑定 in 动作.默认绑定)
                默认文本集.Add(绑定.转文本());

            if (新文本集.SetEquals(默认文本集))
            {
                字典.Remove(动作.标识);
                return;
            }

            字典[动作.标识] = string.Join(';', 新文本列表);
        }
    }
}
