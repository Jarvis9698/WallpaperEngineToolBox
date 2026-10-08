---
name: 绿皮C#编程规范
description: 绿皮C#编程规范——面向所有 C# 项目的全中文命名代码风格。所有标识符使用中文，接口以 接口_ 前缀，枚举以 枚举_ 前缀，判断方法以 若 开头，字段以 _ 开头。
---

# 绿皮 C# 编程规范

全中文命名的 C# 编程规范。适用于所有类型的 C# 项目——控制台应用、ASP.NET Web 应用、WPF/WinForms 桌面应用、MAUI 跨平台应用、Unity 游戏、Blazor 前端等。无论项目规模大小，均可采用此规范。

## 触发条件

- 项目或代码文件采用全中文标识符命名
- 用户明确要求使用"绿皮编程规范"或中文命名风格
- 代码中出现 `接口_`、`枚举_` 等中文前缀命名的类型
- 命名空间使用中文（如 `绿皮框架`、`用户模块`）

---

## 一、核心原则

1. **全部中文标识符**：类名、结构体名、接口名、枚举名、方法名、属性名、字段名、变量名、参数名、命名空间名——无一例外使用中文
2. **无英文混合**：即使是常见的技术术语也用中文表达（如 `获取服务<T>()` 而非 `GetService<T>()`）
3. **框架/库 API 不可变**：.NET 框架、NuGet 包、第三方库提供的 API 不可修改（如 `ToString()`、`JsonConvert.SerializeObject()`、`DbContext.SaveChanges()`），调用时使用原名
4. **C# 关键字不可变**：`class`, `interface`, `enum`, `public`, `private`, `protected`, `static`, `async`, `await`, `new`, `override`, `virtual`, `abstract`, `sealed`, `partial`, `readonly`, `const`, `using`, `namespace`, `return`, `if`, `else`, `for`, `foreach`, `while`, `switch`, `case`, `try`, `catch`, `finally`, `throw`, `yield`, `ref`, `out`, `in`, `params`, `typeof`, `sizeof`, `nameof`, `null`, `true`, `false`, `base`, `this`, `var` 等保持原样
5. **注释使用中文**：所有注释、XML 文档注释使用中文
6. **不考虑 .NET 版本差异**：此规范独立于 .NET Framework / .NET Core / .NET 5+ 版本，适用于所有版本

---

## 二、命名规范详表

### 2.1 接口 — `接口_` 前缀

```csharp
public interface 接口_实体
{
    string 标识 { get; }
    string 名称 { get; }
    DateTime 创建时间 { get; }
}

public interface 接口_可序列化
{
    string 序列化();
    void 反序列化(string 数据);
}

public interface 接口_服务
{
    Task 初始化_异步();
    void 关闭();
}
```

### 2.2 枚举 — `枚举_` 前缀

```csharp
public enum 枚举_状态
{
    已关闭,
    启动中,
    运行中,
    已暂停,
    已错误,
}

public enum 枚举_日志级别
{
    调试,
    信息,
    警告,
    错误,
    致命,
}

public enum 枚举_排序方向
{
    升序,
    降序,
}

public enum 枚举_数据库类型
{
    SqlServer,
    MySql,
    PostgreSQL,
    SQLite,
}
```

### 2.3 类 — 中文名词

```csharp
// 静态工具类
public static class 工具 { ... }
public static class 字符串工具 { ... }
public static class 日期工具 { ... }

// 服务类
public class 用户服务 : 接口_服务 { ... }
public class 邮件服务 { ... }
public class 文件存储服务 { ... }

// 数据类 / 实体
public class 用户 { ... }
public class 订单 { ... }
public class 商品 { ... }

// 泛型工具类
public class 固定字典<键, 值> { ... }
public class 分页列表<T> { ... }

// Controller（ASP.NET）
public class 用户控制器 : ControllerBase { ... }

// DbContext（EF Core）
public class 应用数据库上下文 : DbContext { ... }

// ViewModel / DTO
public class 用户登录请求 { ... }
public class 订单查询结果 { ... }
```

