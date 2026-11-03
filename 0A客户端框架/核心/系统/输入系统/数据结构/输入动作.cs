using System;
using System.Collections.Generic;
using System.Linq;

namespace _壁纸引擎工具箱.核心.输入系统
{
    /// <summary>
    /// 可动作化的输入定义：标识（稳定契约）、显示名词条键、触发方式、长按参数与默认绑定集
    /// <para>标识发布后不可改动，它既是绑定字典的键，也是外部查询动作的凭证</para>
    /// <para>动作本身不可变：要给它默认键请用《带默认绑定》取副本，要给它生效条件请用《带条件》取副本，
    /// 静态单例（如《导航动作集》）因此可以放心共享</para>
    /// </summary>
    public sealed class 输入动作
    {
        /// <summary>
        /// 长按间隔的默认值（毫秒）
        /// </summary>
        public const int 默认长按间隔毫秒 = 400;

        /// <summary>
        /// 构造输入动作
        /// </summary>
        /// <param name="标识">动作唯一标识，不可为空</param>
        /// <param name="显示名词条键">界面显示名的本地化词条键</param>
        /// <param name="触发方式">触发方式</param>
        /// <param name="默认绑定">默认绑定集</param>
        /// <param name="长按间隔毫秒">长按间隔（毫秒），默认 400</param>
        /// <param name="若重复">长按是否按间隔续发，默认 false</param>
        /// <param name="若在文本输入中生效">文本输入聚焦时是否仍然触发，默认 false</param>
        /// <param name="若消费滚轮">滚轮命中本动作时是否消费事件，默认 false</param>
        /// <param name="条件">生效条件，null 表示无条件生效</param>
        /// <exception cref="ArgumentException">标识为空或空白，或序列动作的段数不是 2 或 3</exception>
        /// <exception cref="ArgumentOutOfRangeException">长按间隔不大于 0</exception>
        public 输入动作(string 标识, string 显示名词条键, 枚举_触发方式 触发方式,
            IReadOnlyList<输入绑定> 默认绑定, int 长按间隔毫秒 = 默认长按间隔毫秒,
            bool 若重复 = false, bool 若在文本输入中生效 = false, bool 若消费滚轮 = false,
            输入条件? 条件 = null)
            : this(标识, 显示名词条键, 触发方式, 默认绑定, 长按间隔毫秒, 若重复, 若在文本输入中生效,
                若消费滚轮, 条件, 0)
        {
        }

        /// <summary>
        /// 全量构造：全部只读属性在这里一次性定型
        /// <para>建动作与派生副本（《带默认绑定》《带条件》）都只走这一处，新增属性时编译器会强制两边同步补全，不会漏拷</para>
        /// </summary>
        /// <param name="标识">动作唯一标识，不可为空</param>
        /// <param name="显示名词条键">界面显示名的本地化词条键</param>
        /// <param name="触发方式">触发方式</param>
        /// <param name="默认绑定">默认绑定集；触发方式为《序列》时传入的是段集</param>
        /// <param name="长按间隔毫秒">长按间隔（毫秒），须大于 0</param>
        /// <param name="若重复">长按是否按间隔续发</param>
        /// <param name="若在文本输入中生效">文本输入聚焦时是否仍然触发</param>
        /// <param name="若消费滚轮">滚轮命中本动作时是否消费事件</param>
        /// <param name="条件">生效条件，null 表示无条件生效</param>
        /// <param name="序列超时毫秒">序列超时（毫秒），非序列动作传 0</param>
        /// <exception cref="ArgumentException">标识为空或空白，或序列动作的段数不是 2 或 3</exception>
        /// <exception cref="ArgumentOutOfRangeException">长按间隔不大于 0</exception>
        private 输入动作(string 标识, string 显示名词条键, 枚举_触发方式 触发方式,
            IReadOnlyList<输入绑定> 默认绑定, int 长按间隔毫秒, bool 若重复, bool 若在文本输入中生效,
            bool 若消费滚轮, 输入条件? 条件, int 序列超时毫秒)
        {
            if (string.IsNullOrWhiteSpace(标识))
                throw new ArgumentException("输入动作标识不能为空。", nameof(标识));
            ArgumentNullException.ThrowIfNull(显示名词条键);
            ArgumentNullException.ThrowIfNull(默认绑定);
            if (长按间隔毫秒 <= 0)
                throw new ArgumentOutOfRangeException(nameof(长按间隔毫秒), 长按间隔毫秒, "长按间隔必须大于 0 毫秒。");
            校验序列段数(标识, 触发方式, 默认绑定);

            this.标识 = 标识;
            this.显示名词条键 = 显示名词条键;
            this.触发方式 = 触发方式;
            this.长按间隔毫秒 = 长按间隔毫秒;
            this.若重复 = 若重复;
            this.若在文本输入中生效 = 若在文本输入中生效;
            this.若消费滚轮 = 若消费滚轮;
            this.条件 = 条件;
            this.默认绑定 = 默认绑定.ToArray();
            this.序列超时毫秒 = 序列超时毫秒;
        }

