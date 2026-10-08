using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using NLog;
using _壁纸引擎工具箱.核心.管理器;
using _壁纸引擎工具箱.核心.启动;
using _壁纸引擎工具箱.本地化文本;

namespace _壁纸引擎工具箱.核心.本地化系统
{
    /// <summary>
    /// 本地化管理器
    /// <para>负责当前语言状态、文本查询与语言变更广播</para>
    /// <para>文本按字典懒加载：首次访问某字典时整表载入，切换语言时清空缓存重载</para>
    /// <para>某语言下未翻译的条目会回退到基准语言，并记录警告日志</para>
    /// </summary>
    public sealed class 本地化管理器 : 接口_管理器<本地化管理器>
    {
        /// <summary>
        /// 管理器唯一实例（统一接口锚点与登记句柄）
        /// </summary>
        public static 本地化管理器 实例 { get; } = new();

        private 本地化管理器()
        {
        }

        /// <summary>
        /// 基准语言（来自生成物《本地化文本库.基准语言名称》，即表格语言列首列「中文」）
        /// <para>与 枚举_语言 的一致性由导表期校验保证；解析失败仅可能因生成物被手改，回落默认值并记报错</para>
        /// </summary>
        private static readonly 枚举_语言 基准语言 = 解析基准语言();

        private static readonly Dictionary<string, Dictionary<string, string>> _已加载字典 = new();
        private static readonly Dictionary<string, Dictionary<string, string>> _基准语言字典 = new();
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();
        private static bool _若初始化完成;

        /// <summary>
        /// 当前语言
        /// </summary>
        public static 枚举_语言 当前语言 { get; private set; } = 基准语言;

        /// <summary>
        /// 当前语言对应的区域（日期、数字等格式化使用；见《本地化系统》主题与区域联动）
        /// </summary>
        public static CultureInfo 当前区域 => 语言区域.获取(当前语言);

        /// <summary>
        /// 基准语言对应的区域（供主题内置文案等"不支持当前语言时回退基准语言"的场景使用）
        /// </summary>
        public static CultureInfo 基准区域 => 语言区域.获取(基准语言);

        /// <summary>
        /// 当语言更新后事件
        /// <para>初始化完成时触发一次，此后每次切换语言触发</para>
        /// <para>订阅者必须与退订配对（如控件的 OnAttachedToVisualTree / OnDetachedFromVisualTree），否则静态事件会长期持有引用导致内存泄漏</para>
        /// </summary>
        public static 事件<枚举_语言> 当语言更新后事件 { get; } = new();

        /// <summary>
        /// 取可观察文本：语言切换时自动推送新值（供 XAML 流绑定与《本地化》标记扩展使用）
        /// <para>订阅即刻回放当前文本；无订阅者时自动退订《当语言更新后事件》，不长期持有引用</para>
        /// </summary>
        /// <param name="文本标识">完整文本标识，格式为「字典名:文本标识」</param>
        /// <returns>可观察文本</returns>
        public static IObservable<string?> 可观察文本(string 文本标识)
        {
            return new 可观察文本(() => 获取本地化文本(文本标识));
        }

        /// <summary>
        /// 取可观察文本（带插值参数：语言切换时按新语言重新插值）
        /// </summary>
        /// <param name="文本标识">完整文本标识，格式为「字典名:文本标识」</param>
        /// <param name="参数">插值参数</param>
        /// <returns>可观察文本</returns>
        public static IObservable<string?> 可观察文本(string 文本标识, params object[] 参数)
        {
            return new 可观察文本(() => 获取本地化文本(文本标识, 参数));
        }

        /// <summary>
        /// 取可观察文本（自定义取值：语言切换时按新语言重新取值）
        /// </summary>
        /// <param name="取值">取值委托（每次语言变更后重新调用）</param>
        /// <returns>可观察文本</returns>
        public static IObservable<string?> 可观察文本(Func<string?> 取值)
        {
            return new 可观察文本(取值);
        }

        /// <summary>登记启动步骤（模块初始化时执行）</summary>
        [ModuleInitializer]
        internal static void 注册启动步骤()
        {
            启动系统.注册管理器<本地化管理器>();
        }

        #region 管理器统一接口
        /// <summary>管理器名称（启动清单与日志展示用）</summary>
        public string 名称 => "本地化";

        /// <summary>启动层级：越小越先（同层视为互不依赖）</summary>
        public int 启动层级 => 10;

        /// <summary>是否已完成初始化</summary>
        public bool 若初始化完成 => _若初始化完成;

        /// <summary>初始化（同步加载的异步形态：完成后返回已完成任务）</summary>
        public Task 初始化_异步()
        {
            初始化();
            return Task.CompletedTask;
        }
        #endregion 管理器统一接口