### 2.4 方法 — 动词开头动宾短语

```csharp
// 初始化/销毁
public void 初始化() { ... }
public async Task 初始化_异步() { ... }
public void 释放资源() { ... }

// 获取
public 枚举_状态 获取状态() => 状态;
public static string 获取配置(string 键) { ... }
public async Task<List<用户>> 获取所有用户_异步() { ... }
public T 复制() { ... }

// 设置/更新
public void 同步自(T 源) { ... }
public async Task 更新用户_异步(用户 用户信息) { ... }

// 注册/注销
public static void 注册服务<T>(T 服务实例) { ... }
public static void 注销服务<T>() { ... }

// 查询
public async Task<分页列表<T>> 分页查询_异步(查询条件 条件) { ... }
public static bool 若存在(string 标识) { ... }

// 创建/删除
public async Task 创建订单_异步(订单 新订单) { ... }
public async Task 删除用户_异步(string 用户标识) { ... }

// 序列化/反序列化
public string 序列化() { ... }
public static T 反序列化<T>(string json) { ... }

// 验证
public bool 若输入合法() { ... }
public void 验证并抛出() { ... }
```

**禁止单字动词**：动词一律用规范全称，不得简写为单字——Get 写「获取」不写「取」，Set 写「设置」不写「设」，Create 写「创建」不写「建」。

```csharp
// ✗ 错误：取 / 设 / 建
public 枚举_状态 取状态() { ... }
private static string 取配置(string 键) { ... }
public void 设标题(string 文本) { ... }

// ✓ 正确
public 枚举_状态 获取状态() { ... }
private static string 获取配置(string 键) { ... }
public void 设置标题(string 文本) { ... }
```

### 2.5 判断方法 — `若` 开头

**适用范围**：成员的**存在意义就是那个布尔命题本身**——调用它是为了「知道某事是否成立」，期望结果就是「是 / 否」。此类属性和方法一律以 `若` 开头，根据语义选择具体前缀：

| 前缀 | 含义 | 示例 |
|---|---|---|
| `若已` | 是否已达成某种状态 | `若已激活`、`若已完成`、`若已过期` |
| `若为` | 是否属于某种身份/类型/模式 | `若为核心管理器`、`若为调试模式`、`若为全屏` |
| `若有` | 是否拥有某物 | `若有权限`、`若有存档`、`若有钥匙` |
| `若在` | 是否处于某位置/过程 | `若在地面`、`若在冷却中`、`若在对话中` |
| `若` | 其他纯判断 | `若相同`、`若存在`、`若为空`、`若输入合法` |

**以下四类不用 `若`**——它们的返回值不是「某个指定命题」：

| 类别 | 说明 | 示例 |
|---|---|---|
| 类型取值器 | 只知道返回类型、不知道具体是什么值，本质是「获取 XX 类型值」，与同族保持一致 | `获取bool值`（与 `获取int值`、`获取string值` 同族） |
| 动作附带回执 | 主目的是执行动作，bool 只是「做成了没」，可忽略 | `清空注册表项`、`删除值`、`设置string值`、`保存设置_异步` |
| Try 模式 | `尝试xxx` 形态，主目的是解析 / 尝试，bool 为伴随成功标志 | `尝试解析根目录` |
| 框架 / 库接口实现 | 成员名由接口约定，不可改 | `Match`（`IDataTemplate`） |

**字段不在本条管辖内**：§2.6 只规定字段的 `_` 前缀。若希望 bool 字段也按命题命名（如 `_若允许交互`、`_若为全屏`），属可选风格，与 `_` 前缀叠加即可。

```csharp
// ✅ 正确
public bool 若已初始化 { get; private set; }
protected virtual bool 若为核心管理器 => true;
public bool 若有权限(string 权限名) { ... }
public bool 若在冷却中 { get; }
public bool 若相同(T 比较对象) { ... }

// ❌ 错误
public bool 调试模式;                  // 缺少"若为"前缀
public bool isActive;                   // 英文
public bool 若是核心管理器 => true;      // "是"应改为"为"
```