        /// <summary>
        /// 动作唯一标识
        /// </summary>
        public string 标识 { get; }

        /// <summary>
        /// 界面显示名的本地化词条键
        /// </summary>
        public string 显示名词条键 { get; }

        /// <summary>
        /// 触发方式
        /// </summary>
        public 枚举_触发方式 触发方式 { get; }

        /// <summary>
        /// 长按间隔（毫秒）
        /// </summary>
        public int 长按间隔毫秒 { get; }

        /// <summary>
        /// 长按是否按间隔续发
        /// </summary>
        public bool 若重复 { get; }

        /// <summary>
        /// 文本输入聚焦时是否仍然触发
        /// <para>要让某个动作「焦点在文本输入区时不生效」，用《输入条件.当焦点不在文本输入区》挂在《条件》上</para>
        /// </summary>
        public bool 若在文本输入中生效 { get; }

        /// <summary>
        /// 滚轮命中本动作时是否消费事件
        /// <para>仅对滚轮绑定有意义：默认 false —— 动作照常触发，滚轮事件不标记为已处理，页面照常滚动</para>
        /// <para>true 时动作触发会吃掉本次滚轮事件（页面不滚动），用于需要独占滚轮的交互</para>
        /// </summary>
        public bool 若消费滚轮 { get; }

        /// <summary>
        /// 生效条件：null 表示无条件生效
        /// <para>求值在让位判定之后、优先级裁决之前；不成立时该候选被跳过且事件不被消费</para>
        /// </summary>
        public 输入条件? 条件 { get; }

        /// <summary>
        /// 默认绑定集
        /// </summary>
        public IReadOnlyList<输入绑定> 默认绑定 { get; }

        /// <summary>
        /// 序列超时（毫秒）：首段命中后等待后续段的最长间隔
        /// <para>只对触发方式为《序列》的动作有意义，其余动作恒为 0</para>
        /// </summary>
        public int 序列超时毫秒 { get; }

        /// <summary>
        /// 带默认绑定：返回一份只换掉默认绑定的副本，原实例（含《导航动作集》的静态单例）保持不变
        /// <para>这是「默认绑定」而不是用户改键 —— 《本地设置》的绑定字典只存与默认不同的项，因此它不产生存储条目；
        /// 《输入管理器.恢复默认》恢复成的就是它；用户之后改键仍照常写进设置存储</para>
        /// <para>业务写法：<c>导航动作集.下一个.带默认绑定(输入绑定.物理键绑定(PhysicalKey.Tab, 枚举_修饰键组合.Ctrl))</c>，
        /// 再把这个副本交给《输入管理器.注册上下文》</para>
        /// <para>触发方式为《序列》的动作传入的即「段」，段数须为 2 段或 3 段，规则与《输入动作.序列》一致</para>
        /// <para>传空数组允许，但效果与零绑定等价（动作不会命中任何输入），实际无意义</para>
        /// </summary>
        /// <param name="默认绑定">新的默认绑定集；序列动作传入段集</param>
        /// <returns>仅默认绑定不同的副本，标识 / 显示名 / 触发方式 / 长按参数 / 条件 / 序列超时全部原样保留</returns>
        /// <exception cref="ArgumentNullException">默认绑定为 null</exception>
        /// <exception cref="ArgumentException">序列动作的段数不是 2 或 3</exception>
        public 输入动作 带默认绑定(params 输入绑定[] 默认绑定)
        {
            ArgumentNullException.ThrowIfNull(默认绑定);

            return new 输入动作(标识, 显示名词条键, 触发方式, 默认绑定,
                长按间隔毫秒, 若重复, 若在文本输入中生效, 若消费滚轮, 条件, 序列超时毫秒);
        }

