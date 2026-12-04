using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;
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
    /// <para>并发契约：<see cref="获取本地化文本(string)"/> 与《可观察文本》可从任意线程调用；《初始化》与《切换语言》是界面线程入口，
    /// 在非界面线程调用时排队到界面线程执行且不同步等待。字典引用表的增删由《字典锁》保护，内层文本字典一经载入即只读共享
    /// （工厂每次返回新实例，从不原地修改），因此在任意线程读文本与在界面线程切换语言并发时既不抛异常，也读不到被清空失效的半成品引用</para>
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

        /// <summary>
        /// 字典引用表锁：保护《已加载字典》《基准语言字典》的增删与《当前语言》的读写
        /// <para>锁内只做查表、载入（生成物工厂为纯内存创建）与字典载入日志，绝不回调《当语言更新后事件》的订阅者</para>
        /// </summary>
        private static readonly object _字典锁 = new();

        /// <summary>当前语言的文本字典缓存（字典名 → 文本字典；切换语言时整体清空重载）</summary>
        private static readonly Dictionary<string, Dictionary<string, string>> _已加载字典 = new();

        /// <summary>基准语言的文本字典缓存（字典名 → 文本字典；仅《初始化》时清空）</summary>
        private static readonly Dictionary<string, Dictionary<string, string>> _基准语言字典 = new();

        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        /// <summary>是否已完成初始化（界面线程写、任意线程读）</summary>
        private static volatile bool _若初始化完成;

        /// <summary>
        /// 当前语言
        /// <para>任意线程可读，写入只发生在界面线程（在《字典锁》内完成），因此不会读到切换的一半</para>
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

        /// <summary>
        /// 是否已完成初始化
        /// <para>可从任意线程读取；《初始化》在非界面线程被调用时会排队执行，排队期间本属性仍为 false</para>
        /// </summary>
        public bool 若初始化完成 => _若初始化完成;

        /// <summary>
        /// 初始化（同步加载的异步形态：完成后返回已完成任务）
        /// <para>本方法自身不做线程切换，线程语义完全由《初始化》决定：在非界面线程调用时同样立即返回已完成任务，
        /// 实际初始化排在界面线程队首，等待本任务结束并不代表初始化已经完成</para>
        /// </summary>
        public Task 初始化_异步()
        {
            初始化();
            return Task.CompletedTask;
        }
        #endregion 管理器统一接口

        /// <summary>
        /// 把操作切到界面线程执行：已在界面线程则原地执行，否则投递到界面线程队列
        /// <para>只投递、不同步等待，避免在界面线程上等锁造成死锁</para>
        /// <para>Avalonia 尚未初始化时原地执行：此时界面订阅者还不存在，漏不掉这次调用；更重要的是提前在非界面线程上取
        /// Dispatcher.UIThread 会把它绑到那个线程上，之后 Avalonia 启动会在 VerifyAccess 上直接抛异常</para>
        /// </summary>
        /// <param name="操作">要在界面线程执行的操作</param>
        /// <param name="操作名称">操作名称（进日志）</param>
        private static void 在界面线程执行(Action 操作, string 操作名称)
        {
            if (若为界面线程())
            {
                操作();
                return;
            }

            日志.警告($"<{操作名称}>的调用来自非界面线程，已切到界面线程排队执行（不等待完成）。");
            Dispatcher.UIThread.Post(操作);
        }

        /// <summary>
        /// 当前调用是否可以直接原地执行（Avalonia 尚未初始化时视为可以）
        /// </summary>
        private static bool 若为界面线程()
        {
            if (Application.Current == null)
                return true;

            return Dispatcher.UIThread.CheckAccess();
        }

        /// <summary>
        /// 初始化本地化管理器
        /// <para>文本库为生成的 C# 代码，加载是纯内存操作，故本方法为同步</para>
        /// <para>界面线程入口：在界面线程调用时原地执行；在非界面线程调用时投递到界面线程排队并立即返回（不同步等待，
        /// 排队期间《若初始化完成》仍为 false、《当语言更新后事件》尚未触发）</para>
        /// </summary>
        public static void 初始化()
        {
            在界面线程执行(执行初始化, nameof(初始化));
        }

        /// <summary>
        /// 初始化的实际动作（只允许在界面线程上执行）
        /// </summary>
        private static void 执行初始化()
        {
            日志.记录($"开始初始化本地化管理器，当前语言<{当前语言}>。");

            枚举_语言 语言快照;

            lock (_字典锁)
            {
                _已加载字典.Clear();
                _基准语言字典.Clear();
                _若初始化完成 = true;
                语言快照 = 当前语言;
            }

            日志.记录("本地化管理器初始化完成。");
            当语言更新后事件.触发(语言快照);
        }

        /// <summary>
        /// 切换语言
        /// <para>切换后清空当前语言字典缓存，下次访问时按新语言重新载入</para>
        /// <para>界面线程入口：在界面线程调用时原地执行；在非界面线程调用时投递到界面线程排队并立即返回——
        /// 同步 API 在非界面线程上的语义是「排队执行」，返回时《当前语言》可能尚未改变，也无法从这里拿到执行结果</para>
        /// </summary>
        /// <param name="要切换的语言">目标语言</param>
        public static void 切换语言(枚举_语言 要切换的语言)
        {
            在界面线程执行(() => 执行切换语言(要切换的语言), nameof(切换语言));
        }

        /// <summary>
        /// 切换语言的实际动作（只允许在界面线程上执行）
        /// </summary>
        /// <param name="要切换的语言">目标语言</param>
        private static void 执行切换语言(枚举_语言 要切换的语言)
        {
            枚举_语言 切换前语言;

            lock (_字典锁)
            {
                切换前语言 = 当前语言;

                if (切换前语言 != 要切换的语言)
                {
                    当前语言 = 要切换的语言;
                    _已加载字典.Clear();
                }
            }

            if (切换前语言 == 要切换的语言)
            {
                日志.警告($"切换语言失败！当前语言就是<{切换前语言}>。");
                return;
            }

            日志.记录($"当前语言已由<{切换前语言}>切换为<{要切换的语言}>。");
            当语言更新后事件.触发(要切换的语言);
        }

        /// <summary>
        /// 按键获取当前语言的文本
        /// <para>可从任意线程调用：与界面线程上的《初始化》《切换语言》并发时不会抛异常，也不会返回只写了一半的文本</para>
        /// <para>取到的语言与字典来自同一次加锁，因此回退判断所用的语言必定与所用的字典属于同一代缓存</para>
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

            if (!若取文本字典(字典名, out var 文本字典, out var 语言快照))
                return 占位文本;

            if (文本字典.TryGetValue(文本标识, out string? 文本))
                return 文本;

            if (语言快照 != 基准语言)
            {
                string? 基准文本 = 获取基准语言文本(字典名, 文本标识);
                if (基准文本 != null)
                {
                    日志.警告($"文本标识<{文本标识}>在<{语言快照}>下未翻译，已回退到<{基准语言}>。");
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
        /// 取当前语言下的文本字典（未载入时整表载入）
        /// <para>语言快照与字典取自同一次加锁：读到的要么是切换前的语言配旧字典，要么是切换后的语言配新字典，
        /// 不会出现「新语言配旧字典」这种串味的组合</para>
        /// <para>载入失败只记警告并返回 false，由调用方按占位文本处理</para>
        /// </summary>
        /// <param name="字典名">字典名，对应表格文件名</param>
        /// <param name="文本字典">取到的文本字典（返回 true 时非空）</param>
        /// <param name="语言快照">与文本字典同一次加锁读到的当前语言</param>
        /// <returns>是否取到文本字典</returns>
        private static bool 若取文本字典(string 字典名,
            [NotNullWhen(true)] out Dictionary<string, string>? 文本字典, out 枚举_语言 语言快照)
        {
            lock (_字典锁)
            {
                语言快照 = 当前语言;

                if (_已加载字典.TryGetValue(字典名, out 文本字典) && 文本字典 != null)
                    return true;

                日志.记录($"开始加载文本字典<{字典名}>。");

                文本字典 = 本地化文本库.获取本地化文本字典(语言快照.ToString(), 字典名);
                if (文本字典 == null)
                {
                    日志.警告($"文本字典<{字典名}>在<{语言快照}>下加载失败！获取对象为空。");
                    return false;
                }

                _已加载字典[字典名] = 文本字典;
                日志.记录($"文本字典<{字典名}>加载完成。");
                return true;
            }
        }

        /// <summary>
        /// 获取基准语言下的文本（带缓存）
        /// <para>可从任意线程调用：内层文本字典载入后只读，缓存里存的只是一个引用，
        /// 因此《初始化》清空缓存也不会让其他线程已取到的引用失效</para>
        /// </summary>
        /// <param name="字典名">字典名，对应表格文件名</param>
        /// <param name="文本标识">完整文本标识</param>
        /// <returns>基准语言下的文本；基准语言也没有该词条时返回 null</returns>
        private static string? 获取基准语言文本(string 字典名, string 文本标识)
        {
            Dictionary<string, string>? 文本字典;

            lock (_字典锁)
            {
                if (!_基准语言字典.TryGetValue(字典名, out 文本字典) || 文本字典 == null)
                {
                    文本字典 = 本地化文本库.获取本地化文本字典(基准语言.ToString(), 字典名);
                    if (文本字典 == null)
                        return null;

                    _基准语言字典[字典名] = 文本字典;
                }
            }

            return 文本字典.TryGetValue(文本标识, out string? 文本) ? 文本 : null;
        }
    }
}
