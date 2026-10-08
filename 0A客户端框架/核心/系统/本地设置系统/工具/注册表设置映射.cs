using _壁纸引擎工具箱.核心;
using NLog;
using System;
using System.Reflection;

namespace _壁纸引擎工具箱.核心.本地设置系统
{
    /// <summary>
    /// 系统设置容器的约定式映射：属性名 = 注册表值名；支持 string / bool / int / 枚举（名称）/ Version
    /// <para>读取：值不存在 → 保持默认；值存在但无法解析 → 回落默认并记警告；不支持的类型 → 跳过</para>
    /// <para>保存：不支持的类型 → 记警告并跳过；任一值写入失败 → 返回 false</para>
    /// </summary>
    internal static class 注册表设置映射
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        public static void 读取(本地设置_系统 设置)
        {
            foreach (var 属性 in 获取可映射属性())
            {
                object? 值 = 读取属性值(属性);
                if (值 != null)
                {
                    属性.SetValue(设置, 值);
                }
            }
        }

        public static bool 保存(本地设置_系统 设置)
        {
            bool 若成功 = true;
            foreach (var 属性 in 获取可映射属性())
            {
                if (!写入属性值(属性, 设置))
                {
                    日志.警告($"系统设置值<{属性.Name}>写入失败。");
                    若成功 = false;
                }
            }
            return 若成功;
        }

        private static PropertyInfo[] 获取可映射属性()
        {
            return typeof(本地设置_系统).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        }

        private static object? 读取属性值(PropertyInfo 属性)
        {
            Type 类型 = 属性.PropertyType;
            if (!若类型受支持(类型))
                return null;

            string 值名称 = 属性.Name;
            if (!注册表工具.若值存在(值名称))
                return null;

            if (类型 == typeof(string))
            {
                string? 文本 = 注册表工具.获取string值(值名称);
                if (文本 is null)
                    记录坏值(值名称);
                return 文本;
            }

            if (类型 == typeof(int))
            {
                int? 值 = 注册表工具.获取int值(值名称);
                if (值 is null)
                    记录坏值(值名称);
                return 值;
            }

            if (类型 == typeof(bool))
            {
                bool? 值 = 注册表工具.获取bool值(值名称);
                if (值 is null)
                    记录坏值(值名称);
                return 值;
            }

            if (类型.IsEnum)
            {
                string? 文本 = 注册表工具.获取string值(值名称);
                if (string.IsNullOrWhiteSpace(文本) || !Enum.IsDefined(类型, 文本))
                {
                    记录坏值(值名称);
                    return null;
                }
                return Enum.Parse(类型, 文本);
            }

            if (类型 == typeof(Version))
            {
                string? 文本 = 注册表工具.获取string值(值名称);
                if (string.IsNullOrWhiteSpace(文本) || !Version.TryParse(文本, out Version? 版本))
                {
                    记录坏值(值名称);
                    return null;
                }
                return 版本;
            }

            return null;
        }

        private static bool 写入属性值(PropertyInfo 属性, 本地设置_系统 设置)
        {
            Type 类型 = 属性.PropertyType;
            string 值名称 = 属性.Name;
            object? 值 = 属性.GetValue(设置);

            if (类型 == typeof(string))
                return 注册表工具.设置string值(值名称, 值 as string ?? "");

            if (类型 == typeof(int))
                return 注册表工具.设置int值(值名称, 值 is int 整数 ? 整数 : 0);

            if (类型 == typeof(bool))
                return 注册表工具.设置bool值(值名称, 值 is bool 布尔 && 布尔);

            if (类型.IsEnum)
                return 注册表工具.设置string值(值名称, 值?.ToString() ?? "");

            if (类型 == typeof(Version))
                return 注册表工具.设置string值(值名称, 值?.ToString() ?? "");

            日志.警告($"系统设置字段<{值名称}>类型<{类型.Name}>不受支持，已跳过。");
            return true;
        }

        private static bool 若类型受支持(Type 类型)
        {
            return 类型 == typeof(string) || 类型 == typeof(int) || 类型 == typeof(bool) || 类型.IsEnum || 类型 == typeof(Version);
        }

        private static void 记录坏值(string 值名称)
        {
            日志.警告($"系统设置值<{值名称}>无法解析，已回落默认值。");
        }
    }
}
