using NLog;
using System;
using System.Runtime.CompilerServices;

namespace _壁纸引擎工具箱.核心
{
    public static class NLog扩展
    {
        extension (NLog.Logger 日志)
        {
            public void 调试(string 内容,
                [CallerMemberName] string 函数名 = "",
                [CallerFilePath] string 文件名 = "",
                [CallerLineNumber] int 行数 = 0)
            {
                string 输出内容 = $".{函数名}|行数-{行数}|{内容}";
                日志.Log(new LogEventInfo(LogLevel.Debug, 日志.Name, 输出内容));
            }

            public void 记录(string 内容,
                [CallerMemberName] string 函数名 = "",
                [CallerFilePath] string 文件名 = "",
                [CallerLineNumber] int 行数 = 0)
            {
                string 输出内容 = $".{函数名}|行数-{行数}|{内容}";
                日志.Log(new LogEventInfo(LogLevel.Info, 日志.Name, 输出内容));
            }

            public void 警告(string 内容,
                [CallerMemberName] string 函数名 = "",
                [CallerFilePath] string 文件名 = "",
                [CallerLineNumber] int 行数 = 0)
            {
                string 输出内容 = $".{函数名}|行数-{行数}|{文件名}|" +
                    $"\n{内容}";
                日志.Log(new LogEventInfo(LogLevel.Warn, 日志.Name, 输出内容));
            }

            public void 报错(string 内容, 
                [CallerMemberName] string 函数名 = "",
                [CallerFilePath] string 文件名 = "",
                [CallerLineNumber] int 行数 = 0)
            {
                string 输出内容 = $".{函数名}|行数-{行数}|{文件名}|" +
                    $"\n{内容}";
                日志.Log(new LogEventInfo(LogLevel.Error, 日志.Name, 输出内容));
            }

            public void 遗言(string 内容,
                [CallerMemberName] string 函数名 = "",
                [CallerFilePath] string 文件名 = "",
                [CallerLineNumber] int 行数 = 0)
            {
                string 输出内容 = $".{函数名}|行数-{行数}|{文件名}|" +
                    $"\n{内容}";
                日志.Log(new LogEventInfo(LogLevel.Fatal, 日志.Name, 输出内容));
            }
        }
    }
}
