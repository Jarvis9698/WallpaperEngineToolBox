using System;
using CommunityToolkit.Mvvm.ComponentModel;
using _壁纸引擎工具箱.核心;
using _壁纸引擎工具箱.核心.界面;

namespace _壁纸引擎工具箱.扩展.界面
{
    [视图定位器注册视图(typeof(对话框文本块))]
    internal partial class 对话框文本块模型 : ObservableObject
    {
        [ObservableProperty]
#if DEBUG
        private IObservable<string?> _消息文本 = new 可观察值<string?>("文本文本文本文本文本文本文本文本文本文本文本文本文本文本文本");
#else
        private IObservable<string?> _消息文本 = new 可观察值<string?>("");
#endif
        [ObservableProperty]
        private bool _若允许框选 = true;
    }
}
