using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using NLog;
using System;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Ursa.Controls;
using _壁纸引擎工具箱.核心.输入系统;
using _壁纸引擎工具箱.核心.启动;

namespace _壁纸引擎工具箱.核心.界面
{
    public class 视图定位器 : IDataTemplate
    {
        private static readonly ConcurrentDictionary<Type, Func<Control>> _模型与视图工厂字典 = new();

        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        private static readonly TaskCompletionSource _自动注册完成信号 = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private static 输入阻断? _页面输入上下文令牌;

        private static string _页面输入上下文标识 = string.Empty;

        /// <summary>
        /// 自动扫描注册完成信号：首个视图渲染前可等待它，避免扫描尚未完成时查不到视图
        /// </summary>
        public static Task 等待自动注册完成 => _自动注册完成信号.Task;

        public static void 注册模型与视图(Type 模型类型, Type 视图类型)
        {
            // 找到视图的无参构造函数
            var 构造函数信息 = 视图类型.GetConstructor(Type.EmptyTypes);
            if (构造函数信息 == null)
            {
                日志.报错($"注册模型与视图失败! 视图类型[ {视图类型.Name} ]缺失无参构造函数!");
                return;
            }

            // 构建表达式树：相当于构建了 () => new 视图类型()
            var 新表达式 = Expression.New(构造函数信息);

            // 如果视图类型是 Control 的子类，需要转换类型以匹配 Func<Control> 的签名
            var 转换表达式 = Expression.Convert(新表达式, typeof(Control));

            // 将表达式树编译成真正的委托
            var 工厂 = Expression.Lambda<Func<Control>>(转换表达式).Compile();

            _模型与视图工厂字典[模型类型] = 工厂;
        }

        /// <summary>登记启动步骤（模块初始化时执行）</summary>
        [ModuleInitializer]
        internal static void 注册启动步骤()
        {
            启动系统.注册(启动步骤.异步("视图定位器", 30, () => 等待自动注册完成));
        }

        [ModuleInitializer]
        public static void 自动扫描注册()
        {
            Task.Run(() =>
            {
                try
                {
                    var 程序集 = Assembly.GetExecutingAssembly();

                    foreach (var 模型类型 in 程序集.GetTypes())
                    {
                        try
                        {
                            var 特性 = 模型类型.GetCustomAttribute<视图定位器注册视图Attribute>();
                            if (特性 == null)
                                continue;

                            if (typeof(Control).IsAssignableFrom(特性.视图类型))
                            {
                                注册模型与视图(模型类型, 特性.视图类型);
                            }
                            else
                            {
                                日志.报错($"注册模型与视图失败! 视图类型[ {特性.视图类型.Name} ]不是 Control 的子类!");
                            }
                        }
                        catch (Exception 异常)
                        {
                            日志.报错($"自动扫描注册失败! 模型类型[ {模型类型.FullName} ]注册异常, 已跳过。异常信息如下:" +
                                $"\n{异常}");
                        }
                    }

                    日志.记录($"视图定位器自动扫描注册完成, 当前共 {_模型与视图工厂字典.Count} 个视图模型。");
                }
                catch (Exception 异常)
                {
                    日志.报错($"视图定位器自动扫描注册失败, 异常信息如下:" +
                        $"\n{异常}");
                }
                finally
                {
                    _自动注册完成信号.TrySetResult();
                }
            });
        }

        public Control? Build(object? 参数)
        {
            if (参数 is Control 控件)
            {
                应用页面输入上下文(null);
                return 控件;
            }

            if (参数 is null)
            {
                应用页面输入上下文(null);
                return null;
            }

            var 模型类型 = 参数.GetType();
            if (_模型与视图工厂字典.TryGetValue(模型类型, out var 工厂))
            {
                var 视图 = 工厂();
                应用页面输入上下文(参数);
                return 视图;
            }

            string 报错信息 = $"未找到视图模型 [ {参数} ] 所绑定的视图!";
            日志.报错(报错信息);

            应用页面输入上下文(null);

            return 创建错误提示框(报错信息);
        }

        public bool Match(object? 数据)
        {
            return true;
        }

        /// <summary>
        /// 页面视图模型切换的输入上下文挂钩：先弹出旧页面的上下文，再推入新页面的上下文
        /// <para>只认实现《接口_声明输入上下文》的页面视图模型；切换为空、切换失败或不实现该接口时只弹不推</para>
        /// <para>同一上下文已在栈顶时不重复推入（同一页面的重复渲染不会反复压栈）</para>
        /// </summary>
        /// <param name="页面视图模型">切换后就位的页面视图模型，可为 null</param>
        private static void 应用页面输入上下文(object? 页面视图模型)
        {
            string 新标识 = (页面视图模型 as 接口_声明输入上下文)?.输入上下文标识 ?? string.Empty;

            if (_页面输入上下文令牌 != null && string.Equals(新标识, _页面输入上下文标识, StringComparison.Ordinal))
                return;

            _页面输入上下文令牌?.Dispose();
            _页面输入上下文令牌 = null;
            _页面输入上下文标识 = string.Empty;

            if (新标识.Length == 0)
                return;

            _页面输入上下文令牌 = 输入管理器.推入上下文(新标识, 页面视图模型!.GetType().Name);
            _页面输入上下文标识 = 新标识;
        }

        private static Banner 创建错误提示框(string 报错信息)
        {
            var 提示框 = new Banner
            {
                Type = NotificationType.Error,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                Header = "获取视图对象失败!",
                Content = 报错信息,
            };
            提示框.Classes.Add("Bordered");
            return 提示框;
        }
    }
}
