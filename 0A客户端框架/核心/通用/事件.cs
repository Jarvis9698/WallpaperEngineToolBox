using System;
using NLog;

namespace _壁纸引擎工具箱.核心
{
    public interface 接口_只读事件
    {
        void 订阅(Action 回调);
        void 退订(Action 回调);
    }

    public interface 接口_只读事件<T>
    {
        void 订阅(Action<T> 回调);
        void 退订(Action<T> 回调);
    }

    public interface 接口_只读事件<T1, T2>
    {
        void 订阅(Action<T1, T2> 回调);
        void 退订(Action<T1, T2> 回调);
    }

    public class 事件 : 接口_只读事件, IDisposable
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        private Action? _事件;

        public void 订阅(Action 回调) => _事件 += 回调;

        public void 退订(Action 回调) => _事件 -= 回调;

        /// <summary>
        /// 触发事件：按订阅顺序逐订阅者派发
        /// <para>一个订阅者异常不影响其它订阅者与调用方：异常的订阅者记错误日志后跳过，其余订阅者照常收到，调用方不必承担异常</para>
        /// </summary>
        public void 触发()
        {
            Delegate[] 订阅者集 = _事件?.GetInvocationList() ?? Array.Empty<Delegate>();

            foreach (Delegate 订阅者 in 订阅者集)
            {
                try
                {
                    ((Action)订阅者)();
                }
                catch (Exception 异常)
                {
                    日志.报错($"无参事件的订阅者<{取订阅者名(订阅者)}>抛出异常，已跳过该订阅者。异常信息如下:\n{异常}");
                }
            }
        }

        public void Dispose() => _事件 = null;

        /// <summary>
        /// 取订阅者的「类型名.方法名」，仅用于日志定位
        /// </summary>
        /// <param name="订阅者">订阅者委托</param>
        /// <returns>便于阅读的订阅者名称</returns>
        private static string 取订阅者名(Delegate 订阅者)
        {
            return $"{订阅者.Method.DeclaringType?.Name}.{订阅者.Method.Name}";
        }
    }

    public class 事件<T> : 接口_只读事件<T>, IDisposable
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        private Action<T>? _事件;

        public void 订阅(Action<T> 回调) => _事件 += 回调;

        public void 退订(Action<T> 回调) => _事件 -= 回调;

        /// <summary>
        /// 触发事件：按订阅顺序逐订阅者派发
        /// <para>一个订阅者异常不影响其它订阅者与调用方：异常的订阅者记错误日志后跳过，其余订阅者照常收到，调用方不必承担异常</para>
        /// </summary>
        /// <param name="参数">事件参数</param>
        public void 触发(T 参数)
        {
            Delegate[] 订阅者集 = _事件?.GetInvocationList() ?? Array.Empty<Delegate>();

            foreach (Delegate 订阅者 in 订阅者集)
            {
                try
                {
                    ((Action<T>)订阅者)(参数);
                }
                catch (Exception 异常)
                {
                    日志.报错($"单参事件的订阅者<{取订阅者名(订阅者)}>抛出异常，已跳过该订阅者。异常信息如下:\n{异常}");
                }
            }
        }

        public void Dispose() => _事件 = null;

        /// <summary>
        /// 取订阅者的「类型名.方法名」，仅用于日志定位
        /// </summary>
        /// <param name="订阅者">订阅者委托</param>
        /// <returns>便于阅读的订阅者名称</returns>
        private static string 取订阅者名(Delegate 订阅者)
        {
            return $"{订阅者.Method.DeclaringType?.Name}.{订阅者.Method.Name}";
        }
    }

    public class 事件<T1, T2> : 接口_只读事件<T1, T2>, IDisposable
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        private Action<T1, T2>? _事件;

        public void 订阅(Action<T1, T2> 回调) => _事件 += 回调;

        public void 退订(Action<T1, T2> 回调) => _事件 -= 回调;

        /// <summary>
        /// 触发事件：按订阅顺序逐订阅者派发
        /// <para>一个订阅者异常不影响其它订阅者与调用方：异常的订阅者记错误日志后跳过，其余订阅者照常收到，调用方不必承担异常</para>
        /// </summary>
        /// <param name="参数1">第一个事件参数</param>
        /// <param name="参数2">第二个事件参数</param>
        public void 触发(T1 参数1, T2 参数2)
        {
            Delegate[] 订阅者集 = _事件?.GetInvocationList() ?? Array.Empty<Delegate>();

            foreach (Delegate 订阅者 in 订阅者集)
            {
                try
                {
                    ((Action<T1, T2>)订阅者)(参数1, 参数2);
                }
                catch (Exception 异常)
                {
                    日志.报错($"双参事件的订阅者<{取订阅者名(订阅者)}>抛出异常，已跳过该订阅者。异常信息如下:\n{异常}");
                }
            }
        }

        public void Dispose() => _事件 = null;

        /// <summary>
        /// 取订阅者的「类型名.方法名」，仅用于日志定位
        /// </summary>
        /// <param name="订阅者">订阅者委托</param>
        /// <returns>便于阅读的订阅者名称</returns>
        private static string 取订阅者名(Delegate 订阅者)
        {
            return $"{订阅者.Method.DeclaringType?.Name}.{订阅者.Method.Name}";
        }
    }
}
