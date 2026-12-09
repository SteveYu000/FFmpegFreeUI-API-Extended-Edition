# FFmpegFreeUI Ext Plugin API v2.4 插件开发指南

> **适用范围**：Ext Plugin API `2.4.0` · 对应宿主 `v6.1.39-ext.3+v2.4`（.NET 10 / WinForms / 宿主内置 LakeUI 3.23.0） · `AssemblyVersion = 2.0.0.0`（编译产物可向后兼容运行在 v2.4～v2.6 宿主）。
>
> **返回版本总览**：[Ext Plugin API v2 全版本导航](Ext-Plugin-API-v2.zh-CN.md) · **参考示例**：[C# 综合示例](../Samples/FFmpegFreeUI.Ext.PluginApi.Sample/README.md) · [VB.NET v2.2 基线示例](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/README.md)
>
> **相对 v2.3 的新增能力**：
> 1. **导航页面入口 (`host.PageEntries`)**：在左侧主导航或参数面板一级导航的任意原生选项卡上方/下方插入任意数量的插件页面。
> 2. **编码队列工具栏 (`host.EncodingQueueToolbar`)**：在编码队列顶部任意原生按钮的左侧/右侧插入自定义 WinForms 控件。
> 3. **插件管理内设置页 (`host.PluginSettings`)**：点亮插件详情卡片中的设置齿轮，在插件管理页内提供可选设置页，不占用主窗口最左侧导航。
> 4. **按能力拆分契约文件**：SDK 拆分为 Core、PageEntry、EncodingQueueToolbar 和 Settings 四个契约文件，命名空间仍统一为 `FFmpegFreeUI.Ext.PluginSdk`。

## 快速目录

- **基础必读**
  - [1. 接口选型与架构概览](#quick-selection)（官方与 Ext 分工 · 按需求选型 · 数据流 · 常见组合 · 严格顺序选择）
  - [2. 最小插件项目与入口](#minimal-skeleton)（目录与组件 · 环境与 NuGet 创建 · 入口与双入口 · 宿主总入口 · 插件管理与顺序）
- **按需选读（能力模块）**
  - [模块 A：导航页面、编码队列工具栏与插件设置页](#module-a-navigation)（`PageEntries` · `EncodingQueueToolbar` · `PluginSettings`）
  - [模块 B：参数面板扩展、控件目录与预设状态](#module-b-parameters)（全部参数页/控件 · `Cleanup` · 安全下拉项 · 传统 6 锚点 · `StateJson`/`PresetJson`）
  - [模块 C：声明式 FFmpeg 参数与队列托管外部步骤](#module-c-commands)（`RegisterParameterProvider` · `<ext:*>` 模板 · `RegisterStepProvider`）
  - [模块 D：任务处理链、进度结果与并发](#module-d-pipeline)（14 个阶段 · 上下文 · 成功后处理 · 取消与线程安全）
  - [模块 E：原生行为点、UI 替换与冲突协调](#module-e-behaviors)（`Behaviors` · `ReplaceAnchor` · `Resources` 租约）
- **部署与参考**
  - [4. 构建、一键部署与调试](#build-deploy)
  - [5. 常见问题与公共类型索引](#reference)

---

<a id="quick-selection"></a>

## 1. 接口选型与架构概览

### 1.1 官方 API 与 Ext v2.4 API 的分工

| 功能需求 | 应选用 | 说明 |
|---|---|---|
| 在最左侧插件区域末尾普通追加独立页面 | **官方 API** (`SetHost_AddCustomWinformPanel` / `SetHost_AddCustomWpfPanel`) | 普通追加优先用官方接口（插件管理位于该区域之前）。 |
| 在主导航/参数导航的**指定原生选项卡上方/下方**插入页面 | **Ext v2.4** (`host.PageEntries.RegisterPage`) | 仅当需要相对定位或嵌入参数面板一级导航时使用。 |
| 仅需一个设置页，不想占用主窗口最左侧导航 | **Ext v2.4** (`host.PluginSettings.RegisterPage`) | 通过插件管理详情卡片的齿轮进入。 |
| 在编码队列顶部按钮旁插入控件 | **Ext v2.4** (`host.EncodingQueueToolbar.RegisterControl`) | 宿主自动统一高度并居中布局。 |
| 在现有参数页内部插控件、读写原生控件、存预设状态 | **Ext v2.3+** (`host.ParameterPanel` + `host.Ui`) | 带稳定锚点、`Cleanup` 与 `StateJson`。 |
| 追加 FFmpeg 参数或执行队列托管的外部 EXE | **Ext v2.3+** (`host.Commands`) | 预览、模板、执行与取消/日志统一管理。 |
| 主动官方入队、媒体流选择器、轻量同步队列事件 | **官方 API** (`SetHost_*`) | 官方已原生覆盖；需严格异步等待时改用 `host.Pipeline`。 |

### 1.2 按需求选择接口

| 分类 | 功能需求 | 首选接口 / 成员 | 参考章节 |
|---|---|---|---|
| **导航与交互** | 在主导航或参数面板一级导航指定位置插入一个或多个页面 | `host.PageEntries.RegisterPage` | [模块 A · A.1](#page-entries) |
| **导航与交互** | 在编码队列顶部按钮左侧/右侧插入按钮、下拉框等控件 | `host.EncodingQueueToolbar.RegisterControl` | [模块 A · A.2](#encoding-queue-toolbar) |
| **导航与交互** | 只提供一个插件设置页，不占左侧主导航 | `host.PluginSettings.RegisterPage` | [模块 A · A.3](#plugin-settings-page) |
| **参数与预设** | 给音频/编码器等任意参数页顶/底部加控件或读写原生控件 | `host.ParameterPanel` + `host.Ui.Register` + `ExtPluginControlAccess` | [模块 B · B.1](#b1-parameter-catalog) |
| **参数与预设** | 给原生质量下拉框增加安全选项 | `host.Ui.RegisterChoice` | [模块 B · B.2](#b2-safe-choice) |
| **参数与预设** | 保存插件状态随 v6 预设持久化，或安全修改 `PresetJson` | `StateJson` / `StateRestored` / `JsonNode` | [模块 B · B.4～B.5](#b4-state-json) |
| **命令与工具** | 追加 FFmpeg 参数且预览/模板/实际执行一致 | `host.Commands.RegisterParameterProvider` | [模块 C · C.1](#c1-declarative-args) |
| **命令与工具** | 在编码前后运行外部 EXE 并由队列托管进度/取消/退出码 | `host.Commands.RegisterStepProvider` | [模块 C · C.2](#c2-declarative-steps) |
| **任务处理链** | 在准备、进程、完成、失败、终态执行异步逻辑或上报结果 | `host.Pipeline.Register` + `ReportProgress` / `ReportResult` | [模块 D](#module-d-pipeline) |
| **深度定制** | 修改原生质量联动，或独占替换原生控件 | `host.Behaviors.Register` / `ReplaceAnchor` + `host.Resources.Claim` | [模块 E](#module-e-behaviors) |

> **v2.4 能力范围**：若需要在参数面板与预设管理等所有位置统一输出插件私有参数总览行，请参阅 [v2.5](Ext-Plugin-API-v2.5.zh-CN.md)；若需要编码队列列表右键菜单或 `plugin-metadata.json` 元数据卡片，请参阅 [v2.6](Ext-Plugin-API-v2.6.zh-CN.md)。

### 1.3 系统架构与数据流

```text
FFmpegFreeUI 宿主（插件管理：启停 / 排序 / 可选插件设置页齿轮）
 └─ Plugin\*.3fui.dll → IExtFFmpegFreeUIPlugin.Initialize(host)
     │
     ├─ [导航与顶栏层 · v2.4] host.PageEntries / host.EncodingQueueToolbar / host.PluginSettings
     │     主导航与参数导航页（SupportsPresetState 区分是否接入预设） / 队列顶栏控件 / 插件专属设置页
     │
     ├─ [参数面板与状态层] host.ParameterPanel + host.Ui
     │     任意参数页插槽与原生控件访问 -> 按 PluginId 隔离在 v6 预设中的 StateJson
     │
     ├─ [声明式命令计划层] host.Commands
     │     纯函数读取 PluginStateJson / PresetJson：
     │     ├─ RegisterParameterProvider -> 预览 + 模板 + 执行三处一致
     │     └─ RegisterStepProvider      -> BeforeNative / AfterNative 外部进程由队列托管
     │
     ├─ [任务处理链层] host.Pipeline（14 阶段，按插件管理顺序 → Order 串行执行）
     └─ [行为与冲突层] host.Behaviors + host.Resources
```

### 1.4 常见插件结构组合

| 插件类型 | 典型场景 | 数据流与接口组合 | 必读章节 | 可略过 |
|---|---|---|---|---|
| **仅设置页与后台逻辑插件** | 全局工具配置、完成后通知/上传 | `PluginSettings`（自有配置文件）+ `Pipeline(after-complete)` | 第 2 节 + **模块 A（A.3）** + **模块 D** + 第 4 节 | 模块 B、C、E |
| **独立工具页与队列按钮插件** | 批量分析面板、队列顶栏快捷操作 | `PageEntries`（或官方页面）+ `EncodingQueueToolbar` | 第 2 节 + **模块 A** + 第 4 节 | 模块 B、C、D、E |
| **独立参数页与声明式参数插件** | 在参数面板新增独立选项卡并输出 FFmpeg 参数 | `PageEntries`（参数面板区）→ `StateJson` → `Commands.RegisterParameterProvider` | 第 2 节 + **模块 A（A.1）** + **模块 B（B.4）** + **模块 C（C.1）** + 第 4 节 | 模块 D、E |
| **编码前后外部工具插件** | 编码前旁车准备、编码后 VMAF/校验 | `ParameterPanel`/`Ui` 或 `PluginSettings` → `Commands.RegisterStepProvider`（可选 `after-complete`） | 第 2 节 + **模块 A/B** + **模块 C（C.2）** + 第 4 节 | 模块 E |
| **深度替换与联动改造插件** | 替换原生控件或接管质量联动 | `ParameterPanel` + `ReplaceAnchor` / `Behaviors(ReplaceNative)` + `Resources.Claim` | 第 2 节 + **模块 B** + **模块 E** + 第 4 节 | 模块 A、C、D |

<a id="strict-order-api-choice"></a>

### 1.5 严格执行顺序的 API 选择

- **同步轻量通知** → 官方 `task.*` 事件（按全局顺序调用，但**不等待**回调内自启的后台任务）。
- **需等待异步工作且后续插件必须等它完成** → `host.Pipeline.Register` 的同一异步 `StageId`，并在 `ValueTask` 内真实 `await`（禁 `async void` / `_ = Task.Run(...)`）。
- **编码计划内的外部 EXE** → `host.Commands.RegisterStepProvider`（如“评分后删源”：评分用 `AfterNative` 步骤，删除放 `ext.task.after-complete`）。
- 插件管理器只在**同一条处理链的同一阶段**排序，不交叉重排官方 `task.completed` 与 Ext `after-complete`；不同编码任务仍可并行。

---

<a id="minimal-skeleton"></a>

## 2. 最小插件项目与入口

### 2.1 运行时组成与安装目录

```text
FFmpegFreeUI.exe                    # 宿主核心与可选桥接
FFmpegFreeUI.Ext.PluginHost.dll     # v2.4 宿主实现（放根目录，勿放进 Plugin）
FFmpegFreeUI.Ext.PluginSdk.dll      # v2.4 公共契约（放根目录，勿放进 Plugin）
Plugin\
├─ MyCompany.MyPlugin.3fui.dll      # 插件入口，必须匹配 *.3fui.dll
├─ MyCompany.MyPlugin.Dependency.dll
└─ ExtPluginManager.json            # 插件管理页自动维护的启停与顺序配置
```

- 缺少 `PluginSdk` 或 `PluginHost` 时，Ext v2 安全禁用，依赖 SDK 的插件在加载前被静默跳过。
- 桥接层接受 `2.2.0`+ 且要求 SDK 与 PluginHost 主、次版本一致（v2.4 使用 `2.4.x` SDK 搭配 `2.4.x` Host）。

### 2.2 开发环境与创建项目

v2.4 宿主运行在 **Windows 10/11、.NET 10 与 WinForms**（宿主内置 LakeUI `3.23.0`；不依赖 LakeUI 控件的插件无需引用 LakeUI）。

#### NuGet 包引用（推荐）

```powershell
dotnet new classlib -lang C# -n MyCompany.MyPlugin -f net10.0
cd MyCompany.MyPlugin
dotnet add package FFmpegFreeUI.Ext.PluginSdk --version 2.4.0
```

确认 `.csproj`（VB.NET 项目改为 `.vbproj` 并启用 `OptionExplicit`/`OptionInfer`/`OptionStrict`）：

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
                      Version="2.4.0"
                      PrivateAssets="all"
                      ExcludeAssets="runtime" />
  </ItemGroup>
</Project>
```

> `PrivateAssets="all"` + `ExcludeAssets="runtime"` 避免把 SDK 私有副本输出到插件目录，同时自动获得 XML 中文提示和 `ExtDeployFFmpegFreeUIPlugin` 一键部署目标。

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

同一 DLL 同时包含官方 `Entry` 与 `IExtFFmpegFreeUIPlugin` 时，宿主按序执行：注入官方 `SetHost_*` → `Initialize(host)` → 官方静态 `Entry()`。纯官方插件无法注册 `host.PluginSettings`，双入口插件可在 Ext 入口注册。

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
        if (host.ApiVersion < new Version(2, 4, 0))
            throw new NotSupportedException("需要 Ext Plugin API 2.4 或更高版本");

        host.Log(ExtPluginLogLevel.Information,
            $"已初始化；API={host.ApiVersion}，宿主={host.HostVersion}");
    }
}
```

### 2.4 宿主总入口 `IExtFFmpegFreeUIHost`（v2.4 全景）

| 成员 | 引入版本 | 用途 |
|---|---|---|
| `ApiVersion` / `HostVersion` | v2.2 | 宿主实际 API 版本与主程序版本字符串。 |
| `PageEntries` | **v2.4** | 主导航和参数面板一级导航的插件页面入口注册表。 |
| `EncodingQueueToolbar` | **v2.4** | 编码队列顶部工具栏控件注册表。 |
| `PluginSettings` | **v2.4** | 插件管理详情卡片中的可选插件设置页注册表（每插件最多一个）。 |
| `ParameterPanel` | v2.3 | 全部参数页与原生控件稳定锚点目录。 |
| `Commands` | v2.3 | 声明式 FFmpeg 参数与队列托管外部命令步骤。 |
| `Ui` | v2.2 | 参数页插槽/控件扩展与安全下拉选项。 |
| `Pipeline` | v2.2 | 14 阶段有序处理链。 |
| `Behaviors` | v2.2 | 原生稳定行为点扩展。 |
| `Resources` | v2.2 | 共享资源访问声明与冲突协调。 |
| `Log(level, message, exception)` | v2.2 | 写插件调试日志（任务日志用 `ReportProgress`/`ReportResult`）。 |

<a id="plugin-manager-order"></a>

### 2.5 插件管理、启用状态与全局顺序

主页面“插件管理”查看所有 `*.3fui.dll`，启停、拖放安装与 DLL 替换均在**重启后生效**（写入 `Plugin/ExtPluginManager.json`）。拖动排序对下一次调用立即生效：影响官方 `task.*` 事件、Ext 管线处理器、声明式参数/步骤提供器以及行为点各阶段内部顺序；**不会**改变页面入口、工具栏和参数页 UI 扩展的自身 `Order` 布局顺序。从未手动排序时沿用 `Order → PluginId → Id`。

---

## 3. 按需选读的能力模块

<a id="module-a-navigation"></a>

### 模块 A：导航页面、编码队列工具栏与插件设置页（v2.4 核心新增）

> **何时阅读**：想在主导航或参数导航指定位置增加完整页面、在编码队列顶部按钮旁加控件，或仅在插件管理器中提供一个设置页。
> **核心接口**：`host.PageEntries`、`host.EncodingQueueToolbar`、`host.PluginSettings`、`ExtPluginRelativePosition`。
> **与 `host.Ui` 的区别**：向现有参数页**内部**插一行控件用 `host.ParameterPanel` + `host.Ui.Register`（见模块 B）；新增**完整导航页**、**顶栏控件**或**插件设置页**才用本模块。

先枚举宿主当前实际提供的目标，再用 SDK 常量注册（不要依赖导航序号或反射私有字段）：

```csharp
foreach (var target in host.PageEntries.AvailableTargets)
    host.Log(ExtPluginLogLevel.Trace, $"{target.DisplayName} / {target.TargetId} / {target.Area}");

foreach (var target in host.EncodingQueueToolbar.AvailableTargets)
    host.Log(ExtPluginLogLevel.Trace, $"{target.DisplayName} / {target.TargetId}");
```

#### 全部稳定目标常量

| 区域 | SDK 常量 |
|---|---|
| 左侧主导航 (`MainTabList`) | `ExtFFmpegFreeUIPageTargets`: `MainStart`、`MainEncodingQueue`、`MainPrepareFiles`、`MainParameters`、`MainAgent`、`MainStudios`、`MainMediaInfo`、`MainDebugPlayer`、`MainPerformance`、`MainIntegratedTools`、`MainSettings`、`MainSupporters`、`MainPluginManager` |
| 参数面板一级导航 (`ParameterPanelTabList`) | `ExtFFmpegFreeUIPageTargets`: `ParametersOverview`、`ParametersPresets`、`ParametersOutput`、`ParametersDecoder`、`ParametersVideoEncoder`、`ParametersVideoFrame`、`ParametersVideoQuality`、`ParametersColor`、`ParametersFrameServer`、`ParametersAudio`、`ParametersTrim`、`ParametersFilterOrder`、`ParametersCustom`、`ParametersStreamControl`、`ParametersAdditional` |
| 编码队列顶栏 | `ExtFFmpegFreeUIToolbarTargets`: `EncodingQueueTaskMenu`、`EncodingQueueStart`、`EncodingQueuePause`、`EncodingQueueResume`、`EncodingQueueStop`、`EncodingQueueRemove`、`EncodingQueueReset`、`EncodingQueueLocate` |

> `ExtPluginRelativePosition.Before` / `After`：在纵向导航中表示**上方 / 下方**，在横向编码队列工具栏中表示**左侧 / 右侧**。
> **向前兼容提示**：6.5.1+ 宿主把“参数总览”和“准备文件”对调了导航区域，但常量 ID 保持不变。始终通过 `AvailableTargets` 确认目标，通过 `IExtPluginPageContext.SupportsPresetState` 判断是否支持预设状态，不要按常量名或 `Area` 硬编码假设。

<a id="page-entries"></a>

#### A.1 注册任意数量的页面入口 (`host.PageEntries`)

同一插件可重复调用 `RegisterPage` 注册多个页面（每个 `Id` 在插件内唯一）：

```csharp
if (host.PageEntries.AvailableTargets.Any(x =>
        x.TargetId == ExtFFmpegFreeUIPageTargets.MainEncodingQueue))
{
    _registrations.Add(host.PageEntries.RegisterPage(new ExtPluginPageExtension(
        id: "score-dashboard",
        targetId: ExtFFmpegFreeUIPageTargets.MainEncodingQueue,
        position: ExtPluginRelativePosition.After,
        title: "评分面板",
        createPage: context => new ScoreDashboard { Dock = DockStyle.Fill })
    {
        Order = 100
    }));
}

if (host.PageEntries.AvailableTargets.Any(x =>
        x.TargetId == ExtFFmpegFreeUIPageTargets.ParametersAudio))
{
    _registrations.Add(host.PageEntries.RegisterPage(new ExtPluginPageExtension(
        id: "audio-score-options",
        targetId: ExtFFmpegFreeUIPageTargets.ParametersAudio,
        position: ExtPluginRelativePosition.After,
        title: "音频评分",
        createPage: CreateAudioScorePage)
    {
        Order = 100
    }));
}
```

- `CreatePage` 在 UI 线程调用，每次必须返回未被占用的新 `Control`（优先 `UserControl` 或 `Panel`），宿主会设为 `DockStyle.Fill`。同一目标同侧按 `Order → PluginId → Id` 排列。
- `IExtPluginPageContext` 成员：`PluginId`、`ExtensionId`、`TargetId`、`Area`、`Position`、`PageControl`（`CreatePage` 执行期间为 `null`，返回后可在 `Cleanup` 读取）、`SupportsPresetState`、`StateJson`、`StateRestored`、`RequestParameterRefresh()`。
  - `SupportsPresetState == true`：`StateJson` 随 v6 预设保存和恢复，且与该插件的其他参数 UI 扩展共享同一份按 `PluginId` 隔离的 JSON（多页请在 JSON 中划分各自字段）。
  - `SupportsPresetState == false`：`StateJson` 仅在当前页面实例生命周期内保留，`StateRestored` 不会触发，`RequestParameterRefresh()` 为空操作。
- **个性化背景映射**：普通 WinForms 页面无需引用 LakeUI 即可正常显示（推荐设置明确不透明背景）。若页面希望自动接入 FFmpegFreeUI 的个性化背景与“超容器背景映射”，将页面底板设为 LakeUI `ModernPanel`、精确命名为 `ModernPanel1` 并设为 `DockStyle.Fill`（仅编译期引用，不得将 `LakeUI.dll` 复制到 `Plugin\`）。

<a id="encoding-queue-toolbar"></a>

#### A.2 在编码队列顶部按钮旁插入控件 (`host.EncodingQueueToolbar`)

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
                var button = new Button { AutoSize = false, Width = 96, Text = "评分报告" };
                button.Click += (_, _) => OpenScoreReport();
                return button;
            })
        {
            Order = 100
        }));
}
```

- 工厂可返回按钮、下拉框、标签或紧凑容器。宿主自动将高度统一为 `context.RecommendedHeight`、清除外边距并在插入/移除后重新居中原生按钮组；插件负责控制合理宽度（可用 `context.DeviceDpi` 计算缩放）。
- `ToolbarControl` 与 `TargetControl` 仅用于读取布局信息，不要修改或重新挂载原生控件；`ExtensionControl` 在工厂执行期间为 `null`，可在 `Cleanup` 中读取。
- 同一目标同侧按 `Order → PluginId → Id` 排列；点击回调运行在 UI 线程，耗时工作须异步执行。

<a id="plugin-settings-page"></a>

#### A.3 插件管理内设置页 (`host.PluginSettings`)

插件只需要配置页且不想占主导航时使用。注册成功后，插件管理详情卡片右上角的设置齿轮变为可点击状态：

```csharp
_registrations.Add(host.PluginSettings.RegisterPage(
    new ExtPluginSettingsPageExtension(context =>
        new MyPluginSettingsControl { Dock = DockStyle.Fill })
    {
        Cleanup = context =>
        {
            // 解除对外部对象的事件订阅；不要自行再次 Dispose PageControl。
        }
    }));
```

关键约定：
- 每个 `IExtFFmpegFreeUIPlugin.Id` **最多注册一个**设置页，重复注册会抛异常。
- 每次点击齿轮都会在 UI 线程调用 `CreatePage`，须返回新控件；返回插件详情时宿主会释放页面控件并调用 `Cleanup`。
- 宿主不替插件保存全局设置：插件应读写自己的配置文件（**不要**把全局配置写进随编码预设保存的 `StateJson`）。
- 如需透出个性化背景，直接返回名为 `ModernPanel1`（`DockStyle.Fill`）的 `ModernPanel` 或包含它的 `UserControl`；普通 WinForms 面板设置不透明背景即可。
- 释放注册句柄会使齿轮立即变灰并关闭当前打开的设置页。

---

<a id="module-b-parameters"></a>

### 模块 B：参数面板扩展、控件目录与预设状态

> **何时阅读**：需要在现有参数页内插控件、读写原生参数控件、给质量下拉框加选项，或读写随预设持久化的 `StateJson` / `PresetJson`。
> **核心接口**：`host.ParameterPanel`、`ExtPluginControlAccess`、`host.Ui`、`IExtPluginUiContext`。

<a id="b1-parameter-catalog"></a>

#### B.1 参数面板目录、任意页加控件与原生控件访问

`host.ParameterPanel` 提供 `AvailablePages`（每页含 `PageId`、`DisplayName`、`TopAnchorId`、`BottomAnchorId`）和 `AvailableControls`（每控件含 `ControlId`、`PageId`、`ControlPath`、`ControlName`、`ControlTypeName`、`AnchorId`、`ResourceId`、`ValuePropertyName`）。ID 规则由 `ExtFFmpegFreeUIParameterPanelIds` 定义，始终使用描述符的 `ResourceId`。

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

2. **装饰/修改原生控件并用 `Cleanup` 还原**：按 `PageId + ControlName` 找到描述符，声明 `host.Resources.Claim(descriptor.ResourceId, ...)` 后通过 `host.Ui.Register` 在 `descriptor.AnchorId` 上操作 `context.AnchorControl`，按 `${context.SurfaceId}:${context.ExtensionId}` 保存快照并在 `Cleanup` 中解绑事件、还原属性：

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
3. **无 LakeUI 读写控件 (`ExtPluginControlAccess`)**：在 UI 线程调用 `TryGetValue`/`TrySetValue` 或 `TryGetProperty`/`TrySetProperty`，修改会影响原生捕获的值后调用 `context.RequestParameterRefresh()`。

<a id="b2-safe-choice"></a>

#### B.2 安全下拉选项 (`RegisterChoice`)

向 `ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityMode` 添加持久语义选项（指定 `choiceId` 和 `ExtFFmpegFreeUIUiChoices` 原生回退项，配置 `ValueOverrides`、`DisabledAnchors`、`RestoreSelection`、`SelectionChanged`），由宿主维护排序、预设回退和注销清理：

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

#### B.3 6 个 v2.2 传统 UI 锚点

位于“视频参数｜质量”，继续全部兼容：`ParametersVideoQualityMode`（装饰）、`ParametersVideoQualityParameterName`（装饰）、`ParametersVideoQualityValue`（装饰）、`ParametersVideoQualityAfterGlobal`（插入）、`ParametersVideoQualityBeforeAdvanced`（插入）、`ParametersVideoQualityPageBottom`（插入）。装饰型工厂必须返回 `null`。

<a id="b4-state-json"></a>

#### B.4 `IExtPluginUiContext`、`StateJson` 与安全修改 `PresetJson`

- `IExtPluginUiContext` 提供 `PluginId`、`ExtensionId`、`AnchorId`、`SurfaceId`、`AnchorControl`、`ContainerControl`、`GetAnchorControl(anchorId)`、`StateJson`（按 `PluginId` 隔离在 v6 预设 `插件扩展数据[PluginId]` 中，默认 `{}`）、`StateRestored` 事件和 `RequestParameterRefresh()`。
- 控件工厂每次须返回新实例，恢复状态时加防重入标志，并在 `Disposed` 或 `Cleanup` 解绑 `StateRestored`：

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

- 修改完整 `PresetJson` 时使用 `JsonNode` 原地修改，保留未知字段及其他插件扩展数据：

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

> **何时阅读**：需要给 FFmpeg 追加参数（预览、模板、执行一致），或在编码前后运行独立外部程序并由编码队列托管。
> **核心接口**：`host.Commands`、`ExtPluginCommandParameterProvider`、`ExtPluginCommandStepProvider`、`ExtPluginCommandContext`。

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
- 回调必须同步、快速、幂等、无副作用；`<输入文件>`/`<输出文件>` 自动替换，宿主不自动加引号；自动申请 `ext.command.arguments` 的 `OrderedTransform` 租约。排序先按插件管理全局顺序，再按提供器 `Order → PluginId → Id`。

<a id="c2-declarative-steps"></a>

#### C.2 队列托管外部命令步骤 (`RegisterStepProvider`)

```csharp
_registrations.Add(host.Commands.RegisterStepProvider(
    new ExtPluginCommandStepProvider("prepare-sidecar", context =>
    {
        if (!FeatureEnabled(context.PluginStateJson)) return;
        context.Steps.Add(new ExtPluginCommandStep(
            "prepare", "准备旁车文件", "my-tool.exe",
            "--input \"<输入文件>\" --output \"<输出文件>.json\"")
        {
            Placement = ExtPluginCommandStepPlacement.BeforeNative, // 或 AfterNative
            WorkingDirectory = AppContext.BaseDirectory,
            IncludeInPreview = true,
            ParseFFmpegProgress = false
        });
    })));
```

- 以 `UseShellExecute = false` 直接启动（不经 `cmd`/PowerShell，不套用替代 FFmpeg 设置），由队列统一管理日志、退出码（非零即失败）、暂停/恢复/停止/取消，并继续触发 `ext.process.before-start`/`after-exit`（带 `isPluginStep`、`pluginId`、`pluginProviderId`、`pluginStepId` 属性）。自动申请 `ext.command.plan` 的 `OrderedTransform` 租约。

---

<a id="module-d-pipeline"></a>

### 模块 D：任务处理链、进度结果与并发控制

> **何时阅读**：需要在 14 个任务生命周期阶段执行逻辑、异步探测媒体、做代码级成功后处理或清理按 `TaskId` 隔离的缓存。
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

> 同步阶段（`preset.*`、`queue.*`、`command.*`）必须返回已完成的 `ValueTask`，禁止异步等待或同步阻塞 I/O。VB.NET 异步回调需用 `New ValueTask(Task)` 适配器包装。

#### D.2 上下文、进度结果、后处理示例与并发安全

- `ExtPluginPipelineContext` 字段：`StageId`、`PresetJson`、`InputPath`、`OutputPath`、`CommandLine`、`ProcessFileName`、`TaskId`、`SurfaceId`、`PhaseName`、`IsPreview`、`ExitCode`、`TaskStatus`（只读）、`Properties`（含 `taskName`、`stepCount`、`stepIndex`、`stepNumber`、`isFinalStep`、`commandStage`、`isPluginStep`、`pluginId`、`pluginProviderId`、`pluginStepId`、`elapsedMilliseconds`）。
- 进度与结构化结果：`context.ReportProgress(msg, fraction?)` 与 `context.ReportResult(key, value, displayName?, unit?)`（按 `PluginId + key` 隔离写入任务日志与摘要）：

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

- 顺序与并发：同一任务同一阶段按**插件管理全局顺序 → `Order` → `PluginId` → `HandlerId`** 串行 `await` 且失败即停；**不同任务可并行**，务必用 `ConcurrentDictionary<string, TaskState>` 以 `TaskId` 隔离并在 `after-finish` 清理；操作 UI 控件使用 `InvokeRequired`/`BeginInvoke`。

---

<a id="module-e-behaviors"></a>

### 模块 E：原生行为点、UI 替换与资源冲突协调

> **何时阅读**：需要调整或独占替换质量模式联动、替换原生参数控件，或通过 `AnchorControl` 直接改写原生控件。
> **核心接口**：`host.Behaviors`、`host.Resources`、`ExtPluginUiExtensionMode.ReplaceAnchor`。

- **行为点 (`host.Behaviors`)**：固定 `BeforeNative → 原生 / 唯一 ReplaceNative → AfterNative`。公开点：`ExtFFmpegFreeUIBehaviors.ParametersVideoQualityModeChanged`（属性：`selectedChoiceId`、`nativeChoiceId`、`parameterName`、`qualityValue`）。
- **替换原生 UI (`ReplaceAnchor`)**：仅用于装饰型控件锚点，必须同时指定对应 `ResourceId` 与 `ExtPluginResourceAccess.Exclusive`。
- **资源租约 (`host.Resources`)**：`Observe`（共存）/ `OrderedTransform`（有序共存，与独占冲突）/ `Exclusive`（与非只读均冲突）。冲突在加载期报告双方插件与声明 ID。v2.4 共 9 个稳定资源常量（`ExtFFmpegFreeUIPluginResources`）及动态控件资源 `ext.parameters.control-resource.*`。

---

<a id="build-deploy"></a>

## 4. 构建、一键部署与调试

1. **构建与一键部署**（完全退出宿主后执行）：
   ```powershell
   $env:EXT_FFMPEGFREEUI_INSTALL_DIR = "D:\Apps\FFmpegFreeUI-API-Extended-Edition"
   dotnet build .\MyCompany.MyPlugin.csproj -c Debug -t:ExtDeployFFmpegFreeUIPlugin
   ```
   也可用 `-p:ExtFFmpegFreeUIInstallDir="..."` 按次指定目录，或手动将 `*.3fui.dll` 及插件独有依赖复制到 `Plugin\`（或拖放至插件管理页）后重启。
2. **调试**：IDE 启动程序指向 `FFmpegFreeUI.exe`，在 `Initialize`、页面/工具栏/设置页工厂、命令提供器与管线回调打断点。`host.Log` 输出在调试器“输出”窗口。
3. **发布说明自查**：注明最低 API 版本（`v2.4`）、依赖与许可证、是否联网/启动外部进程及临时文件策略。

---

<a id="reference"></a>

## 5. 常见问题与公共类型索引

### 5.1 常见问题速查

- **如何把完整页面放在主导航或参数面板指定位置**：用 `host.PageEntries.RegisterPage` + `ExtFFmpegFreeUIPageTargets` + `Before`/`After`。普通追加到左侧插件区域末尾时，仍优先用官方 `SetHost_AddCustomWinformPanel` / `SetHost_AddCustomWpfPanel`。
- **如何在编码队列顶部按钮旁加控件**：用 `host.EncodingQueueToolbar.RegisterControl` + `ExtFFmpegFreeUIToolbarTargets`，`Before`/`After` 表示左/右；控制好宽度，勿阻塞 UI 线程。
- **只有设置页，怎么避免占主导航**：用 `host.PluginSettings.RegisterPage`；每插件限 1 个，关闭设置页时控件释放，全局配置自行持久化。
- **插件参数没出现在预览或命令模板**：状态写 `StateJson` → 调 `RequestParameterRefresh()` → 用 `RegisterParameterProvider` 输出；“完全自己写”模板加 `<ext:...>` 标记。
- **同步阶段报错 / `command.*` 频繁触发 / 插件开关不热卸载 / 官方与 Ext 阶段不能混合排序**：见第 2.5 节与模块 C、D 的规则说明。

### 5.2 v2.4 公共类型索引

| 分类 | 类型（命名空间 `FFmpegFreeUI.Ext.PluginSdk`） | 用途 | 详见 |
|---|---|---|---|
| 入口与宿主 | `IExtFFmpegFreeUIPlugin`、`IExtFFmpegFreeUIHost`、`ExtPluginLogLevel`、`ExtFFmpegFreeUIPluginApi`（`2.4.0`） | 插件入口、宿主总入口与日志。 | [第 2 节](#minimal-skeleton) |
| 页面入口 (**v2.4**) | `IExtPluginPageEntryRegistry`、`ExtPluginPageExtension`、`IExtPluginPageContext`、`ExtPluginPageTargetDescriptor`、`ExtFFmpegFreeUIPageTargets`、`ExtPluginPageEntryArea`、`ExtPluginRelativePosition` | 主导航与参数导航相对插入页面。 | [模块 A · A.1](#page-entries) |
| 队列工具栏 (**v2.4**) | `IExtPluginEncodingQueueToolbarRegistry`、`ExtPluginToolbarControlExtension`、`IExtPluginToolbarContext`、`ExtPluginToolbarTargetDescriptor`、`ExtFFmpegFreeUIToolbarTargets` | 编码队列顶部按钮左右插入控件。 | [模块 A · A.2](#encoding-queue-toolbar) |
| 插件设置页 (**v2.4**) | `IExtPluginSettingsRegistry`、`ExtPluginSettingsPageExtension`、`IExtPluginSettingsPageContext` | 插件管理详情卡片中的可选设置页。 | [模块 A · A.3](#plugin-settings-page) |
| 参数目录与 UI | `IExtPluginParameterPanelCatalog`、`ExtPluginParameterPageDescriptor`、`ExtPluginParameterControlDescriptor`、`ExtFFmpegFreeUIParameterPanelIds`、`ExtPluginControlAccess`、`IExtPluginUiRegistry`、`ExtPluginUiExtension`、`ExtPluginUiExtensionMode`、`IExtPluginUiContext`、`ExtPluginUiChoiceExtension`、`IExtPluginUiChoiceContext`、`ExtFFmpegFreeUIUiAnchors`、`ExtFFmpegFreeUIUiChoiceAnchors`、`ExtFFmpegFreeUIUiChoices` | 全部参数页/控件发现、插槽、装饰/清理与安全下拉选项。 | [模块 B](#module-b-parameters) |
| 声明式命令 | `IExtPluginCommandRegistry`、`ExtPluginCommandParameterProvider`、`ExtPluginCommandParameterCallback`、`ExtPluginCommandStepProvider`、`ExtPluginCommandStepCallback`、`ExtPluginCommandContext`、`ExtPluginCommandArgument`、`ExtPluginCommandArgumentPosition`、`ExtPluginCommandStep`、`ExtPluginCommandStepPlacement`、`ExtFFmpegFreeUICommandPlaceholders` | 声明式 FFmpeg 参数与队列托管外部步骤。 | [模块 C](#module-c-commands) |
| 处理链 | `IExtPluginPipelineRegistry`、`ExtPluginPipelineHandler`、`ExtPluginPipelineCallback`、`ExtPluginPipelineContext`、`ExtPluginPipelineProgress`、`ExtPluginTaskResult`、`ExtPluginTaskStatus`、`ExtFFmpegFreeUIPipelineStages` | 14 阶段处理链、进度、结果与状态枚举。 | [模块 D](#module-d-pipeline) |
| 行为与资源 | `IExtPluginBehaviorRegistry`、`ExtPluginBehaviorHandler`、`ExtPluginBehaviorPhase`、`ExtPluginBehaviorCallback`、`ExtPluginBehaviorContext`、`ExtFFmpegFreeUIBehaviors`、`IExtPluginResourceRegistry`、`ExtPluginResourceClaim`、`ExtPluginResourceAccess`、`ExtFFmpegFreeUIPluginResources` | 原生行为点与共享资源冲突协调。 | [模块 E](#module-e-behaviors) |
