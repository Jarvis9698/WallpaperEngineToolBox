using System;
using Avalonia;
using Avalonia.Controls;
using NLog;
using _壁纸引擎工具箱.核心;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 输入条件：动作在本次输入中是否生效的判定，挂在《输入动作.条件》上
    /// <para>不可变：<see cref="且"/><see cref="或"/><see cref="非"/> 都返回新实例，原实例不受影响，可安全共享与重复组合</para>
    /// <para>求值时机在让位判定之后、优先级裁决之前；不成立时该候选动作被跳过，事件不被消费</para>
    /// <para>谓词抛异常时按不成立处理并记 NLog 警告，绝不把异常抛给输入层</para>
    /// <para>谓词可拿到《输入条件上下文》（归属元素与指针位置），据此判断「只在某个区域内生效」：<see cref="当指针在(Visual, string?)"/> 与 <see cref="当焦点在(Visual, string?)"/></para>
    /// <para>现成积木：<see cref="当焦点不在文本输入区(string?)"/> 与 <see cref="当焦点在文本输入区(string?)"/>，判定口径与让位规则完全相同</para>
    /// </summary>
    public sealed class 输入条件
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        private readonly Func<输入条件上下文, bool> _谓词;
        private readonly string _描述;

        private 输入条件(Func<输入条件上下文, bool> 谓词, string 描述)
        {
            _谓词 = 谓词;
            _描述 = 描述;
        }

        /// <summary>
        /// 条件的可读描述（日志与帮助面板展示用）
        /// </summary>
        public string 描述 => _描述;

        /// <summary>
        /// 创建条件：谓词拿到本次输入的条件上下文，返回 true 时动作生效
        /// </summary>
        /// <param name="谓词">判定函数，不可为空</param>
        /// <param name="描述">条件的可读描述，为空时回落为「未命名条件」</param>
        /// <returns>条件实例</returns>
        /// <exception cref="ArgumentNullException">谓词为 null</exception>
        public static 输入条件 当(Func<输入条件上下文, bool> 谓词, string? 描述 = null)
        {
            ArgumentNullException.ThrowIfNull(谓词);

            return new 输入条件(谓词, 取描述(描述));
        }

        /// <summary>
        /// 创建条件：谓词不关心输入上下文，返回 true 时动作生效（等价于忽略上下文的重载）
        /// </summary>
        /// <param name="谓词">判定函数，不可为空</param>
        /// <param name="描述">条件的可读描述，为空时回落为「未命名条件」</param>
        /// <returns>条件实例</returns>
        /// <exception cref="ArgumentNullException">谓词为 null</exception>
        public static 输入条件 当(Func<bool> 谓词, string? 描述 = null)
        {
            ArgumentNullException.ThrowIfNull(谓词);

            return 当(_ => 谓词(), 描述);
        }

        /// <summary>
        /// 创建区域条件：指针落在该控件内才生效
        /// <para>归属元素（指针事件的事件命中元素）在该控件子树内，或指针位置落在该控件的布局矩形内，即成立</para>
        /// <para>键盘事件没有指针位置，退化为「归属元素（焦点元素）在该控件子树内」</para>
        /// </summary>
        /// <param name="区域">区域控件，不可为空</param>
        /// <param name="描述">条件的可读描述，为空时回落为「指针在区域内」</param>
        /// <returns>条件实例</returns>
        /// <exception cref="ArgumentNullException">区域为 null</exception>
        public static 输入条件 当指针在(Visual 区域, string? 描述 = null)
        {
            ArgumentNullException.ThrowIfNull(区域);

            return 当指针在(() => 区域, 描述);
        }

        /// <summary>
        /// 创建区域条件：区域控件在条件创建之后才就位（视图加载时才拿到的控件）时用这个重载
        /// </summary>
        /// <param name="取区域">取区域控件的函数，返回 null 时条件不成立；不可为空</param>
        /// <param name="描述">条件的可读描述，为空时回落为「指针在区域内」</param>
        /// <returns>条件实例</returns>
        /// <exception cref="ArgumentNullException">取区域为 null</exception>
        public static 输入条件 当指针在(Func<Visual?> 取区域, string? 描述 = null)
        {
            ArgumentNullException.ThrowIfNull(取区域);

            return new 输入条件(上下文 => 若指针在区域(上下文, 取区域()), 取描述(描述, "指针在区域内"));
        }

        /// <summary>
        /// 创建区域条件：焦点落在该控件内才生效（键盘事件没有指针位置，只判归属元素）
        /// </summary>
        /// <param name="区域">区域控件，不可为空</param>
        /// <param name="描述">条件的可读描述，为空时回落为「焦点在区域内」</param>
        /// <returns>条件实例</returns>
        /// <exception cref="ArgumentNullException">区域为 null</exception>
        public static 输入条件 当焦点在(Visual 区域, string? 描述 = null)
        {
            ArgumentNullException.ThrowIfNull(区域);

            return new 输入条件(上下文 => 控件子树.若在子树内(上下文.归属元素, 区域), 取描述(描述, "焦点在区域内"));
        }

        /// <summary>
        /// 创建文本输入条件：焦点不在文本输入区时生效（判定口径与让位规则一致，见《输入管理器.若为文本输入区》）
        /// <para>文本输入区＝内置文本控件（TextBox / SelectableTextBlock / AutoCompleteBox / 可编辑 ComboBox）或《输入管理器.注册文本输入判定》登记的自定义判定命中的元素</para>
        /// <para>条件不成立时只跳过本动作，同键的其它候选动作照常裁决，因此比「让位」更适合「同一按键在输入框内外做不同的事」</para>
        /// </summary>
        /// <param name="描述">条件的可读描述，为空时回落为「焦点不在文本输入区」</param>
        /// <returns>条件实例</returns>
        public static 输入条件 当焦点不在文本输入区(string? 描述 = null)
        {
            return 当(上下文 => !输入管理器.若为文本输入区(上下文.归属元素), 描述 ?? "焦点不在文本输入区");
        }

        /// <summary>
        /// 创建文本输入条件：焦点在文本输入区时生效（与《当焦点不在文本输入区》对称，用于「只在输入框里生效」的场景）
        /// </summary>
        /// <param name="描述">条件的可读描述，为空时回落为「焦点在文本输入区」</param>
        /// <returns>条件实例</returns>
        public static 输入条件 当焦点在文本输入区(string? 描述 = null)
        {
            return 当(上下文 => 输入管理器.若为文本输入区(上下文.归属元素), 描述 ?? "焦点在文本输入区");
        }

        /// <summary>
        /// 组合：两者都成立才成立（短路求值）
        /// </summary>
        /// <param name="其他">另一个条件</param>
        /// <returns>新的组合条件</returns>
        /// <exception cref="ArgumentNullException">其他为 null</exception>
        public 输入条件 且(输入条件 其他)
        {
            ArgumentNullException.ThrowIfNull(其他);

            return new 输入条件(上下文 => _谓词(上下文) && 其他._谓词(上下文), $"（{_描述} 且 {其他._描述}）");
        }

        /// <summary>
        /// 组合：任一成立即成立（短路求值）
        /// </summary>
        /// <param name="其他">另一个条件</param>
        /// <returns>新的组合条件</returns>
        /// <exception cref="ArgumentNullException">其他为 null</exception>
        public 输入条件 或(输入条件 其他)
        {
            ArgumentNullException.ThrowIfNull(其他);

            return new 输入条件(上下文 => _谓词(上下文) || 其他._谓词(上下文), $"（{_描述} 或 {其他._描述}）");
        }

        /// <summary>
        /// 组合：取反
        /// </summary>
        /// <returns>新的组合条件</returns>
        public 输入条件 非()
        {
            return new 输入条件(上下文 => !_谓词(上下文), $"非（{_描述}）");
        }

        /// <summary>
        /// 求值：没有输入上下文可取（例如面板上展示条件是否成立），按「归属元素为空、指针位置无效」求值
        /// </summary>
        /// <returns>条件是否成立</returns>
        internal bool 若成立()
        {
            return 若成立(default(输入条件上下文));
        }

        /// <summary>
        /// 求值：谓词异常时按不成立处理并记警告
        /// </summary>
        /// <param name="上下文">本次输入的条件上下文</param>
        /// <returns>条件是否成立</returns>
        internal bool 若成立(输入条件上下文 上下文)
        {
            try
            {
                return _谓词(上下文);
            }
            catch (Exception 异常)
            {
                日志.警告($"输入条件<{_描述}>的谓词抛出异常，已按不成立处理，异常信息如下:\n{异常}");
                return false;
            }
        }

        private static string 取描述(string? 描述, string 缺省描述 = "未命名条件")
        {
            return string.IsNullOrWhiteSpace(描述) ? 缺省描述 : 描述;
        }

        /// <summary>
        /// 区域判定：归属元素在子树内即成立；否则再看指针位置是否落在布局矩形内
        /// </summary>
        private static bool 若指针在区域(输入条件上下文 上下文, Visual? 区域)
        {
            if (区域 == null)
                return false;

            if (控件子树.若在子树内(上下文.归属元素, 区域))
                return true;

            return 上下文.若指针位置有效 && 若指针落在布局矩形内(上下文, 区域);
        }

        /// <summary>
        /// 布局矩形命中：把区域左上角换算到指针位置所在的坐标系（顶层），再与区域尺寸组成矩形做包含判定
        /// </summary>
        private static bool 若指针落在布局矩形内(输入条件上下文 上下文, Visual 区域)
        {
            Visual? 参照 = 上下文.归属元素 is { } 当前归属 ? TopLevel.GetTopLevel(当前归属) : null;
            参照 ??= TopLevel.GetTopLevel(区域);

            Point 左上;

            if (参照 == null || ReferenceEquals(参照, 区域))
                左上 = new Point(0d, 0d);
            else if (区域.TranslatePoint(new Point(0d, 0d), 参照) is { } 偏移)
                左上 = 偏移;
            else
                return false;

            return new Rect(左上, 区域.Bounds.Size).Contains(上下文.指针位置);
        }
    }
}
