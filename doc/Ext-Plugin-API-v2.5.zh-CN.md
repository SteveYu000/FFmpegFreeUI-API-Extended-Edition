# FFmpegFreeUI Ext Plugin API v2.5 插件开发指南

> **适用范围**：Ext Plugin API `2.5.0` · 对应宿主 `v6.1.40-ext.1+v2.5` ～ `v6.6.3-ext.1+v2.5` · `AssemblyVersion = 2.0.0.0`（编译产物可向后兼容运行在 v2.5～v2.6 宿主）。
>
> **运行时提示**：SDK 与普通 WinForms 插件继续使用 `.NET 10` (`net10.0-windows10.0.17763.0`)；宿主从 `v6.5.0-ext.1+v2.5` 起升级至 **.NET 11 + LakeUI 5.x**（`v6.6.0+` 使用 LakeUI `5.502.0` 与 DX11/DX12 双后端）。仅当页面插件显式使用 LakeUI 5.502 控件时，才需要将插件目标框架设为 `.NET 11`。
>
> **返回版本总览**：[Ext Plugin API v2 全版本导航](Ext-Plugin-API-v2.zh-CN.md) · **参考示例**：[C# 综合示例](../Samples/FFmpegFreeUI.Ext.PluginApi.Sample/README.md) · [LakeUI 背景测试插件](../Samples/FFmpegFreeUI.Ext.BackgroundTest/README.md) · [VB.NET v2.2 基线示例](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/README.md)
>
> **相对 v2.4 的新增能力与关键演进**：
> 1. **预设总览行提供器 (`host.PresetOverview`)**：基于本次正在查看的完整预设快照（`PresetJson` + `PluginStateJson`）统一生成插件私有参数总览行，让参数面板、预设管理、队列参数查看等全部总览保持一致。
> 2. **6.5.1+ 导航位置调整兼容**：`ParametersOverview` 移至主导航（仍支持预设状态），`MainPrepareFiles` 移至参数面板“预设管理”下方（仍仅会话状态），常量 ID 保持不变。
> 3. **6.5.1+ 双入口缺失 Ext 降级规则**：缺少 Ext DLL 时按官方 `{AssemblyName}.Entry` 尝试加载，混合插件可通过隔离类型实现平滑降级。
> 4. **LakeUI 5.x GPU 合成与背景映射规范**：明确 `ModernPanel1`、`BackgroundSource` 链与原生 WinForms 透明控件冲突的规避规则。

## 快速目录

- **基础必读**
  - [1. 接口选型与架构概览](#quick-selection)（官方与 Ext 分工 · 按需求选型 · 数据流 · 常见组合 · 严格顺序选择）
  - [2. 最小插件项目与入口](#minimal-skeleton)（目录与降级 · 环境与 NuGet 创建 · 入口与双入口 · 宿主总入口 · 插件管理与顺序）
- **按需选读（能力模块）**
  - [模块 A：导航页面、编码队列工具栏、设置页与 LakeUI 5 背景合成](#module-a-navigation)（`PageEntries` · `EncodingQueueToolbar` · `PluginSettings` · `ModernPanel1`）
  - [模块 B：参数面板扩展、预设状态与统一预设总览](#module-b-parameters)（`PresetOverview` · `ParameterPanel` · 安全下拉项 · `StateJson`/`PresetJson`）
  - [模块 C：声明式 FFmpeg 参数与队列托管外部步骤](#module-c-commands)（`RegisterParameterProvider` · `<ext:*>` 模板 · `RegisterStepProvider`）
  - [模块 D：任务处理链、进度结果与并发](#module-d-pipeline)（14 个阶段 · 上下文 · 成功后处理 · 取消与线程安全）
  - [模块 E：原生行为点、UI 替换与冲突协调](#module-e-behaviors)（`Behaviors` · `ReplaceAnchor` · `Resources` 租约）
- **部署与参考**
  - [4. 构建、一键部署与调试](#build-deploy)
  - [5. 常见问题与公共类型索引](#reference)

---

<a id="quick-selection"></a>

## 1. 接口选型与架构概览

### 1.1 官方 API 与 Ext v2.5 API 的分工

| 功能需求 | 应选用 | 说明 |
|---|---|---|
| 在主窗口最左侧末尾普通追加独立页面 | **官方 API** (`SetHost_AddCustomWinformPanel` / `SetHost_AddCustomWpfPanel`) | 普通追加优先用官方接口。 |
| 主动入队、媒体流可视化选择器、轻量同步队列事件 | **官方 API** (`SetHost_*`) | 官方已原生覆盖；严格异步顺序改用 `host.Pipeline`。 |
| 在主导航/参数导航指定位置插页、在队列顶栏加控件、仅放插件设置页 | **Ext v2.4+** (`PageEntries` / `EncodingQueueToolbar` / `PluginSettings`) | 独立入口，不污染官方布局。 |
| 在参数面板、预设管理等全部总览视图展示插件私有参数 | **Ext v2.5** (`host.PresetOverview.RegisterRowProvider`) | 取代旧的装饰总览控件做法，确保所有预设总览视图一致。 |
| 在任意参数页插控件、读写原生控件、存预设状态 | **Ext v2.3+** (`host.ParameterPanel` + `host.Ui`) | 稳定锚点 + `Cleanup` + `StateJson`。 |
| 追加 FFmpeg 参数或运行编码前后外部 EXE | **Ext v2.3+** (`host.Commands`) | 预览、模板、执行与队列日志/取消统一管理。 |

### 1.2 按需求选择接口

| 分类 | 功能需求 | 首选接口 / 成员 | 参考章节 |
|---|---|---|---|
| **导航与交互** | 在主导航或参数面板指定位置插入一个或多个页面 | `host.PageEntries.RegisterPage` | [模块 A · A.1](#page-entries) |
| **导航与交互** | 让自定义页面/设置页安全透出个性化背景（LakeUI 5） | `ModernPanel1` + `BackgroundSource` 规则 | [模块 A · A.4](#lakeui5-rendering) |
| **导航与交互** | 在编码队列顶栏按钮旁插入自定义控件 | `host.EncodingQueueToolbar.RegisterControl` | [模块 A · A.2](#encoding-queue-toolbar) |
| **导航与交互** | 仅提供一个设置页，不占主窗口最左侧导航 | `host.PluginSettings.RegisterPage` | [模块 A · A.3](#plugin-settings-page) |
| **参数与总览** | 在参数面板、预设管理等所有总览中显示插件私有参数 | `host.PresetOverview.RegisterRowProvider` (**v2.5**) | [模块 B · B.1](#preset-overview) |
| **参数与总览** | 给任意参数页加控件、读写原生控件、给质量框加安全选项 | `host.ParameterPanel` + `host.Ui` + `ExtPluginControlAccess` | [模块 B · B.2～B.4](#b2-parameter-catalog) |
| **参数与总览** | 保存插件状态随 v6 预设持久化，或安全修改 `PresetJson` | `StateJson` / `StateRestored` / `JsonNode` | [模块 B · B.5](#b5-state-json) |
| **命令与工具** | 追加 FFmpeg 参数且预览/模板/执行一致 | `host.Commands.RegisterParameterProvider` | [模块 C · C.1](#c1-declarative-args) |
| **命令与工具** | 在编码前后运行外部 EXE 并交给队列托管 | `host.Commands.RegisterStepProvider` | [模块 C · C.2](#c2-declarative-steps) |
| **任务处理链** | 在准备、进程、完成、失败、终态执行异步逻辑或上报结果 | `host.Pipeline.Register` + `ReportProgress` / `ReportResult` | [模块 D](#module-d-pipeline) |
| **深度定制** | 修改原生质量联动，或独占替换原生控件 | `host.Behaviors.Register` / `ReplaceAnchor` + `host.Resources.Claim` | [模块 E](#module-e-behaviors) |

> **v2.5 能力范围**：若需要在编码队列列表右键菜单增加/替换操作，或向插件详情卡片嵌入 `plugin-metadata.json` 描述/作者/链接，请参阅 **[v2.6 开发指南](Ext-Plugin-API-v2.6.zh-CN.md)**。

### 1.3 系统架构与数据流

```text
FFmpegFreeUI 宿主（插件管理：启停 / 全局排序 / 设置齿轮）
 └─ Plugin\*.3fui.dll → IExtFFmpegFreeUIPlugin.Initialize(host)
     │
     ├─ [导航与顶栏层] host.PageEntries / host.EncodingQueueToolbar / host.PluginSettings
     │
     ├─ [参数面板与状态层] host.ParameterPanel + host.Ui
     │     用户操作 UI -> 写入 StateJson（隔离存于 v6 预设“插件扩展数据[PluginId]”）
     │
     ├─ [纯函数投影层 · 读任意完整 PresetJson + PluginStateJson]
     │     ├─ host.PresetOverview (v2.5) -> 参数面板总览 / 预设管理总览 / 队列参数查看（多处一致）
     │     ├─ host.Commands 参数提供器    -> 参数预览 / 命令模板 / 实际 FFmpeg 命令（三处一致）
     │     └─ host.Commands 步骤提供器    -> BeforeNative / AfterNative 外部进程交给队列托管
     │
     ├─ [任务处理链层] host.Pipeline（14 阶段，插件管理全局顺序 → Order 串行执行）
     └─ [行为与冲突层] host.Behaviors + host.Resources
```

### 1.4 常见插件结构组合

| 插件类型 | 典型场景 | 数据流与接口组合 | 必读章节 | 可略过 |
|---|---|---|---|---|
| **参数扩展插件（含预设总览）** | 参数页加控件/选项 → 总览展示 → 自动生效到命令 | `ParameterPanel`/`Ui`（或参数区 `PageEntries`）→ `StateJson` → `PresetOverview` + `Commands.RegisterParameterProvider` | 第 2 节 + **模块 B** + **模块 C（C.1）** + 第 4 节 | 模块 A（若不用新页面）、D、E |
| **外部工具前后处理插件** | 编码前旁车准备、编码后 VMAF/校验 | `Ui`/`PluginSettings` → `StateJson` → `PresetOverview` + `Commands.RegisterStepProvider`（可选 `after-complete`） | 第 2 节 + **模块 B（B.1/B.5）** + **模块 C（C.2）** + 第 4 节 | 模块 E |
| **独立页面 / 设置页 / 工具栏插件** | 独立工作台、快捷队列操作、全局通知服务 | `PageEntries` / `EncodingQueueToolbar` / `PluginSettings`（+ 可选 `LakeUI 5` 背景映射） | 第 2 节 + **模块 A** + 第 4 节 | 模块 B、C、D、E |
| **深度替换与联动改造插件** | 替换原生控件或接管质量联动 | `ParameterPanel` + `ReplaceAnchor` / `Behaviors(ReplaceNative)` + `Resources.Claim` | 第 2 节 + **模块 B** + **模块 E** + 第 4 节 | 模块 A、C、D |

<a id="strict-order-api-choice"></a>

### 1.5 严格执行顺序的 API 选择

- **同步轻量通知** → 官方 `task.*` 事件（不等待自启后台任务）。
- **需等待异步工作且后续插件必须等它完成** → `host.Pipeline.Register` 的同一异步 `StageId`，并在 `ValueTask` 内真实 `await`。
- **编码计划内的外部 EXE** → `host.Commands.RegisterStepProvider`（如“评分后删源”：评分放 `AfterNative` 步骤，删除放 `ext.task.after-complete`）。
- 插件管理器只在**同一条链的同一阶段**排序（不可跨官方 `task.completed` 与 Ext `after-complete` 重排）；多任务仍并行。

---

<a id="minimal-skeleton"></a>

## 2. 最小插件项目与入口

### 2.1 运行时组成、目录与降级规则

```text
FFmpegFreeUI.exe                    # 宿主核心与可选桥接
FFmpegFreeUI.Ext.PluginHost.dll     # v2.5 宿主实现（放根目录）
FFmpegFreeUI.Ext.PluginSdk.dll      # v2.5 公共契约（放根目录）
Plugin\
├─ MyCompany.MyPlugin.3fui.dll      # 必须匹配 *.3fui.dll
├─ MyCompany.MyPlugin.Dependency.dll
└─ ExtPluginManager.json
```

- 不要将 `PluginHost`、`PluginSdk`、`LakeUI.dll` 或宿主自带依赖复制进 `Plugin\`。
- **缺失 Ext 组件的降级规则（v6.5.1+）**：根目录缺少 `PluginSdk` 或 `PluginHost` 时，Ext v2 安全禁用，但宿主会按官方约定尝试查找 `{AssemblyName}.Entry` 加载（不再因引用 SDK 提前跳过）。若双入口插件需要同时兼容纯官方版或无 Ext DLL 的扩展版：
  - 须使用精确的 `{AssemblyName}.Entry` 类型名（文件名可为 `MyPlugin.3fui.dll`，程序集名 `MyPlugin`、类型 `MyPlugin.Entry`）；
  - 官方入口的基类、字段、属性、方法签名及实际执行路径必须与 Ext 类型隔离，避免 JIT 提前解析缺失的 SDK 程序集。
- 桥接层要求 SDK 与 PluginHost 为 `2.2.0`+ 且主、次版本一致（v2.5 使用 `2.5.x` SDK 搭配 `2.5.x` Host）。

### 2.2 开发环境与创建项目

- **普通插件（不引用 LakeUI 5）**：继续使用 **.NET 10 SDK** (`net10.0-windows10.0.17763.0`)，兼容全部 v2.5 宿主（6.1.40～6.6.3）及 v2.6 宿主。
- **使用 LakeUI 5.502 控件的页面插件**（面向 6.5.0+/6.6.0+ 宿主）：安装 **.NET 11 SDK**，目标设为 `net11.0-windows10.0.17763.0`，按 [模块 A · A.4](#lakeui5-rendering) 增加仅编译期 LakeUI 引用。

#### NuGet 包引用（推荐）

```powershell
dotnet new classlib -lang C# -n MyCompany.MyPlugin -f net10.0
cd MyCompany.MyPlugin
dotnet add package FFmpegFreeUI.Ext.PluginSdk --version 2.5.0
```

确认 `.csproj`（VB.NET 改为 `.vbproj` 并开启 `OptionExplicit`/`OptionInfer`/`OptionStrict`）：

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

  <ItemGroup>
    <PackageReference Include="FFmpegFreeUI.Ext.PluginSdk"
                      Version="2.5.0"
                      PrivateAssets="all"
                      ExcludeAssets="runtime" />
  </ItemGroup>
</Project>
```

#### 源码联调 / 离线 DLL 引用

使用项目引用或离线 DLL（将同版本 `.dll`、`.xml`、`.Deploy.targets` 放于同目录）时，需设置 `<Private>false</Private>` 并显式导入部署目标：

```xml
<!-- 源码联调 -->
<ItemGroup>
  <ProjectReference Include="..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.csproj">
    <Private>false</Private>
  </ProjectReference>
</ItemGroup>
<Import Project="..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />

<!-- 离线 DLL 引用
<ItemGroup>
  <Reference Include="FFmpegFreeUI.Ext.PluginSdk">
    <HintPath>libs\FFmpegFreeUI.Ext.PluginSdk.dll</HintPath>
    <Private>false</Private>
  </Reference>
</ItemGroup>
<Import Project="libs\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />
-->
```

### 2.3 实现插件入口与双入口协同

<a id="official-api-first"></a>

Ext 可用时，双入口插件按序执行：注入官方 `SetHost_*` → `Initialize(host)` → 官方静态 `Entry()`。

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
        if (host.ApiVersion < new Version(2, 5, 0))
            throw new NotSupportedException("需要 Ext Plugin API 2.5 或更高版本");

        host.Log(ExtPluginLogLevel.Information,
            $"已初始化；API={host.ApiVersion}，宿主={host.HostVersion}");
    }
}
```

### 2.4 宿主总入口 `IExtFFmpegFreeUIHost`（v2.5 全景）

| 成员 | 引入版本 | 用途 |
|---|---|---|
| `ApiVersion` / `HostVersion` | v2.2 | 宿主实际 API 版本与主程序版本字符串。 |
| `PresetOverview` | **v2.5** | 基于任意完整预设快照生成插件私有参数总览行。 |
| `PageEntries` | v2.4 | 主导航与参数面板一级导航的页面入口注册表。 |
| `EncodingQueueToolbar` | v2.4 | 编码队列顶部工具栏控件注册表。 |
| `PluginSettings` | v2.4 | 插件管理详情卡片中的可选设置页注册表。 |
| `ParameterPanel` | v2.3 | 全部参数页与原生控件稳定锚点目录。 |
| `Commands` | v2.3 | 声明式 FFmpeg 参数与队列托管外部命令步骤。 |
| `Ui` | v2.2 | 参数页插槽/控件扩展与安全下拉选项。 |
| `Pipeline` | v2.2 | 14 阶段有序处理链。 |
| `Behaviors` | v2.2 | 原生稳定行为点扩展。 |
| `Resources` | v2.2 | 共享资源访问声明与冲突协调。 |
| `Log(level, message, exception)` | v2.2 | 写插件调试日志。 |

<a id="plugin-manager-order"></a>

### 2.5 插件管理与全局执行顺序

“插件管理”页支持启停、拖放安装与排序：启停与安装替换**重启后生效**（写入 `Plugin/ExtPluginManager.json`）；排序调整对下一次调用**立即生效**，作用于官方 `task.*`、Ext 管线、`Commands` 提供器、`PresetOverview` 提供器以及 `Behaviors` 阶段内部，不改变页面入口/工具栏/参数页 UI 的自身 `Order` 布局顺序。

---

## 3. 按需选读的能力模块

<a id="module-a-navigation"></a>

### 模块 A：导航页面、编码队列工具栏、设置页与 LakeUI 5 背景合成

> **何时阅读**：需要增加完整导航页、编码队列顶栏控件、插件设置页，或需要让页面正确接入 LakeUI 5 个性化背景映射。
> **核心接口**：`host.PageEntries`、`host.EncodingQueueToolbar`、`host.PluginSettings`。

<a id="page-entries"></a>

#### A.1 注册主导航 / 参数面板页面入口 (`host.PageEntries`)

先枚举 `host.PageEntries.AvailableTargets`，再以 `ExtFFmpegFreeUIPageTargets` 常量注册（`Before`/`After` 表示上方/下方；同一插件可注册任意数量页面，每页 `Id` 唯一）：

- **左侧主导航常用常量（6.5.1+）**：`MainStart`、`MainEncodingQueue`、`ParametersOverview`、`MainParameters`、`MainAgent`、`MainStudios`、`MainMediaInfo`、`MainDebugPlayer`、`MainPerformance`、`MainIntegratedTools`、`MainSettings`、`MainSupporters`、`MainPluginManager`。
- **参数面板一级导航常用常量（6.5.1+）**：`ParametersPresets`、`MainPrepareFiles`、`ParametersOutput`、`ParametersDecoder`、`ParametersVideoEncoder`、`ParametersVideoFrame`、`ParametersVideoQuality`、`ParametersColor`、`ParametersFrameServer`、`ParametersAudio`、`ParametersTrim`、`ParametersFilterOrder`、`ParametersCustom`、`ParametersStreamControl`、`ParametersAdditional`。

> **6.5.1+ 导航位置兼容说明**：`ParametersOverview` 现位于主导航，`MainPrepareFiles` 现位于参数面板“预设管理”下方，两者均保留历史常量 ID。插在 `ParametersOverview` 前后的插件页仍支持预设状态（`SupportsPresetState = true`），插在 `MainPrepareFiles` 前后的页面仍仅保存会话状态（`SupportsPresetState = false`）。请始终按 `context.SupportsPresetState` 判断能力，不要依赖 `Area` 或 ID 前缀。

```csharp
if (host.PageEntries.AvailableTargets.Any(x =>
        x.TargetId == ExtFFmpegFreeUIPageTargets.ParametersAudio))
{
    _registrations.Add(host.PageEntries.RegisterPage(new ExtPluginPageExtension(
        id: "audio-score-options",
        targetId: ExtFFmpegFreeUIPageTargets.ParametersAudio,
        position: ExtPluginRelativePosition.After,
        title: "音频评分",
        createPage: CreateAudioScorePage)
    { Order = 100 }));
}
```

`CreatePage` 须在 UI 线程返回新控件，宿主设为 `DockStyle.Fill`。`IExtPluginPageContext` 的 `PageControl` 在工厂执行期间为 `null`，返回后可在 `Cleanup` 读取。

<a id="encoding-queue-toolbar"></a>

#### A.2 编码队列工具栏控件 (`host.EncodingQueueToolbar`)

可用 `ExtFFmpegFreeUIToolbarTargets` 常量：`EncodingQueueTaskMenu`、`EncodingQueueStart`、`EncodingQueuePause`、`EncodingQueueResume`、`EncodingQueueStop`、`EncodingQueueRemove`、`EncodingQueueReset`、`EncodingQueueLocate`。`Before`/`After` 表示左侧/右侧：

```csharp
if (host.EncodingQueueToolbar.AvailableTargets.Any(x =>
        x.TargetId == ExtFFmpegFreeUIToolbarTargets.EncodingQueueLocate))
{
    _registrations.Add(host.EncodingQueueToolbar.RegisterControl(
        new ExtPluginToolbarControlExtension(
            id: "open-score-report",
            targetId: ExtFFmpegFreeUIToolbarTargets.EncodingQueueLocate,
            position: ExtPluginRelativePosition.After,
            createControl: context =>
            {
                var btn = new Button { AutoSize = false, Width = 96, Text = "评分报告" };
                btn.Click += (_, _) => OpenScoreReport();
                return btn;
            })
        { Order = 100 }));
}
```

宿主自动统一高度为 `context.RecommendedHeight` 并重新居中按钮组；插件按 `context.DeviceDpi` 控制合理宽度，普通控件请设置明确的不透明背景。

<a id="plugin-settings-page"></a>

#### A.3 插件管理内设置页 (`host.PluginSettings`)

每插件最多注册 1 个，点亮详情卡片齿轮，不占左侧主导航；返回详情时控件被释放并调用 `Cleanup`，全局配置由插件自行写入独立配置文件：

```csharp
_registrations.Add(host.PluginSettings.RegisterPage(
    new ExtPluginSettingsPageExtension(_ =>
        new MyPluginSettingsControl { Dock = DockStyle.Fill })
    {
        Cleanup = _ => { /* 解绑外部事件；不要重复 Dispose PageControl */ }
    }));
```

<a id="lakeui5-rendering"></a>

#### A.4 个性化背景映射与 LakeUI 5 GPU 合成规则（6.3+ / 6.5+ / 6.6+ 宿主必读）

- **纯 WinForms 路线（默认推荐）**：不依赖 LakeUI 时，给页面、容器和标签设置**明确的不透明背景色**即可稳定兼容。
- **透出个性化背景路线（LakeUI 5）**：面向 LakeUI `5.502.0`（6.6.0+ 宿主）的新建 LakeUI 页面插件，将目标框架设为 `net11.0-windows10.0.17763.0`，并添加**仅编译期**引用（不得将 `LakeUI.dll` 复制进 `Plugin\`）：
  ```xml
  <PackageReference Include="LakeUI"
                    Version="[5.502.0]"
                    PrivateAssets="all"
                    ExcludeAssets="runtime" />
  ```
- **GPU 合成约束**（LakeUI 5 每个 GPU 控件拥有独立 HWND 和 swap-chain；原生 WinForms `BackColor=Transparent` 会触发父级 GDI/`WM_PAINT` 覆盖 GPU 帧导致黑块、重影、拖影）：
  1. 整页或设置页需要透出背景时，以精确命名为 `ModernPanel1`、`DockStyle.Fill` 的 `LakeUI.ModernPanel` 作为根底板（可直接返回，或包在 `UserControl` 内）；动态插入宿主页面的一组控件同样用一个 `ModernPanel` 作为组 GPU 根。
  2. 组根 `BackgroundSource` 指向宿主底板，内部 LakeUI 控件（如需要透明文字用 `HtmlColorLabel`）的 `BackgroundSource` 再指向该组根。
  3. **禁止**在 LakeUI 控件与 GPU 根之间夹入透明的原生 `Panel`、`FlowLayoutPanel`、`TableLayoutPanel`、`UserControl` 或 `Label`。
  4. **禁止**用延时、`Timer`、循环 `Invalidate` 或反复切 `Visible` 掩盖旧帧。
  5. 首次显示复杂页面 0～50 ms 内属首帧过渡，不直接判为异常；`ModernComboBox` 关闭动画默认约 300 ms，`SelectedIndexChanged` 会在关闭动画结束后触发，不要用 Timer 猜测选中项。
  6. 完整双场景样例见 [LakeUI 背景测试插件](../Samples/FFmpegFreeUI.Ext.BackgroundTest/README.md)；验证必须在真实宿主中同时开启和关闭个性化背景，并检查 DX11/DX12 与高 DPI 桌面捕获画面。

---

<a id="module-b-parameters"></a>

### 模块 B：参数面板扩展、预设状态与统一预设总览

> **何时阅读**：需要在所有预设总览中展示插件私有参数，或在参数页中加控件、读写原生控件、持久化 `StateJson` / 修改 `PresetJson`。
> **核心接口**：`host.PresetOverview` (**v2.5**)、`host.ParameterPanel`、`ExtPluginControlAccess`、`host.Ui`。

<a id="preset-overview"></a>

#### B.1 v2.5 预设总览行提供器 (`host.PresetOverview`)

仅装饰当前参数面板的 `MTB_预设参数总览` 无法覆盖预设管理器或队列参数查看（因为那时正在查看的并不是当前参数面板状态）。v2.5 使用 `host.PresetOverview.RegisterRowProvider(...)`，宿主每次都会传入**本次正在查看的完整预设快照**：

```csharp
_registrations.Add(host.PresetOverview.RegisterRowProvider(
    new ExtPluginPresetOverviewRowProvider("private-options", context =>
    {
        var state = JsonSerializer.Deserialize<MyPresetState>(context.PluginStateJson)
                    ?? new MyPresetState();

        if (state.Enabled)
        {
            context.Rows.Add(new ExtPluginPresetOverviewRow($"插件质量策略：CRF {state.Crf}")
            {
                Order = 10
            });
        }

        if (state.DeleteSourceAfterComplete)
        {
            context.Rows.Add(new ExtPluginPresetOverviewRow("编码完成后删除源文件")
            {
                Order = 20,
                Level = ExtPluginPresetOverviewRowLevel.Warning
            });
        }
    })
    { Order = 100 }));
```

约定与注意事项：
- `context.PresetJson` 为本次总览对应的只读完整 v6 预设 JSON；`context.PluginStateJson` 为宿主按 `PluginId` 提取并规范化的插件私有 JSON（缺失或损坏时为 `{}`），通常优先解析它。
- 每个 `ExtPluginPresetOverviewRow` 表示一行（换行会被压成空格，空文本忽略）；`Order` 控制同提供器内行序；`Level` 可选 `Normal`、`Warning`、`Error`。
- 跨插件排序先按插件管理全局顺序，再按提供器 `Order → PluginId → ProviderId`，调序从下次刷新生效。
- 回调同步且调用频繁，**必须是纯展示函数**（禁联网、禁启动进程、禁写文件、禁读取当前页面控件）。单插件抛异常时宿主跳过其正常输出并追加一条错误级别行，不影响其他插件。

<a id="b2-parameter-catalog"></a>

#### B.2 参数面板目录、任意页加控件与原生控件访问

1. **在任意参数页顶部或底部插入控件**：
```csharp
var audioPage = host.ParameterPanel.AvailablePages.FirstOrDefault(x => x.PageId == "audio");
if (audioPage is not null)
{
    _registrations.Add(host.Ui.Register(new ExtPluginUiExtension(
        "my-audio-options", audioPage.TopAnchorId, _ =>
            new FlowLayoutPanel
            {
                AutoSize = true,
                Controls = { new CheckBox { AutoSize = true, Text = "启用插件参数" } }
            })));
}
```

2. **装饰/修改原生控件并用 `Cleanup` 还原**：按 `PageId + ControlName` 从 `AvailableControls` 查描述符，用描述符的 `ResourceId` 声明租约，再注册到 `descriptor.AnchorId` 并在 `Cleanup` 中按 `${SurfaceId}:${ExtensionId}` 还原事件和属性：
```csharp
private readonly ConcurrentDictionary<string, (string? Description, EventHandler Changed)>
    _audioEncoderSnapshots = new(StringComparer.OrdinalIgnoreCase);

var descriptor = host.ParameterPanel.AvailableControls.FirstOrDefault(x =>
    x.PageId.Equals("audio", StringComparison.OrdinalIgnoreCase) &&
    x.ControlName == "MCB_音频编码器");

if (descriptor is not null)
{
    _registrations.Add(host.Resources.Claim(new ExtPluginResourceClaim(
        "write-audio-encoder", descriptor.ResourceId,
        ExtPluginResourceAccess.OrderedTransform)));

    _registrations.Add(host.Ui.Register(new ExtPluginUiExtension(
        "decorate-audio-encoder", descriptor.AnchorId, context =>
        {
            var key = $"{context.SurfaceId}:{context.ExtensionId}";
            var oldDesc = context.AnchorControl.AccessibleDescription;
            EventHandler changed = (_, _) => host.Log(
                ExtPluginLogLevel.Trace, context.AnchorControl.Text);
            _audioEncoderSnapshots[key] = (oldDesc, changed);
            context.AnchorControl.AccessibleDescription = "由插件增强";
            context.AnchorControl.TextChanged += changed;
            return null;
        })
    {
        Cleanup = context =>
        {
            var key = $"{context.SurfaceId}:{context.ExtensionId}";
            if (!_audioEncoderSnapshots.TryRemove(key, out var snap)) return;
            context.AnchorControl.TextChanged -= snap.Changed;
            if (!context.AnchorControl.IsDisposed)
                context.AnchorControl.AccessibleDescription = snap.Description;
        }
    }));
}
```

3. **无 LakeUI 读写控件 (`ExtPluginControlAccess`)**：在 UI 线程调用 `TryGetValue`/`TrySetValue` 或 `TryGetProperty`/`TrySetProperty`；修改会影响原生预设捕获时调用 `context.RequestParameterRefresh()`。

#### B.3 安全下拉选项 (`RegisterChoice`) 与 6 个传统锚点

```csharp
var choice = new ExtPluginUiChoiceExtension(
    id: "automatic-crf",
    anchorId: ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityMode,
    choiceId: "com.example.my-plugin.automatic-crf",
    displayText: "自动计算 CRF",
    nativeFallbackChoiceId: ExtFFmpegFreeUIUiChoices.VideoQualityCrf)
{
    Order = 100,
    RestoreSelection = ctx => ReadEnabled(ctx.StateJson),
    SelectionChanged = (ctx, sel) => ctx.StateJson = WriteEnabled(ctx.StateJson, sel)
};
choice.ValueOverrides[ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityParameterName] = "-crf";
choice.DisabledAnchors.Add(ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityValue);
_registrations.Add(host.Ui.RegisterChoice(choice));
```

- 禁止直接增删原生下拉框 `Items` 或依赖 `SelectedIndex`；视频质量页的 6 个 v2.2 传统锚点（`ExtFFmpegFreeUIUiAnchors`）继续全部兼容，装饰型工厂必须返回 `null`。

<a id="b5-state-json"></a>

#### B.4 `StateJson` 状态持久化与安全修改 `PresetJson`

- `IExtPluginUiContext.StateJson`（及 `SupportsPresetState == true` 的页面上下文）按 `PluginId` 隔离存于完整 v6 预设的 `插件扩展数据[PluginId]` 中；监听 `StateRestored` 时加防重入标记并在控件释放时解绑：

```csharp
private sealed class PluginState { public int Version { get; set; } = 1; public bool Enabled { get; set; } public string Value { get; set; } = "32"; }

private static Control CreateQualityOptions(IExtPluginUiContext context)
{
    var row = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = false };
    var enabled = new CheckBox { AutoSize = true, Text = "启用插件质量值" };
    var value = new TextBox { Width = 100 };
    row.Controls.AddRange(new Control[] { enabled, value });

    var restoring = false;
    void Restore()
    {
        restoring = true;
        try
        {
            var s = JsonSerializer.Deserialize<PluginState>(context.StateJson) ?? new();
            enabled.Checked = s.Enabled; value.Text = s.Value;
        }
        catch (JsonException) { enabled.Checked = false; value.Text = "32"; }
        finally { restoring = false; }
    }
    void Save()
    {
        if (restoring) return;
        context.StateJson = JsonSerializer.Serialize(new PluginState { Enabled = enabled.Checked, Value = value.Text.Trim() });
        context.RequestParameterRefresh();
    }

    enabled.CheckedChanged += (_, _) => Save();
    value.TextChanged += (_, _) => Save();
    EventHandler restored = (_, _) => Restore();
    context.StateRestored += restored;
    row.Disposed += (_, _) => context.StateRestored -= restored;
    Restore();
    return row;
}
```

- 修改完整 `PresetJson` 中的原生字段时用 `JsonNode` 原地编辑，保留未知字段及其他插件扩展数据：

```csharp
var preset = JsonNode.Parse(context.PresetJson)?.AsObject()
    ?? throw new InvalidOperationException("预设 JSON 无效");
preset["视频参数_比特率_控制方式"] = 1;
preset["视频参数_质量控制_参数名"] = "crf";
preset["视频参数_质量控制_值"] = "32";
context.PresetJson = preset.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
```

---

<a id="module-c-commands"></a>

### 模块 C：声明式 FFmpeg 参数与队列托管外部步骤

> **何时阅读**：需要给 FFmpeg 追加参数（预览、模板、执行一致），或在编码前后运行独立外部 EXE 并由队列托管。
> **核心接口**：`host.Commands`、`ExtPluginCommandParameterProvider`、`ExtPluginCommandStepProvider`。

<a id="c1-declarative-args"></a>

#### C.1 声明式 FFmpeg 参数 (`RegisterParameterProvider`)

```csharp
_registrations.Add(host.Commands.RegisterParameterProvider(
    new ExtPluginCommandParameterProvider("write-comment", context =>
    {
        var state = JsonSerializer.Deserialize<MyState>(context.PluginStateJson);
        if (state?.Enabled == true)
        {
            context.Arguments.Add(new ExtPluginCommandArgument(
                ExtPluginCommandArgumentPosition.BeforeOutput,
                "-metadata comment=my-plugin")
            { Order = 100, Description = "写入插件标记" });
        }
    })
    { Order = 100 }));
```

- 5 个稳定位置及“完全自己写”模板标记（`ExtFFmpegFreeUICommandPlaceholders`）：`Global` (`<ext:global>`)、`BeforeInput` (`<ext:before-input>`)、`AfterInput` (`<ext:after-input>`)、`BeforeOutput` (`<ext:before-output>`)、`AfterOutput` (`<ext:after-output>`)。
- 参数总览、命令模板、队列快照和实际执行共用同一提供器；回调须同步、幂等、纯计算；`<输入文件>`/`<输出文件>` 按通配替换，宿主不自动加引号；自动申请 `ext.command.arguments` 的 `OrderedTransform` 租约。排序先按插件管理全局顺序再按提供器 `Order`。

<a id="c2-declarative-steps"></a>

#### C.2 队列托管外部命令步骤 (`RegisterStepProvider`)

```csharp
_registrations.Add(host.Commands.RegisterStepProvider(
    new ExtPluginCommandStepProvider("prepare-sidecar", context =>
    {
        if (!FeatureEnabled(context.PluginStateJson)) return;
        context.Steps.Add(new ExtPluginCommandStep(
            "prepare", "准备插件旁车文件", "my-tool.exe",
            "--input \"<输入文件>\" --output \"<输出文件>.json\"")
        {
            Placement = ExtPluginCommandStepPlacement.BeforeNative, // 或 AfterNative
            WorkingDirectory = AppContext.BaseDirectory,
            IncludeInPreview = true,
            ParseFFmpegProgress = false
        });
    })));
```

- 返回 `ExtPluginCommandStep`（`BeforeNative` / `AfterNative`），由编码队列以 `UseShellExecute = false` 直接启动并统一管理预览、日志、退出码（非零即失败）、暂停/恢复/停止/取消，同时触发 `ext.process.before-start`/`after-exit`（附 `isPluginStep`、`pluginId`、`pluginProviderId`、`pluginStepId`）。自动申请 `ext.command.plan` 的 `OrderedTransform` 租约。需要 FFmpeg 进度条解析时显式设置 `ParseFFmpegProgress = true`。

---

<a id="module-d-pipeline"></a>

### 模块 D：任务处理链、进度结果与并发控制

> **何时阅读**：需要在 14 个任务阶段介入逻辑、做异步媒体探测/代码级后处理，或处理多任务并发与取消。
> **核心接口**：`host.Pipeline`、`ExtPluginPipelineHandler`、`ExtPluginPipelineContext`、`ExtFFmpegFreeUIPipelineStages`。

#### D.1 注册、总时序与 14 个阶段详表

```csharp
if (host.Pipeline.AvailableStages.Contains(ExtFFmpegFreeUIPipelineStages.TaskBeforePrepare))
{
    _registrations.Add(host.Pipeline.Register(new ExtPluginPipelineHandler(
        id: "prepare-quality",
        stageId: ExtFFmpegFreeUIPipelineStages.TaskBeforePrepare,
        callback: PrepareQualityAsync)
    { Order = 100 }));
}
```

```text
加载预设：ext.preset.before-apply -> 原生映射 -> StateJson / StateRestored -> ext.preset.after-apply
捕获预设：预取 StateJson -> ext.preset.before-capture -> 捕获原生 -> 再捕获 StateJson -> ext.preset.after-capture
加入队列：ext.queue.before-add -> 入队
任务执行：ext.task.before-prepare (异步)
  -> 每步生成命令：ext.command.before-build -> 原生生成 -> 声明式参数 -> ext.command.after-build
  -> 声明式命令步骤合入 BeforeNative / AfterNative
  -> ext.task.after-prepare (异步；任务数据变更时重建全部步骤)
  -> 逐步骤执行：ext.process.before-start (异步) -> 启动并等待 -> ext.process.after-exit (异步)
全部步骤成功：ext.task.after-complete (异步且一次性；抛错转错误)
终态：错误 ext.task.after-failed -> 全终态 ext.task.after-finish -> 清理 -> 官方 task.completed / task.failed
```

| 阶段常量 / ID | 同步性 | 宿主消费的主要修改 | 典型用途 |
|---|---|---|---|
| `PresetBeforeApply` / `ext.preset.before-apply` | 同步 | `PresetJson` | 迁移旧状态、补默认值（影响随后控件映射）。 |
| `PresetAfterApply` / `ext.preset.after-apply` | 同步 | 仅通知 | 恢复插件控件用 `StateRestored`。 |
| `PresetBeforeCapture` / `ext.preset.before-capture` | 同步 | 辅助内容 | 随后原生控件会覆盖原生字段；最终覆盖用 `after-capture`。 |
| `PresetAfterCapture` / `ext.preset.after-capture` | 同步 | `PresetJson` | 规范化、校验和最终覆盖预设；禁耗时操作。 |
| `QueueBeforeAdd` / `ext.queue.before-add` | 同步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine`、`Properties["taskName"]` | 改新任务快照或显示名；纯命令行任务 `PresetJson` 可为空。 |
| `TaskBeforePrepare` / `ext.task.before-prepare` | 异步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 媒体探测、网络查询、动态选参首选阶段（可取消）。 |
| `CommandBeforeBuild` / `ext.command.before-build` | 同步 | 本次构建的 `PresetJson`、`InputPath`、`OutputPath` | 按 `PhaseName` 调参；加参数优先用 `RegisterParameterProvider`。 |
| `CommandAfterBuild` / `ext.command.after-build` | 同步 | `CommandLine` | 最后修补参数字符串。 |
| `TaskAfterPrepare` / `ext.task.after-prepare` | 异步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 全步骤生成后的最终校验；数据变化会重建全部步骤。 |
| `ProcessBeforeStart` / `ext.process.before-start` | 异步 | `ProcessFileName`、`CommandLine` | 替换可执行文件或包装命令（含插件步骤）。 |
| `ProcessAfterExit` / `ext.process.after-exit` | 异步 | `ExitCode` | 读取或按协议校正单步退出码、清理单步临时文件。 |
| `TaskAfterComplete` / `ext.task.after-complete` | 异步 | `ReportProgress` / `ReportResult` | 代码级可取消成功后处理；外部 EXE 优先用 `AfterNative` 步骤。 |
| `TaskAfterFailed` / `ext.task.after-failed` | 异步 | 只读，可 `ReportResult` | 失败诊断与清理；用户取消不触发；不可取消令牌，须快速。 |
| `TaskAfterFinish` / `ext.task.after-finish` | 异步 | 只读，可 `ReportResult` | 全终态最终清理（释放 `TaskId` 缓存）；不可取消令牌，须快速有界。 |

> 同步阶段（7 个）必须返回已完成 `ValueTask`，禁异步等待或阻塞 I/O。VB.NET 异步回调需用 `New ValueTask(Task)` 适配器。

#### D.2 上下文、进度结果、后处理示例与并发安全

- `ExtPluginPipelineContext` 字段：`StageId`、`PresetJson`、`InputPath`、`OutputPath`、`CommandLine`、`ProcessFileName`、`TaskId`、`SurfaceId`、`PhaseName`、`IsPreview`、`ExitCode`、`TaskStatus`（只读）、`Properties`（含 `taskName`、`stepCount`、`stepIndex`、`stepNumber`、`isFinalStep`、`commandStage`、`isPluginStep`、`pluginId`、`pluginProviderId`、`pluginStepId`、`elapsedMilliseconds`）。
- 进度与结构化结果：`context.ReportProgress(message, fraction?)` 与 `context.ReportResult(key, value, displayName?, unit?)`（按 `PluginId + key` 隔离）：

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

- 顺序与并发：同一任务同一阶段按**插件管理全局顺序 → `Order` → `PluginId` → `HandlerId`** 串行 `await` 且失败即停；多任务并行，须用 `ConcurrentDictionary<string, TaskState>` 按 `TaskId` 隔离并在 `after-finish` 清理；操作控件须回切 UI 线程。

---

<a id="module-e-behaviors"></a>

### 模块 E：原生行为点、UI 替换与资源冲突协调

> **何时阅读**：需要调整或独占替换质量模式联动、替换原生控件，或通过 `AnchorControl` 直接写原生控件。
> **核心接口**：`host.Behaviors`、`host.Resources`、`ExtPluginUiExtensionMode.ReplaceAnchor`。

- **行为点 (`host.Behaviors`)**：`BeforeNative → 原生 / 唯一 ReplaceNative → AfterNative`；公开点 `ExtFFmpegFreeUIBehaviors.ParametersVideoQualityModeChanged`（键：`selectedChoiceId`、`nativeChoiceId`、`parameterName`、`qualityValue`）。
- **UI 替换 (`ReplaceAnchor`)**：仅装饰型控件锚点，同时设置对应 `ResourceId` 与 `Exclusive`。
- **资源租约 (`host.Resources`)**：`Observe` / `OrderedTransform` / `Exclusive`，加载期显式报告不同插件间的冲突。共 9 个稳定资源常量（`ExtFFmpegFreeUIPluginResources`）与动态控件资源 `ext.parameters.control-resource.*`。

---

<a id="build-deploy"></a>

## 4. 构建、一键部署与调试

```powershell
# 设置宿主安装目录并一键还原、编译、部署（部署前请完全退出宿主）
$env:EXT_FFMPEGFREEUI_INSTALL_DIR = "D:\Apps\FFmpegFreeUI-API-Extended-Edition"
dotnet build .\MyCompany.MyPlugin.csproj -c Debug -t:ExtDeployFFmpegFreeUIPlugin

# 或按次指定目标目录：
dotnet build .\MyCompany.MyPlugin.csproj -c Release -t:ExtDeployFFmpegFreeUIPlugin `
  -p:ExtFFmpegFreeUIInstallDir="D:\Apps\FFmpegFreeUI-API-Extended-Edition"
```

- 手动安装时仅复制 `*.3fui.dll` 与插件独有依赖到 `Plugin\`（或拖放至插件管理页），重启生效；不要携带 `PluginSdk`、`PluginHost` 或 `LakeUI.dll` 私有副本。
- IDE 调试将启动程序设为 `FFmpegFreeUI.exe`；`host.Log` 在“输出”窗口查看，任务日志查看 `ReportProgress`/`ReportResult`。

---

<a id="reference"></a>

## 5. 常见问题与公共类型索引

### 5.1 常见问题速查

- **插件私有参数只在当前参数面板总览显示，预设管理器里不显示**：不要只装饰 `MTB_预设参数总览` 或读当前页 `StateJson`，改用 v2.5 `host.PresetOverview.RegisterRowProvider`，直接解析回调中的 `PluginStateJson`。
- **LakeUI 5 页面出现黑块、重影或滚动拖影**：检查是否把 `BackColor=Transparent` 的原生 WinForms 容器或标签叠在 LakeUI GPU 控件或 `ModernPanel1` 上；需要透明文字改用 `HtmlColorLabel`，按模块 A.4 建立完整 `BackgroundSource` 链，无需透明时给 WinForms 控件设不透明背景，禁止用 Timer/循环 `Invalidate` 掩盖。
- **6.5.1+ 宿主中 `ParametersOverview` 和 `MainPrepareFiles` 位置变了怎么办**：常量 ID 不变，始终枚举 `AvailableTargets` 并通过 `IExtPluginPageContext.SupportsPresetState` 判断预设状态能力。
- **没有 Ext DLL 时混合插件怎样安全降级**：确保使用精确 `{AssemblyName}.Entry` 类型名，并把所有引用 Ext SDK 类型的代码隔离到独立类型中，不在 `Entry` 路径触发 JIT 加载。
- **其他常见问题**（同步阶段不可异步、`command.*` 多次触发、不热卸载、官方/Ext 不可跨链排序）：见第 2.5 节及模块 C、D。

### 5.2 v2.5 公共类型索引

| 分类 | 类型（命名空间 `FFmpegFreeUI.Ext.PluginSdk`） | 用途 | 详见 |
|---|---|---|---|
| 入口与宿主 | `IExtFFmpegFreeUIPlugin`、`IExtFFmpegFreeUIHost`、`ExtPluginLogLevel`、`ExtFFmpegFreeUIPluginApi`（`2.5.0`） | 插件入口、宿主总入口与日志。 | [第 2 节](#minimal-skeleton) |
| 预设总览 (**v2.5**) | `IExtPluginPresetOverviewRegistry`、`ExtPluginPresetOverviewRowProvider`、`ExtPluginPresetOverviewRowCallback`、`ExtPluginPresetOverviewContext`、`ExtPluginPresetOverviewRow`、`ExtPluginPresetOverviewRowLevel` | 基于完整预设快照输出统一的总览行（普通/警告/错误）。 | [模块 B · B.1](#preset-overview) |
| 页面与工具栏 | `IExtPluginPageEntryRegistry`、`ExtPluginPageExtension`、`IExtPluginPageContext`、`ExtPluginPageTargetDescriptor`、`ExtFFmpegFreeUIPageTargets`、`ExtPluginPageEntryArea`、`ExtPluginRelativePosition`、`IExtPluginEncodingQueueToolbarRegistry`、`ExtPluginToolbarControlExtension`、`IExtPluginToolbarContext`、`ExtPluginToolbarTargetDescriptor`、`ExtFFmpegFreeUIToolbarTargets` | 主导航/参数导航页面入口与编码队列顶栏控件。 | [模块 A](#module-a-navigation) |
| 插件设置页 | `IExtPluginSettingsRegistry`、`ExtPluginSettingsPageExtension`、`IExtPluginSettingsPageContext` | 插件管理详情卡片中的可选设置页。 | [模块 A · A.3](#plugin-settings-page) |
| 参数目录与 UI | `IExtPluginParameterPanelCatalog`、`ExtPluginParameterPageDescriptor`、`ExtPluginParameterControlDescriptor`、`ExtFFmpegFreeUIParameterPanelIds`、`ExtPluginControlAccess`、`IExtPluginUiRegistry`、`ExtPluginUiExtension`、`ExtPluginUiExtensionMode`、`IExtPluginUiContext`、`ExtPluginUiChoiceExtension`、`IExtPluginUiChoiceContext`、`ExtFFmpegFreeUIUiAnchors`、`ExtFFmpegFreeUIUiChoiceAnchors`、`ExtFFmpegFreeUIUiChoices` | 全部参数页/控件发现、插槽、装饰清理与安全下拉选项。 | [模块 B](#module-b-parameters) |
| 声明式命令 | `IExtPluginCommandRegistry`、`ExtPluginCommandParameterProvider`、`ExtPluginCommandParameterCallback`、`ExtPluginCommandStepProvider`、`ExtPluginCommandStepCallback`、`ExtPluginCommandContext`、`ExtPluginCommandArgument`、`ExtPluginCommandArgumentPosition`、`ExtPluginCommandStep`、`ExtPluginCommandStepPlacement`、`ExtFFmpegFreeUICommandPlaceholders` | 声明式 FFmpeg 参数与队列托管外部步骤。 | [模块 C](#module-c-commands) |
| 处理链 | `IExtPluginPipelineRegistry`、`ExtPluginPipelineHandler`、`ExtPluginPipelineCallback`、`ExtPluginPipelineContext`、`ExtPluginPipelineProgress`、`ExtPluginTaskResult`、`ExtPluginTaskStatus`、`ExtFFmpegFreeUIPipelineStages` | 14 阶段处理链、进度、结果与状态枚举。 | [模块 D](#module-d-pipeline) |
| 行为与资源 | `IExtPluginBehaviorRegistry`、`ExtPluginBehaviorHandler`、`ExtPluginBehaviorPhase`、`ExtPluginBehaviorCallback`、`ExtPluginBehaviorContext`、`ExtFFmpegFreeUIBehaviors`、`IExtPluginResourceRegistry`、`ExtPluginResourceClaim`、`ExtPluginResourceAccess`、`ExtFFmpegFreeUIPluginResources` | 原生行为点与共享资源冲突协调。 | [模块 E](#module-e-behaviors) |
