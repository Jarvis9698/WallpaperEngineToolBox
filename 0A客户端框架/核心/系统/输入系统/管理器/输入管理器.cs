using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using NLog;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.管理器;
using _壁纸引擎工具箱.核心.本地设置系统;
using _壁纸引擎工具箱.核心.启动;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 输入管理器：动作化输入的唯一入口（上下文注册与激活、TopLevel 拦截、事件、状态、阻断、改绑）
    /// <para>红线：这是附加的动作层，不是输入劫持层 —— 只有「动作命中 且 未阻断 且 未让位」才把事件标记为已处理，
    /// 让位一律不消费，控件（文本输入、列表导航、框架自身的选项控件）输入照常</para>
    /// <para>滚轮例外：默认只观察不消费（动作照常触发，页面照常滚动），要独占滚轮须由动作的《若消费滚轮》显式声明</para>
    /// <para>阻断的语义是「让范围内的输入无效」：落在阻断范围内的输入既不触发动作，也被标记为已处理（界面滚动、按钮、输入框都不响应）；
    /// 范围可按控件子树限定（全部 / 范围内 / 范围外），多个令牌取并集，捕获态优先于阻断</para>
    /// <para>按键路径 O(1)：命中索引按（来源, 键值, 修饰键）分桶，上下文变动与改绑后整体重建</para>
    /// <para>序列动作（2–3 段复合快捷键）走独立的首段索引：首段命中即消费并进入等待、起超时计时器，末段命中才触发；
    /// 等待期间按到别的键会清空等待并把该键重放给常规匹配；超时、Esc、阻断、捕获、卸载、失焦、重置与上下文切换都清空等待</para>
    /// <para>指针拖拽动作（绑定来源《指针拖拽》）在按下、移动与抬起三个时刻给出相位与位移：
    /// 管理器在 Tunnel 阶段跟踪 PointerMoved 记录最近指针位置（顶层坐标系），位移取两次位置的差</para>
    /// <para>输入作用域（《推入作用域》）是一层共享范围、作用于所有动作：存在作用域时，归属元素（指针取事件命中元素、键盘取焦点元素）
    /// 不落在任一作用域的子树内就不触发动作、也不消费事件；多层取并集，每层按《枚举_作用域范围》只约束指针或只约束键盘</para>
    /// <para>模式组（《输入上下文.模式组》）是同组互斥：同一模式组内同一时刻只允许一个上下文活动，推入同组的新上下文即替换旧的同组层
    /// （栈深不增加，被替换层的令牌再释放无副作用）；不同组与不参与分组的上下文照常叠加</para>
    /// <para>判定顺序（钉死）：捕获 → 序列推进 → 阻断 → 作用域 → 索引命中（序列首段优先）→ 让位 → 条件 → 优先级裁决 → 触发；
    /// 作用域、让位与条件不成立都不消费事件，优先级裁决按「优先级降序 + 注册序号升序」即同优先级先注册者优先</para>
    /// <para>让位按候选逐个判定：穿过一个候选不影响同键的其它候选，整条命中链都让位才不触发、才把按键交还控件</para>
    /// <para>焦点导航：动作标识属于《导航动作集》时，触发后按方向自动调用《移动焦点》（首次《注册上下文》或《初始化》时订阅一次，
    /// 重置不影响该订阅）；业务只注册动作并绑键，导航动作默认无绑定，Tab 不被隐式抢</para>
    /// <para>绑定落在《本地设置.输入绑定》：管理器自身不落盘，由接线方通过 设置保存委托 接入保存动作</para>
    /// <para>线程约束：所有公开入口（注册 / 激活 / 推入 / 弹出 / 改绑 / 安装 / 卸载 / 重置 / 推入阻断 / 推入作用域 /
    /// 推入捕获 / 移动焦点）都必须在 UI 线程调用；拦截处理与长按、序列计时器回调同样在 UI 线程上执行。
    /// 后台线程调用会与输入处理并发，而上下文表、动作表、命中索引、按住集合等静态集合都不是线程安全的，
    /// 因此本类不加锁、不做线程调度，这条约束由调用方保证</para>
    /// </summary>
    public sealed class 输入管理器 : 接口_管理器<输入管理器>
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        private static readonly Dictionary<string, 输入上下文> _上下文表 = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, int> _上下文注册序号表 = new(StringComparer.Ordinal);
        private static readonly List<string> _活动上下文标识表 = new();
        private static readonly Dictionary<string, 输入动作> _动作表 = new(StringComparer.Ordinal);
        private static readonly HashSet<按键位置> _按住键集 = new();
        private static readonly List<按住动作> _按住动作表 = new();
        private static readonly List<输入阻断> _阻断栈 = new();
        private static readonly List<输入作用域> _作用域栈 = new();
        private static readonly List<Func<object?, bool>> _文本输入判定表 = new();
        private static readonly List<捕获层> _捕获栈 = new();
        private static readonly List<上下文层> _上下文栈 = new();
        private static readonly HashSet<TopLevel> _已安装顶层 = new();

        private static readonly EventHandler<KeyEventArgs> _按键按下处理 = 当按键按下;
        private static readonly EventHandler<KeyEventArgs> _按键抬起处理 = 当按键抬起;
        private static readonly EventHandler<PointerPressedEventArgs> _指针按下处理 = 当指针按下;
        private static readonly EventHandler<PointerReleasedEventArgs> _指针抬起处理 = 当指针抬起;
        private static readonly EventHandler<PointerEventArgs> _指针移动处理 = 当指针移动;
        private static readonly EventHandler<PointerWheelEventArgs> _滚轮处理 = 当滚轮变化;
        private static readonly EventHandler _窗口失活处理 = 当窗口失活;

        private static Dictionary<输入键, List<动作条目>> _索引 = new();
        private static Dictionary<输入键, List<动作条目>> _序列首段索引 = new();
        private static 序列等待? _序列等待;
        private static 按住动作? _拖拽记录;
        private static Point? _最近指针位置;
        /// <summary>
        /// 绑定字典：每次直读《本地设置管理器.当前本地设置.输入绑定》，不持有对象引用
        /// <para>不要缓存：《本地设置管理器.重置设置_异步()》会替换《当前本地设置》实例，
        /// 缓存对象引用会让改绑写进旧字典（重启即丢）</para>
        /// </summary>
        private static IDictionary<string, string> 绑定字典 => 本地设置管理器.当前本地设置.输入绑定;
        private static Action? _保存委托;
        private static bool _若初始化完成;
        private static bool _若已订阅导航分发;
        private static string _当前上下文标识 = string.Empty;
        private static 枚举_冲突策略 _冲突策略 = 枚举_冲突策略.拒绝;
        private static int _上下文注册计数;

        private 输入管理器()
        {
        }

        /// <summary>
        /// 管理器唯一实例（统一接口锚点与登记句柄）
        /// </summary>
        public static 输入管理器 实例 { get; } = new 输入管理器();

        #region 事件与状态
        /// <summary>
        /// 动作触发后广播（按下 / 抬起 / 长按共用；长按续发时参数里的若重复为真）
        /// </summary>
        public static 事件<输入动作触发参数> 当动作触发后事件 { get; } = new 事件<输入动作触发参数>();

        /// <summary>
        /// 绑定变更后广播，参数为动作标识（改绑 / 恢复默认后触发，供界面刷新绑定显示）
        /// </summary>
        public static 事件<string> 当绑定更新后事件 { get; } = new 事件<string>();

        /// <summary>
        /// 上下文切换后广播，参数为切换后的当前上下文标识（栈空时为空字符串）
        /// <para>栈顶标识未发生变化时（例如推入与栈顶同名的上下文、弹出中间层）不广播</para>
        /// </summary>
        public static 事件<string> 当上下文切换后事件 { get; } = new 事件<string>();

        /// <summary>
        /// 当前上下文标识：上下文栈顶的标识；栈空时为空字符串
        /// </summary>
        public static string 当前上下文标识 => _当前上下文标识;

        /// <summary>
        /// 上下文栈快照（栈底在前，栈顶即当前上下文；栈空时为空集）
        /// </summary>
        public static IReadOnlyList<string> 上下文栈
        {
            get
            {
                var 结果 = new List<string>(_上下文栈.Count);
                foreach (上下文层 层 in _上下文栈)
                    结果.Add(层.标识);

                return 结果;
            }
        }

        /// <summary>
        /// 上下文栈深度：栈内的层数，栈空为 0
        /// </summary>
        public static int 上下文栈深度 => _上下文栈.Count;

        /// <summary>
        /// 是否处于阻断状态（阻断栈非空；某个输入是否被阻断由《推入阻断》给出的范围决定）
        /// </summary>
        public static bool 若阻断 => _阻断栈.Count > 0;

        /// <summary>
        /// 是否处于捕获态（捕获期间动作不触发，可绑定按键、鼠标中键 / 右键与滚轮全部被消费）
        /// </summary>
        public static bool 若捕获 => _捕获栈.Count > 0;

        /// <summary>
        /// 是否处于序列等待态（序列首段已命中，正等后续段）
        /// </summary>
        public static bool 若序列等待 => _序列等待 != null;

        /// <summary>
        /// 作用域栈层数（诊断与测试用：为 0 表示没有作用域约束，任何归属元素的输入都能触发动作）
        /// </summary>
        public static int 作用域层数 => _作用域栈.Count;

        /// <summary>
        /// 导航自动分发是否已订阅（诊断与测试用：首次《注册上下文》或《初始化》时置真，《重置》不清除该订阅）
        /// </summary>
        internal static bool 若已订阅导航分发 => _若已订阅导航分发;

        /// <summary>
        /// 查询动作是否处于按下状态（含长按与按住动作；窗口失焦、阻断、捕获、卸载、重置、上下文切换时统一清空）
        /// <para>清空时《按住》动作会先收到相位《取消》的一次触发，因此此处转假即代表按压态已被取消</para>
        /// </summary>
        /// <param name="动作标识">动作唯一标识</param>
        /// <returns>当前按住该动作的任一绑定返回 true</returns>
        public static bool 若按下(string 动作标识)
        {
            if (string.IsNullOrWhiteSpace(动作标识))
                return false;

            foreach (按住动作 记录 in _按住动作表)
            {
                if (string.Equals(记录.动作.标识, 动作标识, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }
        #endregion 事件与状态

        #region 管理器统一接口
        /// <summary>管理器名称（启动清单与日志展示用）</summary>
        public string 名称 => "输入";

        /// <summary>启动层级：越小越先（本地化 10 / 本地设置 20 / 视图定位器 30 之后）</summary>
        public int 启动层级 => 40;

        /// <summary>是否已完成初始化</summary>
        public bool 若初始化完成 => _若初始化完成;
        #endregion 管理器统一接口

        #region 初始化
        /// <summary>登记启动步骤（模块初始化时执行）</summary>
        [ModuleInitializer]
        internal static void 注册启动步骤()
        {
            启动系统.注册管理器<输入管理器>();
        }

        /// <summary>
        /// 初始化：纯内存动作 —— 取《本地设置.输入绑定》作为绑定字典并重建索引，不读写磁盘
        /// </summary>
        /// <returns>已完成的初始化任务</returns>
        public Task 初始化_异步()
        {
            if (_若初始化完成)
            {
                日志.警告($"{nameof(输入管理器)}已初始化，重复调用已跳过。");
                return Task.CompletedTask;
            }

            日志.记录($"开始初始化{nameof(输入管理器)}。");

            重建索引();
            确保导航分发已订阅();
            _若初始化完成 = true;

            日志.记录($"{nameof(输入管理器)}初始化完成：已登记上下文 {_上下文表.Count} 个，活动上下文 {_活动上下文标识表.Count} 个。");

            return Task.CompletedTask;
        }

        /// <summary>
        /// 重置运行期状态：清空上下文、上下文栈、阻断栈、作用域栈、文本输入判定、捕获栈、按住状态、序列等待与各类计时器
        /// <para>供测试与卸载清理用，不动用户的绑定字典</para>
        /// <para>不退订导航自动分发：该订阅是进程内一次性行为，退订会让重置后重新注册的上下文再也吃不到导航，
        /// 《若已订阅导航分发》标志同样保留，重置后再注册不会重复订阅</para>
        /// <para>重置会把《若初始化完成》复位为假：重置后须重新《初始化_异步()》才会重取绑定字典并重建索引</para>
        /// </summary>
        internal static void 重置()
        {
            取消全部捕获();

            _上下文表.Clear();
            _上下文注册序号表.Clear();
            _上下文注册计数 = 0;
            _活动上下文标识表.Clear();
            _上下文栈.Clear();
            _动作表.Clear();
            _索引 = new Dictionary<输入键, List<动作条目>>();
            _序列首段索引 = new Dictionary<输入键, List<动作条目>>();
            _阻断栈.Clear();
            _作用域栈.Clear();
            _文本输入判定表.Clear();
            _当前上下文标识 = string.Empty;
            _冲突策略 = 枚举_冲突策略.拒绝;
            _最近指针位置 = null;

            清空按住状态();

            _若初始化完成 = false;
        }
        #endregion 初始化

        #region 上下文
        /// <summary>
        /// 注册输入上下文（同标识重复注册以新定义覆盖并记警告，注册序号沿用首次注册的值）
        /// <para>注册时检查同上下文内「同键且同优先级」的动作并记警告：不抛异常、不改变注册结果，运行时按先注册者优先</para>
        /// <para>注册时顺带检查默认绑定里的 Ctrl+Alt 组合（被当作 AltGr，运行时永不触发）：只记警告，不阻止注册</para>
        /// <para>首次注册时顺带建立导航自动分发的订阅（惰性幂等）：只《安装》+《注册上下文》、不跑启动系统的宿主
        /// （测试宿主、嵌入式场景）也能正常导航，重复注册不重复订阅</para>
        /// </summary>
        /// <param name="上下文">输入上下文</param>
        public static void 注册上下文(输入上下文 上下文)
        {
            ArgumentNullException.ThrowIfNull(上下文);

            确保导航分发已订阅();

            if (_上下文表.ContainsKey(上下文.标识))
                日志.警告($"输入上下文<{上下文.标识}>已注册，本次登记已覆盖旧定义。");

            _上下文表[上下文.标识] = 上下文;

            if (!_上下文注册序号表.ContainsKey(上下文.标识))
                _上下文注册序号表[上下文.标识] = ++_上下文注册计数;

            foreach (输入动作 动作 in 上下文.动作集)
                检查AltGr组合("注册上下文：", 动作.标识, 动作.默认绑定);

            检查同上下文重复键(上下文);
            检查序列首段冲突(上下文);
            重建索引();
        }

        /// <summary>
        /// 注销输入上下文（同时移出上下文栈；当前上下文随之回落到新的栈顶，按住中的动作补发相位取消）
        /// </summary>
        /// <param name="标识">上下文唯一标识</param>
        public static void 注销上下文(string 标识)
        {
            if (string.IsNullOrWhiteSpace(标识))
                return;

            if (!_上下文表.Remove(标识))
            {
                日志.警告($"输入上下文<{标识}>未注册，注销已忽略。");
                return;
            }

            _上下文注册序号表.Remove(标识);
            _活动上下文标识表.Remove(标识);
            _上下文栈.RemoveAll(层 => string.Equals(层.标识, 标识, StringComparison.Ordinal));
            清空按住状态();
            同步活动上下文();
        }

        /// <summary>
        /// 激活输入上下文：清空上下文栈后把该上下文压入，使其成为当前上下文
        /// <para>需要「进入即激活、返回即恢复上一个」的页面请改用《推入上下文》或实现《接口_声明输入上下文》由《视图定位器》推弹</para>
        /// </summary>
        /// <param name="标识">上下文唯一标识</param>
        public static void 激活上下文(string 标识)
        {
            if (string.IsNullOrWhiteSpace(标识))
                return;

            if (!_上下文表.ContainsKey(标识))
            {
                日志.警告($"输入上下文<{标识}>未注册，激活已忽略。");
                return;
            }

            _上下文栈.Clear();
            _上下文栈.Add(new 上下文层(标识, "激活上下文"));
            同步活动上下文();
        }

        /// <summary>
        /// 取活动上下文：优先级降序、同优先级按注册序号升序（即先注册者优先）
        /// <para>上下文内的动作顺序由《动作集》的声明顺序决定，因此「上下文注册顺序 → 上下文内动作声明顺序」构成唯一的裁决次序</para>
        /// </summary>
        /// <returns>已排好裁决次序的活动上下文</returns>
        private static List<输入上下文> 取活动上下文()
        {
            var 结果 = new List<输入上下文>();
            foreach (string 标识 in _活动上下文标识表)
            {
                if (_上下文表.TryGetValue(标识, out 输入上下文? 上下文))
                    结果.Add(上下文);
            }

            return 结果
                .OrderByDescending(上下文 => 上下文.优先级)
                .ThenBy(上下文 => 取上下文注册序号(上下文.标识))
                .ToList();
        }

        private static int 取上下文注册序号(string 标识)
        {
            return _上下文注册序号表.TryGetValue(标识, out int 序号) ? 序号 : int.MaxValue;
        }
        #endregion 上下文

        #region 上下文栈
        /// <summary>
        /// 推入输入上下文：该上下文加入活动集并成为当前上下文，返回令牌，<see cref="输入阻断.Dispose"/> 即弹出本层并回落到上一个
        /// <para>栈式（后进先出），可嵌套；同一标识已在栈顶时不重复推入（返回的令牌弹出时同样无副作用）</para>
        /// <para>模式组（《输入上下文.模式组》）非空且栈中已有同组层时，先移除那一层再推入本层（切换即替换，栈深不增加），
        /// 并记一条模式切换日志；被替换掉的旧层已不在栈里，它的令牌再释放时无副作用
        /// （模式组为空或空白的上下文不参与分组，与不带模式组时的行为完全一致）</para>
        /// <para>标识为空或未注册时忽略推入并记警告，返回的令牌弹出时无副作用</para>
        /// </summary>
        /// <param name="标识">上下文唯一标识（须已用《注册上下文》登记）</param>
        /// <param name="来源说明">推入来源说明（日志与诊断展示用，界面侧通常传视图模型类型名）</param>
        /// <returns>上下文令牌，Dispose 即弹出本层（幂等）</returns>
        public static 输入阻断 推入上下文(string 标识, string 来源说明)
        {
            ArgumentNullException.ThrowIfNull(来源说明);

            var 层 = new 上下文层(标识, 来源说明);
            输入阻断 令牌 = new 输入阻断($"上下文<{标识}>（{来源说明}）", () => 移除上下文层(层));

            if (string.IsNullOrWhiteSpace(标识))
            {
                日志.警告("输入上下文标识为空，推入已忽略。");
                return 令牌;
            }

            if (!_上下文表.ContainsKey(标识))
            {
                日志.警告($"输入上下文<{标识}>未注册，推入已忽略。");
                return 令牌;
            }

            if (_上下文栈.Count > 0 && string.Equals(_上下文栈[^1].标识, 标识, StringComparison.Ordinal))
                return 令牌;

            移除同组上下文层(标识);

            _上下文栈.Add(层);
            同步活动上下文();

            日志.记录($"输入上下文<{标识}>已推入（来源：{来源说明}），当前栈深 {_上下文栈.Count}。");

            return 令牌;
        }

        /// <summary>
        /// 弹出上下文栈的栈顶（栈空时无副作用），当前上下文回落到新的栈顶
        /// </summary>
        public static void 弹出上下文()
        {
            if (_上下文栈.Count == 0)
                return;

            _上下文栈.RemoveAt(_上下文栈.Count - 1);
            同步活动上下文();
        }

        /// <summary>
        /// 取指定模式组当前活动的上下文标识：返回上下文栈中自上而下第一个属于该组的层
        /// <para>同组互斥（推入同组的新上下文即替换旧的同组层），因此栈内同一组至多一层，栈顶方向找到的第一个即当前模式</para>
        /// </summary>
        /// <param name="模式组">模式组名；为空或空白时返回 null</param>
        /// <returns>该组当前活动上下文的标识；该组没有活动上下文时返回 null</returns>
        public static string? 取活动模式(string 模式组)
        {
            if (string.IsNullOrWhiteSpace(模式组))
                return null;

            for (int 序号 = _上下文栈.Count - 1; 序号 >= 0; 序号--)
            {
                string 标识 = _上下文栈[序号].标识;
                if (!string.Equals(取上下文模式组(标识), 模式组, StringComparison.Ordinal))
                    continue;

                return 标识;
            }

            return null;
        }

        /// <summary>
        /// 移除与目标上下文同模式组的栈层：同组内同一时刻只允许一个上下文活动，推入即替换旧的同组层
        /// <para>目标上下文没有模式组（null 或空白）时什么都不做，行为与不带模式组时一致</para>
        /// <para>只摘层不同步活动上下文：调用方紧接着推入新层并同步，因此一次推入只广播一次切换、只清空一次按住状态</para>
        /// </summary>
        /// <param name="标识">即将推入的上下文标识</param>
        private static void 移除同组上下文层(string 标识)
        {
            string? 组 = 取上下文模式组(标识);
            if (组 == null)
                return;

            for (int 序号 = _上下文栈.Count - 1; 序号 >= 0; 序号--)
            {
                上下文层 层 = _上下文栈[序号];
                if (!string.Equals(取上下文模式组(层.标识), 组, StringComparison.Ordinal))
                    continue;

                _上下文栈.RemoveAt(序号);
                日志.记录($"模式切换：{层.标识} → {标识}（组：{组}）");
            }
        }

        /// <summary>
        /// 取已注册上下文的模式组：未注册或未分组返回 null
        /// </summary>
        /// <param name="标识">上下文唯一标识</param>
        /// <returns>模式组名，未注册或未分组时为 null</returns>
        private static string? 取上下文模式组(string 标识)
        {
            return _上下文表.TryGetValue(标识, out 输入上下文? 上下文) ? 上下文.模式组 : null;
        }

        private static void 移除上下文层(上下文层 层)
        {
            if (!_上下文栈.Remove(层))
                return;

            同步活动上下文();
        }

        /// <summary>
        /// 按上下文栈重建活动上下文集：栈顶标识发生变化时清空按住状态（按住中的《按住》动作补发相位取消）并广播切换
        /// </summary>
        private static void 同步活动上下文()
        {
            string 原标识 = _当前上下文标识;

            _活动上下文标识表.Clear();
            foreach (上下文层 层 in _上下文栈)
            {
                if (_上下文表.ContainsKey(层.标识) && !_活动上下文标识表.Contains(层.标识))
                    _活动上下文标识表.Add(层.标识);
            }

            _当前上下文标识 = _上下文栈.Count > 0 ? _上下文栈[^1].标识 : string.Empty;
            重建索引();

            if (string.Equals(原标识, _当前上下文标识, StringComparison.Ordinal))
                return;

            清空按住状态();

            try
            {
                当上下文切换后事件.触发(_当前上下文标识);
            }
            catch (Exception 异常)
            {
                日志.报错($"上下文切换事件的订阅回调抛出异常，异常信息如下:\n{异常}");
            }
        }
        #endregion 上下文栈

        #region 阻断
        /// <summary>
        /// 推入一层全范围阻断：期间任何输入都不触发动作，且被吞掉（界面滚动、按钮、输入框都不响应），长按计时器停止
        /// <para>等价于《推入阻断(说明, 枚举_阻断范围.全部, null)》</para>
        /// </summary>
        /// <param name="说明">阻断原因说明</param>
        /// <returns>阻断令牌，Dispose 即解除（幂等）</returns>
        public static 输入阻断 推入阻断(string 说明)
        {
            return 推入阻断(说明, 枚举_阻断范围.全部, null);
        }

        /// <summary>
        /// 推入一层带范围的阻断：落在范围内的输入不触发动作且被吞掉，范围外的输入照常
        /// <para>《枚举_阻断范围.范围内》吞掉该控件子树内的输入（只锁某块界面）；《枚举_阻断范围.范围外》放行该控件子树、吞掉其余输入（模态弹层用它）</para>
        /// <para>多个令牌取并集：任一令牌判为阻断即阻断；捕获态优先于阻断</para>
        /// </summary>
        /// <param name="说明">阻断原因说明</param>
        /// <param name="范围模式">阻断范围模式</param>
        /// <param name="范围">范围控件（范围模式为全部时忽略）</param>
        /// <returns>阻断令牌，Dispose 即解除（幂等）</returns>
        public static 输入阻断 推入阻断(string 说明, 枚举_阻断范围 范围模式, Visual? 范围)
        {
            ArgumentNullException.ThrowIfNull(说明);

            输入阻断? 令牌 = null;
            令牌 = new 输入阻断(说明, () => _阻断栈.Remove(令牌!), 范围模式, 范围);
            _阻断栈.Add(令牌);

            清空按住状态();

            return 令牌;
        }

        /// <summary>
        /// 判定某次输入的归属元素是否被阻断（并集：任一令牌判为阻断即阻断）
        /// </summary>
        /// <param name="归属元素">事件的归属元素（指针取事件源，键盘取当前焦点元素，可为 null）</param>
        /// <returns>该输入是否应被吞掉且不触发动作</returns>
        private static bool 若阻断归属(Visual? 归属元素)
        {
            foreach (输入阻断 令牌 in _阻断栈)
            {
                if (令牌.若阻断归属(归属元素))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 取指针类事件的归属元素（指针没有焦点概念，按命中元素判定）
        /// </summary>
        /// <param name="参数">路由事件参数</param>
        /// <returns>事件源对应的控件；非视觉源返回 null（视为不在任何子树内）</returns>
        private static Visual? 取指针归属元素(RoutedEventArgs 参数)
        {
            return 参数.Source as Visual;
        }

        /// <summary>
        /// 构造指针类事件的条件上下文：归属元素取事件命中元素，指针位置取相对顶层的位置（滚轮 / 指针事件有效）
        /// </summary>
        /// <param name="参数">指针事件参数</param>
        /// <param name="顶层">事件所在的顶层，为空时指针位置标记为无效</param>
        /// <returns>条件上下文</returns>
        private static 输入条件上下文 取指针条件上下文(PointerEventArgs 参数, TopLevel? 顶层)
        {
            Visual? 归属元素 = 取指针归属元素(参数);

            if (顶层 == null)
                return new 输入条件上下文(归属元素);

            return new 输入条件上下文(归属元素, 参数.GetPosition(顶层));
        }

        /// <summary>
        /// 构造键盘事件的条件上下文：归属元素取焦点元素，指针位置标记为无效
        /// </summary>
        /// <param name="焦点">当前焦点元素，可为 null</param>
        /// <returns>条件上下文</returns>
        private static 输入条件上下文 取键盘条件上下文(IInputElement? 焦点)
        {
            return new 输入条件上下文(焦点 as Visual);
        }
        #endregion 阻断

        #region 作用域
        /// <summary>
        /// 推入一层输入作用域：期间只有归属元素落在该控件子树内的输入才触发动作；范围外的输入不触发、也不消费事件（照常传给控件）
        /// <para>与阻断正交：阻断优先且会把事件吞掉，作用域从不消费事件；多层作用域取并集，任一层包含归属元素即放行（该层须约束本次输入的类别）</para>
        /// <para>与《输入条件》的区域条件不同：区域条件是「单个动作的生效条件」，作用域是「一层共享范围」，作用于所有动作</para>
        /// <para>按下、抬起、滚轮与指针拖拽的起手都受约束；已经起手的拖拽移动与长按续发属于同一次输入，不再判定</para>
        /// <para>《重置》与《卸载》都会清空作用域栈与阻断栈</para>
        /// </summary>
        /// <param name="说明">作用域说明（日志与诊断展示用）</param>
        /// <param name="范围">范围控件：归属元素须落在其子树内</param>
        /// <param name="模式">范围模式，默认《枚举_作用域范围.指针与键盘》</param>
        /// <returns>作用域令牌，Dispose 即解除（幂等，只摘自己那一层）</returns>
        /// <exception cref="ArgumentNullException">说明或范围控件为 null</exception>
        public static IDisposable 推入作用域(string 说明, Visual 范围, 枚举_作用域范围 模式 = 枚举_作用域范围.指针与键盘)
        {
            输入作用域? 令牌 = null;
            令牌 = new 输入作用域(说明, () => _作用域栈.Remove(令牌!), 范围, 模式);
            _作用域栈.Add(令牌);

            日志.记录($"输入作用域已推入<{说明}>，当前栈深 {_作用域栈.Count}。");

            return 令牌;
        }

        /// <summary>
        /// 判定本次输入是否放行：没有作用域时一律放行；有作用域时只由「约束本次输入类别」的层决定，
        /// 任一层包含归属元素即放行，全都不包含则拦下（既不触发动作，也不消费事件）
        /// </summary>
        /// <param name="归属元素">事件的归属元素（指针取事件命中元素，键盘取焦点元素，可为 null）</param>
        /// <param name="若指针类">true 表示指针类输入，false 表示键盘类输入</param>
        /// <returns>本次输入是否允许触发动作</returns>
        private static bool 若作用域放行(Visual? 归属元素, bool 若指针类)
        {
            if (_作用域栈.Count == 0)
                return true;

            bool 若受约束 = false;

            foreach (输入作用域 层 in _作用域栈)
            {
                if (!层.若约束(若指针类))
                    continue;

                若受约束 = true;

                if (层.若包含(归属元素))
                    return true;
            }

            return !若受约束;
        }
        #endregion 作用域

        #region 捕获
        /// <summary>
        /// 推入一层捕获：期间所有动作不触发，可绑定按键、鼠标中键 / 右键与滚轮全部被消费（标记为已处理）交给回调
        /// <para>用途：改键编辑框等「等用户按一个键」的交互；鼠标左键不捕获，点击照常穿透给界面做「点外部取消」</para>
        /// <para>Esc 表示取消（回调收到 null，不产生绑定）；栈式（后进先出），可嵌套</para>
        /// <para>释放返回值、窗口失焦、卸载与《重置》都会走「取消并清理」，回调对每一层只调用一次</para>
        /// </summary>
        /// <param name="回调">捕获结果回调：收到按下的绑定，取消时为 null</param>
        /// <returns>捕获令牌，Dispose 即取消本层（幂等）</returns>
        public static 输入阻断 推入捕获(Action<输入绑定?> 回调)
        {
            ArgumentNullException.ThrowIfNull(回调);

            var 层 = new 捕获层(回调);
            输入阻断 令牌 = new 输入阻断("输入捕获", () => 结束捕获(层, null));

            _捕获栈.Add(层);
            清空按住状态();

            日志.记录($"输入捕获已推入，当前栈深 {_捕获栈.Count}。");

            return 令牌;
        }

        private static 捕获层? 取栈顶捕获()
        {
            return _捕获栈.Count > 0 ? _捕获栈[^1] : null;
        }

        private static void 结束捕获(捕获层 层, 输入绑定? 绑定)
        {
            if (层.若已结束)
                return;

            层.若已结束 = true;
            _捕获栈.Remove(层);

            try
            {
                层.回调(绑定);
            }
            catch (Exception 异常)
            {
                日志.报错($"输入捕获的回调抛出异常，异常信息如下:\n{异常}");
            }
        }

        private static void 取消全部捕获()
        {
            if (_捕获栈.Count == 0)
                return;

            foreach (捕获层 层 in _捕获栈.ToArray())
                结束捕获(层, null);
        }

        private static void 捕获物理键(KeyEventArgs 参数)
        {
            捕获层? 层 = 取栈顶捕获();
            if (层 == null)
                return;

            if (参数.PhysicalKey == PhysicalKey.Escape)
            {
                结束捕获(层, null);
                return;
            }

            结束捕获(层, 输入绑定.物理键绑定(参数.PhysicalKey, 转换修饰键(参数.KeyModifiers)));
        }

        private static void 捕获鼠标键(PointerPressedEventArgs 参数, TopLevel 顶层)
        {
            捕获层? 层 = 取栈顶捕获();
            if (层 == null)
                return;

            if (!若取鼠标键(参数.GetCurrentPoint(顶层).Properties, out 枚举_鼠标键 鼠标键))
                return;

            参数.Handled = true;
            结束捕获(层, 输入绑定.鼠标键绑定(鼠标键, 转换修饰键(参数.KeyModifiers)));
        }

        private static void 捕获滚轮(double 位移, PointerWheelEventArgs 参数)
        {
            捕获层? 层 = 取栈顶捕获();
            if (层 == null)
                return;

            枚举_滚轮方向 方向 = 位移 > 0 ? 枚举_滚轮方向.上 : 枚举_滚轮方向.下;
            参数.Handled = true;
            结束捕获(层, 输入绑定.滚轮绑定(方向, 转换修饰键(参数.KeyModifiers)));
        }
        #endregion 捕获

        #region 绑定
        /// <summary>
        /// 改绑冲突策略：目标键已被同一上下文内的其他动作占用时的处置方式，默认《枚举_冲突策略.拒绝》
        /// </summary>
        public static 枚举_冲突策略 冲突策略 => _冲突策略;

        /// <summary>
        /// 设置改绑冲突策略（拒绝 / 交换），此后所有槽位级与整体级改绑都按新策略处置冲突
        /// </summary>
        /// <param name="策略">冲突策略</param>
        public static void 设置冲突策略(枚举_冲突策略 策略)
        {
            _冲突策略 = 策略;
        }

        /// <summary>
        /// 设置保存委托：改绑与恢复默认成功后调用（由接线方接到《本地设置管理器.保存设置_异步》）
        /// <para>管理器自身不落盘，避免测试或演示写坏用户的设置文件</para>
        /// </summary>
        /// <param name="保存">保存动作；传 null 取消</param>
        public static void 设置保存委托(Action? 保存)
        {
            _保存委托 = 保存;
        }

        /// <summary>
        /// 改绑：动作的绑定集被替换为该单一绑定（与《替换绑定集》同义，保留为兼容入口）
        /// <para>动作未注册返回未注册；同上下文内其他动作已占用同键（按绑定文本比较）时按《冲突策略》拒绝或交换；其余情况写入并广播</para>
        /// </summary>
        /// <param name="动作标识">动作唯一标识</param>
        /// <param name="绑定">新绑定</param>
        /// <returns>改绑结果</returns>
        public static 输入改绑结果 改绑(string 动作标识, 输入绑定 绑定)
        {
            return 替换绑定集(动作标识, new[] { 绑定 });
        }

        /// <summary>
        /// 改绑槽位：只替换动作的第 N 个绑定，其余槽位与顺序保持不变
        /// <para>动作未注册返回未注册；槽位越界或绑定解析无效返回非法；与其他动作冲突时按《冲突策略》处置</para>
        /// <para>触发方式为《序列》的动作另须满足「替换后仍是 2–3 段」，否则拒绝并记警告（段数规则与《输入动作》共用）</para>
        /// </summary>
        /// <param name="动作标识">动作唯一标识</param>
        /// <param name="槽位索引">槽位下标（从 0 起，按《取绑定》的顺序）</param>
        /// <param name="绑定">新绑定</param>
        /// <returns>改绑结果</returns>
        public static 输入改绑结果 改绑槽位(string 动作标识, int 槽位索引, 输入绑定 绑定)
        {
            if (string.IsNullOrWhiteSpace(动作标识))
                return 输入改绑结果.非法();

            if (!_动作表.TryGetValue(动作标识, out 输入动作? 动作))
                return 输入改绑结果.未注册();

            if (!若绑定合法(绑定))
                return 输入改绑结果.非法();

            IReadOnlyList<输入绑定> 旧绑定集 = 输入绑定存储.取绑定(动作, 绑定字典);
            if (槽位索引 < 0 || 槽位索引 >= 旧绑定集.Count)
                return 输入改绑结果.非法($"槽位下标 {槽位索引} 越界：动作<{动作标识}>当前有 {旧绑定集.Count} 个绑定。");

            var 新绑定集 = new List<输入绑定>(旧绑定集) { [槽位索引] = 绑定 };

            输入改绑结果? 段数结果 = 检查序列段数(动作, 新绑定集);
            if (段数结果 != null)
                return 段数结果;

            输入改绑结果? 冲突结果 = 检查冲突并处理(动作, new[] { 绑定 }, new 输入绑定?[] { 旧绑定集[槽位索引] });
            if (冲突结果 != null)
                return 冲突结果;

            提交绑定(动作, 新绑定集);

            return 输入改绑结果.成功();
        }

        /// <summary>
        /// 追加绑定：在绑定集末尾增加一个绑定
        /// <para>与其他动作冲突时按《冲突策略》处置：拒绝返回冲突；交换会把对方的该绑定移除（本场景没有旧绑定可换）</para>
        /// <para>触发方式为《序列》的动作另须满足「追加后仍是 2–3 段」，否则拒绝并记警告（段数规则与《输入动作》共用）</para>
        /// </summary>
        /// <param name="动作标识">动作唯一标识</param>
        /// <param name="绑定">新绑定</param>
        /// <returns>改绑结果</returns>
        public static 输入改绑结果 追加绑定(string 动作标识, 输入绑定 绑定)
        {
            if (string.IsNullOrWhiteSpace(动作标识))
                return 输入改绑结果.非法();

            if (!_动作表.TryGetValue(动作标识, out 输入动作? 动作))
                return 输入改绑结果.未注册();

            if (!若绑定合法(绑定))
                return 输入改绑结果.非法();

            IReadOnlyList<输入绑定> 旧绑定集 = 输入绑定存储.取绑定(动作, 绑定字典);
            var 新绑定集 = new List<输入绑定>(旧绑定集) { 绑定 };

            输入改绑结果? 段数结果 = 检查序列段数(动作, 新绑定集);
            if (段数结果 != null)
                return 段数结果;

            输入改绑结果? 冲突结果 = 检查冲突并处理(动作, new[] { 绑定 }, new 输入绑定?[] { null });
            if (冲突结果 != null)
                return 冲突结果;

            提交绑定(动作, 新绑定集);

            return 输入改绑结果.成功();
        }

        /// <summary>
        /// 移除绑定：删除动作的第 N 个绑定，其余槽位顺序保持不变
        /// <para>动作未注册返回未注册；槽位越界返回非法；每个动作至少要保留一个绑定，移除最后一个返回非法</para>
        /// </summary>
        /// <param name="动作标识">动作唯一标识</param>
        /// <param name="槽位索引">槽位下标（从 0 起，按《取绑定》的顺序）</param>
        /// <returns>改绑结果</returns>
        public static 输入改绑结果 移除绑定(string 动作标识, int 槽位索引)
        {
            if (string.IsNullOrWhiteSpace(动作标识))
                return 输入改绑结果.非法();

            if (!_动作表.TryGetValue(动作标识, out 输入动作? 动作))
                return 输入改绑结果.未注册();

            IReadOnlyList<输入绑定> 旧绑定集 = 输入绑定存储.取绑定(动作, 绑定字典);
            if (槽位索引 < 0 || 槽位索引 >= 旧绑定集.Count)
                return 输入改绑结果.非法($"槽位下标 {槽位索引} 越界：动作<{动作标识}>当前有 {旧绑定集.Count} 个绑定。");

            if (旧绑定集.Count <= 1)
                return 输入改绑结果.非法($"动作<{动作标识}>至少要保留一个绑定，移除已拒绝。");

            var 新绑定集 = new List<输入绑定>(旧绑定集);
            新绑定集.RemoveAt(槽位索引);
            提交绑定(动作, 新绑定集);

            return 输入改绑结果.成功();
        }

        /// <summary>
        /// 替换绑定集：动作的整组绑定被替换（P0《改绑》的完整语义，支持多绑定）
        /// <para>动作未注册返回未注册；绑定集为空、含非法绑定或解析无效返回非法；与其他动作冲突时按《冲突策略》处置，
        /// 交换时按相同槽位取本动作的旧绑定与对方对调</para>
        /// <para>触发方式为《序列》的动作另须满足「新绑定集仍是 2–3 段」，否则拒绝并记警告（段数规则与《输入动作》共用）</para>
        /// </summary>
        /// <param name="动作标识">动作唯一标识</param>
        /// <param name="绑定集">新的绑定集（顺序即槽位顺序）</param>
        /// <returns>改绑结果</returns>
        public static 输入改绑结果 替换绑定集(string 动作标识, IReadOnlyList<输入绑定> 绑定集)
        {
            if (string.IsNullOrWhiteSpace(动作标识))
                return 输入改绑结果.非法();

            if (!_动作表.TryGetValue(动作标识, out 输入动作? 动作))
                return 输入改绑结果.未注册();

            if (绑定集 == null || 绑定集.Count == 0)
                return 输入改绑结果.非法($"动作<{动作标识}>至少要保留一个绑定。");

            foreach (输入绑定 绑定 in 绑定集)
            {
                if (!若绑定合法(绑定))
                    return 输入改绑结果.非法();
            }

            输入改绑结果? 段数结果 = 检查序列段数(动作, 绑定集);
            if (段数结果 != null)
                return 段数结果;

            IReadOnlyList<输入绑定> 旧绑定集 = 输入绑定存储.取绑定(动作, 绑定字典);

            var 原绑定集 = new List<输入绑定?>(绑定集.Count);
            for (int 序号 = 0; 序号 < 绑定集.Count; 序号++)
                原绑定集.Add(序号 < 旧绑定集.Count ? 旧绑定集[序号] : null);

            输入改绑结果? 冲突结果 = 检查冲突并处理(动作, 绑定集, 原绑定集);
            if (冲突结果 != null)
                return 冲突结果;

            提交绑定(动作, 绑定集);

            return 输入改绑结果.成功();
        }

        /// <summary>
        /// 校验序列动作的段数：绑定集即段集，段数须为 2 段或 3 段
        /// <para>改绑槽位、追加绑定、替换绑定集三条路径在提交前共用这一处，判断与常量取自《输入动作》的同一段代码；
        /// 非序列动作一律放行，行为与改动前一致</para>
        /// <para>不合法时不改绑定字典、不广播、不触发保存，只返回带中文说明的失败结果并记一条警告</para>
        /// </summary>
        /// <param name="动作">目标动作</param>
        /// <param name="新绑定集">准备提交的绑定集</param>
        /// <returns>合法返回 null；不合法返回拒绝结果</returns>
        private static 输入改绑结果? 检查序列段数(输入动作 动作, IReadOnlyList<输入绑定> 新绑定集)
        {
            if (动作.触发方式 != 枚举_触发方式.序列)
                return null;

            if (输入动作.若序列段数合法(新绑定集.Count))
                return null;

            string 说明 = $"序列动作<{动作.标识}>必须为 {输入动作.序列最少段数}–{输入动作.序列最多段数} 段，" +
                $"本次给出 {新绑定集.Count} 段，改绑已拒绝。";
            日志.警告(说明);

            return 输入改绑结果.非法(说明);
        }

        private static 输入改绑结果? 检查冲突并处理(输入动作 动作, IReadOnlyList<输入绑定> 新绑定集,
            IReadOnlyList<输入绑定?> 原绑定集)
        {
            for (int 序号 = 0; 序号 < 新绑定集.Count; 序号++)
            {
                string 新文本 = 新绑定集[序号].转文本();
                if (!若存在冲突(动作, 新文本, out 输入动作? 冲突动作) || 冲突动作 == null)
                    continue;

                if (_冲突策略 == 枚举_冲突策略.拒绝)
                    return 输入改绑结果.冲突(冲突动作.标识);

                输入绑定? 本动作原绑定 = 序号 < 原绑定集.Count ? 原绑定集[序号] : null;
                执行交换(冲突动作, 新文本, 本动作原绑定);
            }

            return null;
        }

        /// <summary>
        /// 判定绑定文本是否已被其他动作占用（同键冲突）
        /// <para>扫描范围是「含目标动作的上下文」内部的其它动作：跨上下文的同键是既有设计，登记允许、运行时由优先级与阻断裁决</para>
        /// <para>同一非空模式组内的上下文永不共活跃，两侧即便同键也不会同时生效，因此按《若属同组互斥的上下文》跳过、不算冲突；
        /// 其余情况（无组、不同组、同一上下文）的判定与不加模式组时一字不变</para>
        /// </summary>
        /// <param name="动作">目标动作</param>
        /// <param name="绑定文本">待判定的绑定文本</param>
        /// <param name="冲突动作">命中的冲突动作；无冲突时为 null</param>
        /// <returns>存在冲突返回 true</returns>
        private static bool 若存在冲突(输入动作 动作, string 绑定文本, out 输入动作? 冲突动作)
        {
            foreach (输入上下文 本上下文 in 取含动作的上下文(动作))
            {
                foreach (输入动作 其他动作 in 本上下文.动作集)
                {
                    if (string.Equals(其他动作.标识, 动作.标识, StringComparison.Ordinal))
                        continue;

                    输入上下文 其他上下文 = 本上下文;

                    if (若属同组互斥的上下文(本上下文, 其他上下文))
                        continue;

                    foreach (输入绑定 其他绑定 in 输入绑定存储.取绑定(其他动作, 绑定字典))
                    {
                        if (!string.Equals(其他绑定.转文本(), 绑定文本, StringComparison.Ordinal))
                            continue;

                        冲突动作 = 其他动作;
                        return true;
                    }
                }
            }

            冲突动作 = null;
            return false;
        }

        /// <summary>
        /// 判定两个上下文是否互为「同一非空模式组内的不同上下文」：它们永不共活跃，同键因此不算冲突
        /// <para>模式组为 null 或空白的一方不参与分组，一律返回 false（按冲突处理）</para>
        /// <para>《若存在冲突》的扫描范围是同一个上下文内的动作，两侧因此取到的是同一次登记的那个上下文，本判定恒为假、
        /// 不改变任何既有判定；把「同组互斥、同键不算冲突」钉在这里，扫描范围一旦扩到跨上下文即自动生效</para>
        /// </summary>
        /// <param name="甲上下文">当前动作所在的上下文</param>
        /// <param name="乙上下文">其它动作所在的上下文</param>
        /// <returns>不同上下文且同属一个非空模式组时返回 true</returns>
        private static bool 若属同组互斥的上下文(输入上下文 甲上下文, 输入上下文 乙上下文)
        {
            if (ReferenceEquals(甲上下文, 乙上下文))
                return false;

            string? 组 = 甲上下文.模式组;
            if (组 == null)
                return false;

            return string.Equals(组, 乙上下文.模式组, StringComparison.Ordinal);
        }

        private static void 执行交换(输入动作 冲突动作, string 冲突文本, 输入绑定? 本动作原绑定)
        {
            var 冲突绑定集 = new List<输入绑定>(输入绑定存储.取绑定(冲突动作, 绑定字典));
            for (int 序号 = 0; 序号 < 冲突绑定集.Count; 序号++)
            {
                if (!string.Equals(冲突绑定集[序号].转文本(), 冲突文本, StringComparison.Ordinal))
                    continue;

                if (本动作原绑定.HasValue)
                    冲突绑定集[序号] = 本动作原绑定.Value;
                else
                    冲突绑定集.RemoveAt(序号);

                break;
            }

            输入绑定存储.保存绑定(冲突动作, 冲突绑定集, 绑定字典);
            重建索引();

            if (冲突绑定集.Count == 0)
                日志.警告($"冲突交换后动作<{冲突动作.标识}>的绑定集为空，已按其默认绑定回落。");

            日志.记录($"冲突交换：动作<{冲突动作.标识}>的绑定<{冲突文本}>已交出，接替为<{本动作原绑定?.转文本() ?? "（无）"}>。");

            触发绑定更新事件(冲突动作.标识);
        }

        private static void 提交绑定(输入动作 动作, IReadOnlyList<输入绑定> 新绑定集)
        {
            检查AltGr组合("改绑：", 动作.标识, 新绑定集);

            输入绑定存储.保存绑定(动作, 新绑定集, 绑定字典);
            重建索引();
            日志.记录($"动作<{动作.标识}>的绑定已更新为<{转绑定文本(新绑定集)}>。");

            触发绑定更新事件(动作.标识);
            请求保存();
        }

        /// <summary>
        /// 检查绑定集里是否出现「修饰键恰为 Ctrl+Alt」的绑定：AltGr 在多数键盘布局上与 Ctrl+Alt 是同一组合，
        /// 运行时会被当成 AltGr 吃掉，动作永不触发
        /// <para>《注册上下文》（查动作的默认绑定）与改绑（《改绑槽位》《追加绑定》《替换绑定集》提交时）两条路径共用；
        /// 只记警告，不阻止注册、不改写绑定、不动运行时行为</para>
        /// </summary>
        /// <param name="来源说明">告警来源标记（注册上下文 / 改绑），便于在日志里定位是哪条路径</param>
        /// <param name="动作标识">绑定所属的动作标识</param>
        /// <param name="绑定集">待检查的绑定集</param>
        private static void 检查AltGr组合(string 来源说明, string 动作标识, IReadOnlyList<输入绑定> 绑定集)
        {
            foreach (输入绑定 绑定 in 绑定集)
            {
                if (绑定.修饰键 != (枚举_修饰键组合.Ctrl | 枚举_修饰键组合.Alt))
                    continue;

                日志.警告($"{来源说明}动作<{动作标识}>的绑定<{绑定.转文本()}>修饰键恰为 Ctrl+Alt，该组合被当作 AltGr，运行时永不触发。");
            }
        }

        /// <summary>
        /// 广播绑定更新：改绑、冲突交换与恢复默认成功后的统一出口
        /// <para>订阅者异常只记错误日志，不影响调用方 —— 因此《提交绑定》与《恢复默认》随后的《请求保存》不会被跳过，
        /// 冲突交换也不会把异常抛回改绑路径</para>
        /// </summary>
        /// <param name="动作标识">绑定已更新的动作标识</param>
        private static void 触发绑定更新事件(string 动作标识)
        {
            try
            {
                当绑定更新后事件.触发(动作标识);
            }
            catch (Exception 异常)
            {
                日志.报错($"绑定更新事件的订阅回调抛出异常，异常信息如下:\n{异常}");
            }
        }

        private static string 转绑定文本(IReadOnlyList<输入绑定> 绑定集)
        {
            var 文本集 = new List<string>(绑定集.Count);
            foreach (输入绑定 绑定 in 绑定集)
                文本集.Add(绑定.转文本());

            return string.Join(';', 文本集);
        }

        /// <summary>
        /// 恢复动作的默认绑定（与默认一致时字典条目被移除，默认键随版本升级自动生效）
        /// </summary>
        /// <param name="动作标识">动作唯一标识</param>
        public static void 恢复默认(string 动作标识)
        {
            if (string.IsNullOrWhiteSpace(动作标识))
                return;

            if (!_动作表.TryGetValue(动作标识, out 输入动作? 动作))
            {
                日志.警告($"动作<{动作标识}>未注册，恢复默认已忽略。");
                return;
            }

            输入绑定存储.保存绑定(动作, 动作.默认绑定, 绑定字典);
            重建索引();
            日志.记录($"动作<{动作.标识}>已恢复默认绑定。");

            触发绑定更新事件(动作.标识);
            请求保存();
        }

        /// <summary>
        /// 取动作的当前绑定（无自定义条目时回落默认绑定；动作未注册时返回空集）
        /// </summary>
        /// <param name="动作标识">动作唯一标识</param>
        /// <returns>动作当前生效的绑定集</returns>
        public static IReadOnlyList<输入绑定> 取绑定(string 动作标识)
        {
            if (string.IsNullOrWhiteSpace(动作标识))
                return Array.Empty<输入绑定>();

            if (!_动作表.TryGetValue(动作标识, out 输入动作? 动作))
                return Array.Empty<输入绑定>();

            return 输入绑定存储.取绑定(动作, 绑定字典);
        }

        private static IEnumerable<输入上下文> 取含动作的上下文(输入动作 动作)
        {
            foreach (输入上下文 上下文 in _上下文表.Values)
            {
                foreach (输入动作 候选 in 上下文.动作集)
                {
                    if (string.Equals(候选.标识, 动作.标识, StringComparison.Ordinal))
                    {
                        yield return 上下文;
                        break;
                    }
                }
            }
        }

        private static bool 若绑定合法(输入绑定 绑定)
        {
            string 文本 = 绑定.转文本();
            return 文本.Length > 0
                && 输入绑定.若可解析(文本, out 输入绑定 校验)
                && 校验.Equals(绑定);
        }

        private static void 请求保存()
        {
            Action? 保存 = _保存委托;
            if (保存 == null)
                return;

            try
            {
                保存();
            }
            catch (Exception 异常)
            {
                日志.报错($"输入绑定的保存委托执行失败，异常信息如下:\n{异常}");
            }
        }

        /// <summary>
        /// 重建命中索引：按「优先级降序 + 注册序号升序」装载候选，桶内再按同一规则显式排序，
        /// 因此裁决次序不依赖字典迭代顺序，同优先级一律先注册者优先
        /// <para>序列动作只装载首段（后续段只参与序列推进，不进普通索引），首段优先于同键的普通动作</para>
        /// </summary>
        private static void 重建索引()
        {
            var 新索引 = new Dictionary<输入键, List<动作条目>>();
            var 新序列首段索引 = new Dictionary<输入键, List<动作条目>>();
            int 注册序号 = 0;

            _动作表.Clear();
            foreach (输入上下文 上下文 in _上下文表.Values)
            {
                foreach (输入动作 动作 in 上下文.动作集)
                    _动作表.TryAdd(动作.标识, 动作);
            }

            foreach (输入上下文 上下文 in 取活动上下文())
            {
                foreach (输入动作 动作 in 上下文.动作集)
                {
                    int 本动作序号 = 注册序号++;
                    IReadOnlyList<输入绑定> 绑定集 = 输入绑定存储.取绑定(动作, 绑定字典);

                    if (动作.触发方式 == 枚举_触发方式.序列)
                    {
                        装载序列首段(新序列首段索引, 动作, 绑定集, 上下文.优先级, 本动作序号);
                        continue;
                    }

                    foreach (输入绑定 绑定 in 绑定集)
                    {
                        输入键 键 = new 输入键(绑定.来源, 取键值(绑定), 绑定.修饰键);
                        if (!新索引.TryGetValue(键, out List<动作条目>? 条目集))
                        {
                            条目集 = new List<动作条目>();
                            新索引[键] = 条目集;
                        }

                        条目集.Add(new 动作条目(动作, 绑定, 上下文.优先级, 本动作序号));
                    }
                }
            }

            foreach (List<动作条目> 条目集 in 新索引.Values)
                条目集.Sort(比较动作条目);

            foreach (List<动作条目> 条目集 in 新序列首段索引.Values)
                条目集.Sort(比较动作条目);

            _索引 = 新索引;
            _序列首段索引 = 新序列首段索引;
        }

        /// <summary>
        /// 把序列动作的首段装进序列索引：段集不足两段（改绑改坏了）时序列失效，不装载
        /// </summary>
        /// <param name="索引">序列首段索引</param>
        /// <param name="动作">序列动作</param>
        /// <param name="段集">动作当前生效的段</param>
        /// <param name="优先级">所属上下文的优先级</param>
        /// <param name="注册序号">裁决用的注册序号</param>
        private static void 装载序列首段(Dictionary<输入键, List<动作条目>> 索引, 输入动作 动作,
            IReadOnlyList<输入绑定> 段集, int 优先级, int 注册序号)
        {
            if (段集.Count < 2)
            {
                日志.警告($"序列动作<{动作.标识}>当前只有 {段集.Count} 段绑定，已跳过装载。");
                return;
            }

            输入绑定 首段 = 段集[0];
            输入键 键 = new 输入键(首段.来源, 取键值(首段), 首段.修饰键);
            if (!索引.TryGetValue(键, out List<动作条目>? 条目集))
            {
                条目集 = new List<动作条目>();
                索引[键] = 条目集;
            }

            条目集.Add(new 动作条目(动作, 首段, 优先级, 注册序号));
        }

        private static int 比较动作条目(动作条目 甲, 动作条目 乙)
        {
            int 优先级比较 = 乙.优先级.CompareTo(甲.优先级);
            return 优先级比较 != 0 ? 优先级比较 : 甲.注册序号.CompareTo(乙.注册序号);
        }

        /// <summary>
        /// 注册期检查：同上下文内多个动作用了同一个键（绑定文本相同），因同一上下文优先级一致，
        /// 运行时只会命中先注册者；这里只记一条警告，不抛异常、不改变注册结果
        /// <para>序列动作整体跳过：它的首段与普通动作同键由《检查序列首段冲突》单独告警，后续段不参与普通索引</para>
        /// </summary>
        /// <param name="上下文">待登记的上下文</param>
        private static void 检查同上下文重复键(输入上下文 上下文)
        {
            var 键表 = new Dictionary<string, 输入动作>(StringComparer.Ordinal);

            foreach (输入动作 动作 in 上下文.动作集)
            {
                if (动作.触发方式 == 枚举_触发方式.序列)
                    continue;

                foreach (输入绑定 绑定 in 输入绑定存储.取绑定(动作, 绑定字典))
                {
                    string 文本 = 绑定.转文本();
                    if (!键表.TryGetValue(文本, out 输入动作? 先注册))
                    {
                        键表[文本] = 动作;
                        continue;
                    }

                    if (string.Equals(先注册.标识, 动作.标识, StringComparison.Ordinal))
                        continue;

                    日志.警告($"输入上下文<{上下文.标识}>（优先级 {上下文.优先级}）内动作<{先注册.标识}>与<{动作.标识}>同键<{文本}>且同优先级，运行时按先注册者优先。");
                }
            }
        }

        /// <summary>
        /// 注册期检查：同上下文内序列首段键与普通动作键相同 —— 运行时序列优先（首段只进入等待，
        /// 不再触发同键的普通动作），这里只记一条警告，不抛异常、不阻止注册
        /// </summary>
        /// <param name="上下文">待登记的上下文</param>
        private static void 检查序列首段冲突(输入上下文 上下文)
        {
            var 普通键表 = new Dictionary<string, 输入动作>(StringComparer.Ordinal);
            foreach (输入动作 动作 in 上下文.动作集)
            {
                if (动作.触发方式 == 枚举_触发方式.序列)
                    continue;

                foreach (输入绑定 绑定 in 输入绑定存储.取绑定(动作, 绑定字典))
                    普通键表.TryAdd(绑定.转文本(), 动作);
            }

            foreach (输入动作 动作 in 上下文.动作集)
            {
                if (动作.触发方式 != 枚举_触发方式.序列)
                    continue;

                IReadOnlyList<输入绑定> 段集 = 输入绑定存储.取绑定(动作, 绑定字典);
                if (段集.Count == 0)
                    continue;

                string 首段文本 = 段集[0].转文本();
                if (!普通键表.TryGetValue(首段文本, out 输入动作? 普通动作))
                    continue;

                if (string.Equals(普通动作.标识, 动作.标识, StringComparison.Ordinal))
                    continue;

                日志.警告($"输入上下文<{上下文.标识}>内序列动作<{动作.标识}>的首段键<{首段文本}>与动作<{普通动作.标识}>同键，运行时序列优先（首段只进入等待，不再触发该普通动作）。");
            }
        }

        private static int 取键值(输入绑定 绑定)
        {
            return 绑定.来源 switch
            {
                枚举_输入来源.物理键 => (int)绑定.物理键,
                枚举_输入来源.鼠标键 => (int)绑定.鼠标键,
                枚举_输入来源.滚轮 => (int)绑定.滚轮方向,
                枚举_输入来源.指针拖拽 => (int)绑定.鼠标键,
                _ => 0,
            };
        }
        #endregion 绑定

        #region 顶层安装
        /// <summary>
        /// 安装到顶层窗口：以 Tunnel 阶段拦截键盘、指针与滚轮事件（幂等，可多窗口各自安装）
        /// </summary>
        /// <param name="顶层">目标顶层（窗口或等价宿主）</param>
        public static void 安装(TopLevel 顶层)
        {
            ArgumentNullException.ThrowIfNull(顶层);

            if (!_已安装顶层.Add(顶层))
                return;

            顶层.AddHandler(InputElement.KeyDownEvent, _按键按下处理, RoutingStrategies.Tunnel, true);
            顶层.AddHandler(InputElement.KeyUpEvent, _按键抬起处理, RoutingStrategies.Tunnel, true);
            顶层.AddHandler(InputElement.PointerPressedEvent, _指针按下处理, RoutingStrategies.Tunnel, true);
            顶层.AddHandler(InputElement.PointerReleasedEvent, _指针抬起处理, RoutingStrategies.Tunnel, true);
            顶层.AddHandler(InputElement.PointerMovedEvent, _指针移动处理, RoutingStrategies.Tunnel, true);
            顶层.AddHandler(InputElement.PointerWheelChangedEvent, _滚轮处理, RoutingStrategies.Tunnel, true);

            if (顶层 is Window 窗口)
                窗口.Deactivated += _窗口失活处理;

            日志.记录($"输入管理器已安装到顶层<{顶层.GetType().Name}>。");
        }

        /// <summary>
        /// 从顶层窗口卸载：移除处理函数、退订失焦、取消捕获、清空按住与序列状态并释放计时器，同时清空作用域栈与阻断栈
        /// <para>作用域与阻断都是「一次性运行期状态」：卸载后能力已撤回，残留的令牌会让重新安装后的输入被无主地拦下或吞掉</para>
        /// </summary>
        /// <param name="顶层">目标顶层</param>
        public static void 卸载(TopLevel 顶层)
        {
            if (顶层 == null)
                return;

            if (!_已安装顶层.Remove(顶层))
                return;

            顶层.RemoveHandler(InputElement.KeyDownEvent, _按键按下处理);
            顶层.RemoveHandler(InputElement.KeyUpEvent, _按键抬起处理);
            顶层.RemoveHandler(InputElement.PointerPressedEvent, _指针按下处理);
            顶层.RemoveHandler(InputElement.PointerReleasedEvent, _指针抬起处理);
            顶层.RemoveHandler(InputElement.PointerMovedEvent, _指针移动处理);
            顶层.RemoveHandler(InputElement.PointerWheelChangedEvent, _滚轮处理);

            if (顶层 is Window 窗口)
                窗口.Deactivated -= _窗口失活处理;

            取消全部捕获();
            清空按住状态();
            _作用域栈.Clear();
            _阻断栈.Clear();
            _最近指针位置 = null;

            日志.记录($"输入管理器已从顶层<{顶层.GetType().Name}>卸载。");
        }

        private static void 当窗口失活(object? 发送者, EventArgs 参数)
        {
            取消全部捕获();
            清空按住状态();
        }
        #endregion 顶层安装

        #region 拦截
        private static void 当按键按下(object? 发送者, KeyEventArgs 参数)
        {
            if (参数.Handled || 参数.PhysicalKey == PhysicalKey.None)
                return;

            按键位置 按键 = new 按键位置(枚举_输入来源.物理键, (int)参数.PhysicalKey);
            if (!_按住键集.Add(按键))
                return;

            参数.Handled = 处理按键按下(发送者 as TopLevel, 按键, 参数, true);
        }

        /// <summary>
        /// 处理一次非自动重复的按下：判定顺序为 捕获 → 序列推进 → 阻断 → 索引（序列首段优先）→ 让位 → 条件 → 触发
        /// <para>序列等待中被按到别的键：先清空等待，再把本次按键当重放交给常规匹配 —— 重放不再进入序列等待，
        /// 因此按到另一条序列的首段也不会起新的等待（与《输入动作.序列》的文档一致）</para>
        /// </summary>
        /// <param name="顶层">事件所在的顶层</param>
        /// <param name="按键">命中的按键</param>
        /// <param name="参数">键盘事件参数</param>
        /// <param name="若允许序列启动">false 表示本次是重放，不允许再进入序列等待</param>
        /// <returns>本次按下事件是否消费</returns>
        private static bool 处理按键按下(TopLevel? 顶层, 按键位置 按键, KeyEventArgs 参数, bool 若允许序列启动)
        {
            if (_捕获栈.Count > 0)
            {
                捕获物理键(参数);
                return true;
            }

            IInputElement? 焦点 = 取当前焦点(顶层);
            枚举_修饰键组合 修饰键 = 转换修饰键(参数.KeyModifiers);
            输入条件上下文 条件上下文 = 取键盘条件上下文(焦点);

            bool 若允许本次进入序列 = 若允许序列启动;

            if (_序列等待 != null)
            {
                if (尝试推进序列(按键, 修饰键, 条件上下文))
                    return true;

                if (按键.键值 == (int)PhysicalKey.Escape)
                {
                    清空序列状态();
                    return true;
                }

                清空序列状态();

                若允许本次进入序列 = false;
            }

            if (若阻断归属(焦点 as Visual))
            {
                参数.Handled = true;
                return true;
            }

            return 尝试触发按下(按键, 修饰键, 参数, 焦点, 条件上下文, 若允许本次进入序列);
        }

        private static void 当按键抬起(object? 发送者, KeyEventArgs 参数)
        {
            if (参数.PhysicalKey == PhysicalKey.None)
                return;

            按键位置 按键 = new 按键位置(枚举_输入来源.物理键, (int)参数.PhysicalKey);
            _按住键集.Remove(按键);
            释放按键状态(按键);

            if (_捕获栈.Count > 0)
            {
                参数.Handled = true;
                return;
            }

            if (参数.Handled)
                return;

            IInputElement? 焦点 = 取当前焦点(发送者 as TopLevel);

            if (若阻断归属(焦点 as Visual))
            {
                参数.Handled = true;
                return;
            }

            枚举_修饰键组合 修饰键 = 转换修饰键(参数.KeyModifiers);

            参数.Handled = 尝试触发抬起(按键, 修饰键, 参数, 焦点, 取键盘条件上下文(焦点));
        }

        private static void 当指针按下(object? 发送者, PointerPressedEventArgs 参数)
        {
            if (参数.Handled)
                return;

            if (发送者 is not TopLevel 顶层)
                return;

            if (_捕获栈.Count > 0)
            {
                捕获鼠标键(参数, 顶层);
                return;
            }

            if (若阻断归属(取指针归属元素(参数)))
            {
                参数.Handled = true;
                return;
            }

            if (!若取鼠标键(参数.GetCurrentPoint(顶层).Properties, out 枚举_鼠标键 鼠标键))
                return;

            Point 位置 = 参数.GetPosition(顶层);
            _最近指针位置 = 位置;

            枚举_修饰键组合 修饰键 = 转换修饰键(参数.KeyModifiers);
            输入条件上下文 条件上下文 = 取指针条件上下文(参数, 顶层);

            if (尝试触发拖拽按下(鼠标键, 修饰键, 条件上下文, 位置))
            {
                参数.Handled = true;
                return;
            }

            按键位置 按键 = new 按键位置(枚举_输入来源.鼠标键, (int)鼠标键);
            if (!_按住键集.Add(按键))
                return;

            参数.Handled = 尝试触发按下(按键, 修饰键, null, null, 条件上下文);
        }

        private static void 当指针移动(object? 发送者, PointerEventArgs 参数)
        {
            if (发送者 is not TopLevel 顶层)
                return;

            Point 位置 = 参数.GetPosition(顶层);
            Point? 上次位置 = _最近指针位置;
            _最近指针位置 = 位置;

            按住动作? 记录 = _拖拽记录;
            if (记录 == null)
                return;

            Point 起点 = 上次位置 ?? 位置;
            触发动作(记录.动作, 记录.绑定, false, 记录.修饰键, 枚举_动作相位.按下,
                new Vector(位置.X - 起点.X, 位置.Y - 起点.Y));
        }

        private static void 当指针抬起(object? 发送者, PointerReleasedEventArgs 参数)
        {
            if (!若取鼠标键(参数.InitialPressMouseButton, out 枚举_鼠标键 鼠标键))
                return;

            按键位置 按键 = new 按键位置(枚举_输入来源.鼠标键, (int)鼠标键);
            按键位置 拖拽按键 = new 按键位置(枚举_输入来源.指针拖拽, (int)鼠标键);
            _按住键集.Remove(按键);
            _按住键集.Remove(拖拽按键);
            释放按键状态(按键);

            if (_捕获栈.Count > 0)
            {
                参数.Handled = true;
                return;
            }

            if (释放按键状态(拖拽按键))
            {
                参数.Handled = true;
                return;
            }

            if (参数.Handled)
                return;

            if (若阻断归属(取指针归属元素(参数)))
            {
                参数.Handled = true;
                return;
            }

            枚举_修饰键组合 修饰键 = 转换修饰键(参数.KeyModifiers);

            参数.Handled = 尝试触发抬起(按键, 修饰键, null, null, 取指针条件上下文(参数, 发送者 as TopLevel));
        }

        private static void 当滚轮变化(object? 发送者, PointerWheelEventArgs 参数)
        {
            if (参数.Handled)
                return;

            double 位移 = 参数.Delta.Y;
            if (位移 == 0)
                return;

            if (_捕获栈.Count > 0)
            {
                捕获滚轮(位移, 参数);
                return;
            }

            if (若阻断归属(取指针归属元素(参数)))
            {
                参数.Handled = true;
                return;
            }

            按键位置 按键 = new 按键位置(枚举_输入来源.滚轮,
                (int)(位移 > 0 ? 枚举_滚轮方向.上 : 枚举_滚轮方向.下));
            枚举_修饰键组合 修饰键 = 转换修饰键(参数.KeyModifiers);

            参数.Handled = 尝试触发滚轮(按键, 修饰键, 位移, 取指针条件上下文(参数, 发送者 as TopLevel));
        }

        /// <summary>
        /// 尝试触发按下类动作：顺序为 作用域 → 索引命中（序列首段优先）→ 让位 → 条件 → 优先级裁决 → 触发
        /// <para>作用域不成立不消费事件；让位与条件不成立都只跳过本候选，继续看下一个候选（让位按候选逐个判定）</para>
        /// <para>作用域先于索引判定：范围外的输入既不触发、也不消费，序列首段同样不会在范围外启动</para>
        /// <para>序列首段命中时消费该键并进入等待，不触发动作；同键的普通动作此时不会被看到</para>
        /// </summary>
        /// <param name="按键">命中的按键</param>
        /// <param name="修饰键">触发时的修饰键组合</param>
        /// <param name="参数">键盘事件参数；指针路径为 null（指针没有让位规则，且归属按命中元素判定）</param>
        /// <param name="焦点">当前焦点元素，可为 null</param>
        /// <param name="条件上下文">本次输入的条件上下文</param>
        /// <param name="若允许序列启动">false 表示本次是序列等待期间的重放，不允许再进入序列等待</param>
        /// <returns>本次按下事件是否消费</returns>
        private static bool 尝试触发按下(按键位置 按键, 枚举_修饰键组合 修饰键,
            KeyEventArgs? 参数, IInputElement? 焦点, 输入条件上下文 条件上下文, bool 若允许序列启动 = true)
        {
            if (_捕获栈.Count > 0 || 若为字符输入修饰键(修饰键))
                return false;

            if (!若作用域放行(条件上下文.归属元素, 参数 == null))
                return false;

            if (若允许序列启动 && 尝试启动序列(按键, 修饰键, 参数, 焦点, 条件上下文))
                return true;

            if (!_索引.TryGetValue(new 输入键(按键.来源, 按键.键值, 修饰键), out List<动作条目>? 命中集))
                return false;

            foreach (动作条目 条目 in 命中集)
            {
                if (条目.动作.触发方式 == 枚举_触发方式.抬起)
                    continue;

                if (参数 != null && 若让位(条目.动作, 参数, 焦点))
                    continue;

                if (!若条件成立(条目.动作, 条件上下文))
                    continue;

                switch (条目.动作.触发方式)
                {
                    case 枚举_触发方式.按下:
                        登记按住(条目, 按键, 修饰键);
                        触发动作(条目.动作, 条目.绑定, false, 修饰键);
                        break;
                    case 枚举_触发方式.长按:
                        开始长按(条目, 按键, 修饰键);
                        break;
                    case 枚举_触发方式.按住:
                        登记按住(条目, 按键, 修饰键);
                        触发动作(条目.动作, 条目.绑定, false, 修饰键, 枚举_动作相位.按下, new Vector(0d, 0d));
                        break;
                    case 枚举_触发方式.数值:
                        触发动作(条目.动作, 条目.绑定, false, 修饰键, 枚举_动作相位.按下, new Vector(1d, 0d));
                        break;
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// 尝试启动序列：首段命中即消费该键并进入等待（不触发动作）
        /// <para>让位与条件对首段同样生效，且都只跳过该候选：整条候选链都让位时不消费、也不进入等待</para>
        /// </summary>
        /// <param name="按键">命中的按键</param>
        /// <param name="修饰键">触发时的修饰键组合</param>
        /// <param name="参数">键盘事件参数；指针路径为 null</param>
        /// <param name="焦点">当前焦点元素，可为 null</param>
        /// <param name="条件上下文">本次输入的条件上下文</param>
        /// <returns>是否已进入序列等待（进入即消费）</returns>
        private static bool 尝试启动序列(按键位置 按键, 枚举_修饰键组合 修饰键,
            KeyEventArgs? 参数, IInputElement? 焦点, 输入条件上下文 条件上下文)
        {
            if (!_序列首段索引.TryGetValue(new 输入键(按键.来源, 按键.键值, 修饰键), out List<动作条目>? 候选集))
                return false;

            foreach (动作条目 条目 in 候选集)
            {
                if (参数 != null && 若让位(条目.动作, 参数, 焦点))
                    continue;

                if (!若条件成立(条目.动作, 条件上下文))
                    continue;

                开始序列等待(条目);
                return true;
            }

            return false;
        }

        /// <summary>
        /// 尝试启动指针拖拽：命中即触发一次《相位 按下、数值 (0, 0)》，并记住起点供后续移动算位移
        /// <para>拖拽只对《枚举_触发方式.数值》的动作生效；条件不成立时跳过候选，不消费</para>
        /// <para>作用域不成立时不触发也不消费：拖拽的起手属于指针类输入，按命中元素判定归属</para>
        /// </summary>
        /// <param name="鼠标键">按下的鼠标键</param>
        /// <param name="修饰键">按下时的修饰键组合</param>
        /// <param name="条件上下文">本次输入的条件上下文</param>
        /// <param name="按下位置">按下位置（顶层坐标系），拖拽位移的起点</param>
        /// <returns>是否命中拖拽动作（命中即消费）</returns>
        private static bool 尝试触发拖拽按下(枚举_鼠标键 鼠标键, 枚举_修饰键组合 修饰键,
            输入条件上下文 条件上下文, Point 按下位置)
        {
            if (_拖拽记录 != null || 若为字符输入修饰键(修饰键))
                return false;

            if (!若作用域放行(条件上下文.归属元素, true))
                return false;

            if (!_索引.TryGetValue(new 输入键(枚举_输入来源.指针拖拽, (int)鼠标键, 修饰键),
                    out List<动作条目>? 命中集))
                return false;

            foreach (动作条目 条目 in 命中集)
            {
                if (条目.动作.触发方式 != 枚举_触发方式.数值)
                    continue;

                if (!若条件成立(条目.动作, 条件上下文))
                    continue;

                var 记录 = new 按住动作
                {
                    动作 = 条目.动作,
                    绑定 = 条目.绑定,
                    按键 = new 按键位置(枚举_输入来源.指针拖拽, (int)鼠标键),
                    修饰键 = 修饰键,
                    按下时间戳 = Stopwatch.GetTimestamp(),
                };

                _按住动作表.Add(记录);
                _拖拽记录 = 记录;
                _最近指针位置 = 按下位置;

                触发动作(条目.动作, 条目.绑定, false, 修饰键, 枚举_动作相位.按下, new Vector(0d, 0d));

                return true;
            }

            return false;
        }

        /// <summary>
        /// 尝试触发抬起类动作：顺序为 作用域 → 索引命中 → 让位 → 条件 → 优先级裁决 → 触发
        /// <para>作用域与让位都不消费事件：范围外的抬起既不触发动作，也不标记为已处理；
        /// 让位只跳过该候选，同键的其它候选照常裁决</para>
        /// </summary>
        /// <param name="按键">命中的按键</param>
        /// <param name="修饰键">触发时的修饰键组合</param>
        /// <param name="参数">键盘事件参数；指针路径为 null（指针没有让位规则，且归属按命中元素判定）</param>
        /// <param name="焦点">当前焦点元素，可为 null</param>
        /// <param name="条件上下文">本次输入的条件上下文</param>
        /// <returns>本次抬起事件是否消费</returns>
        private static bool 尝试触发抬起(按键位置 按键, 枚举_修饰键组合 修饰键,
            KeyEventArgs? 参数, IInputElement? 焦点, 输入条件上下文 条件上下文)
        {
            if (_捕获栈.Count > 0 || 若为字符输入修饰键(修饰键))
                return false;

            if (!若作用域放行(条件上下文.归属元素, 参数 == null))
                return false;

            if (!_索引.TryGetValue(new 输入键(按键.来源, 按键.键值, 修饰键), out List<动作条目>? 命中集))
                return false;

            foreach (动作条目 条目 in 命中集)
            {
                if (条目.动作.触发方式 != 枚举_触发方式.抬起)
                    continue;

                if (参数 != null && 若让位(条目.动作, 参数, 焦点))
                    continue;

                if (!若条件成立(条目.动作, 条件上下文))
                    continue;

                触发动作(条目.动作, 条目.绑定, false, 修饰键);
                return true;
            }

            return false;
        }

        /// <summary>
        /// 尝试触发滚轮动作：顺序为 作用域 → 索引命中 → 条件 → 优先级裁决 → 触发
        /// <para>《按下》触发方式给出数值 (1, 0)，《数值》触发方式给出数值 (0, 刻度)，小数刻度如实传递</para>
        /// <para>作用域不成立时不触发也不消费：滚轮属于指针类输入，按命中元素判定归属</para>
        /// </summary>
        /// <param name="按键">命中的滚轮方向</param>
        /// <param name="修饰键">触发时的修饰键组合</param>
        /// <param name="位移">本次滚轮事件的纵向刻度</param>
        /// <param name="条件上下文">本次输入的条件上下文</param>
        /// <returns>本次滚轮事件是否消费：命中动作时取该动作的《若消费滚轮》，未命中、条件不成立或字符输入修饰键时不消费</returns>
        private static bool 尝试触发滚轮(按键位置 按键, 枚举_修饰键组合 修饰键, double 位移,
            输入条件上下文 条件上下文)
        {
            if (_捕获栈.Count > 0 || 若为字符输入修饰键(修饰键))
                return false;

            if (!若作用域放行(条件上下文.归属元素, true))
                return false;

            if (!_索引.TryGetValue(new 输入键(按键.来源, 按键.键值, 修饰键), out List<动作条目>? 命中集))
                return false;

            foreach (动作条目 条目 in 命中集)
            {
                if (条目.动作.触发方式 is not (枚举_触发方式.按下 or 枚举_触发方式.数值))
                    continue;

                if (!若条件成立(条目.动作, 条件上下文))
                    continue;

                if (条目.动作.触发方式 == 枚举_触发方式.数值)
                    触发动作(条目.动作, 条目.绑定, false, 修饰键, 枚举_动作相位.按下, new Vector(0d, 位移));
                else
                    触发动作(条目.动作, 条目.绑定, false, 修饰键);

                return 条目.动作.若消费滚轮;
            }

            return false;
        }

        /// <summary>
        /// 求值动作的生效条件：无条件的动作一律视为成立
        /// </summary>
        /// <param name="动作">候选动作</param>
        /// <param name="条件上下文">本次输入的条件上下文</param>
        /// <returns>条件是否成立</returns>
        private static bool 若条件成立(输入动作 动作, 输入条件上下文 条件上下文)
        {
            输入条件? 条件 = 动作.条件;
            return 条件 == null || 条件.若成立(条件上下文);
        }

        private static void 登记按住(动作条目 条目, 按键位置 按键, 枚举_修饰键组合 修饰键)
        {
            _按住动作表.Add(new 按住动作
            {
                动作 = 条目.动作,
                绑定 = 条目.绑定,
                按键 = 按键,
                修饰键 = 修饰键,
                按下时间戳 = Stopwatch.GetTimestamp(),
            });
        }

        private static void 开始长按(动作条目 条目, 按键位置 按键, 枚举_修饰键组合 修饰键)
        {
            var 计时器 = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(条目.动作.长按间隔毫秒),
            };

            var 记录 = new 按住动作
            {
                动作 = 条目.动作,
                绑定 = 条目.绑定,
                按键 = 按键,
                修饰键 = 修饰键,
                按下时间戳 = Stopwatch.GetTimestamp(),
                计时器 = 计时器,
            };

            计时器.Tick += (发送者, 参数) => 当长按计时到达(记录, 修饰键);
            _按住动作表.Add(记录);
            计时器.Start();
        }

        private static void 当长按计时到达(按住动作 记录, 枚举_修饰键组合 修饰键)
        {
            if (!_按住动作表.Contains(记录))
            {
                停止计时器(记录);
                return;
            }

            bool 若续发 = 记录.若已触发;
            记录.若已触发 = true;

            触发动作(记录.动作, 记录.绑定, 若续发, 修饰键);

            if (!记录.动作.若重复)
                停止计时器(记录);
        }

        /// <summary>
        /// 广播动作触发：旧触发方式走这个重载，相位恒为《按下》、数值恒为 (1, 0)
        /// </summary>
        /// <param name="动作">被触发的动作</param>
        /// <param name="绑定">命中的绑定</param>
        /// <param name="若重复">本次触发是否来自长按续发</param>
        /// <param name="修饰键">触发时的修饰键组合</param>
        private static void 触发动作(输入动作 动作, 输入绑定 绑定, bool 若重复, 枚举_修饰键组合 修饰键)
        {
            触发动作(动作, 绑定, 若重复, 修饰键, 枚举_动作相位.按下, new Vector(1d, 0d));
        }

        /// <summary>
        /// 广播动作触发（带相位与数值）
        /// </summary>
        /// <param name="动作">被触发的动作</param>
        /// <param name="绑定">命中的绑定</param>
        /// <param name="若重复">本次触发是否来自长按续发</param>
        /// <param name="修饰键">触发时的修饰键组合</param>
        /// <param name="相位">动作相位</param>
        /// <param name="数值">动作数值</param>
        private static void 触发动作(输入动作 动作, 输入绑定 绑定, bool 若重复, 枚举_修饰键组合 修饰键,
            枚举_动作相位 相位, Vector 数值)
        {
            触发动作(动作, 绑定, 若重复, 修饰键, 相位, 数值, 0);
        }

        /// <summary>
        /// 广播动作触发（带相位、数值与序列段数）
        /// </summary>
        /// <param name="动作">被触发的动作</param>
        /// <param name="绑定">命中的绑定</param>
        /// <param name="若重复">本次触发是否来自长按续发</param>
        /// <param name="修饰键">触发时的修饰键组合</param>
        /// <param name="相位">动作相位</param>
        /// <param name="数值">动作数值</param>
        /// <param name="序列段数">本次命中的序列段数；非序列动作为 0</param>
        private static void 触发动作(输入动作 动作, 输入绑定 绑定, bool 若重复, 枚举_修饰键组合 修饰键,
            枚举_动作相位 相位, Vector 数值, int 序列段数)
        {
            try
            {
                当动作触发后事件.触发(new 输入动作触发参数(动作, 绑定, 若重复, 修饰键, DateTime.Now, 相位, 数值, 序列段数));
            }
            catch (Exception 异常)
            {
                日志.报错($"输入动作<{动作.标识}>的订阅回调抛出异常，异常信息如下:\n{异常}");
            }
        }

        /// <summary>
        /// 按键 / 鼠标键被松开：停止计时器、移出按住集合；《按住》动作在此补发相位《抬起》并带上实际按住秒数，
        /// 指针拖拽在此补发相位《抬起》并给出数值 (0, 0)
        /// <para>先移出集合再补发，因此同一记录不会重复补发，回调里查《若按下》也已为假</para>
        /// <para>先取快照再遍历、按记录从《按住动作表》移除（不是按下标移除）：补发时订阅者重入
        /// （推入阻断 / 推入捕获 / 卸载 / 重置都会清空按住状态）也不会下标越界，剩下的记录仍各自收到终态相位</para>
        /// </summary>
        /// <param name="按键">被松开的按键位置</param>
        /// <returns>本次释放是否结束了指针拖拽（拖拽的《抬起》已在此补发）</returns>
        private static bool 释放按键状态(按键位置 按键)
        {
            bool 若拖拽抬起 = false;
            按住动作[] 快照 = _按住动作表.ToArray();

            for (int 序号 = 快照.Length - 1; 序号 >= 0; 序号--)
            {
                按住动作 记录 = 快照[序号];
                if (!记录.按键.Equals(按键))
                    continue;

                停止计时器(记录);
                _按住动作表.Remove(记录);

                if (记录.动作.触发方式 == 枚举_触发方式.按住)
                {
                    触发动作(记录.动作, 记录.绑定, false, 记录.修饰键, 枚举_动作相位.抬起,
                        new Vector(取已按住秒数(记录), 0d));
                    continue;
                }

                if (记录.动作.触发方式 != 枚举_触发方式.数值 || 记录.按键.来源 != 枚举_输入来源.指针拖拽)
                    continue;

                if (ReferenceEquals(_拖拽记录, 记录))
                    _拖拽记录 = null;

                触发动作(记录.动作, 记录.绑定, false, 记录.修饰键, 枚举_动作相位.抬起, new Vector(0d, 0d));
                若拖拽抬起 = true;
            }

            return 若拖拽抬起;
        }

        /// <summary>
        /// 清空按住状态与序列状态：停表并移出全部记录，随后对触发方式为《按住》的动作补发相位《取消》（数值 X 为已按住秒数），
        /// 对指针拖拽补发相位《取消》（数值 (0, 0)）
        /// <para>先取快照再清集合再补发：补发只发生一次，回调里再触发清空也不会重入补发</para>
        /// <para>阻断推入、捕获推入、卸载、失焦、重置与上下文切换都走这一条路径，因此序列等待与按压态在任何取消路径上都不会残留</para>
        /// </summary>
        private static void 清空按住状态()
        {
            清空序列状态();

            var 待取消 = new List<按住动作>(_按住动作表.Count);

            foreach (按住动作 记录 in _按住动作表)
            {
                停止计时器(记录);
                if (记录.动作.触发方式 == 枚举_触发方式.按住
                    || (记录.动作.触发方式 == 枚举_触发方式.数值 && 记录.按键.来源 == 枚举_输入来源.指针拖拽))
                    待取消.Add(记录);
            }

            _按住动作表.Clear();
            _按住键集.Clear();
            _拖拽记录 = null;

            foreach (按住动作 记录 in 待取消)
            {
                if (记录.动作.触发方式 == 枚举_触发方式.按住)
                {
                    触发动作(记录.动作, 记录.绑定, false, 记录.修饰键, 枚举_动作相位.取消,
                        new Vector(取已按住秒数(记录), 0d));
                    continue;
                }

                触发动作(记录.动作, 记录.绑定, false, 记录.修饰键, 枚举_动作相位.取消, new Vector(0d, 0d));
            }
        }

        private static double 取已按住秒数(按住动作 记录)
        {
            return (Stopwatch.GetTimestamp() - 记录.按下时间戳) / (double)Stopwatch.Frequency;
        }

        private static void 停止计时器(按住动作 记录)
        {
            if (记录.计时器 == null)
                return;

            记录.计时器.Stop();
            记录.计时器 = null;
        }

        private static IInputElement? 取当前焦点(TopLevel? 顶层)
        {
            return 顶层?.FocusManager?.GetFocusedElement();
        }

        private static 枚举_修饰键组合 转换修饰键(KeyModifiers 修饰键)
        {
            枚举_修饰键组合 结果 = 枚举_修饰键组合.无;

            if ((修饰键 & KeyModifiers.Control) != 0)
                结果 |= 枚举_修饰键组合.Ctrl;
            if ((修饰键 & KeyModifiers.Shift) != 0)
                结果 |= 枚举_修饰键组合.Shift;
            if ((修饰键 & KeyModifiers.Alt) != 0)
                结果 |= 枚举_修饰键组合.Alt;
            if ((修饰键 & KeyModifiers.Meta) != 0)
                结果 |= 枚举_修饰键组合.Meta;

            return 结果;
        }

        private static bool 若取鼠标键(PointerPointProperties 属性, out 枚举_鼠标键 鼠标键)
        {
            if (属性.IsMiddleButtonPressed)
            {
                鼠标键 = 枚举_鼠标键.中键;
                return true;
            }

            if (属性.IsRightButtonPressed)
            {
                鼠标键 = 枚举_鼠标键.右键;
                return true;
            }

            鼠标键 = default;
            return false;
        }

        private static bool 若取鼠标键(MouseButton 按键, out 枚举_鼠标键 鼠标键)
        {
            switch (按键)
            {
                case MouseButton.Middle:
                    鼠标键 = 枚举_鼠标键.中键;
                    return true;
                case MouseButton.Right:
                    鼠标键 = 枚举_鼠标键.右键;
                    return true;
                default:
                    鼠标键 = default;
                    return false;
            }
        }
        #endregion 拦截

        #region 序列
        /// <summary>
        /// 从首段命中开始等待：起一个超时计时器，超时即清空等待（不触发动作）
        /// </summary>
        /// <param name="条目">命中的序列首段条目</param>
        private static void 开始序列等待(动作条目 条目)
        {
            清空序列状态();

            var 计时器 = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(条目.动作.序列超时毫秒),
            };

            var 等待 = new 序列等待
            {
                动作 = 条目.动作,
                已命中段数 = 1,
                计时器 = 计时器,
            };

            计时器.Tick += (发送者, 参数) => 当序列超时(等待);
            _序列等待 = 等待;
            计时器.Start();
        }

        /// <summary>
        /// 推进序列：命中下一段即消费并前进（中间段重置超时），末段消费并触发动作一次
        /// <para>不匹配返回 false —— 由调用方决定清空等待并把该键重放给常规匹配</para>
        /// </summary>
        /// <param name="按键">本次按下的按键</param>
        /// <param name="修饰键">本次按下的修饰键组合</param>
        /// <param name="条件上下文">本次输入的条件上下文</param>
        /// <returns>是否推进成功（成功即消费）</returns>
        private static bool 尝试推进序列(按键位置 按键, 枚举_修饰键组合 修饰键, 输入条件上下文 条件上下文)
        {
            序列等待 等待 = _序列等待!;
            IReadOnlyList<输入绑定> 段集 = 输入绑定存储.取绑定(等待.动作, 绑定字典);

            if (段集.Count < 2 || 等待.已命中段数 >= 段集.Count)
            {
                清空序列状态();
                return false;
            }

            输入绑定 期望段 = 段集[等待.已命中段数];
            if (期望段.来源 != 按键.来源 || 取键值(期望段) != 按键.键值 || 期望段.修饰键 != 修饰键)
                return false;

            int 已命中段数 = 等待.已命中段数 + 1;
            if (已命中段数 < 段集.Count)
            {
                等待.已命中段数 = 已命中段数;
                重置序列计时器(等待);
                return true;
            }

            清空序列状态();

            if (若条件成立(等待.动作, 条件上下文))
                触发动作(等待.动作, 期望段, false, 修饰键, 枚举_动作相位.按下, new Vector(1d, 0d), 段集.Count);

            return true;
        }

        private static void 当序列超时(序列等待 等待)
        {
            停止序列计时器(等待);

            if (ReferenceEquals(_序列等待, 等待))
                _序列等待 = null;
        }

        /// <summary>
        /// 清空序列等待（超时、Esc、阻断、捕获、卸载、失焦、重置与上下文切换共用这一条路径）
        /// </summary>
        private static void 清空序列状态()
        {
            序列等待? 等待 = _序列等待;
            if (等待 == null)
                return;

            _序列等待 = null;
            停止序列计时器(等待);
        }

        private static void 重置序列计时器(序列等待 等待)
        {
            if (等待.计时器 == null)
                return;

            等待.计时器.Stop();
            等待.计时器.Start();
        }

        private static void 停止序列计时器(序列等待 等待)
        {
            if (等待.计时器 == null)
                return;

            等待.计时器.Stop();
            等待.计时器 = null;
        }
        #endregion 序列

        #region 文本输入判定
        /// <summary>
        /// 注册一条文本输入判定：让自定义控件声明「这是文本输入区」，聚焦后与内置文本控件享受同一套让位规则
        /// <para>判定参数为当前焦点元素（object?，运行时是 IInputElement）：返回 true 表示它是文本输入区</para>
        /// <para>多条判定取并集（任一为真即视为文本输入）；重复注册同一委托会被忽略并记警告，不抛异常</para>
        /// <para>判定抛出的异常一律捕获、记 NLog 警告并按 false 处理，避免用户判定打断输入链</para>
        /// <para>与《输入条件》的区域条件不同：文本输入判定回答「焦点是不是在编辑文本」，让位规则与《若为文本输入区》共用同一批判定；
        /// 要让单个动作「焦点不在文本输入区才生效」，用《输入条件.当焦点不在文本输入区》</para>
        /// <para>《重置》会清空全部已注册判定（与其它静态状态一致）</para>
        /// </summary>
        /// <param name="判定">文本输入判定：参数为焦点元素，返回是否为文本输入区</param>
        /// <exception cref="ArgumentNullException">判定为 null</exception>
        public static void 注册文本输入判定(Func<object?, bool> 判定)
        {
            ArgumentNullException.ThrowIfNull(判定);

            if (_文本输入判定表.Contains(判定))
            {
                日志.警告("文本输入判定重复注册，本次已忽略。");
                return;
            }

            _文本输入判定表.Add(判定);
        }

        /// <summary>
        /// 注销一条文本输入判定
        /// </summary>
        /// <param name="判定">要注销的判定（须与注册时是同一个委托实例）</param>
        /// <returns>注销成功返回 true；未注册或判定为 null 返回 false 并记警告，不抛异常</returns>
        public static bool 注销文本输入判定(Func<object?, bool> 判定)
        {
            if (判定 == null)
            {
                日志.警告("文本输入判定为空，本次注销已忽略。");
                return false;
            }

            if (_文本输入判定表.Remove(判定))
                return true;

            日志.警告("文本输入判定未注册，本次注销已忽略。");
            return false;
        }

        /// <summary>
        /// 判定元素是否落在文本输入区：内置类型（TextBox / SelectableTextBlock / AutoCompleteBox / 可编辑 ComboBox，
        /// 沿逻辑父链（<c>Control.Parent</c>）上溯）任一命中，或任一已注册文本输入判定返回 true
        /// <para>这里上溯用的是逻辑父链（<c>Control.Parent</c>），与阻断 / 作用域使用的视觉父链判定（《控件子树》）是两套口径：
        /// 前者回答「是不是文本输入区」，后者回答「在不在子树内」，两者互不复用</para>
        /// <para>让位规则调用本方法，动作让位与《输入条件.当焦点不在文本输入区》的口径完全一致（同一段代码）</para>
        /// <para>列表控件（SelectingItemsControl 及其派生）不属于文本输入区，由《若为列表焦点》单独成类</para>
        /// <para>传 null 或非 Visual 的元素一律返回 false；已注册判定抛异常时记 NLog 警告并按 false 处理</para>
        /// </summary>
        /// <param name="元素">待判定元素（通常传当前焦点元素），可为 null</param>
        /// <returns>是文本输入区返回 true</returns>
        public static bool 若为文本输入区(object? 元素)
        {
            if (元素 is not Visual)
                return false;

            for (Control? 当前 = 元素 as Control; 当前 != null; 当前 = 当前.Parent as Control)
            {
                switch (当前)
                {
                    case TextBox:
                    case SelectableTextBlock:
                    case AutoCompleteBox:
                        return true;
                    case ComboBox 下拉框:
                        return 下拉框.IsEditable;
                }
            }

            return 若文本判定命中(元素);
        }

        /// <summary>
        /// 求值已注册的文本输入判定（任一返回 true 即视为文本输入）
        /// </summary>
        /// <param name="元素">当前焦点元素</param>
        /// <returns>任一判定返回 true 时返回 true；单个判定抛异常时记警告并按 false 处理，继续看下一条</returns>
        private static bool 若文本判定命中(object 元素)
        {
            for (int 序号 = 0; 序号 < _文本输入判定表.Count; 序号++)
            {
                bool 结果;

                try
                {
                    结果 = _文本输入判定表[序号](元素);
                }
                catch (Exception 异常)
                {
                    日志.警告($"文本输入判定抛出异常，本次按非文本输入处理。异常信息如下:\n{异常}");
                    continue;
                }

                if (结果)
                    return true;
            }

            return false;
        }
        #endregion 文本输入判定

        #region 让位规则
        /// <summary>
        /// 让位判定：焦点在文本输入区（内置类型或已注册判定）或列表控件上时，把按键交还控件（不触发动作、不消费事件）
        /// <para>两个类别互不混用，先判文本输入区、再判列表控件</para>
        /// <para>文本输入区：在无修饰字符键、Backspace / Delete、方向键 / Home / End、Ctrl+C/V/X/A/Z 上让位，
        /// 《若在文本输入中生效》的动作照常穿透；要「只在焦点不在文本输入区时才生效」用《输入条件.当焦点不在文本输入区》</para>
        /// <para>列表控件：方向键 / Enter / 空格让位；列表不算文本输入区，文本输入开关不参与</para>
        /// </summary>
        private static bool 若让位(输入动作 动作, KeyEventArgs 参数, IInputElement? 焦点)
        {
            if (焦点 == null)
                return false;

            if (若为文本输入区(焦点))
                return !动作.若在文本输入中生效 && 若文本消耗键(参数);

            if (若为列表焦点(焦点))
                return 若列表导航键(参数.Key);

            return false;
        }

        private static bool 若为列表焦点(IInputElement 焦点)
        {
            for (Control? 当前 = 焦点 as Control; 当前 != null; 当前 = 当前.Parent as Control)
            {
                if (当前 is SelectingItemsControl)
                    return true;
            }

            return false;
        }

        private static bool 若文本消耗键(KeyEventArgs 参数)
        {
            if (若为字符键(参数.Key) && (参数.KeyModifiers & ~KeyModifiers.Shift) == KeyModifiers.None)
                return true;

            switch (参数.Key)
            {
                case Key.Back:
                case Key.Delete:
                case Key.Left:
                case Key.Right:
                case Key.Up:
                case Key.Down:
                case Key.Home:
                case Key.End:
                    return true;
            }

            if (参数.KeyModifiers != KeyModifiers.Control)
                return false;

            switch (参数.Key)
            {
                case Key.C:
                case Key.V:
                case Key.X:
                case Key.A:
                case Key.Z:
                    return true;
                default:
                    return false;
            }
        }

        private static bool 若列表导航键(Key 键)
        {
            switch (键)
            {
                case Key.Left:
                case Key.Right:
                case Key.Up:
                case Key.Down:
                case Key.Enter:
                case Key.Space:
                    return true;
                default:
                    return false;
            }
        }

        private static bool 若为字符键(Key 键)
        {
            switch (键)
            {
                case Key.None:
                case Key.Escape:
                case Key.Tab:
                case Key.Enter:
                case Key.Back:
                case Key.Delete:
                case Key.Insert:
                case Key.Left:
                case Key.Right:
                case Key.Up:
                case Key.Down:
                case Key.Home:
                case Key.End:
                case Key.PageUp:
                case Key.PageDown:
                case Key.LeftCtrl:
                case Key.RightCtrl:
                case Key.LeftShift:
                case Key.RightShift:
                case Key.LeftAlt:
                case Key.RightAlt:
                case Key.LWin:
                case Key.RWin:
                case Key.CapsLock:
                case Key.NumLock:
                case Key.Scroll:
                case Key.Pause:
                case Key.PrintScreen:
                    return false;
                default:
                    return !(键 >= Key.F1 && 键 <= Key.F24);
            }
        }

        private static bool 若为字符输入修饰键(枚举_修饰键组合 修饰键)
        {
            return 修饰键 == (枚举_修饰键组合.Ctrl | 枚举_修饰键组合.Alt);
        }
        #endregion 让位规则

        #region 焦点导航
        /// <summary>
        /// 按方向移动焦点（供业务动作与《导航动作集》调用），内部走 Avalonia 的 IFocusManager
        /// <para>目标顶层优先取「焦点元素所在的顶层」（TopLevel.GetTopLevel(焦点元素)），取不到时退化为已安装的顶层；
        /// 没有可用顶层时返回 false</para>
        /// <para>下一个 / 上一个 / 左 / 右 / 上 / 下 走 TryMoveFocus；第一个 / 最后一个 走 FindFirstFocusableElement / FindLastFocusableElement
        /// 再落焦（Avalonia 的 TryMoveFocus 只接受前六个方向）</para>
        /// <para>返回是否真的移动：以移动前后的焦点元素是否变化为准 —— 没有可移向的焦点（含只剩一个可聚焦控件、越界后回到原处）
        /// 时返回 false 并记一条日志，不静默</para>
        /// </summary>
        /// <param name="方向">导航方向</param>
        /// <returns>焦点确实移到了另一个元素返回 true；没有可用顶层、顶层没有焦点管理器或焦点保持不动返回 false</returns>
        public static bool 移动焦点(枚举_导航方向 方向)
        {
            TopLevel? 顶层 = 取导航顶层();
            if (顶层 == null)
            {
                日志.记录($"移动焦点未执行：当前没有可用顶层（已安装 {_已安装顶层.Count} 个，焦点元素也不在任何顶层内），方向为<{方向}>。");
                return false;
            }

            IFocusManager? 焦点管理器 = 顶层.FocusManager;
            if (焦点管理器 == null)
            {
                日志.记录($"移动焦点未执行：顶层<{顶层.GetType().Name}>没有焦点管理器，方向为<{方向}>。");
                return false;
            }

            IInputElement? 原焦点 = 焦点管理器.GetFocusedElement();

            if (方向 is 枚举_导航方向.第一个 or 枚举_导航方向.最后一个)
            {
                IInputElement? 目标焦点 = 方向 == 枚举_导航方向.第一个
                    ? 焦点管理器.FindFirstFocusableElement()
                    : 焦点管理器.FindLastFocusableElement();

                if (目标焦点 == null)
                {
                    日志.记录($"移动焦点未生效：顶层<{顶层.GetType().Name}>内没有任何可聚焦元素，方向为<{方向}>。");
                    return false;
                }

                焦点管理器.Focus(目标焦点, NavigationMethod.Tab, KeyModifiers.None);
            }
            else if (!焦点管理器.TryMoveFocus(转换导航方向(方向)))
            {
                日志.记录($"移动焦点未生效：顶层<{顶层.GetType().Name}>内没有可移向<{方向}>的焦点元素，焦点保持不动。");
                return false;
            }

            if (ReferenceEquals(焦点管理器.GetFocusedElement(), 原焦点))
            {
                日志.记录($"移动焦点未生效：顶层<{顶层.GetType().Name}>内没有可移向<{方向}>的焦点元素，焦点保持不动。");
                return false;
            }

            return true;
        }

        /// <summary>
        /// 取导航的目标顶层：先按当前焦点元素反查它所在的顶层，取不到再退化为已安装的顶层
        /// </summary>
        /// <returns>目标顶层；两者都没有时返回 null</returns>
        private static TopLevel? 取导航顶层()
        {
            foreach (TopLevel 顶层 in _已安装顶层)
            {
                if (顶层.FocusManager?.GetFocusedElement() is Visual 焦点元素
                    && TopLevel.GetTopLevel(焦点元素) is TopLevel 焦点顶层)
                    return 焦点顶层;
            }

            return _已安装顶层.FirstOrDefault();
        }

        private static NavigationDirection 转换导航方向(枚举_导航方向 方向)
        {
            return 方向 switch
            {
                枚举_导航方向.上一个 => NavigationDirection.Previous,
                枚举_导航方向.左 => NavigationDirection.Left,
                枚举_导航方向.右 => NavigationDirection.Right,
                枚举_导航方向.上 => NavigationDirection.Up,
                枚举_导航方向.下 => NavigationDirection.Down,
                枚举_导航方向.第一个 => NavigationDirection.First,
                枚举_导航方向.最后一个 => NavigationDirection.Last,
                _ => NavigationDirection.Next,
            };
        }

        /// <summary>
        /// 确保导航自动分发的订阅已建立：首次《注册上下文》或《初始化》时订阅一次，之后由《若已订阅导航分发》挡住重复订阅
        /// <para>惰性幂等：只《安装》+《注册上下文》的宿主（测试宿主、不跑启动系统的场景）也吃得到导航分发；
        /// 《重置》不退订，因此重置后再注册不会二次订阅、也就不会一次按键走两格焦点</para>
        /// </summary>
        private static void 确保导航分发已订阅()
        {
            if (_若已订阅导航分发)
                return;

            当动作触发后事件.订阅(当动作触发后分发导航);
            _若已订阅导航分发 = true;
        }

        /// <summary>
        /// 导航自动分发：动作标识属于《导航动作集》时按对应方向调用《移动焦点》，业务只需注册动作并绑键
        /// </summary>
        /// <param name="参数">触发参数</param>
        private static void 当动作触发后分发导航(输入动作触发参数 参数)
        {
            if (!导航动作集.若为导航动作(参数.动作.标识, out 枚举_导航方向 方向))
                return;

            移动焦点(方向);
        }
        #endregion 焦点导航

        #region 内部类型
        private readonly record struct 按键位置(枚举_输入来源 来源, int 键值);

        private readonly record struct 输入键(枚举_输入来源 来源, int 键值, 枚举_修饰键组合 修饰键);

        private readonly record struct 动作条目(输入动作 动作, 输入绑定 绑定, int 优先级, int 注册序号);

        private sealed class 捕获层
        {
            public 捕获层(Action<输入绑定?> 回调)
            {
                this.回调 = 回调;
            }

            public Action<输入绑定?> 回调 { get; }

            public bool 若已结束 { get; set; }
        }

        private sealed class 上下文层
        {
            public 上下文层(string 标识, string 来源说明)
            {
                this.标识 = 标识;
                this.来源说明 = 来源说明;
            }

            public string 标识 { get; }

            public string 来源说明 { get; }
        }

        private sealed class 按住动作
        {
            public required 输入动作 动作 { get; init; }

            public required 输入绑定 绑定 { get; init; }

            public required 按键位置 按键 { get; init; }

            public required 枚举_修饰键组合 修饰键 { get; init; }

            public required long 按下时间戳 { get; init; }

            public bool 若已触发 { get; set; }

            public DispatcherTimer? 计时器 { get; set; }
        }

        private sealed class 序列等待
        {
            public required 输入动作 动作 { get; init; }

            public int 已命中段数 { get; set; }

            public DispatcherTimer? 计时器 { get; set; }
        }
        #endregion 内部类型
    }
}
