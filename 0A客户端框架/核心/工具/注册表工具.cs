using Microsoft.Win32;
using System;

namespace _壁纸引擎工具箱.核心
{
    /// <summary>
    /// 该类仅支持Windows系统使用
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "CA1416:验证平台兼容性", Justification = "<挂起>")]
    public static class 注册表工具
    {
        // 默认为空字符, 若未初始化, 使用时会自动报错
        public static string 注册表根目录 { get; private set; } = "";

        public static void 初始化注册表工具(string 产品名)
        {
            if (string.IsNullOrWhiteSpace(产品名))
            {
                return;
            }
            注册表根目录 = $@"Software\{产品名}";
        }

        /// <summary>
        /// 根目录参数为空时回退到注册表根目录; 返回 false 表示两者都不可用
        /// </summary>
        private static bool 尝试解析根目录(ref string 根目录)
        {
            if (!string.IsNullOrWhiteSpace(根目录))
                return true;

            if (string.IsNullOrWhiteSpace(注册表根目录))
                return false;

            根目录 = 注册表根目录;
            return true;
        }

        #region 接口.通用
        public static string[]? 获取所有值名称(string 根目录 = "")
        {
            if (!尝试解析根目录(ref 根目录))
                return null;

            try
            {
                using var 键 = Registry.CurrentUser.OpenSubKey(根目录);
                return 键?.GetValueNames();
            }
            catch
            {
                return null;
            }
        }

        public static bool 若值存在(string 值名称, string 根目录 = "")
        {
            if (!尝试解析根目录(ref 根目录))
                return false;

            try
            {
                using var 键 = Registry.CurrentUser.OpenSubKey(根目录);
                if (键 == null)
                    return false;
                return 键.GetValueNames().Contains(值名称);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 递归删除指定注册表项及其所有子项; 根目录参数为空时回退到注册表根目录
        /// </summary>
        public static bool 清空注册表项(string 根目录 = "")
        {
            if (!尝试解析根目录(ref 根目录))
                return false;

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(根目录, throwOnMissingSubKey: false);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool 删除值(string 值名称, string 根目录 = "")
        {
            if (!尝试解析根目录(ref 根目录))
                return false;

            try
            {
                using var 键 = Registry.CurrentUser.CreateSubKey(根目录, writable: true);
                if (键 == null)
                    return false;
                键.DeleteValue(值名称, throwOnMissingValue: false);
                return true;
            }
            catch
            {
                return false;
            }
        }
        #endregion 接口.通用

        #region 接口.值内容
        public static string? 获取string值(string 值名称, string 根目录 = "")
        {
            if (!尝试解析根目录(ref 根目录))
                return null;

            try
            {
                using var 键 = Registry.CurrentUser.OpenSubKey(根目录);
                var 值 = 键?.GetValue(值名称);
                return 值?.ToString();
            }
            catch
            {
                return null;
            }
        }

        public static bool 设置string值(string 值名称, string 值内容, string 根目录 = "")
        {
            if (!尝试解析根目录(ref 根目录))
                return false;

            try
            {
                using var 键 = Registry.CurrentUser.CreateSubKey(根目录);
                键.SetValue(值名称, 值内容, RegistryValueKind.String);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static int? 获取int值(string 值名称, string 根目录 = "")
        {
            if (!尝试解析根目录(ref 根目录))
                return null;

            try
            {
                using var 键 = Registry.CurrentUser.OpenSubKey(根目录);
                var 值 = 键?.GetValue(值名称);
                if (值 == null)
                    return null;

                // 注册表中整数通常以 int 或 dword 存储
                if (值 is int 整数)
                    return 整数;
                if (值 is long 长整数 && 长整数 >= int.MinValue && 长整数 <= int.MaxValue)
                    return (int)长整数;
                if (int.TryParse(值.ToString(), out int 解析结果))
                    return 解析结果;

                return null;
            }
            catch
            {
                return null;
            }
        }

        public static bool 设置int值(string 值名称, int 值内容, string 根目录 = "")
        {
            if (!尝试解析根目录(ref 根目录))
                return false;

            try
            {
                using var 键 = Registry.CurrentUser.CreateSubKey(根目录);
                键.SetValue(值名称, 值内容, RegistryValueKind.DWord);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool? 获取bool值(string 值名称, string 根目录 = "")
        {
            if (!尝试解析根目录(ref 根目录))
                return null;

            try
            {
                using var 键 = Registry.CurrentUser.OpenSubKey(根目录);
                var 值 = 键?.GetValue(值名称);
                if (值 == null)
                    return null;

                // 支持 0/1、true/false、"True"/"False" 等形式
                if (值 is int 整数)
                    return 整数 != 0;
                if (值 is bool 布尔值)
                    return 布尔值;
                if (bool.TryParse(值.ToString(), out bool 解析结果))
                    return 解析结果;

                return null;
            }
            catch
            {
                return null;
            }
        }

        public static bool 设置bool值(string 值名称, bool 值内容, string 根目录 = "")
        {
            if (!尝试解析根目录(ref 根目录))
                return false;

            try
            {
                using var 键 = Registry.CurrentUser.CreateSubKey(根目录);
                // 使用 DWord 存储布尔值（0 或 1）
                键.SetValue(值名称, 值内容 ? 1 : 0, RegistryValueKind.DWord);
                return true;
            }
            catch
            {
                return false;
            }
        }
        #endregion 接口.值内容
    }
}
