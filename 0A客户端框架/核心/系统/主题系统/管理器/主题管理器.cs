using _壁纸引擎工具箱.核心;

namespace _壁纸引擎工具箱.核心.主题系统
{
    /// <summary>
    /// 主题管理器：界面主题状态中枢（当前状态 + 更新事件）
    /// <para>状态映射：true = 浅色 / false = 深色 / null = 跟随系统（与《主题切换按钮》一致）</para>
    /// <para>本管理器不直接触碰 Avalonia：具体套用由《主题切换按钮》订阅《当主题更新后事件》完成；持久化由《本地设置管理器》订阅同一事件完成</para>
    /// </summary>
    internal static class 主题管理器
    {
        /// <summary>
        /// 当前主题状态；true = 浅色 / false = 深色 / null = 跟随系统
        /// </summary>
        public static bool? 当前主题状态 { get; private set; }

        /// <summary>
        /// 当主题更新后事件
        /// </summary>
        public static 事件<bool?> 当主题更新后事件 { get; } = new 事件<bool?>();

        /// <summary>
        /// 切换主题：更新当前状态并触发《当主题更新后事件》
        /// <para>与当前状态相同时直接返回，避免重复套用与多余写盘</para>
        /// </summary>
        /// <param name="状态">目标状态；true = 浅色 / false = 深色 / null = 跟随系统</param>
        public static void 切换主题(bool? 状态)
        {
            if (当前主题状态 == 状态)
                return;

            当前主题状态 = 状态;
            当主题更新后事件.触发(状态);
        }
    }
}