### 2.6 字段 — `_` 前缀

```csharp
private string _连接字符串;
private static HttpClient _http客户端;
private readonly List<用户> _用户缓存;
private Dictionary<string, object> _扩展数据;
private CancellationTokenSource _取消令牌源;
```

### 2.7 属性 — 中文全称，无前缀

```csharp
public string 标识 { get; set; }
public string 名称 { get; set; }
public int 数量 { get; set; }
public DateTime 创建时间 { get; private set; }
public static 枚举_状态 状态 { get; protected set; }
public bool 若已启用 { get; set; } = true;
```

### 2.8 常量 — 中文全称

```csharp
public const string 版本号 = "1.0.0";
private const string 默认密码 = "123456";
private const int 最大重试次数 = 3;
private const string 日期格式 = "yyyy-MM-dd HH:mm:ss";
public static readonly string 应用根目录 = AppDomain.CurrentDomain.BaseDirectory;
```

### 2.9 事件与委托 — `当` 开头

```csharp
public event Action 当数据变更;
public event Action<string> 当用户登录;
public event Action<Exception> 当异常发生;
public static event Action 当服务启动完成;
public Func<string, Task> 自定义处理函数 { get; set; }
```

### 2.10 命名空间

```csharp
namespace 我的项目 { ... }
namespace 我的项目.服务 { ... }
namespace 我的项目.数据模型 { ... }
namespace 我的项目.工具类 { ... }
namespace 我的项目.控制器 { ... }
```

### 2.11 文件名规范

**所有文件和目录在技术允许的前提下，一律使用中文命名。** 除非目标平台或框架明确不支持中文文件名（极少见），否则不设例外：

```
✅ 中文文件名（标准做法）
用户.cs
用户服务.cs
接口_服务.cs
枚举_状态.cs
固定字典.cs
用户控制器.cs
应用数据库上下文.cs
绿皮框架.asmdef
绿皮框架.本地化文本库.asmdef

✅ 中文目录名
脚本/核心/全局管理器/
脚本/扩展/本地化UI/
表格/本地化文本/
Editor/脚本/导表工具/

❌ 不必要时不要用英文
PlayerController.cs        → 玩家控制器.cs
InventoryManager.cs        → 背包管理器.cs
SaveSystem.cs              → 存档系统.cs
```

**例外情况：** 某些 Unity 特殊目录名（`Editor`、`Resources`、`Plugins`、`StreamingAssets`）是引擎硬性约定，不可改名。第三方 DLL 文件名保留原名。

### 2.12 特性注解 — 独占一行

`[JsonInclude]`、`[JsonIgnore]` 等 C# 特性始终独占一行，不与被修饰的成员挤在同一行：

```csharp
// ✅ 特性独占一行
[JsonInclude]
private Dictionary<键, 值> _字典;

[JsonInclude]
public 固定字典<string, object> 动态数据 { get; private set; }

[JsonIgnore]
public bool 若已初始化 { get; private set; }

[JsonProperty("userName")]
public string 用户名 { get; set; }

// ❌ 特性与被修饰成员挤在同一行
[JsonIgnore] public IEnumerable<键> 键列表 => _字典.Keys;
```

### 2.13 方法参数与返回值 — 全部中文

方法的入参、出参（`out`/`ref`）、返回值，以及方法体内所有自定义局部变量（含 `using` 变量）一律使用中文命名，不设例外：

```csharp
// ✅ 全部中文
public static byte[] 加密(byte[] 明文, out byte[] 初始化向量) { ... }
public static byte[] 解密(byte[] 密文, byte[] 初始化向量) { ... }
public static bool 若存档加密(FileStream 文件流) { ... }

using (var 加密算法 = Aes.Create())
using (var 内存流 = new MemoryStream())
using (var 文件流 = new FileStream(路径, FileMode.Create, ...))
{
    byte[] 初始化向量;
    byte[] 密文 = 存档加密工具.加密(明文, out 初始化向量);
    文件流.Write(初始化向量, 0, 初始化向量.Length);
}

// ❌ 中英混用
public static byte[] 加密(byte[] 明文, out byte[] iv) { ... }
using (var aes = Aes.Create())
byte[] iv = new byte[16];
```