        /// <summary>
        /// 带条件：返回一份只换掉生效条件的副本，原实例（含《导航动作集》的静态单例）保持不变
        /// <para>与《带默认绑定》同一个模式 —— 同样只走唯一的私有全量构造，因此《标识》《显示名词条键》《触发方式》
        /// 《默认绑定》《长按间隔毫秒》《若重复》《若在文本输入中生效》《若消费滚轮》《序列超时毫秒》全部原样保留；
        /// 两者可任意顺序链式组合，后调用的换后一个属性</para>
        /// <para>业务写法：<c>输入动作.数值("视图_缩放", 词条键, 输入绑定.滚轮绑定(枚举_滚轮方向.上)).带条件(输入条件.当指针在(视口控件))</c>，
        /// 不必为了挂条件去写长串主构造</para>
        /// <para>传 null 表示清空条件（恢复无条件生效）</para>
        /// </summary>
        /// <param name="条件">新的生效条件；null 表示无条件生效</param>
        /// <returns>仅条件不同的副本</returns>
        public 输入动作 带条件(输入条件? 条件)
        {
            return new 输入动作(标识, 显示名词条键, 触发方式, 默认绑定,
                长按间隔毫秒, 若重复, 若在文本输入中生效, 若消费滚轮, 条件, 序列超时毫秒);
        }

        /// <summary>
        /// 创建按下触发方式（按下边沿触发一次）的动作
        /// </summary>
        /// <param name="标识">动作唯一标识</param>
        /// <param name="显示名词条键">界面显示名的本地化词条键</param>
        /// <param name="默认绑定">默认绑定集</param>
        /// <returns>按下方式的输入动作</returns>
        public static 输入动作 按下(string 标识, string 显示名词条键, params 输入绑定[] 默认绑定)
        {
            return new 输入动作(标识, 显示名词条键, 枚举_触发方式.按下, 默认绑定);
        }

        /// <summary>
        /// 创建抬起触发方式（抬起边沿触发一次）的动作
        /// </summary>
        /// <param name="标识">动作唯一标识</param>
        /// <param name="显示名词条键">界面显示名的本地化词条键</param>
        /// <param name="默认绑定">默认绑定集</param>
        /// <returns>抬起方式的输入动作</returns>
        public static 输入动作 抬起(string 标识, string 显示名词条键, params 输入绑定[] 默认绑定)
        {
            return new 输入动作(标识, 显示名词条键, 枚举_触发方式.抬起, 默认绑定);
        }

        /// <summary>
        /// 创建长按触发方式的动作
        /// </summary>
        /// <param name="标识">动作唯一标识</param>
        /// <param name="显示名词条键">界面显示名的本地化词条键</param>
        /// <param name="间隔毫秒">长按间隔（毫秒）</param>
        /// <param name="若重复">长按是否按间隔续发</param>
        /// <param name="默认绑定">默认绑定集</param>
        /// <returns>长按方式的输入动作</returns>
        public static 输入动作 长按(string 标识, string 显示名词条键, int 间隔毫秒, bool 若重复,
            params 输入绑定[] 默认绑定)
        {
            return new 输入动作(标识, 显示名词条键, 枚举_触发方式.长按, 默认绑定, 间隔毫秒, 若重复);
        }

        /// <summary>
        /// 创建按住触发方式的动作：按下触发一次（相位按下），松开触发一次（相位抬起、数值 X 为已按住秒数），
        /// 按住状态被清除时补发相位取消
        /// </summary>
        /// <param name="标识">动作唯一标识</param>
        /// <param name="显示名词条键">界面显示名的本地化词条键</param>
        /// <param name="默认绑定">默认绑定集</param>
        /// <returns>按住方式的输入动作</returns>
        public static 输入动作 按住(string 标识, string 显示名词条键, params 输入绑定[] 默认绑定)
        {
            return new 输入动作(标识, 显示名词条键, 枚举_触发方式.按住, 默认绑定);
        }

