using System;
using System.Collections.Generic;
using System.Linq;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 输入上下文：一组成员动作及其优先级，同一时刻可有多个上下文同时生效
    /// <para>同键冲突在同上下文内直接拒绝；跨上下文允许登记，运行时由优先级与阻断裁决</para>
    /// <para>模式组把若干上下文编成一组：同一模式组内同一时刻只允许一个上下文活动，推入同组的新上下文即替换旧的同组上下文；
    /// 因此同组上下文永不共活跃，《模式组》为空或空白视为不参与分组，行为与不带模式组时完全一致</para>
    /// </summary>
    public sealed class 输入上下文
    {
        /// <summary>
        /// 构造输入上下文
        /// </summary>
        /// <param name="标识">上下文唯一标识，不可为空</param>
        /// <param name="优先级">优先级，数值越大越先裁决</param>
        /// <param name="动作集">该上下文的动作集，不可为空，且逐项不得为 null</param>
        /// <param name="模式组">模式组名：同组内同一时刻只允许一个上下文活动，null 或空白表示不参与分组（默认）</param>
        /// <exception cref="ArgumentException">标识为空或空白、动作集为空、动作集含 null 元素（消息指明第几个元素）</exception>
        public 输入上下文(string 标识, int 优先级, IReadOnlyList<输入动作> 动作集, string? 模式组 = null)
        {
            if (string.IsNullOrWhiteSpace(标识))
                throw new ArgumentException("输入上下文标识不能为空。", nameof(标识));
            ArgumentNullException.ThrowIfNull(动作集);
            if (动作集.Count == 0)
                throw new ArgumentException("输入上下文的动作集不能为空。", nameof(动作集));

            for (int 序号 = 0; 序号 < 动作集.Count; 序号++)
            {
                if (动作集[序号] is null)
                    throw new ArgumentException($"输入上下文<{标识}>的动作集第 {序号} 个元素为 null（元素下标从 0 起）。", nameof(动作集));
            }

            this.标识 = 标识;
            this.优先级 = 优先级;
            this.模式组 = string.IsNullOrWhiteSpace(模式组) ? null : 模式组;
            this.动作集 = 动作集.ToArray();
        }

        /// <summary>
        /// 上下文唯一标识
        /// </summary>
        public string 标识 { get; }

        /// <summary>
        /// 优先级，数值越大越先裁决
        /// </summary>
        public int 优先级 { get; }

        /// <summary>
        /// 模式组名：同一模式组内同一时刻只允许一个上下文活动（推入同组的新上下文即替换旧的同组上下文）
        /// <para>null 表示不参与分组；构造时传入空或空白同样归一为 null</para>
        /// </summary>
        public string? 模式组 { get; }

        /// <summary>
        /// 动作集
        /// </summary>
        public IReadOnlyList<输入动作> 动作集 { get; }
    }
}
