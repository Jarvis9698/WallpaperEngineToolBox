using System;
using System.Text;
using System.Text.Json;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace _壁纸引擎工具箱.核心
{
    public static class 工具
    {
        #region Json处理
        private static readonly JsonSerializerOptions _Json序列化设置
            = new JsonSerializerOptions
            {
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };

        public static ValueTask<(bool 若成功, string 返回值, string 报错)> 序列化Json(
            object 序列化对象)
        {
            bool 若成功 = false;
            string 返回值 = "";
            string 报错 = "";

            try
            {
                返回值 = JsonSerializer.Serialize(序列化对象, _Json序列化设置);
                若成功 = true;
            }
            catch (Exception 异常)
            {
                报错 = $"序列化对象出错! 异常信息如下:\n{异常.Message}";
            }
            return new ValueTask<(bool 若成功, string 返回值, string 报错)>((若成功, 返回值, 报错));
        }

        public static ValueTask<(bool 若成功, T 返回值, string 报错)> 反序列化Json<T>(
            string json文本, CancellationToken 取消令牌 = default) where T : new()
        {
            bool 若成功 = false;
            T 返回对象 = new T();
            string 报错 = "";

            try
            {
                返回对象 = JsonSerializer.Deserialize<T>(json文本, _Json序列化设置) ?? new T();
                若成功 = true;
            }
            catch (Exception 异常)
            {
                报错 = $"反序列化对象出错! 异常信息如下:\n{异常.Message}";
            }
            return new ValueTask<(bool 若成功, T 返回值, string 报错)>((若成功, 返回对象, 报错));
        }

        public static ValueTask<(bool 若成功, T[] 返回值, string 报错)> 反序列化Json数组<T>(
            string json文本, CancellationToken 取消令牌 = default)
        {
            bool 若成功 = false;
            T[] 返回对象 = Array.Empty<T>();
            string 报错 = "";

            try
            {
                返回对象 = JsonSerializer.Deserialize<T[]>(json文本, _Json序列化设置) ?? Array.Empty<T>();
                若成功 = true;
            }
            catch (Exception 异常)
            {
                报错 = $"反序列化对象出错!异常信息如下:" +
                    $"\n{异常.Message}";
            }
            return new ValueTask<(bool 若成功, T[] 返回值, string 报错)>((若成功, 返回对象, 报错));
        }
        #endregion Json处理

        #region 文件处理
        public static async Task<(bool 若成功, string 文本内容, string 报错)> 读取文件文本_异步(
            string 文件路径)
        {
            bool 若成功 = false;
            string 文本内容 = "";
            string 报错 = "";
            if (!File.Exists(文件路径))
            {
                报错 = "读取文本文件失败! 目标文件不存在! 目标文件路径如下:" +
                    $"\n{文件路径}";
                return (若成功, 文本内容, 报错);
            }

            try
            {
                文本内容 = await File.ReadAllTextAsync(文件路径).ConfigureAwait(false);
                若成功 = true;
            }
            catch (Exception 异常)
            {
                报错 = $"读取文本文件出现异常! 异常信息如下:" +
                    $"\n{异常.Message}";
            }
            return (若成功, 文本内容, 报错);
        }

        public static async Task<(bool 若成功, T 返回值, string 报错)> 读取Json文件并反序列化_异步<T>(
            string 文件路径, CancellationToken 取消令牌 = default) where T : new()
        {
            bool 若成功 = false;
            T 返回值 = new T();
            string 报错 = "";
            if (!File.Exists(文件路径))
            {
                报错 = "读取Json文件失败! 目标文件不存在! 目标文件路径如下:" +
                    $"\n{文件路径}";
                return (若成功, 返回值, 报错);
            }

            try
            {
                await using (var 文件流 = File.OpenRead(文件路径))
                {
                    返回值 = await JsonSerializer.DeserializeAsync<T>(文件流, _Json序列化设置, 取消令牌).ConfigureAwait(false) ?? new T();
                    若成功 = true;
                }
            }
            catch (Exception 异常)
            {
                报错 = $"读取Json文件并反序列化出现异常! 异常信息如下:" +
                    $"\n{异常.Message}";
            }

            return (若成功, 返回值, 报错);
        }

        public static async Task<(bool 若成功, T[] 返回值, string 报错)> 读取Json文件并反序列化数组_异步<T>(
            string 文件路径, CancellationToken 取消令牌 = default)
        {
            bool 若成功 = false;
            T[] 返回值 = Array.Empty<T>();
            string 报错 = "";
            if (!File.Exists(文件路径))
            {
                报错 = "读取Json文件失败! 目标文件不存在! 目标文件路径如下:" +
                    $"\n{文件路径}";
                return (若成功, 返回值, 报错);
            }

            try
            {
                await using (var 文件流 = File.OpenRead(文件路径))
                {
                    返回值 = await JsonSerializer.DeserializeAsync<T[]>(文件流, _Json序列化设置, 取消令牌).ConfigureAwait(false) ?? Array.Empty<T>();
                    若成功 = true;
                }
            }
            catch (Exception 异常)
            {
                报错 = $"读取Json文件并反序列化数组出现异常! 异常信息如下:" +
                    $"\n{异常.Message}";
            }

            return (若成功, 返回值, 报错);
        }

        public static async Task<(bool 若成功, string 报错)> 写入文件_异步(
            string 文件路径, string 文件内容)
        {
            bool 若成功 = false;
            string 报错 = "";
            string 文件目录 = Path.GetDirectoryName(文件路径) ?? "";
            if (string.IsNullOrWhiteSpace(文件目录))
            {
                报错 = "写入文件_异步失败! 文件目录为空! 目标路径如下:" +
                    $"\n{文件路径}";
                return (若成功, 报错);
            }

            string 临时文件路径 = 生成临时文件路径(文件路径);
            try
            {
                if (!Directory.Exists(文件目录))
                    Directory.CreateDirectory(文件目录);

                清理残留临时文件(文件路径);

                // 先写入同目录临时文件, 成功后再原子替换目标, 避免中途失败损坏原文件
                const int bufferSize = 81920; // 与 Stream 默认缓冲一致
                await using (var 文件流 = new FileStream(
                    临时文件路径,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize,
                    FileOptions.Asynchronous | FileOptions.SequentialScan))
                {
                    var 内容字节 = Encoding.UTF8.GetBytes(文件内容);
                    await 文件流.WriteAsync(内容字节).ConfigureAwait(false);
                    await 文件流.FlushAsync().ConfigureAwait(false);
                    文件流.Flush(flushToDisk: true);
                }

                // 同卷重命名: 目标要么保持旧内容, 要么一次性变为新内容
                File.Move(临时文件路径, 文件路径, overwrite: true);

                若成功 = true;
            }
            catch (Exception 异常)
            {
                报错 = $"写入文件_异步出现异常! 异常信息如下:" +
                    $"\n{异常.Message}";
                try
                {
                    if (File.Exists(临时文件路径))
                        File.Delete(临时文件路径);
                }
                catch
                {
                    // 临时文件清理失败忽略
                }
            }
            return (若成功, 报错);
        }

        public static async Task<(bool 若成功, string 报错)> 写入Json文件_异步(
            string 文件路径, object 序列化对象, CancellationToken 取消令牌 = default)
        {
            bool 若成功 = false;
            string 报错 = string.Empty;

            string 文件目录 = Path.GetDirectoryName(文件路径) ?? "";
            if (string.IsNullOrWhiteSpace(文件目录))
            {
                报错 = "写入文件_异步失败! 文件目录为空! 目标路径如下:" +
                    $"\n{文件路径}";
                return (若成功, 报错);
            }

            string 临时文件路径 = 生成临时文件路径(文件路径);
            try
            {
                if (!Directory.Exists(文件目录))
                    Directory.CreateDirectory(文件目录);

                清理残留临时文件(文件路径);

                // 先写入同目录临时文件, 成功后再原子替换目标, 避免中途失败损坏原文件
                const int bufferSize = 81920; // 与 Stream 默认缓冲一致
                await using (var 文件流 = new FileStream(
                    临时文件路径,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize,
                    FileOptions.Asynchronous | FileOptions.SequentialScan))
                {
                    // 使用 System.Text.Json 的异步序列化直接写入流，避免中间字符串/缓冲分配
                    await JsonSerializer.SerializeAsync(文件流, 序列化对象, 序列化对象?.GetType() ?? typeof(object), _Json序列化设置, 取消令牌).ConfigureAwait(false);
                    await 文件流.FlushAsync(取消令牌).ConfigureAwait(false);
                    文件流.Flush(flushToDisk: true);
                }

                // 同卷重命名: 目标要么保持旧内容, 要么一次性变为新内容
                File.Move(临时文件路径, 文件路径, overwrite: true);

                若成功 = true;
            }
            catch (Exception 异常)
            {
                报错 = $"序列化并写入Json文件_异步出现异常! 异常信息如下:" +
                    $"\n{异常.Message}";
                try
                {
                    if (File.Exists(临时文件路径))
                        File.Delete(临时文件路径);
                }
                catch
                {
                    // 临时文件清理失败忽略
                }
            }

            return (若成功, 报错);
        }
        private static string 生成临时文件路径(string 文件路径)
        {
            string 文件目录 = Path.GetDirectoryName(文件路径) ?? "";
            string 文件名 = Path.GetFileName(文件路径);
            return Path.Combine(文件目录, $"{文件名}.{Path.GetRandomFileName()}.tmp");
        }

        private static void 清理残留临时文件(string 文件路径)
        {
            try
            {
                string 文件目录 = Path.GetDirectoryName(文件路径) ?? "";
                if (string.IsNullOrWhiteSpace(文件目录) || !Directory.Exists(文件目录))
                    return;

                string 文件名 = Path.GetFileName(文件路径);
                foreach (var 残留文件 in Directory.GetFiles(文件目录, $"{文件名}.*.tmp"))
                {
                    try
                    {
                        File.Delete(残留文件);
                    }
                    catch
                    {
                        // 单个残留清理失败忽略
                    }
                }
            }
            catch
            {
                // 残留清理整体失败忽略
            }
        }

        #endregion 文件处理
    }
}