        /// <summary>
        /// 创建数值触发方式的动作：滚轮按刻度触发（数值 (0, 刻度)），键盘与鼠标键触发（数值 (1, 0)），相位恒为按下
        /// <para>需要附带生效条件的动作用《带条件》挂上去，不必改写成主构造</para>
        /// </summary>
        /// <param name="标识">动作唯一标识</param>
        /// <param name="显示名词条键">界面显示名的本地化词条键</param>
        /// <param name="默认绑定">默认绑定集</param>
        /// <returns>数值方式的输入动作</returns>
        public static 输入动作 数值(string 标识, string 显示名词条键, params 输入绑定[] 默认绑定)
        {
            return new 输入动作(标识, 显示名词条键, 枚举_触发方式.数值, 默认绑定);
        }

        /// <summary>
        /// 创建序列触发方式的动作：多段复合快捷键（照编辑器惯例）
        /// <para>首段命中即消费该键并进入等待（不触发动作）；中间段命中继续等待；末段命中消费并触发动作一次
        /// （相位《按下》、数值 (1, 0)、序列段数等于段数）；等待超过《超时毫秒》未续则取消</para>
        /// <para>等待期间按下别的键会清空等待并把该键重放给常规匹配（重放不会再进入序列等待）；Esc 取消等待并消费 Esc；
        /// 阻断、捕获、卸载、失焦、重置与上下文切换都走同一条清空路径</para>
        /// <para>首段优先于同键的普通动作；后续段不参与普通索引。段应为物理键或鼠标键绑定</para>
        /// </summary>
        /// <param name="标识">动作唯一标识</param>
        /// <param name="显示名词条键">界面显示名的本地化词条键</param>
        /// <param name="超时毫秒">段与段之间允许的最长间隔（毫秒）</param>
        /// <param name="段">绑定序列：2 段或 3 段，按顺序命中</param>
        /// <returns>序列方式的输入动作</returns>
        /// <exception cref="ArgumentException">段数不是 2 或 3</exception>
        /// <exception cref="ArgumentOutOfRangeException">超时不大于 0 毫秒</exception>
        public static 输入动作 序列(string 标识, string 显示名词条键, int 超时毫秒, params 输入绑定[] 段)
        {
            ArgumentNullException.ThrowIfNull(段);
            校验序列段数(标识, 枚举_触发方式.序列, 段);
            if (超时毫秒 <= 0)
                throw new ArgumentOutOfRangeException(nameof(超时毫秒), 超时毫秒, "序列超时必须大于 0 毫秒。");

            return new 输入动作(标识, 显示名词条键, 枚举_触发方式.序列, 段,
                默认长按间隔毫秒, 若重复: false, 若在文本输入中生效: false, 若消费滚轮: false,
                条件: null, 序列超时毫秒: 超时毫秒);
        }

        /// <summary>
        /// 序列动作的最少段数：建动作与《输入管理器》的改绑路径共用这一组常量，不复制魔法数
        /// </summary>
        internal const int 序列最少段数 = 2;

        /// <summary>
        /// 序列动作的最多段数
        /// </summary>
        internal const int 序列最多段数 = 3;

        /// <summary>
        /// 判定段数是否落在序列的合法区间（2 段或 3 段）
        /// <para>建动作时抛异常、《带默认绑定》派生副本时抛异常、《输入管理器》改绑路径拒绝提交，用的都是这一个判断</para>
        /// </summary>
        /// <param name="段数">段数</param>
        /// <returns>2 段或 3 段返回 true</returns>
        internal static bool 若序列段数合法(int 段数)
        {
            return 段数 >= 序列最少段数 && 段数 <= 序列最多段数;
        }

        /// <summary>
        /// 校验序列动作的段数：2 段或 3 段，建动作与派生副本（《带默认绑定》）共用同一规则
        /// </summary>
        /// <param name="标识">动作唯一标识（出错信息展示用）</param>
        /// <param name="触发方式">触发方式，非序列动作直接放行</param>
        /// <param name="段">段集</param>
        /// <exception cref="ArgumentException">段数不是 2 或 3</exception>
        private static void 校验序列段数(string 标识, 枚举_触发方式 触发方式, IReadOnlyList<输入绑定> 段)
        {
            if (触发方式 != 枚举_触发方式.序列)
                return;

            if (!若序列段数合法(段.Count))
                throw new ArgumentException($"序列动作<{标识}>必须为 {序列最少段数} 段或 {序列最多段数} 段，本次给出 {段.Count} 段。", nameof(段));
        }
    }
}
