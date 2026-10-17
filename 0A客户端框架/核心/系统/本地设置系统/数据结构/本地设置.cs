using System;
using System.Text.Json.Serialization;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;

namespace _壁纸引擎工具箱.核心.本地设置系统
{
    public partial class 本地设置
    {
        public Version 客户端版本 { get; set; } = new Version(0, 0, 0, 0);

        /// <summary>
        /// 界面语言；以枚举名称字符串存入设置文件，读取遇非法值回落零值（中文）
        /// </summary>
        [JsonConverter(typeof(转换器_枚举字符串<枚举_语言>))]
        public 枚举_语言 语言 { get; set; } = 枚举_语言.中文;

        /// <summary>
        /// 界面主题状态；null = 跟随系统，true = 浅色，false = 深色（与《主题切换按钮》状态一致）
        /// </summary>
        public bool? 浅色主题 { get; set; }

        /// <summary>
        /// 关闭主窗口时的行为；以枚举名称字符串存入设置文件，读取遇非法值回落零值（每次询问）
        /// </summary>
        [JsonConverter(typeof(转换器_枚举字符串<枚举_关窗行为>))]
        public 枚举_关窗行为 关窗行为 { get; set; } = 枚举_关窗行为.每次询问;
    }
}
