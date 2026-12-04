using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace _壁纸引擎工具箱.核心.界面
{
    public class 转换器_string转bool : IValueConverter
    {
        public static readonly 转换器_string转bool 实例 = new();
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => !string.IsNullOrWhiteSpace(value as string);
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
