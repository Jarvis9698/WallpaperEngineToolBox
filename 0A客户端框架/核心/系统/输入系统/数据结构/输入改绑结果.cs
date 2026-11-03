namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 改绑结果：成功 / 冲突 / 未注册 / 非法，附带冲突动作标识与中文说明
    /// <para>冲突时由使用方用《窗口通知》提示「该键已被『某某动作』占用」</para>
    /// </summary>
    public sealed class 输入改绑结果
    {
        private 输入改绑结果(bool 若成功, string? 冲突动作标识, string 说明)
        {
            this.若成功 = 若成功;
            this.冲突动作标识 = 冲突动作标识;
            this.说明 = 说明;
        }

        private 输入改绑结果(string 说明)
            : this(false, null, 说明)
        {
        }

        /// <summary>
        /// 是否改绑成功
        /// </summary>
        public bool 若成功 { get; }

        /// <summary>
        /// 占用该键的动作标识（仅冲突时非空，成功后为 null）
        /// </summary>
        public string? 冲突动作标识 { get; }

        /// <summary>
        /// 结果说明（中文，可直接用于提示）
        /// </summary>
        public string 说明 { get; }

        /// <summary>
        /// 改绑成功
        /// </summary>
        /// <returns>成功结果</returns>
        public static 输入改绑结果 成功()
        {
            return new 输入改绑结果(true, null, "绑定已更新。");
        }

        /// <summary>
        /// 目标键已被同一上下文内的其他动作占用
        /// </summary>
        /// <param name="动作标识">占用该键的动作标识</param>
        /// <returns>冲突结果</returns>
        public static 输入改绑结果 冲突(string 动作标识)
        {
            return new 输入改绑结果(false, 动作标识, $"该键已被动作<{动作标识}>占用。");
        }

        /// <summary>
        /// 动作标识未在任何已注册的输入上下文中登记
        /// </summary>
        /// <returns>未注册结果</returns>
        public static 输入改绑结果 未注册()
        {
            return new 输入改绑结果(false, null, "该动作未在已注册的输入上下文中登记。");
        }

        /// <summary>
        /// 绑定或动作标识不合法（例如来源与键值不匹配、左键被动作化）
        /// </summary>
        /// <returns>非法结果</returns>
        public static 输入改绑结果 非法()
        {
            return 非法("输入绑定不合法。");
        }

        /// <summary>
        /// 入参不合法（槽位越界、绑定解析无效、移除后不留任何绑定等），附带具体原因
        /// </summary>
        /// <param name="说明">不合法原因（中文，可直接用于提示）</param>
        /// <returns>非法结果</returns>
        public static 输入改绑结果 非法(string 说明)
        {
            return new 输入改绑结果(说明);
        }
    }
}