        /// <summary>
        /// 初始化本地化管理器
        /// <para>文本库为生成的 C# 代码，加载是纯内存操作，故本方法为同步</para>
        /// </summary>
        public static void 初始化()
        {
            日志.记录($"开始初始化本地化管理器，当前语言<{当前语言}>。");

            _已加载字典.Clear();
            _基准语言字典.Clear();

            _若初始化完成 = true;
            日志.记录("本地化管理器初始化完成。");
            当语言更新后事件.触发(当前语言);
        }

        /// <summary>
        /// 切换语言
        /// <para>切换后清空当前语言字典缓存，下次访问时按新语言重新载入</para>
        /// </summary>
        /// <param name="要切换的语言">目标语言</param>
        public static void 切换语言(枚举_语言 要切换的语言)
        {
            if (当前语言 == 要切换的语言)
            {
                日志.警告($"切换语言失败！当前语言就是<{当前语言}>。");
                return;
            }

            日志.记录($"开始将当前语言切换为<{要切换的语言}>。");

            当前语言 = 要切换的语言;
            _已加载字典.Clear();

            日志.记录($"当前语言已切换为<{当前语言}>。");
            当语言更新后事件.触发(当前语言);
        }

        /// <summary>
        /// 按键获取当前语言的文本
        /// </summary>
        /// <param name="文本标识">完整文本标识，格式为「字典名:文本标识」</param>
        /// <returns>对应文本；当前语言未翻译时回退基准语言；彻底获取失败时返回错误占位文本并记录报错日志</returns>
        public static string 获取本地化文本(string 文本标识)
        {
            string 占位文本 = 生成错误占位(文本标识);

            if (string.IsNullOrWhiteSpace(文本标识))
            {
                日志.报错("文本标识为空！");
                return 占位文本;
            }

            int 分隔位置 = 文本标识.IndexOf(':');
            if (分隔位置 <= 0)
            {
                日志.报错($"文本标识<{文本标识}>格式非法！应为「字典名:文本标识」。");
                return 占位文本;
            }

            string 字典名 = 文本标识[..分隔位置];

            if (!_已加载字典.TryGetValue(字典名, out var 文本字典) || 文本字典 == null)
            {
                if (!加载文本字典(字典名))
                    return 占位文本;

                文本字典 = _已加载字典[字典名];
            }

            if (文本字典.TryGetValue(文本标识, out string? 文本))
                return 文本;

            if (当前语言 != 基准语言)
            {
                string? 基准文本 = 获取基准语言文本(字典名, 文本标识);
                if (基准文本 != null)
                {
                    日志.警告($"文本标识<{文本标识}>在<{当前语言}>下未翻译，已回退到<{基准语言}>。");
                    return 基准文本;
                }
            }

            日志.报错($"文本标识<{文本标识}>不存在对应文本！");
            return 占位文本;
        }

        /// <summary>
        /// 按键获取当前语言的文本并做占位符插值
        /// <para>占位符遵循 string.Format 规则（{0} {1}），各语言可自由调整顺序；参数不匹配时警告并返回原文</para>
        /// <para>参数可以是《词条引用》：解析时先按当前语言取子词条文本（可再嵌套）再统一插值，语言切换后整句一致更新</para>
        /// </summary>
        /// <param name="文本标识">完整文本标识，格式为「字典名:文本标识」</param>
        /// <param name="参数">插值参数（普通值或《词条引用》）</param>
        public static string 获取本地化文本(string 文本标识, params object[] 参数)
        {
            string 文本 = 获取本地化文本(文本标识);

            if (参数 == null || 参数.Length == 0)
                return 文本;

            try
            {
                if (数组含词条引用(参数))
                    参数 = 解析词条引用(参数, 0, new HashSet<string> { 文本标识 });

                return string.Format(文本, 参数);
            }
            catch (FormatException)
            {
                日志.警告($"本地化文本<{文本标识}>格式化失败！占位符与参数数量不匹配，已返回原文。");
                return 文本;
            }
        }

        /// <summary>
        /// 词条引用解析的最大嵌套层数（超出视为过深或成环，返回错误占位）
        /// </summary>
        private const int 最大引用深度 = 8;

