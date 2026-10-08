using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System;

namespace _壁纸引擎工具箱.扩展.界面;

public partial class 通用对话框 : UserControl
{
    public 通用对话框()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is 通用对话框模型 模型)
        {
            模型.PropertyChanged += (发送者, 参数) =>
            {
                if (参数.PropertyName == nameof(通用对话框模型.图标类型))
                    更新图标(模型.图标类型);
                else if (参数.PropertyName == nameof(通用对话框模型.确定按钮样式))
                    更新确定按钮样式(模型.确定按钮样式);
                else if (参数.PropertyName == nameof(通用对话框模型.取消按钮样式))
                    更新取消按钮样式(模型.取消按钮样式);
                else if (参数.PropertyName == nameof(通用对话框模型.按钮结构))
                    更新按钮结构(模型.按钮结构);
            };
            更新图标(模型.图标类型);
            更新按钮结构(模型.按钮结构);
            更新确定按钮样式(模型.确定按钮样式);
            更新取消按钮样式(模型.取消按钮样式);
        }
    }

    private void 更新图标(枚举_图标类型 图标类型)
    {
        var 图标 = this.FindControl<PathIcon>("对话框图标");
        if (图标 is null)
            return;

        switch (图标类型)
        {
            case 枚举_图标类型.无:
                图标.IsVisible = false;
                break;
            case 枚举_图标类型.信息:
                图标.IsVisible = true;
                图标.Data = 尝试获取几何("DialogInformationIconGlyph");
                图标.Foreground = 尝试获取画刷("DialogInfoIconForeground");
                break;
            case 枚举_图标类型.警告:
                图标.IsVisible = true;
                图标.Data = 尝试获取几何("DialogWarningIconGlyph");
                图标.Foreground = 尝试获取画刷("DialogWarningIconForeground");
                break;
            case 枚举_图标类型.报错:
                图标.IsVisible = true;
                图标.Data = 尝试获取几何("DialogErrorIconGlyph");
                图标.Foreground = 尝试获取画刷("DialogErrorIconForeground");
                break;
            case 枚举_图标类型.询问:
                图标.IsVisible = true;
                图标.Data = 尝试获取几何("DialogQuestionIconGlyph");
                图标.Foreground = 尝试获取画刷("DialogQuestionIconForeground");
                break;
            case 枚举_图标类型.成功:
                图标.IsVisible = true;
                图标.Data = 尝试获取几何("DialogSuccessIconGlyph");
                图标.Foreground = 尝试获取画刷("DialogSuccessIconForeground");
                break;
        }
    }

    private void 更新按钮结构(枚举_对话框按钮结构 按钮结构)
    {
        var 确定按钮 = this.FindControl<Button>("确定按钮");
        var 取消按钮 = this.FindControl<Button>("取消按钮");

        switch (按钮结构)
        {
            case 枚举_对话框按钮结构.无按钮:
                if (确定按钮 is not null)
                    确定按钮.IsVisible = false;
                if (取消按钮 is not null)
                    取消按钮.IsVisible = false;
                break;
            case 枚举_对话框按钮结构.单按钮:
                if (确定按钮 is not null)
                    确定按钮.IsVisible = true;
                if (取消按钮 is not null)
                    取消按钮.IsVisible = false;
                break;
            case 枚举_对话框按钮结构.双按钮:
                if (确定按钮 is not null)
                    确定按钮.IsVisible = true;
                if (取消按钮 is not null)
                    取消按钮.IsVisible = true;
                break;
        }
    }

    private void 更新确定按钮样式(枚举_按钮样式 按钮样式)
    {
        var 按钮 = this.FindControl<Button>("确定按钮");
        if (按钮 is null)
            return;

        var 样式类名 = 按钮样式 switch
        {
            枚举_按钮样式.默认 => "Primary",
            枚举_按钮样式.二级 => "Secondary",
            枚举_按钮样式.三级 => "Tertiary",
            枚举_按钮样式.成功 => "Success",
            枚举_按钮样式.警告 => "Warning",
            枚举_按钮样式.报错 => "Danger",
            _ => ""
        };

        按钮.Classes.Clear();
        if (!string.IsNullOrEmpty(样式类名))
            按钮.Classes.Add(样式类名);
    }

    private void 更新取消按钮样式(枚举_按钮样式 按钮样式)
    {
        var 按钮 = this.FindControl<Button>("取消按钮");
        if (按钮 is null)
            return;

        var 样式类名 = 按钮样式 switch
        {
            枚举_按钮样式.默认 => "Primary",
            枚举_按钮样式.二级 => "Secondary",
            枚举_按钮样式.三级 => "Tertiary",
            枚举_按钮样式.成功 => "Success",
            枚举_按钮样式.警告 => "Warning",
            枚举_按钮样式.报错 => "Danger",
            _ => ""
        };

        按钮.Classes.Clear();
        if (!string.IsNullOrEmpty(样式类名))
            按钮.Classes.Add(样式类名);
    }

    private StreamGeometry? 尝试获取几何(string 键)
    {
        if (Application.Current!.TryFindResource(键, null, out var 值) && 值 is StreamGeometry 几何)
            return 几何;
        return null;
    }

    private IBrush? 尝试获取画刷(string 键)
    {
        if (Application.Current!.TryFindResource(键, null, out var 值) && 值 is IBrush 画刷)
            return 画刷;
        return null;
    }
}