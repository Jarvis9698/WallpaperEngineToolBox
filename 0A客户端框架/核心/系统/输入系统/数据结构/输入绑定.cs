using System;
using System.Collections.Generic;
using Avalonia.Input;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 单个输入绑定：来源（物理键 / 鼠标键 / 滚轮 / 指针拖拽）+ 对应键值 + 修饰键组合
    /// <para>文本形式：<c>W</c>、<c>Shift+W</c>、<c>Ctrl+Alt+K</c>、<c>鼠标中键</c>、<c>鼠标右键</c>、<c>滚轮上</c>、<c>滚轮下</c>、
    /// <c>鼠标中键拖拽</c>、<c>Shift+鼠标右键拖拽</c></para>
    /// <para>相等按全部字段比较；鼠标左键不参与动作化，文本 <c>鼠标左键</c> 与 <c>鼠标左键拖拽</c> 解析必定失败</para>
    /// </summary>
    public readonly struct 输入绑定 : IEquatable<输入绑定>
    {
        private static readonly Dictionary<string, PhysicalKey> _物理键文本表 = 构建物理键文本表();

        private readonly 枚举_输入来源 _来源;
        private readonly PhysicalKey _物理键;
        private readonly 枚举_鼠标键 _鼠标键;
        private readonly 枚举_滚轮方向 _滚轮方向;
        private readonly 枚举_修饰键组合 _修饰键;

        private 输入绑定(枚举_输入来源 来源, PhysicalKey 物理键, 枚举_鼠标键 鼠标键,
            枚举_滚轮方向 滚轮方向, 枚举_修饰键组合 修饰键)
        {
            _来源 = 来源;
            _物理键 = 物理键;
            _鼠标键 = 鼠标键;
            _滚轮方向 = 滚轮方向;
            _修饰键 = 修饰键;
        }

        /// <summary>
        /// 输入来源
        /// </summary>
        public 枚举_输入来源 来源 => _来源;

        /// <summary>
        /// 物理键；仅来源为物理键时有效
        /// </summary>
        public PhysicalKey 物理键 => _物理键;

        /// <summary>
        /// 鼠标键；仅来源为鼠标键时有效
        /// </summary>
        public 枚举_鼠标键 鼠标键 => _鼠标键;

        /// <summary>
        /// 滚轮方向；仅来源为滚轮时有效
        /// </summary>
        public 枚举_滚轮方向 滚轮方向 => _滚轮方向;

        /// <summary>
        /// 要求的修饰键组合
        /// </summary>
        public 枚举_修饰键组合 修饰键 => _修饰键;

        /// <summary>
        /// 创建物理键绑定
        /// </summary>
        /// <param name="物理键">按物理位置引用的键</param>
        /// <param name="修饰键">要求的修饰键组合，默认不要求</param>
        /// <returns>来源为物理键的绑定</returns>
        public static 输入绑定 物理键绑定(PhysicalKey 物理键, 枚举_修饰键组合 修饰键 = 枚举_修饰键组合.无)
        {
            return new 输入绑定(枚举_输入来源.物理键, 物理键, default, default, 修饰键);
        }

        /// <summary>
        /// 创建鼠标键绑定
        /// </summary>
        /// <param name="鼠标键">中键或右键（左键不可动作化）</param>
        /// <param name="修饰键">要求的修饰键组合，默认不要求</param>
        /// <returns>来源为鼠标键的绑定</returns>
        public static 输入绑定 鼠标键绑定(枚举_鼠标键 鼠标键, 枚举_修饰键组合 修饰键 = 枚举_修饰键组合.无)
        {
            return new 输入绑定(枚举_输入来源.鼠标键, default, 鼠标键, default, 修饰键);
        }

        /// <summary>
        /// 创建滚轮绑定
        /// </summary>
        /// <param name="滚轮方向">向上或向下</param>
        /// <param name="修饰键">要求的修饰键组合，默认不要求</param>
        /// <returns>来源为滚轮的绑定</returns>
        public static 输入绑定 滚轮绑定(枚举_滚轮方向 滚轮方向, 枚举_修饰键组合 修饰键 = 枚举_修饰键组合.无)
        {
            return new 输入绑定(枚举_输入来源.滚轮, default, default, 滚轮方向, 修饰键);
        }

        /// <summary>
        /// 创建指针拖拽绑定：按住该鼠标键移动即产生位移（配合《枚举_触发方式.数值》使用）
        /// <para>只接受中键与右键：左键归控件（列表选择、视口拖拽、文本插入），一旦动作化就会吞掉这些基础交互</para>
        /// </summary>
        /// <param name="键">鼠标键，只能是中键或右键</param>
        /// <param name="修饰键">要求的修饰键组合，默认不要求</param>
        /// <returns>来源为指针拖拽的绑定</returns>
        /// <exception cref="ArgumentException">键不是中键或右键（含强行转型得到的左键值）</exception>
        public static 输入绑定 指针拖拽(枚举_鼠标键 键, 枚举_修饰键组合 修饰键 = 枚举_修饰键组合.无)
        {
            if (键 != 枚举_鼠标键.中键 && 键 != 枚举_鼠标键.右键)
                throw new ArgumentException("指针拖拽只支持鼠标中键与右键：左键归控件（列表选择、视口拖拽、文本插入），动作化会吞掉这些基础交互。", nameof(键));

            return new 输入绑定(枚举_输入来源.指针拖拽, default, 键, default, 修饰键);
        }

        /// <summary>
        /// 转为绑定文本：修饰键在前，键名在后
        /// </summary>
        /// <returns>可用于《本地设置》的绑定文本</returns>
        public string 转文本()
        {
            string 正文 = _来源 switch
            {
                枚举_输入来源.物理键 => _物理键.ToString(),
                枚举_输入来源.鼠标键 => _鼠标键 == 枚举_鼠标键.中键 ? "鼠标中键" : "鼠标右键",
                枚举_输入来源.滚轮 => _滚轮方向 == 枚举_滚轮方向.上 ? "滚轮上" : "滚轮下",
                枚举_输入来源.指针拖拽 => _鼠标键 == 枚举_鼠标键.中键 ? "鼠标中键拖拽" : "鼠标右键拖拽",
                _ => string.Empty,
            };

            string 前缀 = 转修饰键文本(_修饰键);
            return 前缀.Length == 0 ? 正文 : 前缀 + 正文;
        }

        /// <summary>
        /// 尝试解析绑定文本，不抛异常
        /// </summary>
        /// <param name="文本">绑定文本，可为 null</param>
        /// <returns>解析成功返回 true，否则返回 false</returns>
        public static bool 若可解析(string? 文本)
        {
            return 若可解析(文本, out _);
        }

        /// <summary>
        /// 尝试解析绑定文本，不抛异常
        /// </summary>
        /// <param name="文本">绑定文本，可为 null</param>
        /// <param name="绑定">解析结果，失败时为默认值</param>
        /// <returns>解析成功返回 true，否则返回 false</returns>
        public static bool 若可解析(string? 文本, out 输入绑定 绑定)
        {
            绑定 = default;
            if (string.IsNullOrWhiteSpace(文本))
                return false;

            string[] 片段 = 文本.Trim().Split('+');
            枚举_修饰键组合 修饰键 = 枚举_修饰键组合.无;
            for (int 序号 = 0; 序号 < 片段.Length - 1; 序号++)
            {
                枚举_修饰键组合 单项 = 解析修饰键(片段[序号]);
                if (单项 == 枚举_修饰键组合.无 || (修饰键 & 单项) != 0)
                    return false;

                修饰键 |= 单项;
            }

            string 正文 = 片段[^1];
            if (_物理键文本表.TryGetValue(正文, out PhysicalKey 物理键))
            {
                绑定 = 物理键绑定(物理键, 修饰键);
                return true;
            }

            switch (正文)
            {
                case "鼠标中键":
                    绑定 = 鼠标键绑定(枚举_鼠标键.中键, 修饰键);
                    return true;
                case "鼠标右键":
                    绑定 = 鼠标键绑定(枚举_鼠标键.右键, 修饰键);
                    return true;
                case "鼠标中键拖拽":
                    绑定 = 指针拖拽(枚举_鼠标键.中键, 修饰键);
                    return true;
                case "鼠标右键拖拽":
                    绑定 = 指针拖拽(枚举_鼠标键.右键, 修饰键);
                    return true;
                case "滚轮上":
                    绑定 = 滚轮绑定(枚举_滚轮方向.上, 修饰键);
                    return true;
                case "滚轮下":
                    绑定 = 滚轮绑定(枚举_滚轮方向.下, 修饰键);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 解析绑定文本
        /// </summary>
        /// <param name="文本">绑定文本</param>
        /// <returns>解析出的绑定</returns>
        /// <exception cref="FormatException">文本无法解析为绑定</exception>
        public static 输入绑定 解析(string 文本)
        {
            if (!若可解析(文本, out 输入绑定 绑定))
                throw new FormatException($"无法解析的输入绑定文本<{文本}>。");

            return 绑定;
        }

        /// <summary>
        /// 按全部字段比较相等
        /// </summary>
        /// <param name="其他">比较对象</param>
        /// <returns>全部字段相同返回 true</returns>
        public bool Equals(输入绑定 其他)
        {
            return _来源 == 其他._来源
                && _物理键 == 其他._物理键
                && _鼠标键 == 其他._鼠标键
                && _滚轮方向 == 其他._滚轮方向
                && _修饰键 == 其他._修饰键;
        }

        /// <summary>
        /// 按全部字段比较相等
        /// </summary>
        /// <param name="对象">比较对象</param>
        /// <returns>类型与全部字段都相同返回 true</returns>
        public override bool Equals(object? 对象)
        {
            return 对象 is 输入绑定 其他 && Equals(其他);
        }

        /// <summary>
        /// 取哈希码
        /// </summary>
        /// <returns>由全部字段组合而成的哈希码</returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(_来源, _物理键, _鼠标键, _滚轮方向, _修饰键);
        }

        /// <summary>
        /// 转绑定文本，与 <see cref="转文本"/> 一致
        /// </summary>
        /// <returns>绑定文本</returns>
        public override string ToString()
        {
            return 转文本();
        }

        private static Dictionary<string, PhysicalKey> 构建物理键文本表()
        {
            var 表 = new Dictionary<string, PhysicalKey>(StringComparer.Ordinal);
            foreach (PhysicalKey 候选 in Enum.GetValues<PhysicalKey>())
            {
                if (候选 == PhysicalKey.None)
                    continue;

                表[候选.ToString()] = 候选;
            }

            return 表;
        }

        private static string 转修饰键文本(枚举_修饰键组合 修饰键)
        {
            string 前缀 = string.Empty;
            if ((修饰键 & 枚举_修饰键组合.Ctrl) != 0)
                前缀 += "Ctrl+";
            if ((修饰键 & 枚举_修饰键组合.Shift) != 0)
                前缀 += "Shift+";
            if ((修饰键 & 枚举_修饰键组合.Alt) != 0)
                前缀 += "Alt+";
            if ((修饰键 & 枚举_修饰键组合.Meta) != 0)
                前缀 += "Meta+";

            return 前缀;
        }

        private static 枚举_修饰键组合 解析修饰键(string 文本)
        {
            return 文本 switch
            {
                "Ctrl" => 枚举_修饰键组合.Ctrl,
                "Shift" => 枚举_修饰键组合.Shift,
                "Alt" => 枚举_修饰键组合.Alt,
                "Meta" => 枚举_修饰键组合.Meta,
                _ => 枚举_修饰键组合.无,
            };
        }
    }
}