        /// <summary>
        /// 参数数组中是否含《词条引用》
        /// </summary>
        /// <param name="参数">参数数组</param>
        private static bool 数组含词条引用(object[] 参数)
        {
            foreach (object 项 in 参数)
            {
                if (项 is 词条引用)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 把参数数组中的《词条引用》逐个解析为文本
        /// <para>返回新数组、不改动入参——入参数组可能被《可观察文本》长期捕获复用；解析失败 / 成环 / 超过深度上限时以错误占位替换，不抛异常</para>
        /// </summary>
        /// <param name="参数">原始参数数组</param>
        /// <param name="深度">当前解析深度（顶层为 0）</param>
        /// <param name="链">当前解析链上的文本标识（用于成环检测）</param>
        private static object[] 解析词条引用(object[] 参数, int 深度, HashSet<string> 链)
        {
            var 结果 = (object[])参数.Clone();

            for (int 序号 = 0; 序号 < 结果.Length; 序号++)
            {
                if (结果[序号] is not 词条引用 引用)
                    continue;

                if (深度 >= 最大引用深度)
                {
                    日志.报错($"词条引用嵌套超过{最大引用深度}层！文本标识<{引用.文本标识}>已停止解析，返回错误占位。");
                    结果[序号] = 生成错误占位(引用.文本标识);
                    continue;
                }

                if (!链.Add(引用.文本标识))
                {
                    日志.报错($"词条引用成环！文本标识<{引用.文本标识}>在当前解析链上重复出现，返回错误占位。");
                    结果[序号] = 生成错误占位(引用.文本标识);
                    continue;
                }

                try
                {
                    结果[序号] = 解析子文本(引用, 深度, 链);
                }
                finally
                {
                    链.Remove(引用.文本标识);
                }
            }

            return 结果;
        }

        /// <summary>
        /// 解析单个《词条引用》：先取子词条文本；子词条自带参数时递归解析后插值
        /// </summary>
        /// <param name="引用">词条引用</param>
        /// <param name="深度">当前解析深度</param>
        /// <param name="链">当前解析链上的文本标识（用于成环检测）</param>
        private static string 解析子文本(词条引用 引用, int 深度, HashSet<string> 链)
        {
            string 子文本 = 获取本地化文本(引用.文本标识);

            object[]? 子参数 = 引用.参数;
            if (子参数 == null || 子参数.Length == 0)
                return 子文本;

            if (数组含词条引用(子参数))
                子参数 = 解析词条引用(子参数, 深度 + 1, 链);

            try
            {
                return string.Format(子文本, 子参数);
            }
            catch (FormatException)
            {
                日志.警告($"本地化文本<{引用.文本标识}>格式化失败！占位符与参数数量不匹配，已返回原文。");
                return 子文本;
            }
        }

        /// <summary>
        /// 生成获取失败的错误占位文本
        /// </summary>
        /// <param name="文本标识">完整文本标识</param>
        private static string 生成错误占位(string 文本标识) => $"_错误:<{文本标识}>获取失败_";

        /// <summary>
        /// 从生成物《本地化文本库.基准语言名称》解析基准语言
        /// </summary>
        private static 枚举_语言 解析基准语言()
        {
            if (Enum.TryParse<枚举_语言>(本地化文本库.基准语言名称, out var 语言))
                return 语言;

            LogManager.GetCurrentClassLogger().报错($"生成物中的基准语言名称<{本地化文本库.基准语言名称}>不是有效的 枚举_语言 成员，已回落到默认值<{default(枚举_语言)}>。");
            return default;
        }

        /// <summary>
        /// 按字典名载入当前语言的文本字典
        /// </summary>
        /// <param name="字典名">字典名，对应表格文件名</param>
        /// <returns>是否载入成功</returns>
        private static bool 加载文本字典(string 字典名)
        {
            日志.记录($"开始加载文本字典<{字典名}>。");

            _已加载字典.Remove(字典名);

            var 文本字典 = 本地化文本库.获取本地化文本字典(当前语言.ToString(), 字典名);
            if (文本字典 != null)
            {
                _已加载字典.Add(字典名, 文本字典);
                日志.记录($"文本字典<{字典名}>加载完成。");
                return true;
            }

            日志.警告($"文本字典<{字典名}>在<{当前语言}>下加载失败！获取对象为空。");
            return false;
        }

        /// <summary>
        /// 获取基准语言下的文本（带缓存）
        /// </summary>
        private static string? 获取基准语言文本(string 字典名, string 文本标识)
        {
            if (!_基准语言字典.TryGetValue(字典名, out var 文本字典) || 文本字典 == null)
            {
                var 载入结果 = 本地化文本库.获取本地化文本字典(基准语言.ToString(), 字典名);
                if (载入结果 == null)
                    return null;

                _基准语言字典[字典名] = 载入结果;
                文本字典 = 载入结果;
            }

            return 文本字典.TryGetValue(文本标识, out string? 文本) ? 文本 : null;
        }
    }
}
