# FFmpegFreeUI Ext Plugin API v2.2 插件开发指南

> **适用范围**：Ext Plugin API `2.2.0` · 对应宿主 `v6.1.30-ext.1+v2.2`（.NET 10 / WinForms / 宿主内置 LakeUI 3.16.0） · `AssemblyVersion = 2.0.0.0`（编译产物可向后兼容运行在 v2.2～v2.6 宿主）。
>
> **返回版本总览**：[Ext Plugin API v2 全版本导航](Ext-Plugin-API-v2.zh-CN.md) · **可编译基线示例**：[VB.NET v2.2 兼容基线示例](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/README.md)
>
> 本文按接口选型、最小项目、能力模块、构建部署与类型索引组织。阅读第 1、2、4 节并结合所需能力模块即可完成开发，无需通读全部章节。

## 快速目录

- **基础必读**
  - [1. 接口选型与架构概览](#quick-selection)（官方与 Ext 分工 · 按需求选型 · 数据流 · 常见组合）
  - [2. 最小插件项目与入口](#minimal-skeleton)（目录布局 · 环境与项目 · C#/VB.NET 入口 · 宿主总入口）
- **按需选读（能力模块）**
  - [模块 A：视频质量参数 UI 与预设状态](#module-a-ui)（安全下拉项 · 6 个锚点 · `StateJson` · `PresetJson`）
  - [模块 B：任务处理链、进度结果与并发](#module-b-pipeline)（14 个阶段 · 上下文 · 成功后处理 · 取消与线程安全）
  - [模块 C：原生行为点、UI 替换与冲突协调](#module-c-behaviors)（`Behaviors` · `ReplaceAnchor` · `Resources` 租约）
- **部署与参考**
  - [4. 构建、安装与调试](#build-deploy)
  - [5. 常见问题与公共类型索引](#reference)

---

<a id="quick-selection"></a>

## 1. 接口选型与架构概览

### 1.1 官方 API 与 Ext v2.2 API 的分工

Ext API 用于补充官方插件 API 尚未提供的能力，不取代官方 API。同一个 `*.3fui.dll` 可以同时实现官方 `Entry` 与 Ext `IExtFFmpegFreeUIPlugin`。

| 功能需求 | 应选用 | 说明 |
|---|---|---|
| 在主窗口左侧追加独立 WinForms / WPF 页面 | **官方 API** (`SetHost_AddCustomWinformPanel` / `SetHost_AddCustomWpfPanel`) | v2.2 没有独立页面入口注册表，官方接口已原生提供。 |
| 主动向编码队列添加命令/预设任务、调用媒体流选择器、轻量订阅队列事件 | **官方 API** (`SetHost_AddMissionToQueue*` / `SetHost_MediaStreamVisualSelector` / `SetHost_SubscribeQueueEvents`) | 官方已完整支持。 |
| 在“视频参数｜质量”页面嵌入控件或增加安全下拉选项 | **Ext v2.2** (`host.Ui`) | 官方接口无法安全嵌入原生参数页或随预设保存状态。 |
| 在预设、入队、准备、命令构建、进程启停、任务终态插入有序逻辑，或获取取消令牌 | **Ext v2.2** (`host.Pipeline`) | 支持结构化预设读写、异步等待、取消令牌、进度与结构化结果上报。 |
| 修改或接管“全局质量控制方式”联动逻辑，或协调多插件资源冲突 | **Ext v2.2** (`host.Behaviors` / `host.Resources`) | 提供加载期冲突校验与安全注销回滚。 |

### 1.2 按需求选择接口

| 功能需求 | 首选接口 / 成员 | 参考章节 |
|---|---|---|
| 给“全局质量控制方式”下拉框增加新选项（如“自动 CRF”） | `host.Ui.RegisterChoice` | [模块 A · A.1](#a1-safe-choice) |
| 在“视频参数｜质量”页面插入开关、输入框、按钮或装饰原生控件 | `host.Ui.Register` + `ExtFFmpegFreeUIUiAnchors` | [模块 A · A.2～A.4](#a2-ui-register) |
| 把插件 UI 状态随 v6 预设一起保存和恢复 | `IExtPluginUiContext.StateJson` / `StateRestored` | [模块 A · A.4](#a4-state-json) |
| 安全修改完整 v6 预设 JSON 中的原生参数（不破坏未知字段） | `JsonNode` 修改 `context.PresetJson` | [模块 A · A.5](#a5-preset-json) |
| 在编码前执行媒体探测、查询网络或自动计算编码参数 | `host.Pipeline.Register`（`ext.task.before-prepare`） | [模块 B · B.2～B.4](#module-b-pipeline) |
| 在生成命令时修改结构化预设或最终 FFmpeg 命令行 | `host.Pipeline.Register`（`ext.command.before-build` / `after-build`） | [模块 B · B.2](#b2-lifecycle) |
| 在全部编码步骤成功后运行 VMAF、校验和或生成报告 | `host.Pipeline.Register`（`ext.task.after-complete`）+ `ReportProgress` / `ReportResult` | [模块 B · B.5](#b5-post-processing) |
| 替换实际启动程序或校正进程退出码 | `host.Pipeline.Register`（`ext.process.before-start` / `after-exit`） | [模块 B · B.2](#b2-lifecycle) |
| 无论任务成功、失败还是取消都清理缓存 | `host.Pipeline.Register`（`ext.task.after-finish`） | [模块 B · B.2](#b2-lifecycle) & [B.6](#b6-concurrency) |
| 调整或接管质量模式切换时的原生联动逻辑 | `host.Behaviors.Register` | [模块 C · C.1](#c1-behaviors) |
| 替换原生质量控件，或提前声明多插件共享资源读写冲突 | `ExtPluginUiExtensionMode.ReplaceAnchor` + `host.Resources.Claim` | [模块 C · C.2～C.3](#c2-replace-ui) |

> **v2.2 能力范围**：若需要给音频/编码器等任意参数页增加控件、使用声明式 FFmpeg 参数或队列托管外部命令步骤、注册自定义导航页/队列工具栏/设置页、输出统一预设总览行或扩展队列右键菜单，请参阅[版本导航](Ext-Plugin-API-v2.zh-CN.md)对应的 v2.3～v2.6 指南。

### 1.3 系统架构与数据流

Ext v2.2 插件在 FFmpegFreeUI 的界面层、预设状态层和任务管线层之间注册回调：

```text
FFmpegFreeUI 宿主
 └─ 发现 Plugin\*.3fui.dll → 调用 IExtFFmpegFreeUIPlugin.Initialize(host)
     │
     ├─ [界面与状态层] host.Ui（视频质量页 6 锚点 + 安全下拉项）
     │     用户操作控件 -> 写入 context.StateJson（按 PluginId 隔离在 v6 预设“插件扩展数据”）
     │     切换/加载预设 <- 触发 context.StateRestored 恢复控件
     │
     ├─ [任务处理链层] host.Pipeline（14 个有序阶段）
     │     预设捕获/应用(同步) -> 入队(同步) -> 任务准备(异步,可取消) -> 命令构建(同步)
     │     -> 进程启停(异步,可取消) -> 成功后处理 after-complete(异步,可取消) -> 终态清理(异步)
     │     ▲ 期间可通过 ReportProgress / ReportResult 输出进度与结构化结果到任务日志
     │
     └─ [行为与冲突层] host.Behaviors + host.Resources
           联动前后插桩或独占替换；加载时通过 Observe / OrderedTransform / Exclusive 拦截冲突
```

### 1.4 常见插件结构组合

| 插件类型 | 典型场景 | 数据流与接口组合 | 必读章节 | 可略过 |
|---|---|---|---|---|
| **自动质量策略插件** | 自动计算 CRF、按片源修改编码参数 | `host.Ui`（安全下拉项 + 参数控件）→ `StateJson` → `Pipeline(task.before-prepare)` 修改 `PresetJson` | 第 2 节 + **模块 A** + **模块 B** + 第 4 节 | 模块 C |
| **成功后处理插件** | VMAF 评分、SHA-256 校验、生成报告 | `host.Ui`（质量页底部开关）→ `StateJson` → `Pipeline(task.after-complete)` + `ReportProgress`/`ReportResult` + `after-finish` 清理 | 第 2 节 + **模块 A（A.2/A.4）** + **模块 B** + 第 4 节 | 模块 C |
| **双入口独立工具插件** | 独立页面管理任务并参与任务回调 | 官方 `Entry` 注册左侧页面 + `IExtFFmpegFreeUIPlugin` 注册 `host.Pipeline` | 第 2 节 + **模块 B** + 第 4 节 | 模块 A、模块 C |
| **深度定制与替换插件** | 接管原生质量联动或替换原生控件 | `host.Behaviors` (`ReplaceNative`) 或 `ReplaceAnchor` + `host.Resources.Claim(Exclusive)` | 第 2 节 + **模块 A** + **模块 C** + 第 4 节 | 模块 B（视需要） |

---

<a id="minimal-skeleton"></a>

## 2. 最小插件项目与入口

### 2.1 运行时组成与安装目录

Ext Plugin API v2 由三个独立程序集协作运行，避免插件直接依赖宿主内部实现：

| 组件 | 作用 | 放置位置 |
|---|---|---|
| `FFmpegFreeUI.exe` | 宿主核心；保留不直接引用 SDK 的可选桥接逻辑 | 程序根目录 |
| `FFmpegFreeUI.Ext.PluginHost.dll` | v2 宿主实现；把 SDK 契约连接到界面和任务系统 | 程序根目录 |
| `FFmpegFreeUI.Ext.PluginSdk.dll` | 插件编译时引用的公共契约（仅含接口、上下文和稳定 ID） | 程序根目录 |

```text
FFmpegFreeUI.exe
FFmpegFreeUI.Ext.PluginHost.dll
FFmpegFreeUI.Ext.PluginSdk.dll
Plugin\
├─ MyCompany.MyPlugin.3fui.dll
├─ MyCompany.MyPlugin.Dependency.dll
└─ ...
```

关键运行时规则：

- 宿主只从 `Plugin` 目录发现文件名匹配 `*.3fui.dll` 的插件入口程序集。
- `PluginHost` 和 `PluginSdk` 必须位于程序根目录，不得复制进 `Plugin`；也不要把 LakeUI 或宿主自带依赖放进 `Plugin`。
- 根目录缺少 `FFmpegFreeUI.Ext.PluginSdk.dll` 时，Ext v2 安全禁用，宿主会在加载程序集前检查引用表并静默跳过依赖 SDK 的插件；缺少 `PluginHost` 或版本不兼容时同样安全禁用。
- 桥接层要求 SDK 与 PluginHost 均为 `2.2.0` 或更高的 `2.x`，且**主、次版本必须一致**（如 `2.2.x` SDK 搭配 `2.2.x` Host）。
- 命名隔离约定：扩展程序集、命名空间 (`FFmpegFreeUI.Ext.PluginSdk`)、公开类型均以 `Ext` 开头，所有稳定 ID 以 `ext.` 开头，避免与官方接口冲突。

> 仓库当前相关源码参考：SDK 契约见 [`FFmpegFreeUI.Ext.PluginSdk/ExtPluginCoreContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginCoreContracts.cs)（在 `v6.1.30-ext.1+v2.2` 标签中为单文件 `ExtPluginContracts.cs`）；桥接与宿主见 [`Ext插件扩展桥接.vb`](../FFmpegFreeUI/功能/Ext插件扩展桥接.vb)、[`Ext插件扩展宿主.vb`](../FFmpegFreeUI.Ext.PluginHost/Ext插件扩展宿主.vb) 和 [`FFmpegFreeUI.Ext.PluginHost.vbproj`](../FFmpegFreeUI.Ext.PluginHost/FFmpegFreeUI.Ext.PluginHost.vbproj)。

### 2.2 开发环境与创建项目

v2.2 宿主使用 **Windows 10/11、.NET 10 与 WinForms**。v2.2 尚未提供 NuGet 包或一键部署脚本，使用源码项目引用或离线 DLL 引用即可。

#### 创建 C# 类库

```powershell
dotnet new classlib -lang C# -n MyCompany.MyPlugin -f net10.0
cd MyCompany.MyPlugin
```

修改 `.csproj`：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows10.0.17763.0</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <AssemblyName>MyCompany.MyPlugin.3fui</AssemblyName>
    <RootNamespace>MyCompany.MyPlugin</RootNamespace>
  </PropertyGroup>

  <!-- 方式一：与源码联调 -->
  <ItemGroup>
    <ProjectReference Include="..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.csproj">
      <Private>false</Private>
    </ProjectReference>
  </ItemGroup>

  <!-- 方式二：离线引用发行包中的 SDK DLL（将同名 .xml 放在同目录可获得中文提示）
  <ItemGroup>
    <Reference Include="FFmpegFreeUI.Ext.PluginSdk">
      <HintPath>libs\FFmpegFreeUI.Ext.PluginSdk.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>
  -->
</Project>
```

#### 创建 VB.NET 类库

```powershell
dotnet new classlib -lang VB -n MyCompany.MyPlugin -f net10.0
cd MyCompany.MyPlugin
```

修改 `.vbproj`：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows10.0.17763.0</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <OptionExplicit>On</OptionExplicit>
    <OptionInfer>On</OptionInfer>
    <OptionStrict>On</OptionStrict>
    <AssemblyName>MyCompany.MyPlugin.3fui</AssemblyName>
    <RootNamespace>MyCompany.MyPlugin</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.csproj">
      <Private>false</Private>
    </ProjectReference>
  </ItemGroup>
</Project>
```

关键配置要点：
- `AssemblyName` 必须以 `.3fui` 结尾，生成 `*.3fui.dll`。
- `<Private>false</Private>` 防止把 `FFmpegFreeUI.Ext.PluginSdk.dll` 复制到插件输出目录。
- **不要引用** `FFmpegFreeUI.exe` 或 `FFmpegFreeUI.Ext.PluginHost.dll`。
- LakeUI 不是 Ext API 的硬依赖；普通 WinForms 控件最容易保持跨宿主版本兼容。

### 2.3 实现插件入口与双入口协同

<a id="official-api-first"></a>

宿主在每个 `*.3fui.dll` 中查找实现 `IExtFFmpegFreeUIPlugin` 的非抽象可实例化类型（须具公共无参构造函数，建议公开类；`Id` 须非空且全局唯一，发布后不随意修改）。一个程序集可包含多个入口（按类型全名排序初始化），但通常建议只保留一个。

**双入口加载顺序**：同一 `*.3fui.dll` 同时包含官方 `Entry` 类和 `IExtFFmpegFreeUIPlugin` 时，宿主按顺序执行：
1. 查找 `Entry` 类（先按 `{AssemblyName}.Entry`，未找到时接受程序集内唯一非嵌套的 `Entry`；若存在多个候选则拒绝加载）并注入所有可用的官方 `SetHost_*` 回调；
2. 初始化 `IExtFFmpegFreeUIPlugin.Initialize(host)`，注册 Ext 扩展；
3. 调用官方静态 `Entry()`。

建议把官方注册集中在 `Entry()`，Ext 注册集中在 `Initialize(host)`。

#### C# 最小入口

```csharp
using FFmpegFreeUI.Ext.PluginSdk;

namespace MyCompany.MyPlugin;

public sealed class MyPlugin : IExtFFmpegFreeUIPlugin
{
    private readonly List<IDisposable> _registrations = new();

    public string Id => "com.example.my-plugin";
    public string DisplayName => "我的 FFmpegFreeUI 插件";

    public void Initialize(IExtFFmpegFreeUIHost host)
    {
        if (host.ApiVersion < new Version(2, 2, 0))
        {
            throw new NotSupportedException("需要 Ext Plugin API 2.2 或更高版本");
        }

        host.Log(
            ExtPluginLogLevel.Information,
            $"插件已初始化；API={host.ApiVersion}，FFmpegFreeUI={host.HostVersion}");
    }
}
```

#### VB.NET 最小入口

```vb
Imports FFmpegFreeUI.Ext.PluginSdk

Public NotInheritable Class MyPlugin
    Implements IExtFFmpegFreeUIPlugin

    Private ReadOnly 注册项 As New List(Of IDisposable)

    Public ReadOnly Property Id As String Implements IExtFFmpegFreeUIPlugin.Id
        Get
            Return "com.example.my-plugin"
        End Get
    End Property

    Public ReadOnly Property DisplayName As String Implements IExtFFmpegFreeUIPlugin.DisplayName
        Get
            Return "我的 FFmpegFreeUI 插件"
        End Get
    End Property

    Public Sub Initialize(host As IExtFFmpegFreeUIHost) Implements IExtFFmpegFreeUIPlugin.Initialize
        If host.ApiVersion < New Version(2, 2, 0) Then
            Throw New NotSupportedException("需要 Ext Plugin API 2.2 或更高版本")
        End If

        host.Log(
            ExtPluginLogLevel.Information,
            $"插件已初始化；API={host.ApiVersion}，FFmpegFreeUI={host.HostVersion}")
    End Sub
End Class
```

> `Initialize` 在启动时执行，只做版本检查与轻量注册，不要扫描大目录、联网或阻塞等待；抛出异常会导致该插件加载失败。所有注册方法返回的 `IDisposable` 句柄由宿主自动跟踪并在作用域释放时逆序注销，也可由插件保存后提前释放。当前无热重载，更新 DLL 需完全退出并重启宿主。

### 2.4 宿主总入口 `IExtFFmpegFreeUIHost`（v2.2 全景）

| 成员 | 类型 / 说明 |
|---|---|
| `ApiVersion` | 宿主实际支持的 Ext API 版本（v2.2 为 `2.2.0`）。 |
| `HostVersion` | FFmpegFreeUI 主程序集版本字符串（仅用于诊断，不建议作为功能开关）。 |
| `Ui` | `IExtPluginUiRegistry`：6 个视频质量锚点和安全下拉项注册表。 |
| `Pipeline` | `IExtPluginPipelineRegistry`：14 阶段有序处理链注册表。 |
| `Behaviors` | `IExtPluginBehaviorRegistry`：原生行为点注册表。 |
| `Resources` | `IExtPluginResourceRegistry`：共享资源访问声明与冲突协调注册表。 |
| `Log(level, message, exception)` | 写入插件诊断日志（`Trace` / `Information` / `Warning` / `Error`，当前经 `Debug.WriteLine` 输出；任务日志请用管线上下文的 `ReportProgress` / `ReportResult`）。 |

---

## 3. 按需选读的能力模块

> 以下章节按功能域拆分，可根据第 1.4 节确定的范围按需阅读。

<a id="module-a-ui"></a>

### 模块 A：视频质量参数 UI 与预设状态

> **何时阅读**：需要在“参数面板 → 视频参数｜质量”增加下拉选项、嵌入控件、读写质量控件，或需要把插件配置随 v6 预设保存/修改。
> **核心接口**：`host.Ui`、`ExtPluginUiChoiceExtension`、`ExtPluginUiExtension`、`IExtPluginUiContext`、`ExtFFmpegFreeUIUiAnchors`、`ExtFFmpegFreeUIUiChoices`。
> **原则**：能用 `RegisterChoice` 或插入型锚点解决的，就不要直接改原生 `AnchorControl`。

<a id="a1-safe-choice"></a>

#### A.1 向原生下拉框添加安全选项（推荐）

宿主负责稳定排序、原生预设回退、状态恢复和注销清理，避免直接修改原生 `Items` 破坏预设枚举：

```csharp
var choice = new ExtPluginUiChoiceExtension(
    id: "automatic-crf",
    anchorId: ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityMode,
    choiceId: "com.example.my-plugin.automatic-crf",
    displayText: "自动计算 CRF",
    nativeFallbackChoiceId: ExtFFmpegFreeUIUiChoices.VideoQualityCrf)
{
    Order = 100,
    RestoreSelection = context => ReadEnabled(context.StateJson),
    SelectionChanged = (context, selected) =>
        context.StateJson = WriteEnabled(context.StateJson, selected)
};
choice.ValueOverrides[ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityParameterName] = "-crf";
choice.ValueOverrides[ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityValue] = "";
choice.DisabledAnchors.Add(ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityValue);

_registrations.Add(host.Ui.RegisterChoice(choice));
```

- `choiceId` 必须全局唯一且发布后保持不变；不要依赖 `SelectedIndex`。
- `nativeFallbackChoiceId` 必须取自 `ExtFFmpegFreeUIUiChoices`（`VideoQualityNone`、`VideoQualityCrf`、`VideoQualityVbr`、`VideoQualityCqp`、`VideoQualityCbr`、`VideoQualityTpe`），决定原生联动与预设捕获如何解释该选项。
- 同一锚点的插件选项按 `Order → PluginId → ExtensionId` 排序；离开选项时宿主自动恢复 `DisabledAnchors` 的原启用状态，注销时自动移除选项。
- `IExtPluginUiChoiceContext` 不暴露原生控件，提供 `PluginId`、`ExtensionId`、`AnchorId`、`ChoiceId`、`SurfaceId`、`IsSelected`、`StateJson` 和 `RequestParameterRefresh()`。

<a id="a2-ui-register"></a>

#### A.2 注册普通 UI 扩展与 6 个稳定锚点

注册前先检查 `host.Ui.AvailableAnchors`：

```csharp
if (host.Ui.AvailableAnchors.Contains(
        ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityAfterGlobal))
{
    _registrations.Add(host.Ui.Register(new ExtPluginUiExtension(
        id: "quality-options",
        anchorId: ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityAfterGlobal,
        createControl: CreateQualityOptions)
    {
        Order = 100
    }));
}
```

`ExtPluginUiExtension` 规则：
- `Id` 在同一插件内全局唯一（不能在不同锚点复用）。
- `Order` 决定同一锚点内从小到大排列，相同则按 `PluginId → ExtensionId`。
- `CreateControl` 对每个参数面板实例调用一次：**插入型必须返回全新控件**（不得复用已有 `Parent` 的实例），**装饰型必须返回 `null`/`Nothing`**（返回控件会报错并被释放）。
- `Mode` / `ResourceId` / `ResourceAccess` 默认为插入或装饰；替换原生控件见[模块 C · C.2](#c2-replace-ui)。

v2.2 的 6 个公开锚点均位于“参数面板 → 视频参数｜质量”（UI 锚点只负责界面，持久化与生效需配合 `StateJson` 和模块 B）：

| `ExtFFmpegFreeUIUiAnchors` 常量 / ID | 类型与位置 | 适用用途与限制 |
|---|---|---|
| `ParametersVideoQualityMode` / `ext.parameters.video.quality.mode` | 装饰型；全局质量控制方式下拉框 | 只读观察和无障碍装饰；添加选项请用 `RegisterChoice`，**禁止直接增删 `Items`**。 |
| `ParametersVideoQualityParameterName` / `ext.parameters.video.quality.parameter-name` | 装饰型；质量参数名控件 | 读取或填写 `-crf`、`-cq` 等参数名；工厂返回 `null`。 |
| `ParametersVideoQualityValue` / `ext.parameters.video.quality.value` | 装饰型；质量值输入框 | 读取、填写、清空或锁定质量值；耗时计算应放到异步管线阶段。 |
| `ParametersVideoQualityAfterGlobal` / `ext.parameters.video.quality.global.after` | 插入型；全局质量控制行之后 | 插入与质量策略配套的控件行。 |
| `ParametersVideoQualityBeforeAdvanced` / `ext.parameters.video.quality.advanced.before` | 插入型；比特率之后、进阶质量之前 | 插入高级参数辅助工具、校验按钮或摘要。 |
| `ParametersVideoQualityPageBottom` / `ext.parameters.video.quality.page.bottom` | 插入型；进阶参数编辑区域之前的公开插槽 | 插入后处理开关或工具栏（名称为契约，不保证永远是滚动绝对底部）。 |

#### A.3 `IExtPluginUiContext` 与装饰型示例

| 成员 | 含义 |
|---|---|
| `PluginId` / `ExtensionId` / `AnchorId` / `SurfaceId` | 身份与当前参数面板实例 ID（多个面板实例之间不同）。 |
| `AnchorControl` | 高风险逃生口。直接修改前应先在 `host.Resources` 声明租约，并负责还原。 |
| `ContainerControl` | 插入型锚点由宿主创建的容器；装饰型为 `null`。 |
| `GetAnchorControl(anchorId)` | 获取同一面板实例中的另一个公开锚点控件；不可用时返回 `null`。 |
| `StateJson` | 当前面板中按 `PluginId` 隔离的持久化 JSON（默认 `{}`）；赋非法 JSON 会抛异常。 |
| `StateRestored` | 宿主从另一个预设恢复该插件状态后触发。 |
| `RequestParameterRefresh()` | 请求宿主刷新参数总览和命令预览。 |

装饰型锚点示例：

```csharp
private static Control? DecorateQualityValue(IExtPluginUiContext context)
{
    context.AnchorControl.AccessibleDescription = "插件可辅助填写质量值";
    var modeControl = context.GetAnchorControl(
        ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityMode);
    return null; // 装饰型锚点必须返回 null。
}
```

<a id="a4-state-json"></a>

#### A.4 插入型控件与 `StateJson` 状态持久化

同一插件在同一参数面板注册的多个 UI 扩展共享一份 `StateJson`（不同插件按 `PluginId` 隔离）。恢复期间务必加防重入标志，并在控件释放时解绑 `StateRestored`：

```csharp
private sealed class PluginState
{
    public int Version { get; set; } = 1;
    public bool Enabled { get; set; }
    public string Value { get; set; } = "32";
}

private static Control CreateQualityOptions(IExtPluginUiContext context)
{
    var row = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = false };
    var enabled = new CheckBox { AutoSize = true, Text = "启用插件质量值" };
    var value = new TextBox { Width = 100 };
    var refresh = new Button { AutoSize = true, Text = "刷新预览" };
    row.Controls.AddRange(new Control[] { enabled, value, refresh });

    var restoring = false;

    PluginState ReadState()
    {
        try { return JsonSerializer.Deserialize<PluginState>(context.StateJson) ?? new(); }
        catch (JsonException) { return new PluginState(); }
    }

    void Restore()
    {
        restoring = true;
        try
        {
            var state = ReadState();
            enabled.Checked = state.Enabled;
            value.Text = state.Value;
        }
        finally { restoring = false; }
    }

    void Save()
    {
        if (restoring) return;
        context.StateJson = JsonSerializer.Serialize(new PluginState
        {
            Enabled = enabled.Checked,
            Value = value.Text.Trim()
        });
        context.RequestParameterRefresh();
    }

    enabled.CheckedChanged += (_, _) => Save();
    value.TextChanged += (_, _) => Save();
    refresh.Click += (_, _) => context.RequestParameterRefresh();

    EventHandler restored = (_, _) => Restore();
    context.StateRestored += restored;
    row.Disposed += (_, _) => context.StateRestored -= restored;
    Restore();
    return row;
}
```

<a id="a5-preset-json"></a>

#### A.5 安全修改完整 `PresetJson`

`PresetJson` 是整个 v6 预设，插件状态存放在 `插件扩展数据[PluginId]` 下（值为 JSON 字符串）：

```json
{
  "插件扩展数据": {
    "com.example.my-plugin": "{\"Version\":1,\"Enabled\":true,\"Value\":\"32\"}"
  }
}
```

修改原生预设字段时，**必须保留未知字段及其他插件的键**，推荐用 `JsonNode` 原地修改：

```csharp
var preset = JsonNode.Parse(context.PresetJson)?.AsObject()
    ?? throw new InvalidOperationException("预设 JSON 无效");

preset["视频参数_比特率_控制方式"] = 1;
preset["视频参数_质量控制_参数名"] = "crf";
preset["视频参数_质量控制_值"] = "32";

context.PresetJson = preset.ToJsonString(
    new JsonSerializerOptions { WriteIndented = true });
```

> 字段名属于当前 v6 预设格式，生产插件应校验字段类型、为缺失字段提供默认值，并保留自己的状态 `Version` 以便迁移。

---

<a id="module-b-pipeline"></a>

### 模块 B：任务处理链、进度结果与并发控制

> **何时阅读**：需要在预设应用/捕获、入队、任务准备、命令构建、进程启停、编码成功后处理或终态清理时介入执行。
> **核心接口**：`host.Pipeline`、`ExtPluginPipelineHandler`、`ExtPluginPipelineContext`、`ExtFFmpegFreeUIPipelineStages`、`ExtPluginTaskStatus`。

#### B.1 注册处理器与 C#/VB.NET 异步回调写法

```csharp
if (host.Pipeline.AvailableStages.Contains(
        ExtFFmpegFreeUIPipelineStages.TaskBeforePrepare))
{
    _registrations.Add(host.Pipeline.Register(new ExtPluginPipelineHandler(
        id: "prepare-quality",
        stageId: ExtFFmpegFreeUIPipelineStages.TaskBeforePrepare,
        callback: PrepareQualityAsync)
    {
        Order = 100
    }));
}
```

- `Id` 在同一插件内全局唯一（不得跨阶段复用）。
- **C# 回调**可直接使用 `async ValueTask`：

```csharp
private static async ValueTask PrepareQualityAsync(
    ExtPluginPipelineContext context,
    CancellationToken cancellationToken)
{
    context.ReportProgress("正在分析媒体……", 0.1);
    await Task.Delay(200, cancellationToken).ConfigureAwait(false);
    context.ReportProgress("分析完成", 1);
}
```

- **VB.NET 回调**（`Async Function` 不能直接返回 `ValueTask`，需包装为 `New ValueTask(Task)`）：

```vb
Private Shared Function PrepareQualityAsync(
    context As ExtPluginPipelineContext,
    cancellationToken As CancellationToken) As ValueTask
    Return New ValueTask(PrepareQualityCoreAsync(context, cancellationToken))
End Function

Private Shared Async Function PrepareQualityCoreAsync(
    context As ExtPluginPipelineContext,
    cancellationToken As CancellationToken) As Task
    context.ReportProgress("正在分析媒体……", 0.1)
    Await Task.Delay(200, cancellationToken).ConfigureAwait(False)
    context.ReportProgress("分析完成", 1)
End Function
```

<a id="b2-lifecycle"></a>

#### B.2 完整生命周期时序与 14 个阶段

```text
加载预设到参数面板：
  ext.preset.before-apply -> 原生映射到控件 -> 恢复插件 StateJson & StateRestored -> ext.preset.after-apply

从参数面板捕获预设：
  预取 StateJson -> ext.preset.before-capture -> 捕获原生控件 -> 再捕获 StateJson -> ext.preset.after-capture

加入编码队列：
  ext.queue.before-add -> 任务入队

任务实际启动：
  ext.task.before-prepare (异步)
    -> 计算输入、输出和步骤
    -> 每个步骤生成命令：ext.command.before-build -> 原生生成 -> ext.command.after-build
    -> ext.task.after-prepare (异步；若任务数据变化，重算输出并重建步骤)
    -> 每个步骤依次执行：ext.process.before-start (异步) -> 启动并等待 -> ext.process.after-exit (异步)

全部原生步骤成功：
  ext.task.after-complete (异步且一次性；全部成功后标记完成，抛错则转错误)

进入终态：
  错误：ext.task.after-failed (异步且一次性；取消不触发)
  成功 / 错误 / 取消：ext.task.after-finish (异步且一次性)
    -> 释放进程与临时状态 -> 发送官方 task.completed / task.failed
```

> **同步与异步阶段约束**：全部 `preset.*`、`queue.*`、`command.*` 共 7 个阶段为**同步阶段**，必须立即返回已完成的 `ValueTask`（异步等待会报错，且禁止 `.Result`/`.Wait()` 阻塞 I/O）。全部 `task.*`、`process.*` 共 7 个阶段为**异步阶段**，可等待文件、网络或外部进程。

| 阶段常量 / ID | 同步性 | 宿主消费的主要修改 | 典型用途与注意事项 |
|---|---|---|---|
| `PresetBeforeApply` / `ext.preset.before-apply` | 同步 | `PresetJson` | 迁移旧状态、补默认值，修改会影响随后原生控件映射。 |
| `PresetAfterApply` / `ext.preset.after-apply` | 同步 | 主要作通知 | 再改 `PresetJson` 不会重新映射界面；恢复插件控件用 `StateRestored`。 |
| `PresetBeforeCapture` / `ext.preset.before-capture` | 同步 | 辅助内容 | 随后原生控件会覆盖原生字段；需最终覆盖请用 `after-capture`。 |
| `PresetAfterCapture` / `ext.preset.after-capture` | 同步 | `PresetJson` | 规范化、校验和最终覆盖预设字段的可靠位置；调用频繁，禁耗时操作。 |
| `QueueBeforeAdd` / `ext.queue.before-add` | 同步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine`、`Properties["taskName"]` | 修改入队快照或任务显示名；纯命令行任务的 `PresetJson` 可能为空。 |
| `TaskBeforePrepare` / `ext.task.before-prepare` | 异步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 媒体探测、网络查询、自动选参的首选阶段；必须响应取消。 |
| `CommandBeforeBuild` / `ext.command.before-build` | 同步 | 本次构建的 `PresetJson`、`InputPath`、`OutputPath` | 对当前 `PhaseName` 做结构化参数调整；可能因预览/重算多次触发。 |
| `CommandAfterBuild` / `ext.command.after-build` | 同步 | `CommandLine` | 最后修改参数字符串（易破引号，优先在更早阶段改结构化预设）。 |
| `TaskAfterPrepare` / `ext.task.after-prepare` | 异步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 全部步骤生成后的最终校验；数据变化会触发重建步骤和再次运行 `command.*`。 |
| `ProcessBeforeStart` / `ext.process.before-start` | 异步 | `ProcessFileName`、`CommandLine` | 替换实际启动程序或最后一刻命令调整；改 `PresetJson` 不会触发重建。 |
| `ProcessAfterExit` / `ext.process.after-exit` | 异步 | `ExitCode` | 读取真实退出码、清理单步文件或按工具协议校正退出码；不是整任务完成事件。 |
| `TaskAfterComplete` / `ext.task.after-complete` | 异步 | `ReportProgress` / `ReportResult` | VMAF、校验和等可取消成功后处理；抛错会使任务转错误并进入 `after-failed` / `after-finish`。 |
| `TaskAfterFailed` / `ext.task.after-failed` | 异步 | 主要只读，可 `ReportResult` | 失败诊断与清理；用户取消不触发；使用不可取消令牌，应快速返回。 |
| `TaskAfterFinish` / `ext.task.after-finish` | 异步 | 主要只读，可 `ReportResult` | 任何终态均执行的最终清理（如释放按 `TaskId` 缓存）；使用不可取消令牌，须有界快速。 |

#### B.3 按需求反查阶段速查

- 只存 UI 设置 → 用 `StateJson`，通常无需处理器。
- 迁移旧预设 → `ext.preset.before-apply`；最终修正捕获预设 → `ext.preset.after-capture`。
- 入队改任务名/快照 → `ext.queue.before-add`。
- 探测媒体/耗时计算决定编码参数 → `ext.task.before-prepare`。
- 结构化调整单步参数 → `ext.command.before-build`；仅需修改最终命令行字符串 → `ext.command.after-build`。
- 替换实际执行程序 → `ext.process.before-start`；校正进程退出码 → `ext.process.after-exit`。
- 全部编码步骤成功后跑 VMAF/校验 → `ext.task.after-complete`。
- 失败诊断 → `ext.task.after-failed`；释放 `TaskId` 缓存 → `ext.task.after-finish`。

#### B.4 `ExtPluginPipelineContext` 字段与公开 `Properties`

| 字段 | 说明 |
|---|---|
| `StageId` | 当前阶段 ID（只读）。 |
| `PresetJson` | 完整 v6 预设 JSON（纯命令行任务可能为空）；替换时须保留未知字段。 |
| `InputPath` / `OutputPath` | 输入/输出路径；是否被宿主消费见阶段表。 |
| `CommandLine` / `ProcessFileName` | 参数字符串（不含程序名）及实际启动程序名。 |
| `TaskId` / `SurfaceId` | 任务 ID（用于区分并发任务；预览可能为空）与参数面板实例 ID。 |
| `PhaseName` / `IsPreview` | 当前步骤阶段名及是否为预览（`IsPreview == true` 禁止外部副作用）。 |
| `ExitCode` | 可空退出码；在 `ext.process.after-exit` 可读并可覆盖。 |
| `TaskStatus` | `Unknown` / `Pending` / `Running` / `Paused` / `Succeeded` / `Failed` / `Canceled`（只读；赋值不改变真实任务状态）。 |
| `Properties` | 不区分大小写的阶段附加字典，应保留未知键；宿主不会跨阶段持久化插件私有键。 |

v2.2 公开的 `Properties` 键：`taskName`（`queue.before-add` 可读写）、`stepCount`、`stepIndex`（0 起）、`stepNumber`（1 起）、`isFinalStep`（`"true"`/`"false"`）、`commandStage`（`process.*`）、`elapsedMilliseconds`（`task.after-complete`/`after-failed`/`after-finish`）。

<a id="b5-post-processing"></a>

#### B.5 进度上报、结构化结果与成功后处理示例

- `context.ReportProgress(message, fraction)`：`fraction` 可选，范围 `0`～`1`（越界自动裁切），写入当前任务进度与日志（预览/预设上下文无任务接收器时忽略）。
- `context.ReportResult(key, value, displayName, unit)`：按“插件 ID + `key`”隔离；同 `key` 重复上报会更新原值；写入当前任务日志与结果摘要，任务重跑时清空。当前不提供读取其他插件结果的 API。

成功后处理（SHA-256 校验）示例：

```csharp
private static async ValueTask VerifyOutputAsync(
    ExtPluginPipelineContext context,
    CancellationToken cancellationToken)
{
    if (!File.Exists(context.OutputPath))
        throw new FileNotFoundException("输出文件不存在", context.OutputPath);

    context.ReportProgress("正在校验输出……", 0.5);
    await using var stream = new FileStream(
        context.OutputPath, FileMode.Open, FileAccess.Read, FileShare.Read,
        128 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);

    var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
    context.ReportResult("output.sha256", Convert.ToHexString(hash).ToLowerInvariant(), "SHA-256");
    context.ReportProgress("输出校验完成", 1);
}
```

> 完整的 VB.NET 调用 `ffmpeg`/`libvmaf` 外部进程并解析结果示例，见 [`VbVmafPlugin.Pipeline.vb`](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/VbVmafPlugin.Pipeline.vb)。后处理务必透传取消令牌、停止时终止整棵子进程树、使用含 `TaskId`/GUID 的唯一临时文件并在 `finally` 中清理。

<a id="b6-concurrency"></a>

#### B.6 执行顺序、失败即停、取消与并发安全

- **同阶段顺序（v2.2 规则）**：同一任务、同一阶段的处理器按 `Order → PluginId → HandlerId` **逐个串行 `await`**，前一个处理器修改的上下文会复制给下一个处理器。请务必在 `ValueTask` 中真实等待全部工作，不要用 `_ = Task.Run(...)` 提前返回。
- **失败即停**：任一处理器抛异常会中止本阶段剩余处理器；普通阶段异常导致任务失败；`after-failed` / `after-finish` 异常会被外层记录到日志但不改变终态，仍会中断后续处理器。
- **取消令牌**：`task.before-prepare`、`task.after-prepare`、`process.*`、`task.after-complete` 接收任务取消令牌；`after-failed` / `after-finish` 接收不可取消令牌，必须有界快速。用户取消不会触发 `after-failed`，但会触发 `after-finish`（`TaskStatus = Canceled`）。
- **并发与线程安全**：**多个编码任务可以并行**执行同一回调。严禁用未加锁的静态/全局字段保存“当前任务”，应使用 `ConcurrentDictionary<string, TaskState>` 以 `TaskId` 为键并在 `after-finish` 中删除。管线回调不保证在 UI 线程，操作控件须用 `InvokeRequired` / `BeginInvoke`。

---

<a id="module-c-behaviors"></a>

### 模块 C：原生行为点、UI 替换与资源冲突协调

> **何时阅读**：需要调整或完整接管原生质量模式联动逻辑、替换原生控件，或直接通过 `AnchorControl` 写入原生控件。
> **核心接口**：`host.Behaviors`、`host.Resources`、`ExtPluginUiExtensionMode.ReplaceAnchor`。

<a id="c1-behaviors"></a>

#### C.1 原生行为点 (`host.Behaviors`)

执行顺序固定为：`BeforeNative` → 原生实现（或唯一的 `ReplaceNative`） → `AfterNative`，各阶段内按 `Order → PluginId → HandlerId` 执行。

v2.2 公开行为点：`ExtFFmpegFreeUIBehaviors.ParametersVideoQualityModeChanged`（`ext.parameters.video.quality.mode.changed`），公开属性键为 `selectedChoiceId`、`nativeChoiceId`、`parameterName`、`qualityValue`。

```csharp
_registrations.Add(host.Behaviors.Register(new ExtPluginBehaviorHandler(
    "normalize-quality-name",
    ExtFFmpegFreeUIBehaviors.ParametersVideoQualityModeChanged,
    ExtPluginBehaviorPhase.AfterNative,
    context =>
    {
        if (context.Properties.TryGetValue("parameterName", out var name))
            context.Properties["parameterName"] = name?.Trim();
    })
{
    Order = 100
}));
```

将 `Phase` 设为 `ReplaceNative` 会自动申请该行为资源的 `Exclusive` 租约；独占替换须完整处理空值、原生选项与所有安全插件选项。

<a id="c2-replace-ui"></a>

#### C.2 替换原生 UI (`ReplaceAnchor`)

仅适用于装饰型原生控件锚点；替换时宿主隐藏并禁用原生控件，在相同位置放入插件控件，注销时还原：

```csharp
new ExtPluginUiExtension("custom-quality-mode",
    ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityMode,
    CreateCustomModeControl)
{
    Mode = ExtPluginUiExtensionMode.ReplaceAnchor,
    ResourceId = ExtFFmpegFreeUIPluginResources.ParametersVideoQualityModeControl,
    ResourceAccess = ExtPluginResourceAccess.Exclusive
}
```

> `ParametersVideoQualityModeControl` 是 `mode.items` 和 `mode.behavior` 的父资源，替换整个下拉框会与其他插件的安全下拉项和行为变换冲突。

#### C.3 共享资源租约 (`host.Resources`)

在注册阶段校验不同插件间的访问冲突（同一插件内部不互相冲突）；冲突会使后加载插件初始化失败并明确报告双方 ID：

| 访问模式 | 与 `Observe` 共存 | 与 `OrderedTransform` 共存 | 与 `Exclusive` 共存 |
|---|---:|---:|---:|
| `Observe`（只读监听） | 是 | 是 | 是 |
| `OrderedTransform`（有序变换） | 是 | 是 | 否 |
| `Exclusive`（独占接管） | 是 | 否 | 否 |

- **自动租约**：`RegisterChoice`、`BeforeNative`/`AfterNative`、`ReplaceNative` 以及预设/命令/后处理管线阶段均会自动申请对应租约。
- **手动 `Claim`**：通过 `AnchorControl` 直接修改原生控件，或给管线处理器要求独占语义时需手动声明：

```csharp
_registrations.Add(host.Resources.Claim(new ExtPluginResourceClaim(
    "write-quality-fields",
    ExtFFmpegFreeUIPluginResources.ParametersVideoQualityFields,
    ExtPluginResourceAccess.OrderedTransform)
{
    Purpose = "点击按钮时写入质量参数名和值"
}));
```

v2.2 的 7 个公开资源常量（`ExtFFmpegFreeUIPluginResources`）：`ParametersVideoQualityModeControl`、`ParametersVideoQualityModeItems`、`ParametersVideoQualityModeBehavior`、`ParametersVideoQualityFields`、`PresetDocument`、`CommandLine`、`TaskAfterProcessing`。

---

<a id="build-deploy"></a>

## 4. 构建、安装与调试

### 4.1 编译插件

```powershell
dotnet build .\MyCompany.MyPlugin.csproj -c Debug
# 或 Release：
dotnet build .\MyCompany.MyPlugin.csproj -c Release
```

VB.NET 项目将 `.csproj` 替换为 `.vbproj`。

### 4.2 手动安装步骤

1. 完全退出 FFmpegFreeUI（避免运行中锁定 DLL）。
2. 确认程序根目录存在匹配版本（`2.2.x`）的 `FFmpegFreeUI.Ext.PluginHost.dll` 和 `FFmpegFreeUI.Ext.PluginSdk.dll`。
3. 仅将 `MyCompany.MyPlugin.3fui.dll` 及插件**独有**依赖复制到 `Plugin\` 目录（不要把 `PluginSdk`、`PluginHost` 或宿主依赖复制进 `Plugin\`）。
4. 重新启动 FFmpegFreeUI。

### 4.3 调试与发布检查

- **IDE 调试**：在启动配置中将可执行程序指向 `FFmpegFreeUI.exe`，在 `Initialize`、UI 控件工厂、`StateRestored` 和各管线回调打断点。`host.Log` 输出在调试器“输出”窗口，任务进度与结果在编码队列任务日志查看。
- **发布包说明清单**：注明所需宿主及 Ext API 最低版本（`v2.2`）、安装/卸载步骤、第三方依赖与许可证、网络/外部程序调用及临时文件策略。

---

<a id="reference"></a>

## 5. 常见问题与公共类型索引

### 5.1 常见问题速查

#### 加载与环境
- **插件完全没有加载**：依次检查 ① 文件名是否以 `.3fui.dll` 结尾；② 是否位于 `Plugin\` 目录；③ 根目录是否同时存在匹配版本的 `PluginHost` 和 `PluginSdk`；④ 入口类是否非抽象、实现 `IExtFFmpegFreeUIPlugin` 且有无参构造；⑤ `Id` 是否为空或重复；⑥ 依赖是否齐全；⑦ `Initialize` 是否抛异常。
- **缺少 `PluginSdk` 时为什么不报错**：预期行为。v2.2 宿主在加载前检查程序集引用表，若 Ext 不可用会直接跳过依赖 SDK 的插件，防止类型加载崩溃。
- **能否用 VB.NET 编写**：可以。主要差异是异步 `ValueTask` 回调需使用 `New ValueTask(Task)` 适配器。

#### UI 与预设
- **UI 注册成功但页面没控件**：确认目标锚点存在、已打开“参数面板 → 视频参数｜质量”、插入型返回了新控件（未复用已有 `Parent` 的控件）、装饰型返回了 `null` 且工厂未抛异常。
- **添加下拉项后预设变“未选择”**：不要直接改 `AnchorControl.Items`，改用 `RegisterChoice` 并指定 `choiceId` 和 `nativeFallbackChoiceId`。
- **`ext.preset.before-capture` 写的质量值消失了**：该阶段后宿主才从原生控件捕获字段。改在 `ext.preset.after-capture` 最终覆盖，或直接协调公开控件。
- **`ext.preset.after-apply` 改 JSON 后界面没变**：原生映射已完成。修改原生控件值请用 `ext.preset.before-apply`，恢复插件控件监听 `StateRestored`。

#### 处理链、命令与冲突
- **同步阶段报错提示不能异步等待**：`preset.*`、`queue.*`、`command.*` 必须返回已完成的 `ValueTask`，耗时异步工作移到 `task.before-prepare` 等异步阶段。
- **`command.*` 为什么触发很多次**：预览、总览、准备、重建与二次编码都会调用。根据 `IsPreview` / `PhaseName` 保持幂等且无副作用。
- **编码后算 VMAF/校验和用哪个阶段**：用 `ext.task.after-complete`，不要用 `ext.process.after-exit` 猜最后一个进程。
- **多个 `ext.task.after-finish` 会并发吗**：同一任务不会（按 `Order → PluginId → HandlerId` 串行），不同任务会并行。
- **修改 `TaskStatus` 能改任务结果吗**：不能，`TaskStatus` 只读。要让后处理失败请抛异常；要校正单步退出码请改 `process.after-exit` 的 `ExitCode`。
- **能读取其他插件的 `ReportResult` 吗**：当前不能，结果按插件 ID 隔离用于展示。
- **两个插件修改同一原生逻辑怎么办**：校正输入/输出都用 `BeforeNative`/`AfterNative` 有序组合；完整接管用 `ReplaceNative`（独占冲突会在加载时显式暴露）。缺行为点时不要用反射/IL 注入私有方法，应申请新增公开行为点。

### 5.2 v2.2 公共类型索引

| 分类 | 类型（命名空间 `FFmpegFreeUI.Ext.PluginSdk`） | 用途 | 详见 |
|---|---|---|---|
| 入口与宿主 | `IExtFFmpegFreeUIPlugin`、`IExtFFmpegFreeUIHost`、`ExtPluginLogLevel`、`ExtFFmpegFreeUIPluginApi` | 插件入口、宿主总入口、日志级别、SDK 版本常量（`2.2.0`）。 | [第 2 节](#minimal-skeleton) |
| UI 与下拉项 | `IExtPluginUiRegistry`、`ExtPluginUiExtension`、`ExtPluginUiExtensionMode`、`IExtPluginUiContext` | 6 个视频质量锚点的插入/装饰/替换与 `StateJson` 上下文。 | [模块 A](#module-a-ui) |
| UI 与下拉项 | `ExtPluginUiChoiceExtension`、`IExtPluginUiChoiceContext`、`ExtFFmpegFreeUIUiAnchors`、`ExtFFmpegFreeUIUiChoiceAnchors`、`ExtFFmpegFreeUIUiChoices` | 安全下拉项及稳定锚点/选项 ID 常量。 | [模块 A](#a1-safe-choice) |
| 处理链 | `IExtPluginPipelineRegistry`、`ExtPluginPipelineHandler`、`ExtPluginPipelineCallback`、`ExtPluginPipelineContext` | 14 阶段注册与可变管线上下文。 | [模块 B](#module-b-pipeline) |
| 处理链 | `ExtPluginPipelineProgress`、`ExtPluginTaskResult`、`ExtPluginTaskStatus`、`ExtFFmpegFreeUIPipelineStages` | 进度、结构化结果、任务状态枚举及 14 阶段 ID 常量。 | [模块 B](#module-b-pipeline) |
| 行为与资源 | `IExtPluginBehaviorRegistry`、`ExtPluginBehaviorHandler`、`ExtPluginBehaviorPhase`、`ExtPluginBehaviorCallback`、`ExtPluginBehaviorContext`、`ExtFFmpegFreeUIBehaviors` | 原生行为点前后插桩或独占替换。 | [模块 C](#c1-behaviors) |
| 行为与资源 | `IExtPluginResourceRegistry`、`ExtPluginResourceClaim`、`ExtPluginResourceAccess`、`ExtFFmpegFreeUIPluginResources` | 共享资源访问模式声明与 7 个稳定资源常量。 | [模块 C](#c2-replace-ui) |
