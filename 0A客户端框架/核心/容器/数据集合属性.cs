using Avalonia.Threading;
using NLog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace _壁纸引擎工具箱.核心
{
    public class 数据集合属性<T> : ObservableCollection<T>, IDisposable
    {
        private readonly Dispatcher _调度器;
        private readonly object _令牌锁 = new();
        private CancellationTokenSource _取消令牌 = new CancellationTokenSource();
        private int _批量代数;
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        public bool 若正在批量操作 { get; private set; }
        public 事件<double> 进度回调 { get; private set; } = new 事件<double>();
        public 事件 加载完成回调 { get; private set; } = new 事件();
        public 事件<Exception> 加载异常回调 { get; private set; } = new 事件<Exception>();

        public 数据集合属性(Dispatcher? 目标调度器 = null)
        {
            _调度器 = 目标调度器 ?? Dispatcher.UIThread;
        }

        public void 设置数据(IReadOnlyList<T> 数据列表, int 每批数量 = 500)
        {
            Task.Run(() => 设置数据_异步(数据列表, 每批数量));
        }

        private async Task 设置数据_异步(IReadOnlyList<T> 数据列表, int 每批数量)
        {
            try
            {
                CancellationTokenSource 本次取消令牌 = new CancellationTokenSource();
                lock (_令牌锁)
                {
                    if (若正在批量操作)
                    {
                        日志.警告($"数据集合属性正在批量操作! 将清空原有数据并覆盖数据!");
                    }

                    // 无条件取消前任操作: 避免依赖标志判断时漏取消, 导致多个操作的批次交错
                    取消添加数据();

                    // 每次操作前重置取消令牌，否则一旦取消过一次，后续所有操作都会瞬间结束
                    _取消令牌 = 本次取消令牌;
                }

                await _调度器.InvokeAsync(ClearItems);

                // 已被后继操作取代: 直接退出, 批量标志交由后继操作管理
                if (本次取消令牌.Token.IsCancellationRequested)
                    return;

                int 本次代数 = Interlocked.Increment(ref _批量代数);
                若正在批量操作 = true;
                try
                {
                    int 总数量 = 数据列表.Count;
                    int 已处理数量 = 0;

                    while (已处理数量 < 总数量 && !本次取消令牌.Token.IsCancellationRequested)
                    {
                        // 1. 在后台线程切割数据批次 (极快，不卡UI)
                        int 取出数量 = Math.Min(每批数量, 总数量 - 已处理数量);
                        var 批次数据 = 数据列表.Skip(已处理数量).Take(取出数量).ToList();

                        // 2. 将批次数据异步封送到UI线程，使用高性能方法
                        await _调度器.InvokeAsync(() => 添加数据集(批次数据));
                        已处理数量 += 取出数量;

                        _调度器.Post(() => 进度回调.触发((double)已处理数量 / 总数量 * 100));
                        // 增加微小的延迟以允许UI线程处理其他事件，保持界面响应
                        await Task.Delay(1);
                    }

                    if (!本次取消令牌.Token.IsCancellationRequested)
                    {
                        _调度器.Post(加载完成回调.触发);
                    }
                }
                finally
                {
                    if (本次代数 == _批量代数)
                        若正在批量操作 = false;
                }
            }
            catch (Exception 异常)
            {
                try
                {
                    _调度器.Post(() => 加载异常回调.触发(异常));
                }
                catch
                {
                    // 调度器已关闭时忽略
                }
            }
        }

        public void 添加数据集(IEnumerable<T> 数据集)
        {
            if (数据集 == null) 
                throw new ArgumentNullException(nameof(数据集));

            // 确保在UI线程执行
            if (!_调度器.CheckAccess())
            {
                // 使用 Post 异步派发，不用 Invoke 防止死锁
                _调度器.Post(() => 添加数据集(数据集));
                return;
            }

            // 绕过原生Add的逐条通知，只触发一次Reset
            foreach (var 数据 in 数据集)
            {
                // 直接操作底层的 Items 集合，不触发任何通知
                Items.Add(数据);
            }

            // 直接调用 base.On... 绕过重写方法中的 if(若正在批量操作) 拦截
            // 确保批量添加期间，每一批次的修改都能强制通知UI刷新
            base.OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            base.OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        }

        public void 取消添加数据()
        {
            lock (_令牌锁)
            {
                _取消令牌.Cancel();
                若正在批量操作 = false;
            }
        }

        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            // 如果正在批量操作，AddRange内部已经自行管理了通知，这里直接屏蔽底层的琐碎通知
            if (若正在批量操作)
                return;

            // 必须确保通知事件是在UI线程上触发的，否则会报跨线程异常
            if (_调度器.CheckAccess())
            {
                base.OnCollectionChanged(e);
            }
            else
            {
                _调度器.Post(() => base.OnCollectionChanged(e));
            }
        }

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            if (_调度器.CheckAccess())
            {
                base.OnPropertyChanged(e);
            }
            else
            {
                _调度器.Post(() => base.OnPropertyChanged(e));
            }
        }

        public void Dispose()
        {
            ClearItems();
            _取消令牌.Cancel();
            _取消令牌.Dispose();
            若正在批量操作 = false;
            进度回调.Dispose();
            加载完成回调.Dispose();
            加载异常回调.Dispose();
        }
    }
}
