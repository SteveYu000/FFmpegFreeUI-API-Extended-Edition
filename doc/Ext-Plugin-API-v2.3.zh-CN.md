# FFmpegFreeUI Ext Plugin API v2.3 插件开发指南

> **适用范围**：Ext Plugin API `2.3.0` · 对应宿主 `v6.1.39-ext.1+v2.3` ～ `v6.1.39-ext.2+v2.3`（.NET 10 / WinForms / 宿主内置 LakeUI 3.23.0） · `AssemblyVersion = 2.0.0.0`（编译产物可向后兼容运行在 v2.3～v2.6 宿主）。
>
> **返回版本总览**：[Ext Plugin API v2 全版本导航](Ext-Plugin-API-v2.zh-CN.md) · **参考示例**：[C# 综合示例](../Samples/FFmpegFreeUI.Ext.PluginApi.Sample/README.md) · [VB.NET v2.2 基线示例](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/README.md)
>
> **相对 v2.2 的新增能力**：
> 1. **参数面板目录 (`host.ParameterPanel`)**：枚举全部参数页与原生控件，任意参数页顶/底部插入控件，提供不依赖 LakeUI 的 `ExtPluginControlAccess` 和 `ExtPluginUiExtension.Cleanup` 清理回调。
> 2. **声明式命令 (`host.Commands`)**：统一进入预览/模板/实际执行的 FFmpeg 参数提供器（含 `<ext:*>` 占位符），以及由编码队列统一托管日志、退出码、暂停和取消的外部命令步骤。
> 3. **插件管理页与全局顺序**：可视化查看插件、拖放安装、启停（重启生效）与拖拽调整同阶段全局执行顺序（`Plugin/ExtPluginManager.json`）。
> 4. **NuGet 与一键部署**：SDK 发布至 NuGet.org (`2.3.0`)，内置 `ExtDeployFFmpegFreeUIPlugin` MSBuild 目标。

## 快速目录

- **基础必读**
  - [1. 接口选型与架构概览](#quick-selection)（官方与 Ext 分工 · 按需求选型 · 数据流 · 常见组合 · 严格顺序选择）
  - [2. 最小插件项目与入口](#minimal-skeleton)（目录与组件 · 环境与 NuGet/源码创建 · 入口与双入口 · 宿主总入口 · 插件管理与顺序）
- **按需选读（能力模块）**
  - [模块 A：参数面板扩展、控件目录与预设状态](#module-b-parameters)（全部参数页/控件 · `Cleanup` · 安全下拉项 · 传统 6 锚点 · `StateJson`/`PresetJson`）
  - [模块 B：声明式 FFmpeg 参数与队列托管外部步骤](#module-c-commands)（`RegisterParameterProvider` · `<ext:*>` 模板 · `RegisterStepProvider`）
  - [模块 C：任务处理链、进度结果与并发](#module-d-pipeline)（14 个阶段 · 上下文 · 成功后处理 · 取消与线程安全）
  - [模块 D：原生行为点、UI 替换与冲突协调](#module-e-behaviors)（`Behaviors` · `ReplaceAnchor` · `Resources` 租约）
- **部署与参考**
  - [4. 构建、一键部署与调试](#build-deploy)
  - [5. 常见问题与公共类型索引](#reference)

---

<a id="quick-selection"></a>

## 1. 接口选型与架构概览

### 1.1 官方 API 与 Ext v2.3 API 的分工

| 功能需求 | 应选用 | 说明 |
|---|---|---|
| 在主窗口最左侧追加独立 WinForms / WPF 页面 | **官方 API** (`SetHost_AddCustomWinformPanel` / `SetHost_AddCustomWpfPanel`) | v2.3 尚无自定义导航位置接口，独立页直接使用官方接口。 |
| 主动向编码队列入队、媒体流选择器、轻量同步队列通知 | **官方 API** (`SetHost_AddMissionToQueue*` / `SetHost_MediaStreamVisualSelector` / `SetHost_SubscribeQueueEvents`) | 官方已原生覆盖。 |
| 给任意参数页加控件、读写原生控件、安全扩充质量下拉框 | **Ext v2.3** (`host.ParameterPanel` + `host.Ui`) | 带稳定锚点、资源租约、`Cleanup` 清理和 `StateJson` 预设持久化。 |
| 追加 FFmpeg 参数且预览/模板/执行一致，或执行编码前/后外部 EXE | **Ext v2.3** (`host.Commands`) | 无需手拼命令行或自管进程树，预览、暂停、取消与日志由宿主统一管理。 |
| 严格异步顺序、任务准备探测、取消令牌、进度与结构化结果 | **Ext v2.3** (`host.Pipeline`) | 同阶段严格串行 `await`，与插件管理页顺序联动。 |
| 改写原生质量联动或独占替换控件 | **Ext v2.3** (`host.Behaviors` / `host.Resources`) | 加载期冲突拦截与注销回滚。 |

### 1.2 按需求选择接口

| 功能需求 | 首选接口 / 成员 | 参考章节 |
|---|---|---|
| 在音频、视频编码器等**任意参数页**顶部或底部加控件 | `host.ParameterPanel.AvailablePages` + `host.Ui.Register` | [模块 A · A.1](#a1-parameter-catalog) |
| 查找、读取或修改任意原生参数控件（不依赖 LakeUI） | `host.ParameterPanel.AvailableControls` + `ExtPluginControlAccess` + `Cleanup` | [模块 A · A.1](#a1-parameter-catalog) |
| 给原生质量下拉框增加安全选项 | `host.Ui.RegisterChoice` | [模块 A · A.2](#a2-safe-choice) |
| 在视频质量页传统 6 锚点插入或装饰 | `host.Ui.Register` + `ExtFFmpegFreeUIUiAnchors` | [模块 A · A.3](#a3-legacy-anchors) |
| 把插件控件状态随 v6 预设保存并恢复 | `IExtPluginUiContext.StateJson` / `StateRestored` | [模块 A · A.4～A.5](#a4-state-json) |
| 给 FFmpeg 追加参数，且参数预览/模板/执行完全一致 | `host.Commands.RegisterParameterProvider` | [模块 B · B.1](#b1-declarative-args) |
| 在编码前或编码后运行外部 EXE（如探测、VMAF、旁车工具）并由队列统一管理 | `host.Commands.RegisterStepProvider`（`BeforeNative` / `AfterNative`） | [模块 B · B.2](#b2-declarative-steps) |
| 在入队、准备、进程启停、完成、失败、结束时执行自定义逻辑 | `host.Pipeline.Register` | [模块 C](#module-d-pipeline) |
| 编码成功后用 C#/VB 异步算校验和或自定义后处理并上报结果 | `ext.task.after-complete` + `ReportProgress` / `ReportResult` | [模块 C · C.5](#c5-post-processing) |
| 多个插件必须“前一个真正完成，后一个才开始” | 同一 Ext 异步阶段或 `RegisterStepProvider` + 插件管理排序 | [1.5 严格顺序选择](#strict-order-api-choice) & [2.5 插件管理](#plugin-manager-order) |
| 修改原生质量模式联动，或独占替换原生控件 | `host.Behaviors.Register` / `ReplaceAnchor` + `host.Resources.Claim` | [模块 D](#module-e-behaviors) |

> **v2.3 能力范围**：若需要自定义主导航/参数导航页面位置、编码队列顶栏按钮或插件管理内设置页，请参阅 [v2.4](Ext-Plugin-API-v2.4.zh-CN.md)；需要统一预设总览行请参阅 [v2.5](Ext-Plugin-API-v2.5.zh-CN.md)；需要队列右键菜单与 `plugin-metadata.json` 请参阅 [v2.6](Ext-Plugin-API-v2.6.zh-CN.md)。

### 1.3 系统架构与数据流

```text
FFmpegFreeUI 宿主（含“插件管理”全局启停与排序）
 └─ Plugin\*.3fui.dll → IExtFFmpegFreeUIPlugin.Initialize(host)
     │
     ├─ [参数面板与状态层] host.ParameterPanel + host.Ui
     │     发现任意页面/控件 -> 插入控件/安全选项 -> 读写按 PluginId 隔离的 StateJson
     │
     ├─ [声明式命令计划层] host.Commands（v2.3 新增，推荐优先使用）
     │     纯函数读取 PluginStateJson / PresetJson：
     │     ├─ RegisterParameterProvider -> 参数预览 + 命令模板 + 实际 FFmpeg 命令三处一致
     │     └─ RegisterStepProvider      -> BeforeNative / AfterNative 外部进程交给队列统一执行
     │
     ├─ [任务处理链层] host.Pipeline（14 阶段，按插件管理顺序 → Order 串行执行）
     │     预设(同步) -> 入队(同步) -> 任务准备(异步) -> 命令构建(同步，包围声明式参数)
     │     -> 进程启停(异步，含插件步骤) -> 成功后处理(异步) -> 终态清理(异步)
     │
     └─ [行为与冲突层] host.Behaviors + host.Resources（含动态控件与命令计划资源租约）
```

### 1.4 常见插件结构组合

| 插件类型 | 典型场景 | 数据流与接口组合 | 必读章节 | 可略过 |
|---|---|---|---|---|
| **声明式参数扩展插件** | 给任意参数页加开关/输入框，自动附加 FFmpeg 参数 | `ParameterPanel` + `Ui.Register` → `StateJson` → `Commands.RegisterParameterProvider` | 第 2 节 + **模块 A** + **模块 B（B.1）** + 第 4 节 | 模块 C、模块 D |
| **外部工具前后处理插件** | 编码前预处理、编码后执行 VMAF/校验 EXE | `ParameterPanel`/`Ui` → `StateJson` → `Commands.RegisterStepProvider`（可选配合 `after-complete` 上报结果） | 第 2 节 + **模块 A（A.1/A.4）** + **模块 B（B.2）** + 第 4 节 | 模块 D |
| **动态探测与自动调参插件** | 启动任务前通过异步探测决定编码参数 | `Ui` → `StateJson` → `Pipeline(task.before-prepare)` 修改 `PresetJson` | 第 2 节 + **模块 A** + **模块 C** + 第 4 节 | 模块 B、模块 D |
| **深度替换与控件改造插件** | 改造原生控件或接管质量联动 | `ParameterPanel` + `Ui(ReplaceAnchor)` / `Behaviors(ReplaceNative)` + `Resources.Claim` | 第 2 节 + **模块 A** + **模块 D** + 第 4 节 | 模块 B、模块 C |

<a id="strict-order-api-choice"></a>

### 1.5 对执行顺序要求严格时如何选择 API

**直接结论：严格顺序的任务处理优先使用 Ext API；官方 API 继续用于普通独立页面和轻量通知。**

| 场景 | 优先选择 | 宿主保证 |
|---|---|---|
| 仅在 `task.completed` 后同步写日志/更新页面 | 官方 `task.*` 事件 | 按插件全局顺序依次调用；**不会等待**回调内自行启动的后台任务。 |
| 需异步等待文件/网络/计算，且后续插件必须等它完成 | `host.Pipeline.Register` 的同一异步 `StageId` | 对同一任务按全局顺序逐个 `await`，上一个成功返回才进入下一个。 |
| 运行 VMAF、校验等外部 EXE 作为编码计划一部分 | `host.Commands.RegisterStepProvider` | 逐步执行并等待进程退出，统一托管日志、退出码、暂停和取消。 |
| 修改原生行为的前后关系 | `host.Behaviors.Register` | 先保持 `BeforeNative → ReplaceNative → AfterNative`，阶段内按全局顺序与 `Order`。 |

关键约束：① 插件管理器不会把官方 `task.completed` 与 Ext `ext.task.after-complete` 交叉重排，依赖双方须在**同一条链的同一阶段**；② Ext 回调必须返回代表真实工作的 `ValueTask`，禁止 `async void` 或 `_ = Task.Run(...)` 提前返回；③ 顺序保证仅限“同一任务、同一阶段”，多任务仍可并行（独占全局外部资源请自行用 `SemaphoreSlim`）。

> 例：“评分完成后才删除源文件”：若评分是外部程序，最佳实践是把评分注册为 `AfterNative` 命令步骤，删除放进 `ext.task.after-complete`（评分失败则任务转错，不会触发删除）；若两者都是管线回调，则都注册到 `ext.task.after-complete` 并在插件管理中把评分排在删除之前。

---

<a id="minimal-skeleton"></a>

## 2. 最小插件项目与入口

### 2.1 运行时组成与安装目录

| 组件 | 作用 | 放置位置 |
|---|---|---|
| `FFmpegFreeUI.exe` | 宿主核心；保留可选桥接逻辑 | 程序根目录 |
| `FFmpegFreeUI.Ext.PluginHost.dll` | v2.3 宿主实现 | 程序根目录 |
| `FFmpegFreeUI.Ext.PluginSdk.dll` | 公共契约程序集 | 程序根目录 |

```text
FFmpegFreeUI.exe
FFmpegFreeUI.Ext.PluginHost.dll
FFmpegFreeUI.Ext.PluginSdk.dll
Plugin\
├─ MyCompany.MyPlugin.3fui.dll
├─ MyCompany.MyPlugin.Dependency.dll
└─ ExtPluginManager.json          # 插件管理页自动生成的启停与顺序配置
```

运行时规则：
- 只发现 `Plugin\*.3fui.dll`；不要把 `PluginHost`、`PluginSdk`、LakeUI 或宿主依赖放进 `Plugin\`。
- 缺少 `PluginSdk` 或 `PluginHost` 时，Ext v2 安全禁用，依赖 SDK 的插件在加载前被静默跳过。
- 桥接层接受 `2.2.0` 或更高的 `2.x`，且要求 SDK 与 PluginHost 主、次版本一致（v2.3 宿主配 `2.3.x` SDK + `2.3.x` Host）。

### 2.2 开发环境与创建项目

v2.3 宿主运行在 **Windows 10/11、.NET 10 与 WinForms**（宿主内部通过 NuGet 使用 LakeUI `3.23.0`，独立插件无需引用 LakeUI）。先确认机器安装了 `.NET 10 SDK`：

```powershell
dotnet --list-sdks
```

#### 方式一：NuGet.org 包引用（推荐，自动带中文 XML 文档与一键部署目标）

```powershell
dotnet new classlib -lang C# -n MyCompany.MyPlugin -f net10.0
cd MyCompany.MyPlugin
dotnet add package FFmpegFreeUI.Ext.PluginSdk --version 2.3.0
```

确认 `.csproj`（VB.NET 项目改为 `.vbproj` 并开启 `OptionExplicit`/`OptionInfer`/`OptionStrict`）：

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
                      Version="2.3.0"
                      PrivateAssets="all"
                      ExcludeAssets="runtime" />
  </ItemGroup>
</Project>
```

- `PrivateAssets="all"` 防止 SDK 继续传递；`ExcludeAssets="runtime"` 防止把 SDK 私有副本复制到插件输出。
- NuGet 包通过 `buildTransitive` 自动导入 `ExtDeployFFmpegFreeUIPlugin` 一键部署目标，无需手写 `<Import>`。

#### 方式二：源码联调 / 离线文件引用

SDK 产出三个开发文件：`FFmpegFreeUI.Ext.PluginSdk.dll`、`FFmpegFreeUI.Ext.PluginSdk.xml`（编辑器中文提示）和 `FFmpegFreeUI.Ext.PluginSdk.Deploy.targets`。使用项目引用或离线 DLL 时需手动设置 `<Private>false</Private>` 并显式导入部署目标：

```xml
<!-- 源码联调 -->
<ItemGroup>
  <ProjectReference Include="..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.csproj">
    <Private>false</Private>
  </ProjectReference>
</ItemGroup>
<Import Project="..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />

<!-- 或离线 DLL 引用（将 .xml 放于同目录）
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

入口类须实现 `IExtFFmpegFreeUIPlugin`、非抽象、提供公共无参构造函数，并返回非空且全局唯一的 `Id`。同一 DLL 同时包含官方 `Entry` 与 Ext 入口时，宿主先注入官方 `SetHost_*` 回调 → 再调用 Ext `Initialize(host)` → 最后调用官方静态 `Entry()`。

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
        if (host.ApiVersion < new Version(2, 3, 0))
            throw new NotSupportedException("需要 Ext Plugin API 2.3 或更高版本");

        host.Log(ExtPluginLogLevel.Information,
            $"已初始化；API={host.ApiVersion}，宿主={host.HostVersion}");
    }
}
```

VB.NET 入口结构与 [v2.2 指南](Ext-Plugin-API-v2.2.zh-CN.md#minimal-skeleton) 相同，只需将版本检查调整为 `New Version(2, 3, 0)`。`Initialize` 仅做轻量注册，返回的 `IDisposable` 句柄由宿主自动跟踪释放。

### 2.4 宿主总入口 `IExtFFmpegFreeUIHost`（v2.3 全景）

v2.3 直接在统一的 `IExtFFmpegFreeUIHost` 上追加成员，无需转换接口类型：

| 成员 | 引入版本 | 用途 |
|---|---|---|
| `ApiVersion` / `HostVersion` | v2.2 | 检查实际 API 版本与宿主版本字符串。 |
| `ParameterPanel` | **v2.3** | 枚举全部参数页与原生控件描述符（稳定锚点、资源 ID、默认值属性）。 |
| `Commands` | **v2.3** | 注册声明式 FFmpeg 参数提供器与外部命令步骤提供器。 |
| `Ui` | v2.2 | 在任意参数页插槽/控件锚点注册扩展，或注册安全下拉选项。 |
| `Pipeline` | v2.2 | 注册 14 个生命周期阶段的有序处理器。 |
| `Behaviors` | v2.2 | 在原生行为点前后插桩或独占替换。 |
| `Resources` | v2.2 | 声明共享资源访问意图并拦截加载期冲突。 |
| `Log(level, message, exception)` | v2.2 | 写插件调试日志（任务日志使用管线上下文的 `ReportProgress`/`ReportResult`）。 |

<a id="plugin-manager-order"></a>

### 2.5 插件管理、启用状态与全局顺序

主页面的“插件管理”列出 `Plugin\` 中全部 `*.3fui.dll`（含启用状态、官方/Ext/双接口类型、程序集版本、SDK 引用版本、保守推断的最低 Ext API 版本、加载状态与错误）。

- **重启生效，无热卸载**：由于官方插件无统一卸载协议且程序集无法从默认上下文安全移除，启用/禁用、拖放安装与 DLL 替换均写入 `Plugin/ExtPluginManager.json`，**重启宿主后生效**。
- **全局顺序立即生效**：拖动列表或上下移可设置插件优先级，对下一次调用立即生效：
  - 官方 `task.*` 事件：按插件全局顺序调用；
  - Ext 管线处理器、声明式参数与步骤提供器：先按**插件全局顺序**，再按各自 `Order → PluginId → Id`；
  - 行为点：先保持 `BeforeNative → ReplaceNative → AfterNative`，阶段内按全局顺序与 `Order`；
  - UI 扩展：仍按锚点内自身 `Order` 排列，不受全局列表顺序影响。
- **未排序兼容**：从未在管理页手动排序时，所有插件全局优先级相同，保持旧版 `Order → PluginId → Id` 规则。

---

## 3. 按需选读的能力模块

<a id="module-b-parameters"></a>

### 模块 A：参数面板扩展、控件目录与预设状态

> **何时阅读**：需要给任意参数页加控件、读写原生控件、给质量下拉框加选项，或读写随预设保存的 `StateJson` / `PresetJson`。
> **核心接口**：`host.ParameterPanel`、`ExtPluginControlAccess`、`host.Ui`、`IExtPluginUiContext`。

<a id="a1-parameter-catalog"></a>

#### A.1 v2.3 参数面板目录、任意页加控件与读写原生控件

`host.ParameterPanel` 提供两个只读快照：
- `AvailablePages`：收录主参数页、内嵌子页及已实例化的画面参数弹窗（如 `overview`、`presets`、`output`、`decoder`、`video-encoder`、`video-frame`、`video-quality`、`color`、`frame-server`、`audio`、`trim`、`filter-order`、`custom*`、`stream-control`、`additional`、`metadata`、`chapters`、`attachments`、`video-frame-*`；始终枚举，不要硬编码穷举），每项提供 `PageId`、`DisplayName`、`TopAnchorId`、`BottomAnchorId`。
- `AvailableControls`：提供 `ControlId`、`PageId`、`ControlPath`、`ControlName`（设计器名）、`ControlTypeName`、`AnchorId`、`ResourceId`、`ValuePropertyName`。

ID 规则由 `ExtFFmpegFreeUIParameterPanelIds` 定义：`ext.parameters.page.{pageId}.top` / `.bottom`、`ext.parameters.control.{pageId}.{escaped-path}`、`ext.parameters.control-resource.*`（存在传统别名时会返回传统资源 ID，**始终使用描述符提供的 `ResourceId`**）。

**1）在任意参数页顶部或底部插入控件：**

```csharp
var audioPage = host.ParameterPanel.AvailablePages
    .FirstOrDefault(x => x.PageId == "audio");
if (audioPage is not null)
{
    _registrations.Add(host.Ui.Register(new ExtPluginUiExtension(
        "my-audio-options", audioPage.TopAnchorId, context =>
            new FlowLayoutPanel
            {
                AutoSize = true,
                Controls = { new CheckBox { AutoSize = true, Text = "启用插件参数" } }
            })));
}
```

**2）装饰/修改任意原生控件，并用 v2.3 `Cleanup` 还原：**

目录只负责发现，取得每个面板实例中的真实控件仍统一通过 `host.Ui.Register(...)`：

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
            return null; // 装饰型必须返回 null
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

**3）不引用 LakeUI 读写控件属性（`ExtPluginControlAccess`）：**

`TryGetValue` / `TrySetValue` 按默认语义属性读写（`Checked` / `Value` / `Text` / `SelectedIndex`），`TryGetProperty` / `TrySetProperty` 支持任意公开属性及常见类型转换。调用方必须在控件所属 UI 线程；改动会影响原生预设捕获时应调用 `context.RequestParameterRefresh()`。

<a id="a2-safe-choice"></a>

#### A.2 向原生下拉框添加安全选项 (`RegisterChoice`)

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

- `choiceId` 必须全局唯一且发布后稳定；`nativeFallbackChoiceId` 取自 `ExtFFmpegFreeUIUiChoices`（`None`/`Crf`/`Vbr`/`Cqp`/`Cbr`/`Tpe`）；不要直接修改原生 `Items` 或依赖 `SelectedIndex`。
- 同一锚点插件选项按 `Order → PluginId → ExtensionId` 排序，离开选项时宿主自动恢复 `DisabledAnchors`。

<a id="a3-legacy-anchors"></a>

#### A.3 6 个 v2.2 传统 UI 锚点（完全兼容）

位于“参数面板 → 视频参数｜质量”，`host.Ui.AvailableAnchors` 同时包含这 6 个传统锚点与 v2.3 动态目录锚点：

| `ExtFFmpegFreeUIUiAnchors` 常量 / ID | 类型 | 说明 |
|---|---|---|
| `ParametersVideoQualityMode` / `ext.parameters.video.quality.mode` | 装饰型 | 全局质量控制方式下拉框；加选项用 `RegisterChoice`。 |
| `ParametersVideoQualityParameterName` / `ext.parameters.video.quality.parameter-name` | 装饰型 | 质量参数名控件。 |
| `ParametersVideoQualityValue` / `ext.parameters.video.quality.value` | 装饰型 | 质量值输入框。 |
| `ParametersVideoQualityAfterGlobal` / `ext.parameters.video.quality.global.after` | 插入型 | 全局质量控制行之后。 |
| `ParametersVideoQualityBeforeAdvanced` / `ext.parameters.video.quality.advanced.before` | 插入型 | 比特率之后、进阶质量之前。 |
| `ParametersVideoQualityPageBottom` / `ext.parameters.video.quality.page.bottom` | 插入型 | 进阶参数编辑区域之前的公开插槽。 |

<a id="a4-state-json"></a>

#### A.4 `IExtPluginUiContext` 与 `StateJson` 状态持久化

`IExtPluginUiContext` 提供：`PluginId`、`ExtensionId`、`AnchorId`、`SurfaceId`、`AnchorControl`（直接改前须声明租约并在 `Cleanup` 还原）、`ContainerControl`、`GetAnchorControl(anchorId)`、`StateJson`（按 `PluginId` 隔离，默认 `{}`，非法 JSON 抛错）、`StateRestored` 事件和 `RequestParameterRefresh()`。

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

#### A.5 安全修改完整 `PresetJson`

插件状态存储在完整 v6 预设的 `插件扩展数据[PluginId]` 中。修改原生预设字段时用 `JsonNode` 原地编辑以保留未知字段及其他插件数据：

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

### 模块 B：声明式 FFmpeg 参数与队列托管外部步骤

> **何时阅读**：需要给 FFmpeg 追加参数（且希望参数预览、命令模板、实际执行三处一致），或者需要在编码前/后运行外部 EXE 并交给队列统一管理。
> **核心接口**：`host.Commands`、`ExtPluginCommandParameterProvider`、`ExtPluginCommandStepProvider`、`ExtPluginCommandContext`。

<a id="b1-declarative-args"></a>

#### B.1 声明式 FFmpeg 参数 (`RegisterParameterProvider`)

能表达为 FFmpeg 参数的扩展优先使用本接口，不要手拼或正则解析整段 `CommandLine`：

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
            {
                Order = 100,
                Description = "写入插件标记"
            });
        }
    })
    {
        Order = 100
    }));
```

| `ExtPluginCommandArgumentPosition` | 插入位置 | “完全自己写”模板标记 (`ExtFFmpegFreeUICommandPlaceholders`) |
|---|---|---|
| `Global` | `-hide_banner` 之前（仅全局选项） | `<ext:global>` |
| `BeforeInput` | 原生输入选项后、主输入 `-i` 前 | `<ext:before-input>` |
| `AfterInput` | 全部输入后、输出选项前 | `<ext:after-input>` |
| `BeforeOutput` | 原生输出选项后、输出目标前 | `<ext:before-output>` |
| `AfterOutput` | 输出目标之后 | `<ext:after-output>` |

要点：
- **三处一致**：参数总览、命令模板、队列快照和实际执行都调用同一提供器；宿主自动申请 `ext.command.arguments` 的 `OrderedTransform` 租约。
- **纯计算、同步、幂等**：回调会因预览、预设切换、重建和二次编码频繁触发，禁止启动进程、联网或生成临时文件。
- **通配与转义**：`Text` 中的 `<输入文件>` / `<输出文件>` 按宿主通配规则替换；宿主**不会自动加引号**，插件负责合法转义。
- **排序**：先按插件管理器全局顺序，再按提供器 `Order → PluginId → ProviderId`；同提供器内按参数 `Order`。
- **与旧 `command.*` 协作**：`ext.command.before-build` 先运行 → 声明式参数加入 → `ext.command.after-build` 最后运行。“完全自己写”旧模板缺少 `<ext:*>` 标记时宿主按位置推断兼容，新模板建议显式写出标记。

<a id="b2-declarative-steps"></a>

#### B.2 队列托管外部命令步骤 (`RegisterStepProvider`)

需要在编码前或编码后执行独立程序时，声明为步骤交给队列统一托管，不要在预览或命令回调里 `Process.Start`：

```csharp
_registrations.Add(host.Commands.RegisterStepProvider(
    new ExtPluginCommandStepProvider("prepare-sidecar", context =>
    {
        if (!FeatureEnabled(context.PluginStateJson)) return;
        context.Steps.Add(new ExtPluginCommandStep(
            "prepare", "准备插件旁车文件", "my-tool.exe",
            "--input \"<输入文件>\" --output \"<输出文件>.json\"")
        {
            Placement = ExtPluginCommandStepPlacement.BeforeNative,
            WorkingDirectory = AppContext.BaseDirectory,
            IncludeInPreview = true,
            ParseFFmpegProgress = false
        });
    })));
```

- **身份与位置**：身份为 `PluginId + ProviderId + StepId`（同回调内 `Id` 非空且唯一）；`BeforeNative` 在全部原生步骤前执行，`AfterNative` 在全部原生步骤后执行。需要 ffprobe 探测掐头去尾总时长时，宿主先单独探测再重建计划，避免前置插件步骤执行两次。
- **执行机制**：以 `UseShellExecute = false` 直接启动 `ProcessFileName`（不经 `cmd`/PowerShell，不套用“替代 FFmpeg 程序”或“覆盖参数传递”；如需 shell 语法请显式把 `cmd.exe`/`pwsh` 设为进程并正确转义）。宿主自动申请 `ext.command.plan` 的 `OrderedTransform` 租约。
- **队列统一托管**：自动进入命令模板与预览、捕获 stdout/stderr 到步骤日志、支持暂停/恢复/停止/取消、触发 `ext.process.before-start`/`after-exit`（带 `isPluginStep` 等属性）、非零退出码视为步骤失败并进入错误链；仅当 `ParseFFmpegProgress = true` 时按 FFmpeg 进度解析输出。

`ExtPluginCommandContext` 公共字段：`PluginId`、`PresetJson`、`PluginStateJson`（已隔离提取）、`InputPath`、`OutputPath`、`TaskId`、`PhaseName`、`IsPreview`、`Properties`、`Arguments`、`Steps`。

---

<a id="module-d-pipeline"></a>

### 模块 C：任务处理链、进度结果与并发控制

> **何时阅读**：需要在生命周期节点执行逻辑（如 `before-prepare` 探测媒体、`after-complete` 做代码级后处理、`after-finish` 清理缓存），或需要理解 14 个阶段、严格顺序与并发隔离。
> **核心接口**：`host.Pipeline`、`ExtPluginPipelineHandler`、`ExtPluginPipelineContext`、`ExtFFmpegFreeUIPipelineStages`。

#### C.1 注册处理器与 C#/VB.NET 回调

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

- **C#**：直接写 `async ValueTask Method(ExtPluginPipelineContext context, CancellationToken ct)`。
- **VB.NET**：返回 `New ValueTask(InnerAsync(context, ct))` 适配器（完整写法见 [v2.2 模块 B.1](Ext-Plugin-API-v2.2.zh-CN.md#module-b-pipeline) 或 [`VbVmafPlugin.Pipeline.vb`](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/VbVmafPlugin.Pipeline.vb)）。

#### C.2 生命周期总时序与 14 个阶段

```text
加载预设：ext.preset.before-apply -> 原生映射 -> StateJson / StateRestored -> ext.preset.after-apply
捕获预设：预取 StateJson -> ext.preset.before-capture -> 捕获原生 -> 再捕获 StateJson -> ext.preset.after-capture
加入队列：ext.queue.before-add -> 入队

任务执行：
  ext.task.before-prepare (异步)
    -> 计算输入/输出与原生步骤
    -> 每步生成命令：ext.command.before-build -> 原生生成 -> 声明式参数提供器 -> ext.command.after-build
    -> 声明式命令步骤提供器合入 BeforeNative / AfterNative 步骤
    -> ext.task.after-prepare (异步；任务数据变更时重建全部步骤)
    -> 逐步骤执行：ext.process.before-start (异步) -> 启动进程并等待 -> ext.process.after-exit (异步)

全部原生及声明式插件步骤成功：
  ext.task.after-complete (异步且一次性；全成功标记完成，抛错则转错误)

终态：
  错误：ext.task.after-failed (异步且一次性；取消不触发)
  所有终态：ext.task.after-finish (异步且一次性) -> 清理 -> 发送官方 task.completed / task.failed
```

> **同步阶段（7 个）**：`preset.*`、`queue.*`、`command.*` 必须返回已完成 `ValueTask`，禁止异步等待或同步阻塞 I/O。
> **异步阶段（7 个）**：`task.*`、`process.*` 可异步等待并传递取消令牌。

| 阶段常量 / ID | 同步性 | 宿主消费的主要修改 | 典型用途 |
|---|---|---|---|
| `PresetBeforeApply` / `ext.preset.before-apply` | 同步 | `PresetJson` | 迁移旧状态、补默认值（影响随后控件映射）。 |
| `PresetAfterApply` / `ext.preset.after-apply` | 同步 | 仅通知 | 恢复插件控件请监听 `StateRestored`。 |
| `PresetBeforeCapture` / `ext.preset.before-capture` | 同步 | 辅助内容 | 随后原生捕获可能覆盖字段；最终覆盖请用 `after-capture`。 |
| `PresetAfterCapture` / `ext.preset.after-capture` | 同步 | `PresetJson` | 最终规范化与覆盖预设；调用频繁，禁耗时操作。 |
| `QueueBeforeAdd` / `ext.queue.before-add` | 同步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine`、`Properties["taskName"]` | 修改入队快照或显示名；纯命令行任务 `PresetJson` 可能为空。 |
| `TaskBeforePrepare` / `ext.task.before-prepare` | 异步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 媒体探测、网络查询、动态选参首选阶段。 |
| `CommandBeforeBuild` / `ext.command.before-build` | 同步 | 本次构建的 `PresetJson`、`InputPath`、`OutputPath` | 按 `PhaseName` 结构化调整；加参数优先用声明式参数提供器。 |
| `CommandAfterBuild` / `ext.command.after-build` | 同步 | `CommandLine` | 最终字符串级修补（谨慎转义）。 |
| `TaskAfterPrepare` / `ext.task.after-prepare` | 异步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 全步骤生成后的最终校验；数据变化会重建全部步骤。 |
| `ProcessBeforeStart` / `ext.process.before-start` | 异步 | `ProcessFileName`、`CommandLine` | 替换可执行文件或包装命令（包括声明式插件步骤）。 |
| `ProcessAfterExit` / `ext.process.after-exit` | 异步 | `ExitCode` | 读取或按协议校正单步退出码、清理单步临时文件。 |
| `TaskAfterComplete` / `ext.task.after-complete` | 异步 | `ReportProgress` / `ReportResult` | 代码级可取消成功后处理（外部 EXE 优先用 `AfterNative` 命令步骤）。 |
| `TaskAfterFailed` / `ext.task.after-failed` | 异步 | 只读，可 `ReportResult` | 失败诊断与清理；用户取消不触发；不可取消令牌，须快速返回。 |
| `TaskAfterFinish` / `ext.task.after-finish` | 异步 | 只读，可 `ReportResult` | 任何终态均执行的最终清理（释放 `TaskId` 缓存）；须快速有界。 |

#### C.3 按需求反查阶段

- 只存 UI 设置 → `StateJson`；加 FFmpeg 参数 → `RegisterParameterProvider`；编码前后跑 EXE → `RegisterStepProvider`。
- 探测媒体/耗时决策 → `ext.task.before-prepare`；代码级成功后处理 → `ext.task.after-complete`；全终态释放缓存 → `ext.task.after-finish`。
- 迁移预设 → `ext.preset.before-apply`；最终修正捕获预设 → `ext.preset.after-capture`；改入队任务名 → `ext.queue.before-add`。

#### C.4 `ExtPluginPipelineContext` 字段与 `Properties`

上下文字段：`StageId`、`PresetJson`、`InputPath`、`OutputPath`、`CommandLine`、`ProcessFileName`、`TaskId`、`SurfaceId`、`PhaseName`、`IsPreview`、`ExitCode`、`TaskStatus`（只读枚举）、`Properties`。

v2.3 公开 `Properties` 键：
- 通用与步骤：`taskName`（`queue.before-add` 可读写）、`stepCount`、`stepIndex`、`stepNumber`、`isFinalStep`、`commandStage`、`elapsedMilliseconds`。
- **v2.3 新增插件步骤标识**（在 `process.before-start` / `process.after-exit` 可用）：`isPluginStep`、`pluginId`、`pluginProviderId`、`pluginStepId`。

<a id="c5-post-processing"></a>

#### C.5 进度、结构化结果与成功后处理

- `context.ReportProgress(message, fraction?)`：更新任务进度与日志（`fraction` 为 `0`～`1`）。
- `context.ReportResult(key, value, displayName?, unit?)`：按“插件 ID + `key`”隔离上报结果到任务日志与摘要，同 `key` 覆盖更新，重跑时清空；不可读取其他插件的结果。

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

#### C.6 同阶段顺序、失败即停、取消与并发

- **执行顺序**：同一任务同一阶段按 **插件管理全局顺序 → `Order` → `PluginId` → `HandlerId`** 串行 `await`，前一个的修改对下一个可见。务必真实 `await`，不要 `_ = Task.Run(...)` 后提前返回。
- **失败即停**：异常中止当前阶段剩余处理器；普通阶段异常导致任务失败；终态阶段异常记日志但不改终态。
- **取消与并发**：异步任务/进程阶段接收任务取消令牌；`after-failed`/`after-finish` 接收不可取消令牌（用户取消只触发 `after-finish`）。**不同任务可并行**，使用 `ConcurrentDictionary<string, TaskState>` 按 `TaskId` 隔离并在 `after-finish` 清理；访问 UI 控件须 `InvokeRequired`/`BeginInvoke`。

---

<a id="module-e-behaviors"></a>

### 模块 D：原生行为点、UI 替换与资源冲突协调

> **何时阅读**：需要调整或独占接管原生质量模式联动、替换原生参数控件，或通过 `AnchorControl` 直接改写原生控件。
> **核心接口**：`host.Behaviors`、`host.Resources`、`ExtPluginUiExtensionMode.ReplaceAnchor`。

#### D.1 原生行为点 (`host.Behaviors`)

固定顺序：`BeforeNative` → 原生实现（或唯一 `ReplaceNative`） → `AfterNative`（各阶段内按插件全局顺序 → `Order` → `PluginId` → `HandlerId`）。

公开行为点：`ExtFFmpegFreeUIBehaviors.ParametersVideoQualityModeChanged`（属性键：`selectedChoiceId`、`nativeChoiceId`、`parameterName`、`qualityValue`）。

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
{ Order = 100 }));
```

`ReplaceNative` 自动申请行为资源的 `Exclusive` 租约，接管时必须完整处理空值、原生项和所有插件安全选项。

#### D.2 替换原生 UI (`ReplaceAnchor`)

仅适用于装饰型原生控件锚点；替换需同时指定 `Mode = ReplaceAnchor`、`ResourceId`（取自控件描述符或传统资源常量）和 `ResourceAccess = Exclusive`。宿主隐藏原控件并放置插件控件，注销时还原。

#### D.3 共享资源租约 (`host.Resources`)

| 访问模式 | 与 `Observe` 共存 | 与 `OrderedTransform` 共存 | 与 `Exclusive` 共存 |
|---|---:|---:|---:|
| `Observe` | 是 | 是 | 是（不可写入） |
| `OrderedTransform` | 是 | 是（有序组合） | 否 |
| `Exclusive` | 是 | 否 | 否 |

- **自动租约**：`RegisterChoice`、`Behaviors`、`RegisterParameterProvider`（`ext.command.arguments`）、`RegisterStepProvider`（`ext.command.plan`）及预设/命令/后处理管线均自动声明租约。
- **手动 `Claim`**：通过 `AnchorControl` 直接改写控件时，使用控件描述符的 `ResourceId`（动态控件一般为 `ext.parameters.control-resource.*`）手动声明 `OrderedTransform` 或 `Exclusive`。
- v2.3 公开资源常量（`ExtFFmpegFreeUIPluginResources`，共 9 个）：`ParametersVideoQualityModeControl`、`ParametersVideoQualityModeItems`、`ParametersVideoQualityModeBehavior`、`ParametersVideoQualityFields`、`PresetDocument`、`CommandLine`、`CommandArguments`（v2.3）、`CommandPlan`（v2.3）、`TaskAfterProcessing`。

---

<a id="build-deploy"></a>

## 4. 构建、一键部署与调试

### 4.1 构建

```powershell
dotnet restore .\MyCompany.MyPlugin.csproj
dotnet build .\MyCompany.MyPlugin.csproj -c Debug --no-restore
```

### 4.2 一键部署 (`ExtDeployFFmpegFreeUIPlugin`)

NuGet `PackageReference` 已自动导入部署目标（源码/DLL 引用需按第 2.2 节导入 `.targets`）。先设置 FFmpegFreeUI 安装根目录（临时会话或用户环境变量）：

```powershell
# 当前会话生效
$env:EXT_FFMPEGFREEUI_INSTALL_DIR = "D:\Apps\FFmpegFreeUI-API-Extended-Edition"

# 或永久写入当前用户环境变量（写入后需重启 IDE 和终端）
[Environment]::SetEnvironmentVariable(
  "EXT_FFMPEGFREEUI_INSTALL_DIR",
  "D:\Apps\FFmpegFreeUI-API-Extended-Edition",
  "User")
```

完全退出 FFmpegFreeUI 后，一条命令完成还原、编译和增量部署到 `Plugin\`：

```powershell
dotnet build .\MyCompany.MyPlugin.csproj -c Debug -t:ExtDeployFFmpegFreeUIPlugin

# 或不设环境变量，按次指定目录：
dotnet build .\MyCompany.MyPlugin.csproj -c Release -t:ExtDeployFFmpegFreeUIPlugin `
  -p:ExtFFmpegFreeUIInstallDir="D:\Apps\FFmpegFreeUI-API-Extended-Edition"
```

可选本机自动部署（勿提交个人路径到公共仓库）：在项目配置加入 `<ExtFFmpegFreeUIAutoDeploy>true</ExtFFmpegFreeUIAutoDeploy>`。Debug 默认部署 PDB，Release 默认不部署（可用 `-p:ExtFFmpegFreeUIDeploySymbols=true/false` 覆盖）。部署目标会校验根目录存在 `FFmpegFreeUI.exe`、匹配 SDK 和 PluginHost，且自动排除 SDK/PluginHost/LakeUI 私有副本，不清空其他插件。

### 4.3 手动安装、调试与本地 SDK 联调

- **手动安装**：完全退出宿主 → 确认根目录有 `2.3.x` SDK 和 Host → 仅复制 `*.3fui.dll` 及插件独有依赖进 `Plugin\`（或拖放到插件管理页）→ 重启生效。
- **IDE 调试**：启动程序指向 `FFmpegFreeUI.exe`，在 `Initialize`、UI 工厂、命令提供器与管线回调设断点。
- **本地 SDK 打包联调**（仅参与 SDK 开发时需要）：`dotnet pack .\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.csproj -c Release -o .\artifacts\packages -p:PackageVersion=2.3.1-local.1`，还原时同时传入本地目录与 NuGet.org 源。

---

<a id="reference"></a>

## 5. 常见问题与公共类型索引

### 5.1 常见问题速查

#### 加载、管理与顺序
- **插件完全未加载**：核对 `.3fui.dll` 命名、`Plugin\` 目录、根目录 `2.3.x` Host+SDK、入口公有且有无参构造、`Id` 唯一、依赖完整、`Initialize` 无异常，以及在“插件管理”中是否已启用。
- **为什么插件开关不能热卸载**：官方插件无统一卸载协议，默认加载上下文无法安全移除程序集；因此启停和替换均在重启后生效，仅排序调整对下一次调用立即生效。
- **官方 `task.completed` 和 Ext 完成阶段能混合排序吗**：不能。宿主先完成全部 Ext `after-complete`/`after-finish` 再派发官方事件，排序只在各自链内生效。

#### 参数 UI 与预设
- **如何给音频或其他参数页加控件**：从 `host.ParameterPanel.AvailablePages` 找到页面，注册到 `TopAnchorId`/`BottomAnchorId`；修改已有控件从 `AvailableControls` 查描述符后注册到其 `AnchorId` 并实现 `Cleanup`。
- **添加下拉项后预设变“未选择”**：改用 `RegisterChoice` 并指定 `choiceId` 和 `nativeFallbackChoiceId`，勿直接操作 `Items`。
- **`before-capture` 写入值被覆盖 / `after-apply` 改 JSON 界面没变**：最终覆盖预设请用 `ext.preset.after-capture`；加载前改原生控件值用 `ext.preset.before-apply`，恢复插件控件监听 `StateRestored`。

#### 声明式命令与处理链
- **插件参数没出现在预览或命令模板**：把状态写入 `StateJson`，调用 `RequestParameterRefresh()`，并由 `RegisterParameterProvider` 读取 `PluginStateJson` 输出参数；“完全自己写”模板应加入 `<ext:...>` 占位符。
- **自定义外部命令应在哪里启动**：作为编码流程一部分的外部程序使用 `RegisterStepProvider`；不能表示为固定前后步骤的复杂代码级后处理才用 `ext.task.after-complete`。
- **同步阶段提示不能异步等待 / `command.*` 触发很多次**：同步阶段必须立即返回已完成 `ValueTask` 且幂等无副作用；耗时逻辑移至 `ext.task.before-prepare` 等异步阶段。
- **修改 `TaskStatus` 能改变结果吗 / 能读其他插件 `ReportResult` 吗**：均不能。后处理失败请抛异常，校正单步退出码请改 `ext.process.after-exit` 的 `ExitCode`。

### 5.2 v2.3 公共类型索引

| 分类 | 类型（命名空间 `FFmpegFreeUI.Ext.PluginSdk`） | 用途 | 详见 |
|---|---|---|---|
| 入口与宿主 | `IExtFFmpegFreeUIPlugin`、`IExtFFmpegFreeUIHost`、`ExtPluginLogLevel`、`ExtFFmpegFreeUIPluginApi` | 插件入口、宿主总入口（含 `ParameterPanel`、`Commands`）、日志与版本常量（`2.3.0`）。 | [第 2 节](#minimal-skeleton) |
| 参数目录与 UI | `IExtPluginParameterPanelCatalog`、`ExtPluginParameterPageDescriptor`、`ExtPluginParameterControlDescriptor`、`ExtFFmpegFreeUIParameterPanelIds`、`ExtPluginControlAccess` | **v2.3** 枚举全部参数页/控件描述符、ID 规则与无 LakeUI 属性读写器。 | [模块 A](#a1-parameter-catalog) |
| 参数目录与 UI | `IExtPluginUiRegistry`、`ExtPluginUiExtension`（含 v2.3 `Cleanup`）、`ExtPluginUiExtensionMode`、`IExtPluginUiContext`、`ExtPluginUiChoiceExtension`、`IExtPluginUiChoiceContext`、`ExtFFmpegFreeUIUiAnchors`、`ExtFFmpegFreeUIUiChoiceAnchors`、`ExtFFmpegFreeUIUiChoices` | 插入/装饰/替换 UI、清理回调与安全下拉选项。 | [模块 A](#module-b-parameters) |
| 声明式命令 | `IExtPluginCommandRegistry`、`ExtPluginCommandParameterProvider`、`ExtPluginCommandParameterCallback`、`ExtPluginCommandStepProvider`、`ExtPluginCommandStepCallback`、`ExtPluginCommandContext`、`ExtPluginCommandArgument`、`ExtPluginCommandArgumentPosition`、`ExtPluginCommandStep`、`ExtPluginCommandStepPlacement`、`ExtFFmpegFreeUICommandPlaceholders` | **v2.3** 声明式 FFmpeg 参数（5 位置 + 模板占位符）与队列托管外部命令步骤。 | [模块 B](#module-c-commands) |
| 处理链 | `IExtPluginPipelineRegistry`、`ExtPluginPipelineHandler`、`ExtPluginPipelineCallback`、`ExtPluginPipelineContext`、`ExtPluginPipelineProgress`、`ExtPluginTaskResult`、`ExtPluginTaskStatus`、`ExtFFmpegFreeUIPipelineStages` | 14 阶段处理链、进度、结构化结果与状态枚举。 | [模块 C](#module-d-pipeline) |
| 行为与资源 | `IExtPluginBehaviorRegistry`、`ExtPluginBehaviorHandler`、`ExtPluginBehaviorPhase`、`ExtPluginBehaviorCallback`、`ExtPluginBehaviorContext`、`ExtFFmpegFreeUIBehaviors`、`IExtPluginResourceRegistry`、`ExtPluginResourceClaim`、`ExtPluginResourceAccess`、`ExtFFmpegFreeUIPluginResources` | 行为点扩展与共享资源租约（9 个稳定资源常量 + 动态控件资源）。 | [模块 D](#module-e-behaviors) |
