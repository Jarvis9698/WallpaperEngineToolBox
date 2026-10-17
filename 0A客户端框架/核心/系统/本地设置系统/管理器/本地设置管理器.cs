using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.管理器;
using _壁纸引擎工具箱.核心.启动;
using _壁纸引擎工具箱.核心.主题系统;
using NLog;
using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace _壁纸引擎工具箱.核心.本地设置系统
{
    /// <summary>
    /// 本地设置管理器：文件存储（默认主路径，跨平台）+ 系统存储（选用辅通道，Windows=注册表）
    /// </summary>
    internal sealed class 本地设置管理器 : 接口_管理器<本地设置管理器>
    {
        /// <summary>管理器唯一实例（统一接口锚点与登记句柄）</summary>
        public static 本地设置管理器 实例 { get; } = new 本地设置管理器();

        public static 本地设置 当前本地设置 { get; private set; } = new 本地设置();

        /// <summary>
        /// 本地设置文件路径（文件存储初始化完成后有效；供排查与界面展示）
        /// </summary>
        public static string 本地设置文件路径 => _本地设置文件路径;

        /// <summary>
        /// 系统存储是否可用（平台能力；Windows=注册表，其他平台当前不可用）
        /// </summary>
        public static bool 若系统存储可用 { get; private set; } = false;

        /// <summary>
        /// 系统存储位置描述（供展示与排查；不可用时为空）
        /// </summary>
        public static string 系统存储位置
        {
            get
            {
                if (!若系统存储可用 || string.IsNullOrWhiteSpace(注册表工具.注册表根目录))
                    return "";
                return $@"HKEY_CURRENT_USER\{注册表工具.注册表根目录}";
            }
        }

        private const string 本地设置文件名 = "客户端设置.json";

        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();
        private static bool _若初始化完成;
        private static string _本地设置根目录 = "";
        private static string _本地设置文件路径 = "";

        private 本地设置管理器()
        {
            本地化管理器.当语言更新后事件.订阅(当语言更新时);
            主题管理器.当主题更新后事件.订阅(当主题更新时);
        }

        /// <summary>
        /// 语言更新时把选择写入本地设置（切换即保存）
        /// <para>启动套用语言时设置值已相同，此处自行跳过，不产生多余写盘</para>
        /// </summary>
        /// <param name="语言">更新后的语言</param>
        private static void 当语言更新时(枚举_语言 语言)
        {
            if (!_若初始化完成)
                return;

            if (当前本地设置.语言 == 语言)
                return;

            当前本地设置.语言 = 语言;
            日志.记录($"界面语言已切换为<{语言}>，正在写入本地设置。");

            保存设置_异步().ContinueWith(任务 =>
            {
                if (任务.IsFaulted)
                {
                    日志.报错($"保存界面语言设置失败, 异常信息如下:" +
                        $"\n{任务.Exception}");
                }
            });
        }

        /// <summary>
        /// 主题更新时把选择写入本地设置（切换即保存）
        /// <para>启动套用主题时设置值已相同，此处自行跳过，不产生多余写盘</para>
        /// </summary>
        /// <param name="状态">更新后的主题状态</param>
        private static void 当主题更新时(bool? 状态)
        {
            if (!_若初始化完成)
                return;

            if (当前本地设置.浅色主题 == 状态)
                return;

            当前本地设置.浅色主题 = 状态;
            日志.记录($"界面主题已切换为<{主题状态文字(状态)}>，正在写入本地设置。");

            保存设置_异步().ContinueWith(任务 =>
            {
                if (任务.IsFaulted)
                {
                    日志.报错($"保存界面主题设置失败, 异常信息如下:" +
                        $"\n{任务.Exception}");
                }
            });
        }

        /// <summary>
        /// 主题状态的中文文字（日志展示用）
        /// </summary>
        private static string 主题状态文字(bool? 状态) => 状态 switch
        {
            true => "浅色",
            false => "深色",
            null => "跟随系统",
        };

        /// <summary>
        /// 按本地设置套用界面语言
        /// <para>本地化的启动层级(10)早于本地设置(20)，此处切换必定生效</para>
        /// </summary>
        private static void 套用界面语言()
        {
            if (当前本地设置.语言 == 本地化管理器.当前语言)
                return;

            日志.记录($"按本地设置套用界面语言<{当前本地设置.语言}>。");
            本地化管理器.切换语言(当前本地设置.语言);
        }

        /// <summary>
        /// 按本地设置套用界面主题
        /// <para>实际套用由《主题切换按钮》订阅《主题管理器.当主题更新后事件》完成（此刻界面尚未创建，状态先入中枢、按钮就绪时自取）</para>
        /// </summary>
        private static void 套用界面主题()
        {
            if (当前本地设置.浅色主题 == 主题管理器.当前主题状态)
                return;

            日志.记录($"按本地设置套用界面主题<{主题状态文字(当前本地设置.浅色主题)}>。");
            主题管理器.切换主题(当前本地设置.浅色主题);
        }

        /// <summary>
        /// 设置《关窗行为》并落盘（供关闭询问层的「以后都按此选择」与设置界面调用）
        /// <para>与当前值相同时直接返回；初始化前只更新内存值、不写盘</para>
        /// </summary>
        /// <param name="行为">目标行为</param>
        public static void 设置关窗行为(枚举_关窗行为 行为)
        {
            if (当前本地设置.关窗行为 == 行为)
                return;

            当前本地设置.关窗行为 = 行为;
            日志.记录($"关窗行为已切换为<{行为}>，正在写入本地设置。");

            if (!_若初始化完成)
                return;

            保存设置_异步().ContinueWith(任务 =>
            {
                if (任务.IsFaulted)
                {
                    日志.报错($"保存关窗行为设置失败, 异常信息如下:" +
                        $"\n{任务.Exception}");
                }
            });
        }

        #region 管理器统一接口
        /// <summary>管理器名称（启动清单与日志展示用）</summary>
        public string 名称 => "本地设置";

        /// <summary>启动层级：越小越先（同层视为互不依赖）</summary>
        public int 启动层级 => 20;

        /// <summary>是否已完成初始化</summary>
        public bool 若初始化完成 => _若初始化完成;
        #endregion 管理器统一接口

        #region 初始化
        /// <summary>登记启动步骤（模块初始化时执行）</summary>
        [ModuleInitializer]
        internal static void 注册启动步骤()
        {
            启动系统.注册管理器<本地设置管理器>();
        }

        public async Task 初始化_异步()
        {
            if (_若初始化完成)
            {
                日志.警告($"{nameof(本地设置管理器)}已初始化，重复调用已跳过。");
                return;
            }

            日志.记录($"开始初始化{nameof(本地设置管理器)}。");

            try
            {
                if (初始化平台设置())
                    await 初始化文件存储_异步();
            }
            catch (Exception 异常)
            {
                日志.报错($"初始化{nameof(本地设置管理器)}失败, 异常信息如下:\n{异常}");
            }
            finally
            {
                _若初始化完成 = true;
            }

            套用界面语言();
            套用界面主题();

            日志.记录($"{nameof(本地设置管理器)}初始化完成。");
        }

        /// <summary>
        /// 初始化当前平台的平台能力与设置根目录
        /// <para>Windows：注册表（系统存储）+ %LocalAppData%；Linux：$XDG_CONFIG_HOME（须为绝对路径，回落 ~/.config）；Mac：~/Library/Application Support</para>
        /// <para>移动端（安卓 / IOS）记「记录」并跳过、未知平台记警告并跳过，本次运行不读写设置文件</para>
        /// </summary>
        /// <returns>当前平台是否支持文件存储</returns>
        private static bool 初始化平台设置()
        {
            switch (全局变量.当前运行平台)
            {
                case 枚举_运行平台.Windows:
                    注册表工具.初始化注册表工具(全局变量.产品名);
                    若系统存储可用 = true;
                    _本地设置根目录 = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        全局变量.产品名);
                    break;

                case 枚举_运行平台.Linux:
                    if (!尝试确定用户目录(out string linux用户目录))
                        return false;
                    _本地设置根目录 = Path.Combine(
                        解析Linux配置根目录(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"), linux用户目录),
                        全局变量.产品名);
                    break;

                case 枚举_运行平台.Mac:
                    if (!尝试确定用户目录(out string mac用户目录))
                        return false;
                    _本地设置根目录 = Path.Combine(
                        解析Mac应用支持根目录(mac用户目录),
                        全局变量.产品名);
                    break;

                default:
                    if (全局变量.当前运行平台 is 枚举_运行平台.安卓 or 枚举_运行平台.IOS)
                        日志.记录($"当前平台<{全局变量.当前运行平台}>为移动端：框架仅承诺桌面端（Windows / Linux / macOS），本次运行不读写本地设置文件。");
                    else
                        日志.警告($"当前平台<{全局变量.当前运行平台}>的文件存储尚未实现，本次运行不会读写本地设置文件。");
                    return false;
            }

            _本地设置文件路径 = Path.Combine(_本地设置根目录, 本地设置文件名);
            return true;
        }

        /// <summary>
        /// 解析 Linux 配置根目录：$XDG_CONFIG_HOME（须为绝对路径）→ 回落 ~/.config
        /// </summary>
        /// <param name="xdg配置目录">XDG_CONFIG_HOME 环境变量值（可为空）</param>
        /// <param name="用户目录">用户主目录</param>
        internal static string 解析Linux配置根目录(string? xdg配置目录, string 用户目录)
        {
            if (!string.IsNullOrWhiteSpace(xdg配置目录) && Path.IsPathRooted(xdg配置目录))
                return xdg配置目录;

            return Path.Combine(用户目录, ".config");
        }

        /// <summary>
        /// 解析 Mac 应用支持根目录：~/Library/Application Support
        /// </summary>
        /// <param name="用户目录">用户主目录</param>
        internal static string 解析Mac应用支持根目录(string 用户目录)
            => Path.Combine(用户目录, "Library", "Application Support");

        /// <summary>
        /// 尝试确定用户主目录：SpecialFolder.UserProfile → 回落 HOME 环境变量
        /// </summary>
        /// <param name="用户目录">解析出的用户主目录</param>
        private static bool 尝试确定用户目录(out string 用户目录)
        {
            用户目录 = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrWhiteSpace(用户目录))
                用户目录 = Environment.GetEnvironmentVariable("HOME") ?? "";

            if (string.IsNullOrWhiteSpace(用户目录))
            {
                日志.警告($"当前平台<{全局变量.当前运行平台}>无法确定用户目录，本次运行不会读写本地设置文件。");
                return false;
            }

            return true;
        }

        private async Task 初始化文件存储_异步()
        {
            if (string.IsNullOrWhiteSpace(_本地设置文件路径))
            {
                日志.警告("本地设置文件路径未就绪，已跳过文件存储初始化。");
                return;
            }

            Directory.CreateDirectory(_本地设置根目录);

            if (File.Exists(_本地设置文件路径))
            {
                var 读取结果 = await 工具.读取Json文件并反序列化_异步<本地设置>(_本地设置文件路径);
                if (读取结果.若成功)
                {
                    日志.记录("成功读取本地设置文件。");
                    当前本地设置 = 读取结果.返回值;
                    if (当前本地设置.客户端版本 < 全局变量.当前版本)
                    {
                        // 迁移完成后落定版本号并保存：防止每次启动重复迁移，也让新增字段随文件落地
                        更新旧版本设置();
                        当前本地设置.客户端版本 = 全局变量.当前版本;
                        await 保存设置_异步();
                    }
                }
                else
                {
                    日志.报错($"读取设置文件失败: {_本地设置文件路径}，错误信息如下:" +
                        $"\n{读取结果.报错}");

                    // 先把损坏文件改名备份，再重建新设置，保留人工恢复的可能
                    string 备份路径 = 生成损坏文件备份路径();
                    try
                    {
                        File.Move(_本地设置文件路径, 备份路径);
                        日志.记录($"损坏的设置文件已备份到: {备份路径}");
                    }
                    catch (Exception 备份异常)
                    {
                        日志.报错($"备份损坏的设置文件失败, 将继续重建新设置。异常信息如下:" +
                            $"\n{备份异常}");
                    }

                    await 创建新设置并保存_异步(_本地设置文件路径);
                }
            }
            else
            {
                await 创建新设置并保存_异步(_本地设置文件路径);
            }
        }

        private async Task 创建新设置并保存_异步(string 设置文件路径)
        {
            当前本地设置 = new 本地设置();
            当前本地设置.客户端版本 = 全局变量.当前版本;

            var 写入结果 = await 工具.写入Json文件_异步(设置文件路径, 当前本地设置);
            if (!写入结果.若成功)
            {
                日志.报错($"创建新设置并保存_异步失败，错误信息如下:\n{写入结果.报错}");
            }
        }

        private void 更新旧版本设置()
        {
            // 预留: 在此补充旧版本设置的字段迁移
        }

        private static string 生成损坏文件备份路径()
        {
            string 无扩展名 = Path.GetFileNameWithoutExtension(本地设置文件名);
            return Path.Combine(_本地设置根目录, $"{无扩展名}.损坏备份_{DateTime.Now:yyyyMMdd_HHmmss_fff}.json");
        }
        #endregion 初始化

        #region 文件存储
        /// <summary>
        /// 从设置文件读取一份设置并返回（不改变当前使用中的设置）
        /// <para>文件缺失 → 默认实例；损坏 / 读取失败 → 默认实例并记警告；不触发备份重建与版本迁移（那是初始化流程的职责）</para>
        /// </summary>
        public static async Task<本地设置> 读取设置_异步()
        {
            if (string.IsNullOrWhiteSpace(_本地设置文件路径))
            {
                日志.警告("当前平台的本地设置文件路径未就绪，读取设置已回落默认值。");
                return new 本地设置();
            }

            if (!File.Exists(_本地设置文件路径))
            {
                return new 本地设置();
            }

            var 读取结果 = await 工具.读取Json文件并反序列化_异步<本地设置>(_本地设置文件路径);
            if (!读取结果.若成功)
            {
                日志.警告($"读取设置文件失败: {_本地设置文件路径}，已回落默认值。错误信息如下:" +
                    $"\n{读取结果.报错}");
                return new 本地设置();
            }
            return 读取结果.返回值;
        }

        public static async Task<bool> 保存设置_异步()
        {
            if (string.IsNullOrWhiteSpace(_本地设置文件路径))
            {
                日志.警告("本地设置文件路径未就绪，保存设置已跳过。");
                return false;
            }

            var 写入结果 = await 工具.写入Json文件_异步(_本地设置文件路径, 当前本地设置);
            if (!写入结果.若成功)
            {
                日志.报错($"保存设置_异步失败，错误信息如下:\n{写入结果.报错}");
                return false;
            }
            return true;
        }

        /// <summary>
        /// 重置文件通道设置：恢复默认值并落盘（保留当前版本号）
        /// </summary>
        public static async Task<bool> 重置设置_异步()
        {
            当前本地设置 = new 本地设置();
            当前本地设置.客户端版本 = 全局变量.当前版本;
            return await 保存设置_异步();
        }
        #endregion 文件存储

        #region 系统存储
        /// <summary>
        /// 读取系统存储设置（同步）；值缺失 → 默认实例；值存在但无法解析 → 回落默认并记警告
        /// </summary>
        public static 本地设置_系统 读取系统设置()
        {
            if (!若系统存储可用)
            {
                日志.警告($"当前平台<{全局变量.当前运行平台}>无可用的系统存储，读取系统设置已回落默认值。");
                return new 本地设置_系统();
            }

            var 设置 = new 本地设置_系统();
            注册表设置映射.读取(设置);
            return 设置;
        }

        /// <summary>
        /// 保存系统存储设置（同步）；失败 / 平台不可用 → false 并记警告
        /// </summary>
        public static bool 保存系统设置(本地设置_系统 设置)
        {
            if (!若系统存储可用)
            {
                日志.警告($"当前平台<{全局变量.当前运行平台}>无可用的系统存储，保存系统设置已跳过。");
                return false;
            }

            return 注册表设置映射.保存(设置);
        }

        /// <summary>
        /// 清空系统存储设置（同步）：删除注册表子键（全部回落默认）；失败 / 平台不可用 → false 并记警告
        /// </summary>
        public static bool 清空系统设置()
        {
            if (!若系统存储可用)
            {
                日志.警告($"当前平台<{全局变量.当前运行平台}>无可用的系统存储，清空系统设置已跳过。");
                return false;
            }

            return 注册表工具.清空注册表项();
        }
        #endregion 系统存储
    }
}
