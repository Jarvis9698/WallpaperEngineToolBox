using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心.本地化系统;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using NLog;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.界面;
using _壁纸引擎工具箱.核心.输入系统;
using System;
using System.Threading;
using System.Threading.Tasks;
using Ursa.Controls;

namespace _壁纸引擎工具箱.扩展.界面
{
    public static class 对话框
    {
        private static readonly Logger 日志 = LogManager.GetCurrentClassLogger();

        public static void 弹出文本通知对话框_免等待_覆盖式(
            string 标题,
            string 消息文本,
            string? 确定按钮文本 = null,
            string? 取消按钮文本 = null,
            Func<bool>? 确定回调 = null,
            Action? 取消回调 = null,
            bool 若允许框选 = true,
            string 宿主 = "主窗口内容层级",
            bool 若为全屏 = false,
            bool 若可拖拽 = false,
            bool 若可快捷关闭 = false,
            bool 若可调尺寸 = false,
            CancellationToken? 取消令牌 = null,
            枚举_图标类型 图标类型 = 枚举_图标类型.无,
            枚举_按钮样式 确定按钮样式 = 枚举_按钮样式.默认,
            枚举_按钮样式 取消按钮样式 = 枚举_按钮样式.三级,
            枚举_对话框按钮结构 按钮结构 = 枚举_对话框按钮结构.单按钮)
        {
            _ = 弹出文本通知对话框_覆盖式_异步(
                标题,
                消息文本,
                确定按钮文本,
                取消按钮文本,
                确定回调,
                取消回调,
                若允许框选,
                宿主,
                若为全屏,
                若可拖拽,
                若可快捷关闭,
                若可调尺寸,
                取消令牌,
                图标类型,
                确定按钮样式,
                取消按钮样式,
                按钮结构).ContinueWith(任务 =>
                {
                    if (任务.IsFaulted)
                    {
                        日志.报错($"弹出文本通知对话框_覆盖式_异步时发生异常, 异常信息如下:" +
                            $"\n{任务.Exception}");
                    }
                });
        }

        public static async Task<object?> 弹出文本通知对话框_覆盖式_异步(
            string 标题,
            string 消息文本,
            string? 确定按钮文本 = null,
            string? 取消按钮文本 = null,
            Func<bool>? 确定回调 = null,
            Action? 取消回调 = null,
            bool 若允许框选 = true,
            string 宿主 = "主窗口内容层级",
            bool 若为全屏 = false,
            bool 若可拖拽 = false,
            bool 若可快捷关闭 = false,
            bool 若可调尺寸 = false,
            CancellationToken? 取消令牌 = null,
            枚举_图标类型 图标类型 = 枚举_图标类型.无,
            枚举_按钮样式 确定按钮样式 = 枚举_按钮样式.默认,
            枚举_按钮样式 取消按钮样式 = 枚举_按钮样式.三级,
            枚举_对话框按钮结构 按钮结构 = 枚举_对话框按钮结构.单按钮)
        {
            确定按钮文本 ??= 本地化管理器.获取本地化文本(本地化键_通用.确定);
            取消按钮文本 ??= 本地化管理器.获取本地化文本(本地化键_通用.取消);

            var 内层模型 = new 对话框文本块模型
            {
                消息文本 = new 可观察值<string?>(消息文本),
                若允许框选 = 若允许框选,
            };
            var 外层模型 = new 通用对话框模型(
                内层模型,
                标题,
                确定按钮文本,
                取消按钮文本,
                确定回调,
                取消回调,
                图标类型: 图标类型,
                确定按钮样式: 确定按钮样式,
                取消按钮样式: 取消按钮样式,
                按钮结构: 按钮结构,
                内容最大宽度: 300,
                内容最大高度: 400);
            var 弹层 = new 通用对话框 { DataContext = 外层模型 };
            using (输入管理器.推入阻断("对话框", 枚举_阻断范围.范围外, 弹层宿主定位.取(宿主)))
            {
                return await OverlayDialog.ShowCustomAsync<object?>(
                    弹层,
                    外层模型,
                    宿主,
                    new OverlayDialogOptions()
                    {
                        FullScreen = 若为全屏,
                        HorizontalAnchor = HorizontalPosition.Center,
                        VerticalAnchor = VerticalPosition.Center,
                        CanLightDismiss = 若可快捷关闭,
                        CanDragMove = 若可拖拽,
                        IsCloseButtonVisible = 按钮结构 == 枚举_对话框按钮结构.无按钮,
                        CanResize = 若可调尺寸,
                    },
                    取消令牌);
            }
        }

        public static async Task<object?> 弹出表单对话框_覆盖式_异步(
            ObservableObject 表单模型实例,
            string 标题,
            string? 确定按钮文本 = null,
            string? 取消按钮文本 = null,
            Func<bool>? 确定回调 = null,
            Action? 取消回调 = null,
            string 宿主 = "主窗口内容层级",
            bool 若为全屏 = false,
            bool 若可拖拽 = false,
            bool 若可快捷关闭 = false,
            bool 若可调尺寸 = false,
            CancellationToken? 取消令牌 = null,
            枚举_图标类型 图标类型 = 枚举_图标类型.无,
            枚举_按钮样式 确定按钮样式 = 枚举_按钮样式.默认,
            枚举_按钮样式 取消按钮样式 = 枚举_按钮样式.三级,
            枚举_对话框按钮结构 按钮结构 = 枚举_对话框按钮结构.双按钮)
        {
            确定按钮文本 ??= 本地化管理器.获取本地化文本(本地化键_通用.确定);
            取消按钮文本 ??= 本地化管理器.获取本地化文本(本地化键_通用.取消);

            var 模型 = new 通用对话框模型(
                表单模型实例,
                标题,
                确定按钮文本,
                取消按钮文本,
                确定回调,
                取消回调,
                图标类型: 图标类型,
                确定按钮样式: 确定按钮样式,
                取消按钮样式: 取消按钮样式,
                按钮结构: 按钮结构);
            var 弹层 = new 通用对话框 { DataContext = 模型 };
            using (输入管理器.推入阻断("对话框", 枚举_阻断范围.范围外, 弹层宿主定位.取(宿主)))
            {
                return await OverlayDialog.ShowCustomAsync<object?>(
                    弹层,
                    模型,
                    宿主,
                    new OverlayDialogOptions()
                    {
                        FullScreen = 若为全屏,
                        HorizontalAnchor = HorizontalPosition.Center,
                        VerticalAnchor = VerticalPosition.Center,
                        CanLightDismiss = 若可快捷关闭,
                        CanDragMove = 若可拖拽,
                        IsCloseButtonVisible = 按钮结构 == 枚举_对话框按钮结构.无按钮,
                        CanResize = 若可调尺寸,
                    },
                    取消令牌);
            }
        }
    }
}
