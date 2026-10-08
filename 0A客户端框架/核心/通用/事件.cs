using System;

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
        private Action? _事件;
        public void 订阅(Action 回调) => _事件 += 回调;
        public void 退订(Action 回调) => _事件 -= 回调;
        public void 触发() => _事件?.Invoke();
        public void Dispose() => _事件 = null;
    }

    public class 事件<T> : 接口_只读事件<T>, IDisposable
    {
        private Action<T>? _事件;
        public void 订阅(Action<T> 回调) => _事件 += 回调;
        public void 退订(Action<T> 回调) => _事件 -= 回调;
        public void 触发(T 参数) => _事件?.Invoke(参数);
        public void Dispose() => _事件 = null;
    }

    public class 事件<T1, T2> : 接口_只读事件<T1, T2>, IDisposable
    {
        private Action<T1, T2>? _事件;
        public void 订阅(Action<T1, T2> 回调) => _事件 += 回调;
        public void 退订(Action<T1, T2> 回调) => _事件 -= 回调;
        public void 触发(T1 参数1, T2 参数2) => _事件?.Invoke(参数1, 参数2);
        public void Dispose() => _事件 = null;
    }
}
