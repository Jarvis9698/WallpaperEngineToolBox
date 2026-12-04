# Ursa 本地化方案分析

> 用途：分析 Ursa.Avalonia 及其配套库 Irihi.Lingua 的本地化做法，作为《开发计划》§一 本地化各项的实施依据。
> 读者：接手《开发计划》§一 本地化各项的开发者 —— **本机不需要有 Ursa 源码**，要点已摘录在本文。
> 结论先行：**不替换我们的方案**（CSV 管线在表级校验、翻译欠账清单、零依赖、构建期自动导表上更贴合本项目），只借鉴其中若干点。

## 一、源码与资料位置

| 资料 | 位置 |
| --- | --- |
| Ursa 源码 | 上游 <https://github.com/irihitech/Ursa.Avalonia>；分析时用的本地副本 `D:\Desktop\Ursa.Avalonia-main`（Desktop 版已编译） |
| 版本信息 | 该仓库 `Directory.Packages.props`：`AvaloniaVersion=12.0.2`、`Semi.Avalonia 12.0.1`、`Irihi.Lingua 1.0.0` |
| Lingua 包（含权威 README） | NuGet 缓存 `%USERPROFILE%\.nuget\packages\irihi.lingua\1.0.0\`：`README.md` 说明、`analyzers/dotnet/cs/Irihi.Lingua.Generator.dll`（源生成器）、`lib/net10.0/Irihi.Lingua.Core.dll`（运行期） |
| Lingua 源码 | 单独仓库 <https://github.com/irihitech/Irihi.Lingua> |

## 二、总体结构：他们其实是**两套并存**

```
应用/演示文案  →  Irihi.Lingua（.resx / .json + 源生成器 + 可观察字符串）
控件/主题文案  →  Ursa.Themes.Semi/Locale/*.axaml（每语言一个 ResourceDictionary，按 CultureInfo 整体替换）
```

切一次语言要**两个开关都拨**：`LanguageManager.Instance.UpdateCulture(...)` 管应用文案，`SemiTheme/UrsaSemiTheme.OverrideLocaleResources(...)` 管控件文案。缺一个，就有一半界面不跟着变。

## 三、层 1：主题内置文案（纯 Avalonia 资源字典）

**文件**：`src/Ursa.Themes.Semi/Locale/<culture>.axaml`（语言数按版本不同，见 §六 第 1 条），每个文件 **17 条** `x:String`，键名 `STRING_*`。管的是**控件自己的文案**：右键菜单、分页、主题切换提示、日期时间选择器。

```xml
<ResourceDictionary ... x:Class="Ursa.Themes.Semi.Locale.zh_cn">
    <x:String x:Key="STRING_MENU_DIALOG_OK">确定</x:String>
    <x:String x:Key="STRING_PAGINATION_PAGE">页</x:String>
    <x:String x:Key="STRING_THEME_TOGGLE_DARK">暗色</x:String>
    <x:String x:Key="STRING_DATE_TIME_START_TIME">开始时间</x:String>
</ResourceDictionary>
```

**切换 API**（`src/Ursa.Themes.Semi/UrsaSemiTheme.axaml.cs`；旧版 `Legacy/SemiTheme.axaml.cs` 机制相同）：

```csharp
public CultureInfo? Locale { get; set; }                                 // 启动时指定
UrsaSemiTheme.OverrideLocaleResources(Application.Current, culture);    // 运行期整体替换（应用级）
UrsaSemiTheme.OverrideLocaleResources(someControl, culture);            // 只作用于某个元素
```

- 内部：`Dictionary<CultureInfo, ResourceDictionary>` 查表，再把语言字典批量灌进 `Resources`；
- **回退**：`Locale` 属性查不到 → 用默认资源（zh-CN）；**但静态方法 `OverrideLocaleResources` 查不到就直接 return（不回落、不报错）**；
- 源码注释提醒：`InvariantGlobalization` 模式下不要设 `Locale`。

**对我们的意义**：`应用.axaml` 里写死的 `<semi:SemiTheme Locale="zh-CN"/>` / `<semi:UrsaSemiTheme Locale="zh-CN"/>` 只是**启动初值**，运行期切换必须自己调 `OverrideLocaleResources`（**已落地**：见《本地化系统》主题与区域联动）。

## 四、层 2：应用文案（Irihi.Lingua 1.0.0）

### 4.1 声明（就这三行）

```csharp
[LinguaManager("Resources.resx")]
public partial class LanguageManager;
```

### 4.2 生成物：每个键 = 一个可观察字符串

- `LanguageManager.Instance.<键>` 的类型是 **`IObservable<string?>`**（不是 `string`）；
- **订阅立即回放当前值**（behavior subject 语义），此后每次文化变更推送新值；
- 另有嵌套 `Keys` 类供 XAML 引用；
- `UpdateCulture(CultureInfo)` 切换，**按文化层级回退**（`zh-Hans-CN` → `zh-Hans` → invariant）。

### 4.3 三种消费姿势

```xml
<!-- 1) 标记扩展：TranslateExtension 注册在 Avalonia 标准 xmlns（XmlnsDefinition），无需额外 xmlns 声明 -->
<TextBlock Text="{Translate {x:Static local:LanguageManager+Keys.App_Title}}" />

<!-- 2) 视图模型暴露 IObservable<string?>，XAML 用流绑定（^ 运算符）自动更新 -->
<TextBlock Text="{Binding Title^}" />

<!-- 3) 格式化：参数可以是别的词条，也可以是普通 Binding；任一变化自动重算 -->
<FormatTranslate FormatKey="{x:Static local:LanguageManager+Keys.Page_Template}">
    <TranslateEntry Binding="{Binding #page.Value}" />
    <TranslateEntry Key="{x:Static local:LanguageManager+Keys.Greeting_Message}" />
</FormatTranslate>
```

### 4.4 语言列表与切换控件

```xml
<lingua:CulturePicker CultureChanged="CulturePicker_OnCultureChanged">
    <lingua:LinguaCulture Culture="zh-CN" DisplayName="简体中文" ShortDisplayName="中" />
    <lingua:LinguaCulture Culture="en-US" DisplayName="English"  ShortDisplayName="EN" />
</lingua:CulturePicker>
```

- `LinguaCulture`：`CultureName`（内容）/ `DisplayName` / `ShortDisplayName` / `DisplayText` / `SelectionDisplayText`；
- `CulturePicker` 可**同时驱动多个** manager（`Managers` 属性），并暴露 `CultureChanged` 路由事件；
- 主题要显式引入：`<StyleInclude Source="avares://Irihi.Lingua.Core/Themes/Generic.axaml" />`。

### 4.5 资源落地形态（实测）

- `.resx`（**也支持 `.json`**，嵌套对象摊平成 `c_z_m` 这样的键）；语言靠 `<BaseName>.<culture>.resx` **文件命名自动发现**；
- 编译成**标准附属程序集**：demo 输出目录里有 `zh-Hans/`、`cs-CZ/`、`de-DE/`、`fr-FR/`、`pl-PL/`、`ru-RU/` 的 `*.resources.dll`（即走 .NET `ResourceManager`）；
- demo 规模：应用文案 **748 键 × 7 语言**，主题文案 17 键 × 9 语言（两边语言数并不一致）。

### 4.6 其它细节

- `LinguaObservableString.FromLiteral("…")`：把**纯字面量 / 运行期文本**也包成同一个可观察类型，界面控件不必区分来源；
- 可声明**多个** `[LinguaManager]`（按模块 / 页面切分），互不干扰；
- 宣称 NativeAOT 兼容（全靠源生成器，无运行期反射）。

## 五、对照与结论

| 维度 | 他们 | 我们 |
| --- | --- | --- |
| 资源 | .resx / .json + 附属程序集 | CSV 表格 + 导表工具 → C# 字典 |
| 键 | 编译期强类型属性 | 强类型常量 `本地化键_*`（导表生成，写错即编译失败） |
| 刷新 | 响应式，自动 | 可观察文本 + 流绑定（视图模型零刷新代码） |
| 语言清单 | 文件命名自动发现 | 表头驱动 + 枚举双向校验（原为三处手工对齐，1.6 已收口） |
| 校验 | 只有编译器 | 表头 / 前缀 / 唯一性 / 欠账清单，构建期失败 |
| 日期数字格式 | 随 `CultureInfo` | `区域适配` 设 `CurrentCulture`，随语言联动 |
| 依赖 | 第三方包 + 源生成器（1.0.0） | 零依赖 |

**不换方案**，只吸收 —— 对应《开发计划》§一（原 1.1 主题 Locale 跟随、1.2 CultureInfo 联动、1.3 键类型化、1.4 格式化参数可为词条、1.6 语言清单表头驱动、1.7 语言短名、1.9 日文主题字典**均已落地**）：1.1 订阅即得当前值、1.2 响应式刷新、1.3 键类型化、1.4 格式化参数可为词条、1.6 语言清单表头驱动。

## 六、实施避坑（给接手人）

1. **`OverrideLocaleResources` 的静默失败**：静态方法只认内置语言清单，传别的（例如 `zh-Hans`）**既不生效也不报错**。清单**按版本不同**：`Irihi.Ursa.Themes.Semi 2.2.0`（我们钉的）只有 **7 种**（zh-CN / en-US / de-DE / fr-FR / ru-RU / pl-PL / cs-CZ），**没有 ja-JP**；本地那份 main 快照有 9 种。→ `区域适配` 里做**确定性回退**（不支持的语言回退基准区域 + 警告），并做**日文例外**：回退后套用框架自带《主题语言字典_ja》覆盖（《开发计划》1.9，**已落地**；Ursa 自带 ja-JP 后可与覆盖逻辑一并撤回）。
2. `SemiTheme`（旧）与 `UrsaSemiTheme`（新）**各有一套 Locale**，都要调；我们 `应用.axaml` 两个都引了。
3. 主题 locale 与我们的语言枚举是两个体系，需要一张 `枚举_语言 → CultureInfo` 映射表 —— **已落地**：`语言区域`（映射）+ `区域适配`（两个主题 Override + `CurrentCulture`），见《本地化系统》。
4. 借鉴**机制**，不借鉴**命名**：他们的键是英文 PascalCase（`Menu_Header_Introduction`），我们的键是「字典名:中文标识」，须符合《绿皮C#编程规范》的全中文标识符要求。
5. 不要照搬 `.resx`：表级校验与翻译欠账清单是 .resx 做不到的 —— 那正是我们不换方案的主要理由。
