namespace _壁纸引擎工具箱.核心.本地化系统
{
    /// <summary>
    /// 语言显示名
    /// <para>语言名称一律显示自名（中文 / English / 日本語），不随当前语言翻译</para>
    /// </summary>
    public static class 语言显示名
    {
        /// <summary>
        /// 获取语言的显示名
        /// </summary>
        /// <param name="语言">目标语言</param>
        /// <returns>该语言的自名</returns>
        public static string 获取(枚举_语言 语言)
        {
            return 语言 switch
            {
                枚举_语言.中文 => "中文",
                枚举_语言.英文 => "English",
                枚举_语言.日文 => "日本語",
                _ => 语言.ToString(),
            };
        }

        /// <summary>
        /// 获取语言的短名（供窄按钮 / 图标位使用）
        /// </summary>
        /// <param name="语言">目标语言</param>
        /// <returns>该语言的自名短形（中 / EN / 日）</returns>
        public static string 获取短名(枚举_语言 语言)
        {
            return 语言 switch
            {
                枚举_语言.中文 => "中",
                枚举_语言.英文 => "EN",
                枚举_语言.日文 => "日",
                _ => 语言.ToString(),
            };
        }
    }
}