### 2.14 控制流格式 — 语句体必须换行

`if`、`for`、`foreach`、`while` 等控制流语句的条件后必须换行。单行语句体可省略大括号，多行语句体必须使用大括号：

```csharp
// ✅ 正确——单行换行，无需大括号
if (若为核心管理器)
    总管理器.注册核心管理器(实例);

// ✅ 正确——多行用大括号
for (int i = 0; i < 列表.Count; i++)
{
    处理(列表[i]);
    Debug.Log($"第{i}项已处理");
}

// ❌ 错误——挤在同一行
if (若为核心管理器) 总管理器.注册核心管理器(实例);
for (int i = 0; i < 列表.Count; i++) 处理(列表[i]);
```

---

## 三、完整代码模板

### 3.1 服务基类

```csharp
using System;
using System.Threading.Tasks;

namespace 我的项目.服务
{
    public interface 接口_服务
    {
        枚举_服务状态 获取状态();
        Task 初始化_异步();
        Task 关闭_异步();
    }

    public enum 枚举_服务状态
    {
        已关闭,
        启动中,
        运行中,
        已错误,
    }

    public abstract class 服务基类 : 接口_服务
    {
        public 枚举_服务状态 状态 { get; protected set; } = 枚举_服务状态.已关闭;

        public 枚举_服务状态 获取状态() => 状态;

        public virtual async Task 初始化_异步()
        {
            状态 = 枚举_服务状态.启动中;
            await 执行初始化_异步();
            状态 = 枚举_服务状态.运行中;
        }

        protected abstract Task 执行初始化_异步();

        public virtual async Task 关闭_异步()
        {
            await 执行关闭_异步();
            状态 = 枚举_服务状态.已关闭;
        }

        protected abstract Task 执行关闭_异步();
    }
}
```

### 3.2 数据模型

```csharp
using System;

namespace 我的项目.数据模型
{
    public class 用户
    {
        public string 标识 { get; set; } = Guid.NewGuid().ToString();
        public string 用户名 { get; set; }
        public string 邮箱 { get; set; }
        public DateTime 创建时间 { get; set; } = DateTime.Now;
        public bool 若已激活 { get; set; } = false;

        public void 同步自(用户 源)
        {
            用户名 = 源.用户名;
            邮箱 = 源.邮箱;
            若已激活 = 源.若已激活;
        }

        public 用户 复制()
        {
            用户 副本 = new 用户();
            副本.同步自(this);
            副本.标识 = 标识;
            副本.创建时间 = 创建时间;
            return 副本;
        }

        public bool 若相同(用户 比较对象)
        {
            return 用户名 == 比较对象.用户名
                && 邮箱 == 比较对象.邮箱
                && 若已激活 == 比较对象.若已激活;
        }
    }
}
```

### 3.3 ASP.NET 控制器

```csharp
using Microsoft.AspNetCore.Mvc;

namespace 我的项目.控制器
{
    [ApiController]
    [Route("api/[controller]")]
    public class 用户控制器 : ControllerBase
    {
        private readonly 用户服务 _用户服务;

        public 用户控制器(用户服务 用户服务)
        {
            _用户服务 = 用户服务;
        }

        [HttpGet("{标识}")]
        public async Task<ActionResult<用户>> 获取用户_异步(string 标识)
        {
            var 用户 = await _用户服务.获取用户_异步(标识);
            if (用户 == null)
            {
                return NotFound($"用户<{标识}>不存在");
            }
            return Ok(用户);
        }

        [HttpPost]
        public async Task<ActionResult<用户>> 创建用户_异步([FromBody] 创建用户请求 请求)
        {
            if (!请求.若输入合法())
            {
                return BadRequest("输入数据不合法");
            }
            var 用户 = await _用户服务.创建用户_异步(请求);
            return CreatedAtAction(nameof(获取用户_异步), new { 标识 = 用户.标识 }, 用户);
        }
    }
}
```

