using System;
using System.Collections.Generic;
using _壁纸引擎工具箱.本地化文本;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 焦点导航动作集：八种导航方向各一个动作定义，显示名走框架词条，默认绑定为空（Tab 不被隐式抢）
    /// <para>业务用法：把动作注册进上下文并自行绑键（例如《下一个》绑 Ctrl+Tab、《上一个》绑 Ctrl+Shift+Tab），
    /// 触发后由《输入管理器》按标识自动分发到《移动焦点.移动焦点》，业务不需要再写订阅代码</para>
    /// <para>动作标识固定为 导航_下一个 / 导航_上一个 / 导航_左 / 导航_右 / 导航_上 / 导航_下 / 导航_第一个 / 导航_最后一个；
    /// 自动分发按标识匹配，业务自建同标识的动作同样能吃到分发</para>
    /// </summary>
    public static class 导航动作集
    {
        private static readonly Dictionary<string, 枚举_导航方向> _方向表 = 构建方向表();

        /// <summary>
        /// 下一个：按 TabIndex 顺序前移（对应 NavigationDirection.Next）
        /// </summary>
        public static 输入动作 下一个 { get; } = 创建("导航_下一个", 本地化键_框架.导航_下一个);

        /// <summary>
        /// 上一个：按 TabIndex 顺序后退（对应 NavigationDirection.Previous）
        /// </summary>
        public static 输入动作 上一个 { get; } = 创建("导航_上一个", 本地化键_框架.导航_上一个);

        /// <summary>
        /// 左：向几何左侧移动（对应 NavigationDirection.Left）
        /// </summary>
        public static 输入动作 左 { get; } = 创建("导航_左", 本地化键_框架.导航_左);

        /// <summary>
        /// 右：向几何右侧移动（对应 NavigationDirection.Right）
        /// </summary>
        public static 输入动作 右 { get; } = 创建("导航_右", 本地化键_框架.导航_右);

        /// <summary>
        /// 上：向几何上方移动（对应 NavigationDirection.Up）
        /// </summary>
        public static 输入动作 上 { get; } = 创建("导航_上", 本地化键_框架.导航_上);

        /// <summary>
        /// 下：向几何下方移动（对应 NavigationDirection.Down）
        /// </summary>
        public static 输入动作 下 { get; } = 创建("导航_下", 本地化键_框架.导航_下);

        /// <summary>
        /// 第一个：直达首个可聚焦控件（对应 NavigationDirection.First）
        /// </summary>
        public static 输入动作 第一个 { get; } = 创建("导航_第一个", 本地化键_框架.导航_第一个);

        /// <summary>
        /// 最后一个：直达末个可聚焦控件（对应 NavigationDirection.Last）
        /// </summary>
        public static 输入动作 最后一个 { get; } = 创建("导航_最后一个", 本地化键_框架.导航_最后一个);

        /// <summary>
        /// 全部导航动作，顺序为 下一个 / 上一个 / 左 / 右 / 上 / 下 / 第一个 / 最后一个
        /// </summary>
        public static IReadOnlyList<输入动作> 全部 { get; } = new[]
        {
            下一个, 上一个, 左, 右, 上, 下, 第一个, 最后一个,
        };

        /// <summary>
        /// 按动作标识取导航方向：供《输入管理器》判断某个动作是否需要自动分发
        /// </summary>
        /// <param name="动作标识">动作唯一标识，可为 null</param>
        /// <param name="方向">解析出的方向；不是导航动作时为默认值</param>
        /// <returns>标识属于导航动作集时返回 true</returns>
        public static bool 若为导航动作(string? 动作标识, out 枚举_导航方向 方向)
        {
            if (string.IsNullOrWhiteSpace(动作标识))
            {
                方向 = default;
                return false;
            }

            return _方向表.TryGetValue(动作标识, out 方向);
        }

        private static 输入动作 创建(string 标识, string 显示名词条键)
        {
            return 输入动作.按下(标识, 显示名词条键);
        }

        private static Dictionary<string, 枚举_导航方向> 构建方向表()
        {
            return new Dictionary<string, 枚举_导航方向>(StringComparer.Ordinal)
            {
                ["导航_下一个"] = 枚举_导航方向.下一个,
                ["导航_上一个"] = 枚举_导航方向.上一个,
                ["导航_左"] = 枚举_导航方向.左,
                ["导航_右"] = 枚举_导航方向.右,
                ["导航_上"] = 枚举_导航方向.上,
                ["导航_下"] = 枚举_导航方向.下,
                ["导航_第一个"] = 枚举_导航方向.第一个,
                ["导航_最后一个"] = 枚举_导航方向.最后一个,
            };
        }
    }
}
