using Avalonia.Data.Converters;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace _壁纸引擎工具箱.核心.界面
{
    public class 转换器_或转换 : IMultiValueConverter
    {
        public static readonly 转换器_或转换 实例 = new 转换器_或转换();
        public object Convert(IList<object?>? values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values == null || values.Count == 0)
            {
                return false;
            }
            foreach (var 值 in values)
            {
                if (值 is true)
                    return true;
            }
            return false;
        }
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