---

## 四、常用动词对照总表

| 中文 | 英文等价 | 典型用法 |
|---|---|---|
| 获取 | Get | `获取状态()`, `获取配置()`, `获取所有用户_异步()` |
| 设置 | Set | `应用设置`, `用户设置` |
| 初始化 | Init/Initialize | `初始化()`, `初始化_异步()`, `初始化数据库()` |
| 同步自 | SyncFrom/CopyFrom | `同步自(源对象)` |
| 复制 | Clone/Copy | `复制()` |
| 注册 | Register | `注册服务()`, `注册中间件()` |
| 注销 | Unregister/Remove | `注销服务()` |
| 创建 | Create | `创建订单_异步()`, `创建用户_异步()` |
| 删除 | Delete/Remove | `删除用户_异步()`, `删除文件()` |
| 加载 | Load | `加载配置()`, `加载数据_异步()` |
| 保存 | Save | `保存更改_异步()`, `保存并应用设置()` |
| 应用 | Apply | `应用迁移()`, `应用设置()` |
| 切换 | Switch/Change | `切换环境()`, `切换数据库()` |
| 合并 | Merge | `合并()`, `合并数据()` |
| 查询 | Query/Search | `分页查询_异步()`, `按条件查询()` |
| 验证 | Validate/Check | `若输入合法()`, `验证并抛出()` |
| 序列化 | Serialize | `序列化()`, `序列化为Json()` |
| 反序列化 | Deserialize | `反序列化<T>()`, `反序列化自Json()` |
| 若 | Is/Has/Can | `若相同()`, `若存在()`, `若为空`, `若已过期`, `若有权限()` |
| 当 | On/When | `当数据变更`, `当用户登录`, `当异常发生` |
| 写入 | Write | `写入文件()`, `写入日志()` |
| 读取 | Read | `读取文件()`, `读取全部文本()` |
| 释放 | Dispose/Release | `释放资源()`, `释放非托管资源()` |
| 执行 | Execute | `执行命令()`, `执行查询()`, `执行初始化_异步()` |
| 转换 | Convert/Map | `转换DTO()`, `映射到实体()` |
| 回调 | Callback | `回调()`, `完成回调` |
| 列表 | List | `用户列表`, `分页列表<T>` |
| 字典 | Dictionary | `配置字典`, `缓存字典` |
| 路径 | Path | `文件路径`, `应用根目录` |
| 标识 | ID/Key | `用户标识`, `订单标识`, `缓存键` |
| 工厂 | Factory | `连接工厂`, `服务工厂` |

---

## 五、`#region` 使用规范

```csharp
#region 服务生命周期
// ...
#endregion 服务生命周期

#region 数据查询
// ...
#endregion 数据查询

#region 数据变更
// ...
#endregion 数据变更

#region 输入验证
// ...
#endregion 输入验证

#region 序列化
// ...
#endregion 序列化
```

---

## 六、XML 文档注释

```csharp
/// <summary>
/// 用户管理服务
/// <para>提供用户的增删改查功能</para>
/// </summary>
public class 用户服务 : 接口_服务 { ... }

/// <summary>
/// 根据标识获取用户
/// </summary>
/// <param name="标识">用户唯一标识</param>
/// <returns>用户实体，不存在时返回 null</returns>
public async Task<用户> 获取用户_异步(string 标识) { ... }
```

---

## 七、常见反模式与避坑

### 7.1 不要做
```csharp
// ❌ 中英混合
public int itemCount;
public enum ItemType { ... }
public class UserService { ... }

// ❌ 拼音
public void HuoQuYongHu() { ... }

// ❌ 翻译腔（过长）
public void 根据用户名和邮箱地址获取所有匹配的用户列表() { ... }

// ❌ 英文前缀（E_、I_ 等）
public enum E_用户状态 { ... }
public interface I用户服务 { ... }
```

