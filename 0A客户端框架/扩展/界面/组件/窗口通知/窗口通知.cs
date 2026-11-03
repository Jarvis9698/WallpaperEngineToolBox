using Avalonia.Controls.Notifications;
using Avalonia.Threading;
using _壁纸引擎工具箱.核心.界面;
using System;
using Ursa.Controls;
using Notification = Ursa.Controls.Notification;
using WindowNotificationManager = Ursa.Controls.WindowNotificationManager;

namespace _壁纸引擎工具箱.扩展.界面
{
    public static class 窗口通知
    {
        public static void 信息_高亮(
            string 标题, 
            string 内容, 
            double 持续时间 = 3, 
            bool 若显示图标 = true, 
            bool 若显示关闭按钮 = true, 
            Action? 点击回调 = null, 
            Action<MessageCloseReason>? 关闭回调 = null,
            string[]? 伪类 = null,
            WindowNotificationManager? 通知管理器 = null)
        {
            发送高亮通知(
                标题, 
                内容, 
                NotificationType.Information, 
                持续时间, 
                若显示图标, 
                若显示关闭按钮, 
                点击回调, 
                关闭回调,
                伪类,
                通知管理器);
        }

        public static void 成功_高亮(
            string 标题, 
            string 内容, 
            double 持续时间 = 3, 
            bool 若显示图标 = true, 
            bool 若显示关闭按钮 = true, 
            Action? 点击回调 = null, 
            Action<MessageCloseReason>? 关闭回调 = null,
            string[]? 伪类 = null,
            WindowNotificationManager? 通知管理器 = null)
        {
            发送高亮通知(
                标题, 
                内容, 
                NotificationType.Success, 
                持续时间, 
                若显示图标, 
                若显示关闭按钮, 
                点击回调, 
                关闭回调,
                伪类,
                通知管理器);
        }

        public static void 警告_高亮(
            string 标题, 
            string 内容, 
            double 持续时间 = 3, 
            bool 若显示图标 = true, 
            bool 若显示关闭按钮 = true, 
            Action? 点击回调 = null, 
            Action<MessageCloseReason>? 关闭回调 = null,
            string[]? 伪类 = null,
            WindowNotificationManager? 通知管理器 = null)
        {
            发送高亮通知(
                标题, 
                内容, 
                NotificationType.Warning, 
                持续时间, 
                若显示图标, 
                若显示关闭按钮, 
                点击回调, 
                关闭回调,
                伪类,
                通知管理器);
        }

        public static void 报错_高亮(
            string 标题, 
            string 内容, 
            bool 若显示图标 = true, 
            bool 若显示关闭按钮 = true, 
            Action? 点击回调 = null, 
            Action<MessageCloseReason>? 关闭回调 = null,
            string[]? 伪类 = null,
            WindowNotificationManager? 通知管理器 = null)
        {
            发送高亮通知(
                标题, 
                内容, 
                NotificationType.Error, 
                0, 
                若显示图标, 
                若显示关闭按钮, 
                点击回调, 
                关闭回调,
                伪类,
                通知管理器);
        }

        private static void 发送高亮通知(
            string 标题, 
            string 内容,
            NotificationType 类型 = NotificationType.Information,
            double 持续时间 = 0, 
            bool 若显示图标 = true, 
            bool 若显示关闭按钮 = true, 
            Action? 点击回调 = null, 
            Action<MessageCloseReason>? 关闭回调 = null,
            string[]? 伪类 = null,
            WindowNotificationManager? 通知管理器 = null)
        {
            if (通知管理器 == null)
                通知管理器 = 主窗口.主窗口通知管理器;

            if (伪类 is null || 伪类.Length == 0)
            {
                伪类 = new string[] { "Light" };
            }
            else if (Array.IndexOf(伪类, "Light") == -1)
            {
                string[]? 旧伪类 = 伪类;
                伪类 = new string[旧伪类.Length + 1];
                Array.Copy(旧伪类, 伪类, 旧伪类.Length);
                伪类[^1] = "Light";
            }

            TimeSpan 持续时间设置 = 持续时间 > 0 ? TimeSpan.FromSeconds(持续时间) : TimeSpan.Zero;
            // 通知卡片可能被连续点击多次, 包装点击回调以确保只执行一次
            Action? 包装后的点击回调 = null;
            if (点击回调 != null) 
            {
                bool 已执行 = false;
                包装后的点击回调 = () =>
                {
                    if (!已执行)
                    {
                        已执行 = true;
                        点击回调();
                    }
                };
            }
            Action 委托 = () => 通知管理器.Show(
                new Notification(
                    标题, 
                    内容,
                    type: 类型,
                    expiration: 持续时间设置,
                    showClose: 若显示关闭按钮),
                类型,
                expiration: 持续时间设置,
                showIcon: 若显示图标,
                showClose: 若显示关闭按钮,
                onClick: 包装后的点击回调,
                onClose: 关闭回调,
                classes: 伪类);
            // 确保线程安全
            if (Dispatcher.UIThread.CheckAccess())
            {
                委托();
            }
            else
            {
                Dispatcher.UIThread.Post(委托);
            }
        }
    }
}
