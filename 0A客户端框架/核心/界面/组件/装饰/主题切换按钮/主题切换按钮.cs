using _壁纸引擎工具箱.本地化文本;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.本地化系统;
using _壁纸引擎工具箱.核心.主题系统;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Irihi.Avalonia.Shared.Helpers;
using System;
using Ursa.Controls;

namespace _壁纸引擎工具箱.核心.界面
{
    /// <summary>
    /// 主题切换按钮：三段循环（跟随系统 → 浅色 → 深色）的标题栏按钮
    /// <para>状态统一走《主题管理器》中枢：点击经它广播（多实例联动 + 设置持久化），启动时从它取状态完成套用</para>
    /// </summary>
    internal class 主题切换按钮 : ThemeToggleButton
    {
        private Button? _按钮;
        private bool? _状态;

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            主题管理器.当主题更新后事件.订阅(当主题更新时);
            同步主题状态();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            主题管理器.当主题更新后事件.退订(当主题更新时);
            base.OnDetachedFromVisualTree(e);
        }

        protected override void OnPointerEntered(PointerEventArgs e)
        {
            base.OnPointerEntered(e);
            装饰层提示.请求显示(this, 获取当前提示文本());
        }

        protected override void OnPointerExited(PointerEventArgs e)
        {
            base.OnPointerExited(e);
            装饰层提示.请求隐藏(this);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            // 依赖点：基类 ThemeToggleButton（Ursa / Semi）在模板应用时会自行给内部按钮接线，
            // 这里先摘掉基类的处理器再重新挂上，避免一次点击被处理两次。
            // 升级 Ursa / Semi 后需回归本文件。
            Button.ClickEvent.RemoveHandler(当按钮被点击时, _按钮);

            // 重新查找并保存内部按钮的引用
            _按钮 = e.NameScope.Get<Button>(PART_ThemeButton);

            if (_按钮 != null)
            {
                Button.ClickEvent.AddHandler(当按钮被点击时, _按钮);
            }
        }

        private void 当按钮被点击时(object? 发送者, RoutedEventArgs 事件参数)
        {
            bool? 新状态;
            if (base.Mode == ThemeSelectorMode.Indicator || !IsThreeState)
            {
                // 二态模式：仅在 浅色 / 深色 之间来回切换
                // 起始状态为 null 时按深色处理，避免首次点击无状态可用
                新状态 = !(_状态 ?? false);
            }
            else
            {
                // 三态循环：跟随系统(null) → 浅色(true) → 深色(false) → 跟随系统(null)
                新状态 = _状态 switch
                {
                    null => true,
                    false => null,
                    true => false,
                };
            }

            // 经《主题管理器》统一切换：多实例联动与设置持久化都由其更新事件驱动
            主题管理器.切换主题(新状态);
            装饰层提示.请求隐藏(this);
        }

        /// <summary>
        /// 将当前状态应用为主题选择与界面提示
        /// <para>状态映射：true=浅色 / false=深色 / null=跟随系统</para>
        /// </summary>
        private void 应用当前状态()
        {
            base.SelectedTheme = _状态 switch
            {
                true => ThemeVariant.Light,
                false => ThemeVariant.Dark,
                null => ThemeVariant.Default,
            };
            base.PseudoClasses.Set(":light", base.SelectedTheme == ThemeVariant.Light);
            base.PseudoClasses.Set(":dark", base.SelectedTheme == ThemeVariant.Dark);
            base.PseudoClasses.Set(":default", base.SelectedTheme == ThemeVariant.Default);
            刷新提示文本();
        }

        /// <summary>
        /// 按当前状态刷新提示文本（提示已弹出时即时更新）
        /// </summary>
        private void 刷新提示文本()
        {
            装饰层提示.更新文本(this, 获取当前提示文本());
        }

        /// <summary>
        /// 获取当前状态对应的提示文本
        /// </summary>
        private string 获取当前提示文本()
        {
            string 键 = _状态 switch
            {
                true => 本地化键_框架.浅色模式,
                false => 本地化键_框架.深色模式,
                null => 本地化键_框架.跟随系统,
            };

            return 本地化管理器.获取本地化文本(键);
        }

        /// <summary>
        /// 主题更新时同步本实例的状态与提示
        /// </summary>
        private void 当主题更新时(bool? 状态)
        {
            if (_状态 == 状态)
                return;

            _状态 = 状态;
            应用当前状态();
        }

        /// <summary>
        /// 按《主题管理器》当前状态初始化本实例（启动时即完成主题套用，无需用户手动切换）
        /// </summary>
        private void 同步主题状态()
        {
            if (_状态 == 主题管理器.当前主题状态)
                return;

            _状态 = 主题管理器.当前主题状态;
            应用当前状态();
        }
    }
}