### 7.2 应该做
```csharp
// ✅ 纯中文
public int 物品数量;
public enum 枚举_用户状态 { ... }
public class 用户服务 { ... }

// ✅ 达意且简洁
public void 搜索用户() { ... }
public async Task<List<用户>> 搜索用户_异步(string 关键词) { ... }

// ✅ 统一中文前缀
public enum 枚举_用户状态 { ... }
public interface 接口_用户服务 { ... }
```

### 7.3 与框架/库交互

```csharp
// ✅ 内部调用 .NET/第三方 API，对外接口保持中文
public async Task<string> 读取文件内容_异步(string 文件路径)
{
    return await File.ReadAllTextAsync(文件路径, Encoding.UTF8);
}

// ✅ 使用 JsonProperty 映射英文 JSON 字段
public class 用户
{
    [JsonProperty("id")]
    public string 标识 { get; set; }

    [JsonProperty("userName")]
    public string 用户名 { get; set; }
}

// ✅ EF Core 配置
public class 用户配置 : IEntityTypeConfiguration<用户>
{
    public void Configure(EntityTypeBuilder<用户> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(e => e.标识);
        builder.Property(e => e.用户名).HasColumnName("UserName").HasMaxLength(50);
    }
}
```

### 7.4 异步方法命名

异步方法统一加中文 `_异步` 后缀（与核心原则 1「全部中文标识符」、原则 2「无英文混合」一致）：

```csharp
public async Task 初始化_异步() { ... }
public async Task<List<用户>> 获取所有用户_异步() { ... }
public async Task 保存更改_异步() { ... }
```

方法名本身已含下划线分段的，后缀追加在末尾：`弹出文本通知对话框_覆盖式` → `弹出文本通知对话框_覆盖式_异步`。

> 说明：早期版本沿用英文 `Async` 后缀，与核心原则 1 / 2 冲突，自 1.6.3 起统一为中文 `_异步`。
> 框架 / 库自带的异步 API（如 `File.ReadAllTextAsync`）保持原名，见原则 3。

---

## 八、技能目录结构

```
green-skin-coding-style/
├── SKILL.md          ← 主技能文件（本文件）
├── references/       ← 参考范例目录
└── scripts/          ← 辅助脚本目录
```

---

## 九、版本历史

| 版本 | 日期 | 变更 |
|---|---|---|
| 1.0.0 | 2026-06-14 | 初始版本——整理自《绿皮框架》项目实践经验，面向 Unity 项目 |
| 1.1.0 | 2026-06-14 | 扩展适用范围至所有 C# 项目类型，新增 ASP.NET、EF Core 等模板，技能名更新为"绿皮C#编程规范" |
| 1.2.0 | 2026-06-16 | 新增 2.12 特性注解格式规范 + 7.5 特性反模式，特性始终独占一行 |
| 1.3.0 | 2026-06-16 | 扩展 2.11 文件名规范：所有文件/目录在技术允许前提下使用中文命名 |
| 1.4.0 | 2026-06-16 | 新增 2.13 方法参数与返回值规范：入参、出参、局部变量全部使用中文 |
| 1.4.1 | 2026-06-16 | 强化 2.13：明确 using 变量、所有自定义局部变量均使用中文命名 |
| 1.5.0 | 2026-06-24 | 重写 2.5：bool 判断方法按前缀分类（若已/若为/若有/若在/若），统一用"为"判断身份归属 |
| 1.6.0 | 2026-06-24 | 新增 2.14：控制流格式——语句体必须换行，单行可省略大括号，多行必须加 |
| 1.6.1 | 2026-06-24 | 修正 2.14：单行语句体可省略大括号但必须换行 |
| 1.6.2 | 2026-09-30 | 细化 2.5：明确 `若` 前缀只用于判断语义，并列明四类豁免（类型取值器 / 动作附带回执 / Try 模式 / 接口实现） |
| 1.6.3 | 2026-09-30 | 7.4 异步方法命名改为中文 `_异步` 后缀（与原则 1 / 2 对齐），并同步全文示例 |
| 1.6.4 | 2026-10-04 | 新增 2.4「禁止单字动词」：Get 一律写「获取」，不得写作「取」（Set → 设置、Create → 创建 同理） |
