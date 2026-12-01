# FFmpegFreeUI Ext Plugin API v2.6 插件开发指南

本文面向希望扩展 FFmpegFreeUI 界面、原生参数和任务处理链的插件开发者，对应 Ext Plugin API `2.6.0`。

> **这篇指南不需要从头看到尾。** 先看下面的接口选择表，确定插件要做什么；然后只阅读“基础必读 + 对应能力 + 构建部署”三部分。通常只需引用 `FFmpegFreeUI.Ext.PluginSdk`；只有插件明确使用 LakeUI 控件时才增加 LakeUI 编译引用。不要引用宿主内部程序集或通过反射访问私有控件。

## 快速目录

### 首次接入

- [0. 接口速览](#quick-interface-selection)
    - [对执行顺序要求严格时如何选择 API](#strict-order-api-choice)
- [1. 运行时组成与安装目录](#runtime-layout)
- [2. 开发环境与示例](#development-environment)
- [3. 从零创建插件项目](#create-project)
- [4. 实现插件入口与选择官方 API](#plugin-entry)
    - [插件详情元数据](#plugin-metadata)
- [5. 宿主总入口 `IExtFFmpegFreeUIHost`](#host-interface)
- [7.2 插件管理、启用状态与全局顺序](#plugin-manager-order)

### 按能力选读

- [6. UI：修改原生参数与增加控件](#ui-extension)
    - [页面入口与编码队列工具栏](#page-entry-and-toolbar)
    - [编码队列列表右键菜单](#encoding-queue-context-menu)
    - [插件管理内设置页](#plugin-settings-page)
    - [预设总览行提供器](#preset-overview)
- [7. 命令与任务：处理链和声明式命令](#pipeline-and-commands)
- [8. 深度定制：原生行为点与 UI 替换](#behavior-extension)
- [9. 处理链生命周期与全部阶段](#pipeline-lifecycle)
- [10. `ExtPluginPipelineContext` 字段](#pipeline-context)
- [11. 安全修改预设 JSON](#preset-json)
- [12. 进度与结构化结果](#progress-and-results)
- [13. 成功后处理示例](#post-processing)
- [14. 取消、并发与线程安全](#concurrency)
- [15. 冲突协调：资源声明与租约](#resource-coordination)
- [16. 处理阶段选择速查](#stage-selection)

### 构建和查阅

- [17. 构建、部署与调试](#build-deploy)
- [18. 常见问题](#faq)
- [附录. 公共类型索引](#type-index)

<a id="quick-interface-selection"></a>

## 0. 接口速览

### 0.1 每个 Ext 插件都要用的两个接口

| 接口 | 主要成员 | 用途 | 详细说明 |
|---|---|---|---|
| `IExtFFmpegFreeUIPlugin` | `Id`、`DisplayName`、`Initialize(host)` | 插件递给 FFmpegFreeUI 的入口。宿主发现插件后调用 `Initialize`，插件在这里注册所需能力。 | [第 4 节](#plugin-entry) |
| `IExtFFmpegFreeUIHost` | `ApiVersion`、`HostVersion`、`PageEntries`、`EncodingQueueToolbar`、`ContextMenus`、`PluginSettings`、`PresetOverview`、`Ui`、`ParameterPanel`、`Commands`、`Pipeline`、`Behaviors`、`Resources`、`Log` | FFmpegFreeUI 递给插件的功能入口。先检查 `ApiVersion`，再使用需要的注册表。 | [第 5 节](#host-interface) |

### 0.2 能力与接口对应表

| 能力 | 从 `host` 进入 | 主要接口、成员和类型 | 用途 | 详细说明 |
|---|---|---|---|---|
| 插件页面入口 | `host.PageEntries` | `AvailableTargets`、`RegisterPage`；页面目标、扩展和上下文 | 在左侧主导航或参数面板一级导航的任意原生选项卡上方/下方插入页面。 | [页面入口](#page-entries) |
| 编码队列工具栏 | `host.EncodingQueueToolbar` | `AvailableTargets`、`RegisterControl`；工具栏目标、控件扩展和上下文 | 在编码队列任意原生按钮左侧/右侧插入自定义控件。 | [编码队列工具栏](#encoding-queue-toolbar) |
| 编码队列列表右键菜单 | `host.ContextMenus` | `AvailableTargets`、`RegisterItem`、`ReplaceItem` | 插入插件菜单项，或修改原生项的文字和点击操作。 | [右键菜单](#encoding-queue-context-menu) |
| 插件设置页 | `host.PluginSettings` | `RegisterPage`；设置页扩展和上下文 | 在插件管理器中提供可选设置入口，不占用主导航。每个 Ext 插件最多注册一个。 | [插件管理内设置页](#plugin-settings-page) |
| 预设总览行 | `host.PresetOverview` | `RegisterRowProvider`；总览提供器、上下文、总览行和级别 | 根据宿主当前正在查看的完整预设显示插件私有参数；参数面板、预设管理和其他宿主总览使用同一结果。 | [预设总览行提供器](#preset-overview) |
| 参数面板目录 | `host.ParameterPanel` | `IExtPluginParameterPanelCatalog.AvailablePages`、`AvailableControls`；页面/控件描述符；`ExtPluginControlAccess.TryGetValue`、`TrySetValue`、`TryGetProperty`、`TrySetProperty` | 找到原有参数页和控件，知道控件的稳定锚点、资源 ID 和默认值属性；取得真实控件后读取或修改公开属性。 | [参数面板目录与全部控件](#parameter-panel-catalog) |
| 安全 UI 扩展 | `host.Ui` | `IExtPluginUiRegistry.AvailableAnchors`、`AvailableChoiceAnchors`、`Register`、`RegisterChoice`；`ExtPluginUiExtension`、`ExtPluginUiChoiceExtension`、两个 UI 上下文 | 在原页面增加控件、装饰或替换原控件，或者给宿主管理的下拉框增加稳定选项。 | [第 6 节](#ui-extension) |
| 声明式命令 | `host.Commands` | `IExtPluginCommandRegistry.RegisterParameterProvider`、`RegisterStepProvider`；`ExtPluginCommandContext.Arguments`、`Steps`；参数和步骤类型 | 让插件参数同时进入预览、命令模板和实际 FFmpeg 命令；或者增加由队列统一执行的外部程序步骤。 | [声明式参数](#declarative-arguments) / [外部命令步骤](#declarative-steps) |
| 处理链扩展 | `host.Pipeline` | `IExtPluginPipelineRegistry.AvailableStages`、`Register`；`ExtPluginPipelineHandler`、`ExtPluginPipelineContext`、`CancellationToken` | 在加载预设、入队、准备任务、生成命令、启动进程以及任务结束等时间点执行插件逻辑。 | [处理链注册](#pipeline-registration) / [全部阶段](#pipeline-stages) |
| 行为点扩展 | `host.Behaviors` | `IExtPluginBehaviorRegistry.AvailableBehaviors`、`Register`；`ExtPluginBehaviorHandler`、`ExtPluginBehaviorPhase`、`ExtPluginBehaviorContext` | 在某一段明确的原生联动逻辑之前或之后调整数据；确有必要时完整替换该逻辑。 | [第 8 节](#behavior-extension) |
| 资源冲突协调 | `host.Resources` | `IExtPluginResourceRegistry.AvailableResources`、`Claim`；`ExtPluginResourceClaim`；`Observe`、`OrderedTransform`、`Exclusive` | 提前声明插件要读、改还是独占某个共享资源，让宿主在加载时阻止互相打架的插件组合。 | [第 15 节](#resource-coordination) |

参数面板目录只负责“找到控件”，真正取得某个界面实例中的控件仍通过 `host.Ui.Register(...)`。资源注册表也不负责实际修改，它只声明和检查访问冲突。

### 0.3 按具体需求分类

| 我想实现的功能 | 优先使用 | 直接阅读 |
|---|---|---|
| 在最左侧末尾追加普通插件入口并打开独立页面 | 官方 `SetHost_AddCustomWinformPanel` / `SetHost_AddCustomWpfPanel` | [官方 API 优先与双入口插件](#official-api-first) |
| 在最左侧任意原生选项卡上方/下方插入一个或多个页面 | `host.PageEntries.RegisterPage` | [页面入口](#page-entries) |
| 在参数面板一级选项卡任意位置插入一个或多个页面 | `host.PageEntries.RegisterPage` | [页面入口](#page-entries) |
| 在编码队列顶部任意按钮左侧/右侧插入控件 | `host.EncodingQueueToolbar.RegisterControl` | [编码队列工具栏](#encoding-queue-toolbar) |
| 在编码队列列表右键菜单中增加操作或替换原生操作 | `host.ContextMenus` | [右键菜单](#encoding-queue-context-menu) |
| 在插件管理中显示描述、作者、下载和反馈链接 | 嵌入 `plugin-metadata.json` | [插件详情元数据](#plugin-metadata) |
| 插件只需要一个设置页，不希望占用最左侧导航 | `host.PluginSettings.RegisterPage` | [插件管理内设置页](#plugin-settings-page) |
| 在参数面板和预设管理的参数总览中显示插件私有参数 | `host.PresetOverview.RegisterRowProvider` | [预设总览行提供器](#preset-overview) |
| 在原有参数页顶部或底部增加输入框、按钮或整块面板 | `host.ParameterPanel` + `host.Ui.Register` | [任意参数页增加控件](#insert-controls-on-page) |
| 查找、读取或修改现有的视频/音频参数控件 | `host.ParameterPanel` + `host.Ui.Register` + `ExtPluginControlAccess` | [参数面板目录与全部控件](#parameter-panel-catalog)；写操作再看[资源租约](#resource-coordination) |
| 给原生下拉框增加新选项 | `host.Ui.RegisterChoice` | [安全下拉选项](#safe-choice-extension) |
| 保存插件控件状态，并随预设恢复 | `IExtPluginUiContext.StateJson` / `IExtPluginUiChoiceContext.StateJson` | [UI 上下文](#ui-context)和[安全修改预设 JSON](#preset-json) |
| 给 FFmpeg 增加参数，并保证预览、模板和实际执行一致 | `host.Commands.RegisterParameterProvider` | [声明式 FFmpeg 参数](#declarative-arguments) |
| 在编码前后运行另一个 EXE，并交给队列管理 | `host.Commands.RegisterStepProvider` | [插件自定义命令步骤](#declarative-steps) |
| 在入队、任务准备、进程启动、完成或失败时运行代码 | `host.Pipeline.Register` | 先看[阶段选择速查](#stage-selection)，再看[处理链注册](#pipeline-registration) |
| 修改某一段原生联动行为 | `host.Behaviors.Register` | [原生行为点](#behavior-extension) |
| 完全替换原生控件或原生行为 | `ReplaceAnchor` / `ReplaceNative` + `Exclusive` | [深度定制](#behavior-extension)和[资源冲突协调](#resource-coordination) |
| 编码完成后计算 VMAF、校验和或生成报告 | 优先使用 `RegisterStepProvider`，并将步骤的 `Placement` 设为 `AfterNative`；需要直接使用任务上下文时用 `ext.task.after-complete` | [命令步骤](#declarative-steps)和[成功后处理示例](#post-processing) |
| 多个插件必须“前一个真正完成后，后一个才开始” | 使用同一个 Ext 异步管线阶段；外部程序优先 `RegisterStepProvider` | [严格顺序的 API 选择](#strict-order-api-choice)和[同阶段执行规则](#pipeline-ordering) |

### 0.4 推荐阅读路线

1. 所有人先读：[开发环境](#development-environment) → [创建项目](#create-project) → [插件入口](#plugin-entry) → [宿主总入口](#host-interface)。
2. 回到上面两张表，只选择插件真正需要的能力章节，不需要把第 6～16 节全部读完。
3. 最后读[构建、部署与调试](#build-deploy)，用示例项目或一键部署目标做第一次运行验证。
4. 遇到类型名称时用文末的[公共类型索引](#type-index)；遇到加载或行为问题先查[常见问题](#faq)。

<a id="strict-order-api-choice"></a>

### 0.5 对执行顺序要求严格时如何选择 API

**直接结论：严格顺序的任务处理优先使用 Ext API；官方 API 继续用于页面入口、轻量通知和它已经完整提供的能力。** 同一个插件可以使用官方 API 注册左侧页面，同时仅对需要等待和严格排序的部分使用 Ext API。

| 场景 | 优先选择 | 宿主能保证什么 |
|---|---|---|
| 仅在 `task.completed` 后同步记一条日志、更新页面 | 官方 `task.*` 事件 | 按插件全局顺序调用，前一个同步回调返回后才调用下一个。不会等待回调内自行启动的后台任务。 |
| 需要等待文件、网络、异步计算，并且后续插件必须等它完成 | `host.Pipeline.Register` 的同一个异步 `StageId` | 对同一任务按全局插件顺序逐个 `Await`；上一个处理器成功返回后才进入下一个。 |
| 需要运行 VMAF、校验工具或其他 EXE，它是编码计划的一部分 | `host.Commands.RegisterStepProvider` | 按计划逐步执行并等待进程退出；日志、退出码、暂停、停止和取消由队列统一管理。 |
| 必须修改原生行为的前后关系 | `host.Behaviors.Register` | 先保持 `BeforeNative → ReplaceNative → AfterNative` 的固定语义，各阶段内再按全局顺序和 `Order` 执行。 |

使用严格顺序时还必须同时满足以下条件：

1. 若希望通过“插件管理”列表调整依赖顺序，相关插件必须选择**同一条处理链、同一个阶段**。不同阶段只能依赖第 9 节记录的固定生命周期；插件管理器不会把官方 `task.completed` 与 Ext `ext.task.after-complete` 交叉重排。
2. Ext 回调必须返回代表真实工作的 `ValueTask`，并在内部 `Await` 全部工作。不要使用 `async void`，也不要用 `_ = Task.Run(...)` 启动后台任务后立即返回。
3. 这个顺序保证是“**同一任务、同一阶段**”内的。多个编码任务仍可并行调用同一插件；若某个外部资源全局只允许一个任务使用，插件还需要自行使用 `SemaphoreSlim` 或专用队列限制并发。

例如“评分完成后才删除源文件”：若评分是外部程序，最稳妥的做法是把评分注册为 `AfterNative` 命令步骤，删除逻辑再放到 `ext.task.after-complete`。宿主只会在评分进程成功退出、全部命令步骤完成后进入 `after-complete`；评分失败时任务转为错误，不会进入成功删除逻辑。如果两项都是 Ext 管线回调，则让它们都注册到 `ext.task.after-complete`，并在插件管理中将评分插件放在删除插件之前。

Ext Plugin API v2 仍处于实验阶段。公开的锚点 ID、阶段 ID 和合同类型会作为兼容性契约维护；如果以后必须进行破坏性修改，应提升 API 主版本号。

<details>
<summary><strong>Ext 命名隔离规则（一般插件开发无需细读）</strong></summary>

为避免与官方未来可能发布的插件 SDK 发生程序集、类型或事件名冲突，扩展 API 使用独立身份：

- 程序集：`FFmpegFreeUI.Ext.PluginSdk.dll`、`FFmpegFreeUI.Ext.PluginHost.dll`；
- 命名空间：`FFmpegFreeUI.Ext.PluginSdk`；
- 公开合同类型：统一以 `Ext` 开头，例如 `IExtFFmpegFreeUIPlugin`、`ExtPluginPipelineContext`；
- 稳定锚点、选项、行为、资源和阶段 ID：统一以 `ext.` 开头，例如 `ext.task.before-prepare`；
- 官方兼容 API：`Entry`、`SetHost_*` 以及官方队列事件名保持原样；同一插件程序集可以同时提供官方入口和 Ext 入口，两个入口按各自规则加载。

</details>

<a id="runtime-layout"></a>

## 1. 运行时组成与安装目录

Ext Plugin API v2 由三部分组成：

| 组件 | 作用 | 放置位置 |
|---|---|---|
| `FFmpegFreeUI.exe` | FFmpegFreeUI 核心；只保留不直接引用 SDK 的桥接逻辑 | 程序根目录 |
| `FFmpegFreeUI.Ext.PluginHost.dll` | v2 宿主实现；把 SDK 合同连接到 FFmpegFreeUI 的界面和任务系统 | 程序根目录 |
| `FFmpegFreeUI.Ext.PluginSdk.dll` | 插件编译时引用的公共合同 | 程序根目录 |

标准目录结构如下：

```text
FFmpegFreeUI.exe
FFmpegFreeUI.Ext.PluginHost.dll
FFmpegFreeUI.Ext.PluginSdk.dll
Plugin\
├─ MyCompany.MyPlugin.3fui.dll
├─ MyCompany.MyPlugin.Dependency.dll
└─ ...
```

注意：

- FFmpegFreeUI 只从 `Plugin` 目录发现文件名匹配 `*.3fui.dll` 的入口程序集。
- 手动复制到 `Plugin` 的新插件默认禁用。打开插件管理页刷新，选中插件后点击「启用插件」，重启后加载。拖放到管理页新装的插件默认启用，替换已有插件时沿用原来的启用状态。
- 第一次启用或安装会启用的插件时会显示安全提示，确认后继续操作。插件拥有与 FFmpegFreeUI 相同的系统访问权限，请自行判断来源，只使用信任的开发者发布的插件。
- `PluginHost` 和 `PluginSdk` 必须放在程序根目录，不要放进 `Plugin`。
- 插件自己的托管依赖可以放在 `Plugin`；不要复制另一份 SDK、PluginHost、LakeUI 或宿主自带依赖。
- 根目录缺少 `FFmpegFreeUI.Ext.PluginSdk.dll` 或 `FFmpegFreeUI.Ext.PluginHost.dll` 时，Ext Plugin API v2 会安全禁用；组件版本不兼容或初始化失败时同样禁用。
- Ext 不可用时，插件按官方逻辑加载：精确查找 `{AssemblyName}.Entry`，注入可用的 `SetHost_*` 回调，再调用静态 `Entry()`。
- 降级是否成功取决于插件本身是否做兼容性处理。没有官方入口的纯 Ext 插件，或官方入口确实用到缺失依赖的插件，会在插件管理页显示加载错误；其他插件和 FFmpegFreeUI 本体继续运行。
- 当前桥接层接受 `2.2.0` 或更高的 `2.x` 组件，并要求 SDK 与 PluginHost 的主、次版本一致；v2.6 构建使用 `2.6.x` SDK 搭配 `2.6.x` Host。
- 新主程序若误配成完整的旧版 SDK/Host 组合，只会保留该旧版合同本身提供的能力；参数目录、声明式命令、布局扩展、预设总览和右键菜单会按实际版本降级。这只用于容错，发布时不要混装版本。
- 只提供 `Entry` / `SetHost_*` 的插件仍走官方兼容逻辑；需要补充能力时，可以在同一程序集内再实现 `IExtFFmpegFreeUIPlugin`，无需放弃官方接口。

### 为什么同时需要 PluginSdk 和 PluginHost

`PluginSdk` 只定义接口、上下文和稳定 ID，不引用 FFmpegFreeUI 内部实现；`PluginHost` 负责把这些接口连接到FFmpegFreeUI。这样核心程序没有 SDK 时仍能启动，也避免插件直接依赖庞大的宿主程序集。

相关源码：

- SDK 核心合同：[`FFmpegFreeUI.Ext.PluginSdk/ExtPluginCoreContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginCoreContracts.cs)
- 页面入口合同：[`FFmpegFreeUI.Ext.PluginSdk/ExtPluginPageEntryContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginPageEntryContracts.cs)
- 编码队列工具栏合同：[`FFmpegFreeUI.Ext.PluginSdk/ExtPluginEncodingQueueToolbarContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginEncodingQueueToolbarContracts.cs)
- 编码队列右键菜单合同：[`ExtPluginContextMenuContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginContextMenuContracts.cs)
- 插件设置页合同：[`FFmpegFreeUI.Ext.PluginSdk/ExtPluginSettingsContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginSettingsContracts.cs)
- 预设总览合同：[`FFmpegFreeUI.Ext.PluginSdk/ExtPluginPresetOverviewContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginPresetOverviewContracts.cs)
- 可选桥接。[`Ext插件扩展桥接.vb`](../FFmpegFreeUI/功能/Ext插件扩展桥接.vb)
- 宿主实现。[`Ext插件扩展宿主.vb`](../FFmpegFreeUI/功能/Ext插件扩展宿主.vb)
- PluginHost 项目：[`FFmpegFreeUI.Ext.PluginHost/FFmpegFreeUI.Ext.PluginHost.vbproj`](../FFmpegFreeUI.Ext.PluginHost/FFmpegFreeUI.Ext.PluginHost.vbproj)

<a id="development-environment"></a>

## 2. 开发环境与示例

### 2.1 必备环境

宿主当前使用 Windows、.NET 11 与 WinForms；已发布的 Ext SDK 和不依赖新 LakeUI 的插件仍可使用 .NET 10。开发机需要：

- Windows 10/11；目标体系结构应与准备调试的 FFmpegFreeUI 发行包兼容；
- 构建宿主或使用 LakeUI 5.502 的页面插件需要 .NET 11 SDK；只开发基于现有 SDK 的普通插件可继续使用 .NET 10 SDK。运行宿主需要 .NET 11 Desktop Runtime；
- Visual Studio（安装“.NET 桌面开发”工作负载）、Rider，或 Visual Studio Code 配合 C# Dev Kit；
- 若使用 VB.NET，选择支持 VB 项目的 Visual Studio、Rider 或 `dotnet` CLI。

先在终端确认 SDK：

```powershell
dotnet --info
dotnet --list-sdks
```

构建完整源码时，列表中应存在 `11.0.x` 或兼容的新 SDK；普通 .NET 10 插件也可使用 `10.0.x`。只有运行时而没有 SDK 时，编辑器可能能打开代码，但不能还原或编译插件。

在完整源码仓库中首次构建：

```powershell
git clone https://github.com/SteveYu000/FFmpegFreeUI-API-Extended-Edition.git
cd .\FFmpegFreeUI-API-Extended-Edition
dotnet restore .\FFmpegFreeUI-API-Extended-Edition.slnx
dotnet build .\FFmpegFreeUI-API-Extended-Edition.slnx -c Debug --no-restore
```

当前主程序和回归项目以 `net11.0-windows` 为目标框架，避免引入未使用的 Windows SDK .NET 投影；PluginHost 使用 `net11.0-windows10.0.17763.0` 以引用既有 SDK。上述项目通过 NuGet 使用 **LakeUI 5.502.0**。执行 `dotnet restore` 时会自动还原依赖，不需要同级 LakeUI 源码仓库或本地 `HintPath`。Ext SDK 与普通 C#/VB 示例继续使用 `net10.0-windows10.0.17763.0`，已发布 SDK 的程序集身份与公共接口保持不变。独立 LakeUI 背景测试插件使用 .NET 11；普通插件可继续使用 .NET 10。只开发不使用 LakeUI 控件的独立 Ext 插件时，无需显式引用 LakeUI。

### 2.2 SDK 引用与编辑器提示

Ext 插件默认只引用 `FFmpegFreeUI.Ext.PluginSdk`。不要引用 `FFmpegFreeUI.exe`、`FFmpegFreeUI.dll` 或 `FFmpegFreeUI.Ext.PluginHost.dll`，这些属于宿主运行时实现，不是插件合同。只有在页面底板或其他控件明确使用 LakeUI 类型时，才按 [6.9.1](#page-entries) 的规则增加**仅编译期** LakeUI 引用；LakeUI 仍不属于 Ext SDK 合同。

推荐按开发方式选择引用：

1. 独立插件开发（推荐）：从 [NuGet.org](https://www.nuget.org/packages/FFmpegFreeUI.Ext.PluginSdk) 引用 `FFmpegFreeUI.Ext.PluginSdk`，可以自动获得合同程序集、XML 文档和一键部署目标；
2. 与 SDK 源码一起联调：使用 `ProjectReference`，可以直接导航和修改 SDK 源码；
3. 离线开发：引用发行包中的 `FFmpegFreeUI.Ext.PluginSdk.dll`，并把同版本 XML 文档和部署目标放在旁边。

Visual Studio、Rider 和支持 C#/VB 语言服务的 VS Code 会根据程序集元数据提供类型补全、构造函数和方法参数提示、回调签名检查及编译期类型检查。`FFmpegFreeUI.Ext.PluginSdk.xml` 负责额外显示中文摘要；只有 DLL 时仍有类型和参数提示，但通常看不到详细说明。

SDK 构建输出中的开发文件是：

```text
FFmpegFreeUI.Ext.PluginSdk.dll
FFmpegFreeUI.Ext.PluginSdk.xml
FFmpegFreeUI.Ext.PluginSdk.Deploy.targets
```

### 2.3 示例

仓库提供两套可直接编译的示例：

- [C# v2.6 综合示例](../Samples/FFmpegFreeUI.Ext.PluginApi.Sample)覆盖右键菜单、插件详情元数据、预设总览、导航页面、队列工具栏、动态参数、声明式命令和 SHA-256 后处理。
- [VB.NET v2.2 兼容基线示例](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample)：传统锚点、命令/进程处理和 VMAF 后处理。

C# 示例覆盖 v2.6 右键菜单和 v2.5 预设总览能力、v2.4 布局能力、v2.3 参数/命令能力，以及 6 个传统 UI 锚点、1 个安全下拉框锚点、1 个行为点和 14 个处理阶段；VB.NET 示例用于证明只使用 v2.2 合同的插件仍可在 v2.6 宿主运行。遇到文档与行为不一致时，以当前 SDK 公共合同和可编译示例为准。

<a id="create-project"></a>

## 3. 从零创建插件项目

### 3.1 创建 C# 类库

```powershell
dotnet new classlib -lang C# -n MyCompany.MyPlugin -f net10.0
cd MyCompany.MyPlugin
```

将 `.csproj` 改为：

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

### 3.2 创建 VB.NET 类库

```powershell
dotnet new classlib -lang VB -n MyCompany.MyPlugin -f net10.0
cd MyCompany.MyPlugin
```

将 `.vbproj` 改为：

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
    <PackageReference Include="FFmpegFreeUI.Ext.PluginSdk"
                      Version="2.5.0"
                      PrivateAssets="all"
                      ExcludeAssets="runtime" />
  </ItemGroup>
</Project>
```

关键设置：

- 必须使用与当前 SDK 兼容的 Windows 目标框架并启用 WinForms。
- `AssemblyName` 必须以 `.3fui` 结尾，输出文件才会匹配 `*.3fui.dll`。
- `PrivateAssets="all"` 防止 SDK 作为插件的传递依赖暴露给其他工程。
- `ExcludeAssets="runtime"` 防止构建时把 SDK 私有副本复制进插件输出；SDK 由 FFmpegFreeUI 根目录统一提供。
- NuGet 包通过 `buildTransitive` 自动导入 `ExtDeployFFmpegFreeUIPlugin`；普通 `Build` 默认不会复制到安装目录。
- SDK 源码联调和离线开发仍可使用 `ProjectReference` 或带 `HintPath` 的 DLL 引用，见下文。
- LakeUI 不是 Ext Plugin API 的硬依赖。普通、**不透明**的 WinForms 控件通常最容易保持兼容；不要把 `BackColor=Transparent` 的原生 `Label`、`Panel`、`UserControl` 或 `TableLayoutPanel` 直接叠在 LakeUI 5 GPU 控件/背景映射表面上。透明背景场景见 [6.9.1](#page-entries) 的合成约束。如果插件引用其他 UI 库，开发者仍需处理版本兼容、分发和许可证义务。

### 3.3 SDK 源码与独立文件引用

如果插件与 FFmpegFreeUI API Extended Edition 源码一起开发，可以把 `PackageReference` 临时替换为项目引用：

```xml
<ItemGroup>
  <ProjectReference Include="..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.csproj">
    <Private>false</Private>
  </ProjectReference>
</ItemGroup>

<Import Project="..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />
```

`ProjectReference` 便于跳转和调试 SDK 源码；`Private=false` 防止把 SDK 私有副本复制到插件输出。因为项目引用不会导入 NuGet 包中的 `buildTransitive` 内容，所以需要显式导入部署目标。

离线开发时，把同一版本的三个开发文件放进插件仓库的 `libs` 目录，然后使用：

```xml
<ItemGroup>
  <Reference Include="FFmpegFreeUI.Ext.PluginSdk">
    <HintPath>libs\FFmpegFreeUI.Ext.PluginSdk.dll</HintPath>
    <Private>false</Private>
  </Reference>
</ItemGroup>

<Import Project="libs\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />
```

`FFmpegFreeUI.Ext.PluginSdk.xml` 不需要写进项目文件，只要与 DLL 同名并位于同一目录，编辑器就能读取中文提示。提交插件源码时可以提交这些开发文件，也可以改用包引用；发布插件成品时不要把 SDK 放进 `Plugin`。

### 3.4 NuGet.org 包与本地 SDK 联调

`FFmpegFreeUI.Ext.PluginSdk` 已发布到 NuGet.org。新建或现有插件项目可以直接安装固定版本：

```powershell
dotnet add package FFmpegFreeUI.Ext.PluginSdk --version 2.5.0
```

安装后确认项目中的引用包含以下两个资产控制属性：

```xml
<ItemGroup>
  <PackageReference Include="FFmpegFreeUI.Ext.PluginSdk"
                    Version="2.5.0"
                    PrivateAssets="all"
                    ExcludeAssets="runtime" />
</ItemGroup>
```

正常开发时直接还原即可，NuGet.org 是 .NET SDK 的默认包源：

```powershell
dotnet restore
```

`PrivateAssets="all"` 防止 SDK 继续传递给引用插件项目的其他工程；`ExcludeAssets="runtime"` 只保留编译合同，避免将 SDK 私有副本复制到插件输出。包内的 XML 文档会为编辑器提供中文 API 提示，部署目标通过 `buildTransitive` 自动导入，不需要手写 `<Import>`。

只有在参与 SDK 本身开发、需要验证尚未发布的合同时，才建议生成带预发布版本号的本地包：

```powershell
dotnet pack .\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.csproj `
  -c Release -o .\artifacts\packages `
  -p:PackageVersion=2.5.1-local.1
```

把插件项目中的版本临时改为 `2.5.1-local.1`，再同时保留本地目录和 NuGet.org 两个还原源：

```powershell
dotnet restore .\MyCompany.MyPlugin.csproj `
  --source "D:\src\FFmpegFreeUI-API-Extended-Edition\artifacts\packages" `
  --source "https://api.nuget.org/v3/index.json" `
  --no-cache
```

<a id="plugin-entry"></a>

## 4. 实现插件入口

FFmpegFreeUI 会在每个 `*.3fui.dll` 中查找实现 `IExtFFmpegFreeUIPlugin` 的可实例化类型。入口必须：

1. 实现 `IExtFFmpegFreeUIPlugin`；
2. 不是抽象类或接口；
3. 提供公共无参构造函数；为便于其他工具发现和调试，也建议入口类型本身公开；
4. 返回非空且全局唯一的插件 `Id`。

一个程序集可以包含多个入口，宿主按类型全名排序后初始化；为了发布和排错简单，通常一个程序集只提供一个入口。

<a id="official-api-first"></a>

### 4.1 官方接口优先与双入口插件

Ext SDK 的定位是补充官方插件接口尚未提供的能力，而不是替代官方接口。所以官方接口提供了的能力，就尽量使用官方接口，（碎碎念：这个项目就是因为官方不肯开放一些接口，逼得我自己写扩展的）例如：

- 使用 `SetHost_AddCustomWinformPanel` 或 `SetHost_AddCustomWpfPanel` 注册主窗口左侧入口和独立页面；
- 使用官方入队、媒体流选择器和队列事件回调完成已有能力；
- 只有原生 UI 锚点、预设扩展数据、有序处理链、取消令牌和资源冲突协调等官方接口没有提供的能力才使用 Ext SDK。

同一个 `*.3fui.dll` 可以同时包含：

1. 一个或多个 `IExtFFmpegFreeUIPlugin` 实现；
2. 一个官方兼容 `Entry` 类及其 `SetHost_*` 方法。

Ext 组件可用时，宿主按以下顺序加载双入口插件：

1. 找到 `Entry` 类并注入全部可用的官方回调；
2. 初始化 `IExtFFmpegFreeUIPlugin`，注册 Ext 扩展；
3. 调用官方静态 `Entry()`，完成页面等官方能力注册。

因此官方回调在 Ext `Initialize` 执行前已经可用；一般仍建议把官方注册集中放在 `Entry()` 中，把 Ext 注册集中放在 `Initialize()` 中，避免重复初始化。纯官方插件和纯 Ext 插件的行为保持不变。

宿主首先按原有 `{AssemblyName}.Entry` 约定查找；若未找到，也接受程序集中唯一一个名称为 `Entry` 的非嵌套类型，以兼容程序集名称以 `.3fui` 结尾的 Ext 项目。存在多个候选 `Entry` 时会拒绝加载，插件应只保留一个官方入口。

需要同时兼容纯官方版本或缺少 Ext DLL 的扩展版时，必须使用精确的 `{AssemblyName}.Entry` 类型名；后者不会执行上述宽松查找。文件可以命名为 `MyPlugin.3fui.dll`，但程序集名保持 `MyPlugin`，对应类型名为 `MyPlugin.Entry`。

官方入口的基类、字段、属性、方法签名、静态初始化及实际执行路径应与可选 Ext 依赖隔离；只在函数内部判断 DLL 文件是否存在，不能保证类型解析或 JIT 编译不会提前加载依赖。Ext 专用代码应放入独立类型或按需加载的适配程序集。完整 Ext 环境下可以由 `Initialize(host)` 在完成能力/版本检查后设置共享模式标记，随后由 `Entry()` 选择官方或 Ext 实现；Ext 初始化异常仍会按原规则报告加载失败，不会自动掩盖该异常。

### 4.2 C# 入口

```csharp
using FFmpegFreeUI.Ext.PluginSdk;

namespace MyCompany.MyPlugin;

public sealed class MyPlugin : IExtFFmpegFreeUIPlugin
{
    private readonly List<IDisposable> _registrations = new();

    // 推荐使用组织前缀或反向域名；发布后不要随意修改。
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

### 4.3 VB.NET 入口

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

`Initialize` 在启动加载插件时调用。这里只做版本检查和轻量注册，不要同步扫描大量文件、访问网络或等待外部进程。初始化抛出异常会导致当前插件加载失败。

注册方法返回 `IDisposable`。宿主会跟踪这些句柄，并在插件作用域释放时按相反顺序注销；插件也可保存句柄以便主动提前注销。当前版本没有插件热重载，修改 DLL 后应完全退出并重新启动 FFmpegFreeUI。“插件管理”中的启用/禁用开关也会提示重启，不会在任务进行中强行卸载程序集。

<a id="plugin-metadata"></a>

### 4.4 插件详情元数据

官方 API 插件和 Ext 插件都可以把 `plugin-metadata.json` 嵌入 `*.3fui.dll`。把 UTF-8 JSON 放在插件项目目录，并在项目文件中加入这个资源项。

```xml
<ItemGroup>
  <EmbeddedResource Include="plugin-metadata.json" LogicalName="plugin-metadata.json" />
</ItemGroup>
```

`plugin-metadata.json` 的根值必须是 JSON 对象，编码为 UTF-8，资源大小上限为 64 KiB。根对象中的所有字段均为可选字段，`{}` 也是有效内容。FFmpegFreeUI 在扫描 DLL 时读取该资源，因此停用的插件也可以显示这些资料。

#### 根对象字段

| 字段 | 类型 | 详情卡片中的显示 |
|---|---|---|
| `description` | 字符串 | 插件描述。支持纯文本换行，可在 JSON 字符串中写 `\n`。 |
| `authors` | 人员条目数组 | 作者，按数组顺序显示。 |
| `contributors` | 人员条目数组 | 贡献者，按数组顺序显示。 |
| `license` | 字符串或字符串数组 | 许可证。可以填一个标识，例如 `"MIT"`，或填多个标识组成的数组。 |
| `contact` | 联系对象 | 项目信息的可点击链接。 |

#### 人员条目

`authors` 和 `contributors` 的数组元素可混用以下两种形式。

| 形式 | 字段 | 说明 |
|---|---|---|
| 字符串 | — | 直接填写名称，例如 `"Alice"`。 |
| 对象 | `name` | 必填的非空名称字符串。 |
| 对象 | `contact` | 可选的联系对象，使用下表的字段。个人链接的标签带上该人员的名称。 |

#### 联系对象字段

根对象的 `contact`、作者的 `contact` 和贡献者的 `contact` 共用以下结构。每个字段的值都是字符串，每个字段均可省略。

| 字段 | 值的格式 | 详情卡片中的显示 |
|---|---|---|
| `email` | 电子邮件地址，例如 `alice@example.org` | 「联系邮箱」，点击打开默认邮件应用。 |
| `homepage` | HTTP 或 HTTPS 网址 | 「项目主页」。 |
| `download` | HTTP 或 HTTPS 网址 | 「下载 / 更新」，共用一个入口，适合指向插件发布页。 |
| `issues` | HTTP 或 HTTPS 网址 | 「问题反馈」。 |
| `sources` | HTTP 或 HTTPS 网址 | 「源码」。 |
| `discord` | HTTP 或 HTTPS 网址 | 「Discord」。 |
| 自定义字段名，例如 `Forum` | HTTP 或 HTTPS 网址 | 以字段名显示。 |

网址须为带协议的绝对地址。旧 `update` 字段会被忽略，发布地址统一填在 `download` 中。根对象和人员对象使用表中的小写键名，联系对象的内置键名识别时忽略大小写。

宿主会去掉字符串首尾的空白。未知的根字段、类型不匹配的字段、缺少有效名称的人员条目和无效链接会被忽略。JSON 语法错误、根值类型错误或资源超过大小上限时，详情卡片会显示元数据错误。

#### 完整示例

```json
{
  "description": "为编码队列增加导出任务信息的操作。\n支持批量导出。",
  "authors": [
    "Example Team",
    {
      "name": "Alice",
      "contact": {
        "email": "alice@example.org",
        "homepage": "https://example.org/alice"
      }
    }
  ],
  "contributors": [
    "Bob",
    {
      "name": "Chris",
      "contact": {
        "sources": "https://example.org/chris"
      }
    }
  ],
  "license": ["MIT"],
  "contact": {
    "email": "support@example.org",
    "homepage": "https://example.org/plugin",
    "download": "https://example.org/plugin/releases",
    "issues": "https://example.org/plugin/issues",
    "sources": "https://example.org/plugin/source",
    "discord": "https://example.org/community",
    "Forum": "https://example.org/plugin/forum"
  }
}
```

从试用版迁移时，将文件名和 `LogicalName` 都改为 `plugin-metadata.json`，把发布地址填入 `contact.download`，然后重新编译插件。

#### 与项目文件的对应规则

同一信息可以同时写入 `.vbproj`／`.csproj` 和 JSON。插件管理页以 JSON 中的可选资料为准，缺少的资料从卡片省略。NuGet 包的作者、描述、许可证及项目链接则由项目文件中的打包属性提供。两处都填写时，建议让它们指向相同的作者、授权和项目。 [NuGet 打包属性](https://learn.microsoft.com/en-us/nuget/reference/msbuild-targets#pack-target)

| 信息 | 插件管理页来源 | 项目文件中对应的 NuGet 属性 |
|---|---|---|
| 作者 | `authors` | `<Authors>` |
| 描述 | `description` | `<PackageDescription>`，默认采用 `<Description>` |
| 许可证 | `license` | `<PackageLicenseExpression>` 或 `<PackageLicenseFile>` |
| 项目主页 | `contact.homepage` | `<PackageProjectUrl>` |
| 源码链接 | `contact.sources` | `<RepositoryUrl>` |

插件名称优先使用 Ext 入口提供的 `DisplayName`，再取 DLL 的产品名称，最后使用文件名。可通过项目文件的 `<Product>` 设置产品名称。插件版本依次读取 DLL 的产品版本、文件版本和程序集版本，通常用 `<Version>` 设置。这些程序集信息随 DLL 交付。 [.NET 程序集属性](https://learn.microsoft.com/en-us/dotnet/standard/assembly/set-attributes-project-file)

管理页还显示处理顺序、启用和加载状态、接口类型、文件名和路径、程序集版本及错误。Ext 插件的详情还显示 SDK 程序集引用版本、推断的最低 API 版本和入口登记的 `Id`。

<a id="host-interface"></a>

## 5. 宿主总入口 `IExtFFmpegFreeUIHost`

| 成员 | 含义 |
|---|---|
| `ApiVersion` | 宿主实际支持的 Ext Plugin API 版本；注册新能力前应检查。 |
| `HostVersion` | FFmpegFreeUI 主程序集版本字符串，可用于诊断，不建议依赖字符串比较实现功能开关。 |
| `PageEntries` | v2.4 主导航和参数面板一级导航中的插件页面入口注册表。 |
| `EncodingQueueToolbar` | v2.4 编码队列顶部工具栏的插件控件注册表。 |
| `ContextMenus` | v2.6 编码队列列表右键菜单注册表。 |
| `PluginSettings` | v2.4 插件管理页面中的可选插件设置页注册表。 |
| `PresetOverview` | v2.5 基于完整预设快照生成插件私有参数总览行的注册表。 |
| `Ui` | UI 扩展注册表。 |
| `Pipeline` | 处理链注册表。 |
| `Behaviors` | 原生稳定行为点注册表。 |
| `Resources` | 共享资源访问声明和冲突协调注册表。 |
| `ParameterPanel` | v2.3 参数页、全部原生控件及其稳定锚点目录。 |
| `Commands` | v2.3 声明式 FFmpeg 参数和外部命令步骤注册表。 |
| `Log(level, message, exception)` | 写插件诊断信息；当前实现输出到调试器，不等同于任务日志。 |

v2.3～v2.6 都直接把新能力加入基础宿主接口，插件不需要转换成其他版本接口。使用相应成员前应检查宿主能力版本：

```csharp
if (host.ApiVersion < new Version(2, 4, 0))
{
    throw new NotSupportedException("需要 Ext Plugin API 2.4");
}

var pageTargets = host.PageEntries.AvailableTargets;
var toolbarTargets = host.EncodingQueueToolbar.AvailableTargets;

// 只有插件确实需要设置页面时才注册；每个 Ext 插件最多一个。
host.PluginSettings.RegisterPage(
    new ExtPluginSettingsPageExtension(CreateSettingsPage));

if (host.ApiVersion < new Version(2, 5, 0))
{
    throw new NotSupportedException("需要 Ext Plugin API 2.5");
}

var overview = host.PresetOverview;
```

已编译的 v2.2 至 v2.5 插件可以继续在 v2.6 宿主运行。SDK 程序集版本维持 `2.0.0.0`，新菜单接口使用 `2.6.0` 契约。使用新成员前先检查 `ApiVersion`，或者把最低宿主版本写在插件发布说明中。

`ExtPluginLogLevel` 包含：

- `Trace`：高频诊断；
- `Information`：初始化或正常状态；
- `Warning`：功能降级或可恢复问题；
- `Error`：插件错误，可附带异常。

需要让用户在当前编码任务日志中看到信息时，使用管线上下文的 `ReportProgress` 或 `ReportResult`，不要只调用 `host.Log`。

<a id="ui-extension"></a>

## 6. UI：修改原生参数与增加控件

本节包含“给现有控件加能力”和“给页面加新控件”两条路线：

| 需求 | 接口 | 阅读位置 |
|---|---|---|
| 给原生下拉框增加一个受宿主管理的选项 | `RegisterChoice` | 6.1 |
| 在已有稳定锚点插入、装饰或替换控件 | `Register` | 6.2～6.6 |
| 查找任意参数页或原生控件 | `ParameterPanel` | 6.7 |
| 在任意参数页顶部或底部增加控件 | `ParameterPanel` + `Register` | 6.8 |
| 在主导航或参数导航插入页面入口 | `PageEntries` | 6.9.1 |
| 在编码队列工具栏插入控件 | `EncodingQueueToolbar` | 6.9.2 |
| 只在插件管理器中提供一个设置页 | `PluginSettings` | 6.10 |

优先级原则：能用 `RegisterChoice` 或插入型锚点完成的功能，不要直接修改 `AnchorControl`。安全 API 由宿主维护稳定 ID、顺序、注销清理和预设回退；原始控件仅作为兼容旧插件及少数深度场景的逃生口。

<a id="safe-choice-extension"></a>

### 6.1 向原生下拉框添加安全选项

下面的选项显示在“全局质量控制方式”原生下拉框中，但原生预设仍按 CRF 捕获。插件卸载后该选项会被删除；预设恢复时由插件状态决定是否重新选中。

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

`choiceId` 是插件选项的持久语义标识，必须全局唯一且发布后保持不变。不要读取或保存它的 `SelectedIndex`。`nativeFallbackChoiceId` 必须是 `ExtFFmpegFreeUIUiChoices` 中的原生选项；它决定原生联动和预设枚举怎样理解插件选项。

同一锚点的插件选项按 `Order → PluginId → ExtensionId` 排列。宿主在离开选项时恢复 `DisabledAnchors` 的原启用状态，在注销时移除选项；多个插件不能注册相同的 `choiceId`。

### 6.2 注册普通 UI 扩展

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

`ExtPluginUiExtension` 成员：

| 成员 | 规则 |
|---|---|
| `Id` | 当前插件内全局唯一；同一插件不能在不同锚点复用同一扩展 ID。 |
| `AnchorId` | 宿主公开的稳定锚点 ID。优先使用 `ExtFFmpegFreeUIUiAnchors` 常量。 |
| `Order` | 同一锚点内从小到大排列。相同值再按插件 ID、扩展 ID 排序。 |
| `CreateControl` | 每个参数面板实例都会调用；插入型返回新控件，装饰型必须返回 `null`/`Nothing`。 |
| `Cleanup` | v2.3 可选回调；扩展注销或界面销毁时在 UI 线程调用。必须在这里移除给原生控件添加的事件并恢复主动修改的属性。 |
| `Mode` / `ResourceId` / `ResourceAccess` | 默认只插入/装饰；替换原生控件必须使用 `ReplaceAnchor`，并以描述符给出的资源 ID 申请 `Exclusive`。 |

`AvailableAnchors` 同时包含 6 个传统合同锚点和 v2.3 当前参数面板目录中的动态锚点。插件加载前主参数面板目录已经建立；仍应在注册前检查目标 ID，便于兼容不同宿主版本。

### 6.3 6 个传统 UI 锚点

这些 v2.2 兼容锚点都位于“参数面板 → 视频参数｜质量”，在 v2.3 中继续原样可用。UI 锚点只决定界面位置，不会自动修改预设或处理链；需要持久化和参数生效时，应配合 `StateJson` 与声明式命令或管线阶段。

| SDK 常量 / ID | 类型与位置 | 可做的事情 | 限制 |
|---|---|---|---|
| `ParametersVideoQualityMode` / `ext.parameters.video.quality.mode` | 装饰型；全局质量控制方式下拉框 | 只读观察和无障碍装饰；添加选项应使用 `RegisterChoice` | 工厂必须返回 `null`/`Nothing`；禁止直接增删或重排 `Items`。 |
| `ParametersVideoQualityParameterName` / `ext.parameters.video.quality.parameter-name` | 装饰型；质量参数名控件 | 读取或填写 `-crf`、`-cq` 等参数名 | 原生捕获仍按宿主逻辑执行。 |
| `ParametersVideoQualityValue` / `ext.parameters.video.quality.value` | 装饰型；质量值输入框 | 读取、填写、清空或锁定质量值 | 耗时计算不能阻塞 UI，应放到异步任务阶段。 |
| `ParametersVideoQualityAfterGlobal` / `ext.parameters.video.quality.global.after` | 插入型；全局质量控制行之后 | 插入与质量策略配套的下拉框、输入框、按钮和说明 | 工厂返回一个新控件。 |
| `ParametersVideoQualityBeforeAdvanced` / `ext.parameters.video.quality.advanced.before` | 插入型；比特率区域之后、进阶质量控制之前 | 插入高级参数生成器、校验按钮或摘要 | 只是视觉位置，参数仍需写入预设或命令上下文。 |
| `ParametersVideoQualityPageBottom` / `ext.parameters.video.quality.page.bottom` | 插入型；进阶参数编辑区域之前的公开插槽 | 插入后处理开关或工具栏 | 名称是兼容性合同，不应假设它永远是滚动页面绝对末尾。 |

<a id="ui-context"></a>

### 6.4 `IExtPluginUiContext` 全部成员

| 成员 | 含义 |
|---|---|
| `PluginId` | 当前插件入口 ID。 |
| `ExtensionId` | 当前 UI 扩展 ID。 |
| `AnchorId` | 当前锚点 ID。 |
| `SurfaceId` | 当前参数面板实例 ID；多个面板实例之间不同。 |
| `AnchorControl` | 高风险逃生口。读取/监听可声明 `Observe`；直接修改前必须声明相应资源，并在注销时完整还原。 |
| `ContainerControl` | 插入型锚点由宿主创建的容器；装饰型为 `null`/`Nothing`。 |
| `GetAnchorControl(anchorId)` | 获取同一参数面板实例中的另一个公开锚点控件；不可用时返回空。 |
| `StateJson` | 当前参数面板实例中、按插件 ID 隔离的持久化 JSON。默认是 `{}`。 |
| `StateRestored` | 宿主从另一个预设恢复该插件状态后触发。 |
| `RequestParameterRefresh()` | 请求刷新参数总览和命令预览。 |

同一插件在一个参数面板中注册的多个 UI 扩展共享一份 `StateJson`；不同插件按插件 ID 隔离。赋给`StateJson` 的内容必须是有效 JSON，宿主会解析并规范化，损坏的 JSON 会抛出异常。

### 6.5 插入型控件与状态持久化示例

```csharp
private sealed class PluginState
{
    public int Version { get; set; } = 1;
    public bool Enabled { get; set; }
    public string Value { get; set; } = "32";
}

private static Control CreateQualityOptions(IExtPluginUiContext context)
{
    var row = new FlowLayoutPanel
    {
        AutoSize = true,
        Dock = DockStyle.Top,
        WrapContents = false
    };
    var enabled = new CheckBox { AutoSize = true, Text = "启用插件质量值" };
    var value = new TextBox { Width = 100 };
    var refresh = new Button { AutoSize = true, Text = "刷新预览" };
    row.Controls.AddRange(new Control[] { enabled, value, refresh });

    var restoring = false;

    PluginState ReadState()
    {
        try
        {
            return JsonSerializer.Deserialize<PluginState>(context.StateJson) ?? new();
        }
        catch (JsonException)
        {
            return new PluginState();
        }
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
        finally
        {
            restoring = false;
        }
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

每次调用控件工厂必须创建新的控件，不能复用已经有 `Parent` 的全局实例。订阅 `StateRestored` 后，应在
控件释放时取消订阅；恢复期间使用保护标志，避免 `TextChanged` 等事件形成写回和刷新循环。

### 6.6 装饰型锚点示例

```csharp
private static Control? DecorateQualityValue(IExtPluginUiContext context)
{
    context.AnchorControl.AccessibleDescription = "插件可以辅助填写该质量值";

    var modeControl = context.GetAnchorControl(
        ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityMode);
    // 可以读取或协调另一个公开锚点，但不要依赖宿主私有类型。

    return null; // 装饰型锚点必须返回 null。
}
```

如果装饰型工厂返回了控件，宿主会释放该控件并报错。

<a id="parameter-panel-catalog"></a>

### 6.7 v2.3 参数面板目录与全部控件

`IExtFFmpegFreeUIHost.ParameterPanel` 提供两个只读快照：

| 集合 | 描述符关键字段 |
|---|---|
| `AvailablePages` | `PageId`、显示名以及该页的 `TopAnchorId` / `BottomAnchorId`。 |
| `AvailableControls` | `ControlId`、所属页、层级路径、设计器名称、控件类型、`AnchorId`、`ResourceId`、默认值属性名。 |

宿主会收录主参数页、内嵌子页以及已经实例化的画面参数弹窗。页面 ID 包括 `overview`、`presets`、`output`、`decoder`、`video-encoder`、`video-frame`、`video-quality`、`color`、`frame-server`、`audio`、`trim`、`filter-order`、`custom*`、`stream-control`、`additional`、`metadata`、`chapters`、`attachments` 和 `video-frame-*`。不要依靠这段文字穷举；始终枚举 `AvailablePages`。

ID 规则由 `ExtFFmpegFreeUIParameterPanelIds` 定义：

- 页面插槽：`ext.parameters.page.{pageId}.top` / `.bottom`；
- 控件锚点：`ext.parameters.control.{pageId}.{escaped-control-path}`；
- 控件资源通常以 `ext.parameters.control-resource.` 开头；存在传统别名时可能返回传统资源 ID，所以必须使用描述符的 `ResourceId`，不要自行拼接。

控件路径以设计器 `Name` 为主，发布后按兼容合同维护。上游新增控件会自然出现在目录；插件必须按 `PageId + ControlName` 或已保存的 `AnchorId` 查找，并在目标缺失时降级，不得按控件序号或私有窗体字段反射查找。

下面示例修改音频编码器控件。目录只提供描述信息；取得真实控件仍统一通过 `Ui.Register`，因此每个参数面板实例都有独立上下文和完整生命周期：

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
            var oldDescription = context.AnchorControl.AccessibleDescription;
            EventHandler changed = (_, _) => host.Log(
                ExtPluginLogLevel.Trace, context.AnchorControl.Text);
            _audioEncoderSnapshots[key] = (oldDescription, changed);
            context.AnchorControl.AccessibleDescription = "由插件增强";
            context.AnchorControl.TextChanged += changed;
            return null;
        })
    {
        Cleanup = context =>
        {
            var key = $"{context.SurfaceId}:{context.ExtensionId}";
            if (!_audioEncoderSnapshots.TryRemove(key, out var snapshot)) return;
            context.AnchorControl.TextChanged -= snapshot.Changed;
            if (!context.AnchorControl.IsDisposed)
                context.AnchorControl.AccessibleDescription = snapshot.Description;
        }
    }));
}
```

示例按 `SurfaceId + ExtensionId` 分别保存每个界面实例的快照。只改无障碍文本可声明 `OrderedTransform`；完整替换控件必须将 UI 扩展设为 `ReplaceAnchor`，并使用同一 `ResourceId` 的 `Exclusive`。读取可用 `Observe`。修改会影响原生预设捕获的值时，调用 `RequestParameterRefresh()`。

`ExtPluginControlAccess` 可在不引用 LakeUI 的情况下按公开属性读写：`TryGetValue` / `TrySetValue` 使用描述符所示的默认值语义，`TryGetProperty` / `TrySetProperty` 可处理 `Text`、`Checked`、`Value`、`Enabled`、`Visible` 等公共属性并执行常见类型转换。调用方必须处于控件所属 UI 线程。

<a id="insert-controls-on-page"></a>

### 6.8 在任意参数页增加控件

使用页面描述符的顶部或底部锚点，无需修改设计器，也无需依赖页面私有布局：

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

页面插槽内的插件控件按 `Order → PluginId → ExtensionId` 排列。控件由宿主容器持有并随页面释放；插件订阅其他对象事件时仍应在控件 `Disposed` 或扩展 `Cleanup` 中解绑。

<a id="page-entry-and-toolbar"></a>

### 6.9 v2.4 页面入口与编码队列工具栏

v2.4 将这两类能力分成两个独立注册表：`host.PageEntries` 只负责完整页面及其导航入口，`host.EncodingQueueToolbar` 只负责编码队列顶栏控件。它们与前面的 `host.Ui` 不同：

| 需求 | 使用接口 |
|---|---|
| 在现有参数页**内部**增加一行控件 | `host.ParameterPanel` + `host.Ui.Register` |
| 在主窗口左侧 TabList 中增加一个可进入的新页面 | `host.PageEntries.RegisterPage`，目标区域为 `MainTabList` |
| 在参数面板左侧 TabList 中增加一个新页面 | `host.PageEntries.RegisterPage`，目标区域为 `ParameterPanelTabList` |
| 在编码队列顶部按钮组增加按钮、下拉框或其他控件 | `host.EncodingQueueToolbar.RegisterControl` |

每个目标都使用稳定的 `ext.` ID。先枚举实际可用目标，再用 SDK 常量注册；不要读取导航索引、按钮名称或反射宿主私有字段：

```csharp
foreach (var target in host.PageEntries.AvailableTargets)
    host.Log(ExtPluginLogLevel.Trace,
        $"页面目标：{target.DisplayName} / {target.TargetId} / {target.Area}");

foreach (var target in host.EncodingQueueToolbar.AvailableTargets)
    host.Log(ExtPluginLogLevel.Trace,
        $"工具栏目标：{target.DisplayName} / {target.TargetId}");
```

#### 可用目标常量

| 区域 | SDK 常量 |
|---|---|
| 左侧主导航 | `ExtFFmpegFreeUIPageTargets.MainStart`、`MainEncodingQueue`、`ParametersOverview`、`MainParameters`、`MainAgent`、`MainStudios`、`MainMediaInfo`、`MainDebugPlayer`、`MainPerformance`、`MainIntegratedTools`、`MainSettings`、`MainSupporters`、`MainPluginManager` |
| 参数面板一级导航 | `ExtFFmpegFreeUIPageTargets.ParametersPresets`、`MainPrepareFiles`、`ParametersOutput`、`ParametersDecoder`、`ParametersVideoEncoder`、`ParametersVideoFrame`、`ParametersVideoQuality`、`ParametersColor`、`ParametersFrameServer`、`ParametersAudio`、`ParametersTrim`、`ParametersFilterOrder`、`ParametersCustom`、`ParametersStreamControl`、`ParametersAdditional` |
| 编码队列顶栏 | `ExtFFmpegFreeUIToolbarTargets.EncodingQueueTaskMenu`、`EncodingQueueStart`、`EncodingQueuePause`、`EncodingQueueResume`、`EncodingQueueStop`、`EncodingQueueRemove`、`EncodingQueueReset`、`EncodingQueueLocate` |

> 6.5.1 扩展版调整了入口位置：参数总览位于主导航，准备文件位于参数面板的“预设管理”下方。两个目标保留历史 ID，已有插件不用改常量；`Area` 表示当前实际区域。插在 `ParametersOverview` 前后的插件页面仍可随预设保存状态，插在 `MainPrepareFiles` 前后的页面仍仅保存会话状态。

`ExtPluginRelativePosition.Before` / `After` 的含义随区域变化：对纵向页面导航分别是目标的**上方/下方**，对横向编码队列工具栏分别是目标的**左侧/右侧**。

<a id="page-entries"></a>

#### 6.9.1 注册任意数量的页面入口

下面分别在左侧“编码队列”下方和参数面板“音频参数”下方注册页面。继续调用 `RegisterPage` 即可增加更多页面，没有数量上限；每个 `Id` 必须在当前插件内唯一：

```csharp
if (host.ApiVersion < new Version(2, 4, 0))
    throw new NotSupportedException("需要 Ext Plugin API 2.4");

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

`CreatePage` 在 UI 线程调用，每次必须返回一个未被其他容器占用的新 `Control`；优先返回 `UserControl` 或 `Panel`。宿主会把它设为 `DockStyle.Fill`。同一目标、同一侧的页面按 `Order → PluginId → Id` 排列；列表中的插件全局顺序不会替代这里的页面布局顺序。

`IExtPluginPageContext` 提供 `PluginId`、`ExtensionId`、`TargetId`、`Area`、`Position`、`PageControl`、`SupportsPresetState`、`StateJson`、`StateRestored` 和 `RequestParameterRefresh()`。其中：

- `SupportsPresetState` 为 `true` 时，`StateJson` 会随 v6 预设保存和恢复；同一插件的其他参数 UI 扩展共享这份按插件 ID 隔离的 JSON，多个页面应在 JSON 中使用各自字段；
- `SupportsPresetState` 为 `false` 时，`StateJson` 只保留到当前页面实例被释放。请检查此属性，不要根据导航区域或 ID 前缀推断预设状态能力；
- `PageControl` 在执行 `CreatePage` 时还是 `null`，工厂返回后才可在 `Cleanup` 中读取；
- 关联参数面板状态的页面可以调用 `RequestParameterRefresh()` 更新总览和预览（包括移到主导航的总览目标）；未关联参数面板的页面调用时不执行操作。

若插件页面要自动获得 FFmpegFreeUI 的个性化背景和“超容器背景映射”，页面底板必须是 **LakeUI 的 `ModernPanel`**，控件名称必须精确为 `ModernPanel1`，并设为 `DockStyle.Fill`。普通 WinForms 页面不需要依赖 LakeUI，也能正常显示，只是不会自动获得这项背景映射。

可运行的验证样例见独立的 [LakeUI 背景测试插件](../Samples/FFmpegFreeUI.Ext.BackgroundTest/README.md)：左侧页面使用直接根容器，插件管理设置页使用嵌套根容器，两页都能单独开关插件自己的背景。现有 C# 综合示例仍保持纯 WinForms，不依赖 LakeUI。

当前宿主运行 **LakeUI 5.502.0**，该包要求 .NET 11。新建 LakeUI 页面时，将插件目标设为 `net11.0-windows10.0.17763.0` 并使用与目标宿主一致的编译引用；SDK 仍可引用现有的 .NET 10 版本。已有按 LakeUI 5.201 或更早版本编译的插件不必仅因宿主升级而自动重新编译，但必须另做运行时与视觉兼容验证。引用必须限制为编译用途，插件发布目录中只能放插件自己的程序集，不能携带私有的 `LakeUI.dll`：

```xml
<PackageReference Include="LakeUI"
                  Version="[5.502.0]"
                  PrivateAssets="all"
                  ExcludeAssets="runtime" />
```

这项引用只允许使用经实际 FFmpegFreeUI 版本验证仍兼容的公开类型；它不会把 LakeUI 变成 Ext SDK 的稳定 ABI。使用了 LakeUI 控件的插件必须在目标 FFmpegFreeUI 发行版中做视觉回归，不能只以插件项目编译成功为依据。

LakeUI 5 的每个 GPU 控件拥有独立 HWND 和 swap-chain。`Visible`、`Size`、`Parent`、`Dock`、页面切换以及 `BackgroundSource` 失效会分别影响这些 presenter。原生 WinForms 的“透明”控件并不是真正透明，它会要求父控件通过 GDI/`WM_PAINT` 重绘背景；当它与 GPU swap-chain 混合时，可能把空白或旧的 GDI 帧重新合成到 GPU 画面上，表现为黑块、重复文字、滚动拖影，且控件的 `Bounds`、`Visible` 和 presenter 实例看起来都可能完全正常。

因此页面应遵守以下规则：

- 不需要透出背景时，使用普通 WinForms 控件，但给容器和标签设置明确的不透明背景色；
- 自定义整页需要透出背景时，以名为 `ModernPanel1` 的 `ModernPanel` 作为根底板；动态插入宿主页面的一组控件也应以一个 `ModernPanel` 作为该组的 GPU 根，而不是透明 `UserControl`；
- 组根的 `BackgroundSource` 指向宿主提供的外层背景源，组内 LakeUI 控件的 `BackgroundSource` 再指向这个组根。需要透明文字时使用 `HtmlColorLabel` 等 LakeUI GPU 控件；
- LakeUI 控件应直接放在 GPU 根下，或放进同样采用 LakeUI 合成路径的容器。不要在它们与 GPU 根之间夹入透明的原生 `Panel`、`TableLayoutPanel` 等布局容器；可在根容器的 `OnLayout` 中按 DPI 计算边界，且仅在边界变化时设置 `Bounds`；
- 不要用长延时、循环 `Invalidate`、频繁 `Timer` 或反复切换 `Visible` 掩盖旧帧，这些做法会增加 GPU/CPU 开销且不能消除两套合成路径；
- 页面切换后应同时测试个性化背景开/关、滚动、缩放、最小化/恢复和目标 DPI，并通过真实桌面捕获检查最终 swap-chain 输出。

首次显示尚未创建 presenter 的复杂页面时，0～50 ms 内可能仍是上一帧或空表面，不能仅凭这一帧判定异常。本项目对官方 6.2.13 与合并版做了同条件捕获：参数面板约 250 ms 已完成首帧。只有在官方基线已经稳定后仍长期存在黑块、旧帧、文字截断，或重复切换后持续恶化，才应按合成问题排查。

`ModernComboBox` 的关闭动画默认约 300 ms。弹层打开时改变选中项会立即更新控件文字，但 `SelectedIndexChanged` 会延迟到关闭动画结束后发送；插件不要另加 Timer 猜测选择结果，应在该事件到达后更新自己的页面状态。

<a id="encoding-queue-toolbar"></a>

#### 6.9.2 在编码队列按钮左侧或右侧插入控件

下面在“定位”按钮右侧增加一个普通 WinForms 按钮：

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
                var button = new Button
                {
                    AutoSize = false,
                    Width = 96,
                    Text = "评分报告"
                };
                button.Click += (_, _) => OpenScoreReport();
                return button;
            })
        {
            Order = 100
        }));
}
```

工具栏工厂可以返回按钮、下拉框、标签或包含多个子控件的小型容器。宿主会将其高度统一为 `IExtPluginToolbarContext.RecommendedHeight`，清除外边距，并在插入/移除后重新计算原生按钮组居中位置；插件负责设置合适的宽度。普通 WinForms 工具栏控件应使用明确的不透明背景；若必须透出 LakeUI 背景，则遵守上一节的 GPU 控件和 `BackgroundSource` 规则。`DeviceDpi` 可用于 DPI 尺寸计算，`ToolbarControl` 和 `TargetControl` 只应用于读取布局信息，不要修改或重新挂载原生控件。`ExtensionControl` 与页面上下文相同，在工厂执行期间为 `null`，返回后可在 `Cleanup` 中使用。

同一目标、同一侧的工具栏控件按 `Order → PluginId → Id` 排列。控件数量虽不受 API 限制，但顶栏宽度有限，应保持紧凑；耗时工作不要阻塞点击事件所在的 UI 线程。注册返回的 `IDisposable` 被释放或插件作用域结束时，宿主会移除页面/控件并调用 `Cleanup`。当前插件管理器不热卸载程序集，正常安装、替换、启用或停用插件仍应重启应用。

<a id="plugin-settings-page"></a>

### 6.10 v2.4 插件管理内设置页

如果插件只需要一个配置页面，不需要长期占用主窗口最左侧导航，使用 `host.PluginSettings.RegisterPage(...)`。注册成功后，插件管理器会点亮该插件详情标题右侧的设置齿轮；没有注册、插件未加载或加载失败时，齿轮保持灰色且不可点击。

```csharp
private IDisposable? _settingsRegistration;

public void Initialize(IExtFFmpegFreeUIHost host)
{
    _settingsRegistration = host.PluginSettings.RegisterPage(
        new ExtPluginSettingsPageExtension(context =>
        {
            return new MyPluginSettingsControl
            {
                Dock = DockStyle.Fill
            };
        })
        {
            Cleanup = context =>
            {
                // 解除设置页对外部对象的事件订阅；不要再次 Dispose PageControl。
            }
        });
}
```

约定如下：

- 每个 `IExtFFmpegFreeUIPlugin.Id` 最多注册一个设置页；重复注册会抛出异常。
- `CreatePage` 在用户点击齿轮时于 UI 线程调用，每次都应返回一个未被其他容器占用、尚未释放的新 `Control`。最小做法是返回普通 WinForms `Panel`，将它和内部布局容器、标签、复选框设置为不透明背景；[示例插件设置页](../Samples/FFmpegFreeUI.Ext.PluginApi.Sample/SamplePlugin.Settings.cs)不依赖 LakeUI。
- 如果插件另外需要透出个性化背景，可直接返回名为 `ModernPanel1` 的 LakeUI `ModernPanel` 根容器，或返回包含该根容器的 `UserControl`；与普通插件页面一样，该面板必须设置 `DockStyle.Fill`。宿主会查找它，并把它的 `BackgroundSource` 接到插件管理器的设置页底板；子级 LakeUI 控件再以该根容器为 `BackgroundSource`。不要在中间加入透明的原生 WinForms `Panel`、`FlowLayoutPanel`、`Label` 等，以免出现黑块或文字重叠。完整做法见[页面背景与 LakeUI 5 合成规则](#page-entries)。
- 设置页会填满插件管理器的内容区域。用户点击“返回插件详情”时，页面控件会被释放；下次进入会重新调用工厂。
- `IExtPluginSettingsPageContext.PageControl` 在工厂执行期间为 `null`，工厂返回后可在 `Cleanup` 中读取。
- 宿主只负责入口和页面生命周期，不替插件保存全局配置。插件应把设置写入自己的配置文件，并在创建新页面时重新读取；不要把全局插件配置写入随编码预设保存的 `StateJson`。
- 设置页中的耗时读取、联网检查或模型扫描应异步执行，不要阻塞 UI 线程。
- 纯官方 API 插件不能直接注册此入口；同一 DLL 同时提供官方 `Entry` 与 Ext 入口时，可以由 Ext 入口注册设置页。

注册返回值由宿主自动跟踪，插件也可以保存并提前释放。释放注册会使齿轮立即变灰，并关闭已经创建的设置页。

<a id="preset-overview"></a>

### 6.11 v2.5 预设总览行提供器

只装饰参数面板中的 `MTB_预设参数总览` 控件并不能正确覆盖所有场景：装饰回调属于某个当前 UI 实例，只能直接取得该实例的 `StateJson`；用户在预设管理器中选中磁盘上的另一个预设时，正在生成总览的并不是当前参数面板状态。

需要在参数面板、预设管理器和宿主其他预设总览中显示插件私有参数时，注册 `host.PresetOverview.RegisterRowProvider(...)`。宿主每次都把**本次正在生成总览的完整预设快照**交给插件：

```csharp
if (host.ApiVersion < new Version(2, 5, 0))
{
    throw new NotSupportedException("需要 Ext Plugin API 2.5");
}

_registrations.Add(host.PresetOverview.RegisterRowProvider(
    new ExtPluginPresetOverviewRowProvider(
        "private-options",
        context =>
        {
            var state = JsonSerializer.Deserialize<MyPresetState>(
                            context.PluginStateJson)
                        ?? new MyPresetState();

            if (state.Enabled)
            {
                context.Rows.Add(new ExtPluginPresetOverviewRow(
                    $"插件质量策略：CRF {state.Crf}")
                {
                    Order = 10
                });
            }

            if (state.DeleteSourceAfterComplete)
            {
                context.Rows.Add(new ExtPluginPresetOverviewRow(
                    "编码完成后删除源文件")
                {
                    Order = 20,
                    Level = ExtPluginPresetOverviewRowLevel.Warning
                });
            }
        })
    {
        Order = 100
    }));
```

上下文和输出约定：

- `PresetJson` 是本次总览对应的完整 v6 预设 JSON，可能来自当前参数面板，也可能来自预设管理器中选中的预设；它是只读快照。插件需要同时查看原生字段时解析它，但必须保留对未知字段的兼容。
- `PluginStateJson` 是宿主按当前插件 ID 从 `PresetJson` 的 `插件扩展数据[PluginId]` 中提取并规范化的私有 JSON；没有状态或状态损坏时为 `{}`。通常优先解析这个字段。
- 插件向 `Rows` 添加 `ExtPluginPresetOverviewRow`。一个对象只表示一行，换行会被压成空格，空文本会被忽略；`Order` 只控制同一提供器返回的多行顺序；`Level` 可选 `Normal`、`Warning`、`Error`。
- 不同插件先按插件管理器的全局顺序执行，再按提供器 `Order → PluginId → ProviderId` 排列。调整插件顺序会从下一次总览刷新开始生效。
- 回调是同步且可能被频繁调用的纯展示函数。不要访问网络、启动进程、写文件、修改预设或依赖当前页面控件；需要改变命令时仍使用 `RegisterParameterProvider` 或处理链。
- 某个提供器抛出异常时，宿主会跳过它的正常输出、记录调试信息，并追加一条错误级别总览行；其他插件的总览仍会继续生成。

旧插件仍可继续装饰总览控件，但正式的私有参数展示应迁移到该提供器。这样插件只实现一次解析逻辑，就不会再出现“当前参数面板能显示，预设管理器中的已保存预设却不显示”的差异。

<a id="encoding-queue-context-menu"></a>

### 6.12 v2.6 编码队列列表右键菜单

在 `Initialize(host)` 中使用 `host.ContextMenus`。`RegisterItem` 新增一项，指定 `TargetId` 可插在原生项上方或下方，省略目标则追加到末尾。`ReplaceItem` 可以修改文字、替换点击回调，或同时替换两者。只提供 `Text` 会继续执行原操作。

```csharp
if (host.ApiVersion >= new Version(2, 6, 0) && host.ContextMenus is { } menus)
{
    var target = ExtFFmpegFreeUIEncodingQueueMenuTargets.CopyCommandLine;
    var added = menus.RegisterItem(new ExtPluginContextMenuItem(
        "copy-input-paths", "复制输入文件路径",
        context => Clipboard.SetText(string.Join(Environment.NewLine,
            context.SelectedTasks.Select(task => task.InputPath))))
    {
        TargetId = target,
        Position = ExtPluginRelativePosition.Before,
        IsVisible = context => context.SelectedTasks.Any(task => task.InputPath.Length > 0)
    });
    var renamed = menus.ReplaceItem(target,
        new ExtPluginContextMenuReplacement { Text = "复制任务命令行" });

    // 需要主动注销时，保存 added 和 renamed 并调用 Dispose()。
}
```

| 原生菜单项 | `ExtFFmpegFreeUIEncodingQueueMenuTargets` 成员 |
|---|---|
| 打开任务日志 | `OpenTaskLog` |
| 定位输出 | `LocateOutput` |
| 复制命令行 | `CopyCommandLine` |
| 查看任务参数 | `ViewTaskParameters` |

- `AvailableTargets` 列出当前支持的稳定 ID。同一插件可注册多个菜单项，各自使用唯一的 `Id`。一个插件对同一个原生目标注册一次替换。
- 每次右键打开菜单时重新评估 `IsVisible` 和 `When`。`ClickedTask` 是鼠标下方的任务，点在空白处时为 `null`。`SelectedTasks` 是宿主处理本次右键选中行为后的任务快照。点击操作收到同一份快照。
- 多个插件替换同一项时，按插件管理页从上到下选择第一个 `When` 满足的替换。同一目标同一侧的新增项也使用该顺序。同一插件的新增项按注册顺序显示。
- 条件与点击操作均在 UI 线程执行，适合短操作。替换回调接管该次点击。释放注册句柄后，下次打开菜单时即移除该注册。
- 同一个 DLL 若还要在 v2.5 或更早的 SDK 上运行，把访问新菜单类型的代码放入单独的非内联方法，在检查 `host.ApiVersion` 后调用。使用编译期合同项目引用或本地包即可练习本节示例。

<a id="pipeline-and-commands"></a>
<a id="pipeline-registration"></a>

## 7. 命令与任务：处理链和声明式命令

这两套接口解决的问题不同：

| 需求 | 接口 | 阅读位置 |
|---|---|---|
| 在某个生命周期阶段执行逻辑或修改上下文 | `host.Pipeline.Register` | 7.1～7.4，并结合第 9、10、16 节 |
| 给 FFmpeg 命令增加参数 | `host.Commands.RegisterParameterProvider` | 7.5 |
| 给编码计划增加独立外部进程 | `host.Commands.RegisterStepProvider` | 7.6 |

### 7.1 注册处理器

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

`ExtPluginPipelineHandler` 成员：

| 成员 | 规则 |
|---|---|
| `Id` | 当前插件内全局唯一；不能在不同阶段复用同一处理器 ID。 |
| `StageId` | 必须是宿主支持的阶段；使用 `ExtFFmpegFreeUIPipelineStages` 常量。 |
| `Order` | 同一阶段内从小到大执行。 |
| `Callback` | 签名为 `ValueTask Callback(ExtPluginPipelineContext, CancellationToken)`。 |

<a id="pipeline-ordering"></a>

### 7.2 同阶段多个插件如何执行

对同一个上下文，同一阶段的处理器不是并行执行，而是按下面的稳定顺序逐个等待：

1. “插件管理”中该插件的全局顺序；
2. 同一插件或同一全局位置内，处理器 `Order` 从小到大；
3. 再按插件 ID；
4. 仍相同时按处理器 ID。

每个处理器成功返回后，宿主把它对上下文的修改复制回共享上下文，所以下一个处理器能看到前一个处理器的修改，也可能再次覆盖这些修改。不同阶段的 `Order` 互不比较。

<a id="plugin-manager-order"></a>

#### 插件管理器的全局顺序

主页面“插件管理”列出 `Plugin` 目录中的所有 `*.3fui.dll`。它会显示插件是否启用、官方 API / Ext API / 双接口类型、插件和程序集版本、Ext SDK 程序集引用版本、推断的最低 Ext API 版本、实际 Ext 插件 ID、加载状态与错误。类型和最低 API 是在不执行插件代码的情况下读取程序集元数据得到的；“最低 API”属于保守推断，插件发布说明仍应明确写出真实要求。

拖动列表或使用上移/下移会立即改变后续调用的全局顺序：

- 官方 `task.*` 事件按插件全局顺序逐个调用，同一插件的多个订阅再按注册先后调用；
- Ext 管线处理器、声明式参数提供器和命令步骤提供器先按插件全局顺序，再按各自 `Order`；
- 行为点必须先保持 `BeforeNative → ReplaceNative → AfterNative` 的阶段语义，每个阶段内部才按插件全局顺序和处理器 `Order`；
- UI 扩展仍按锚点内自己的 `Order` 排列，插件管理顺序不会改变页面布局。

新安装且从未排序的环境中，所有插件的全局优先级相同，Ext 宿主继续按原有 `Order → PluginId → HandlerId` 规则执行，以兼容旧插件。第一次手动调整列表后，全局顺序成为第一排序键，并写入 `Plugin/ExtPluginManager.json`。排序对已经加载的回调立即生效；若顺序改变了启动时的资源抢占结果或插件当前加载失败，仍需重启后重新加载。

官方队列订阅类型是同步 `Action`。宿主能保证“前一个回调返回后再调用下一个”，但无法等待插件在回调内部自行启动且未等待的后台任务。需要确保评分完成后才能删除源文件时，应把这类工作放入可等待的 Ext 异步阶段，或者让官方回调在工作真正完成后才返回。

#### 严格顺序的回调规则

对顺序有硬性要求时，处理器必须把它的真实完成状态交给宿主等待。下面的写法会等待评分完成，因此同阶段中排在后面的插件不会提前执行：

```csharp
private static async ValueTask ScoreAsync(
    ExtPluginPipelineContext context,
    CancellationToken cancellationToken)
{
    await CalculateScoreAsync(
        context.OutputPath,
        cancellationToken).ConfigureAwait(false);
}
```

下面的写法不具有这个保证，因为回调在真实工作结束前就已经返回：

```csharp
private static ValueTask ScoreIncorrectlyAsync(
    ExtPluginPipelineContext context,
    CancellationToken cancellationToken)
{
    _ = Task.Run(() => CalculateScoreAsync(context.OutputPath, cancellationToken));
    return ValueTask.CompletedTask;
}
```

对同一任务，第一种写法会按“插件全局顺序 → `Handler.Order` → 插件 ID → 处理器 ID”串行等待。不同任务仍可并行，详见[14. 取消、并发与线程安全](#concurrency)。

当前实现采用失败即停：

- 一个处理器抛出异常后，当前阶段剩余处理器不再执行；
- 异常信息会包含插件 ID、处理器 ID 和阶段 ID；
- 普通任务阶段的异常通常会使当前任务失败；
- `ext.task.after-failed` 和 `ext.task.after-finish` 的外层会捕获并写任务日志，不改变已经确定的终态，但当前阶段中排在失败处理器之后的其他插件仍不会运行；
- 一个终态处理器长时间不返回，也会阻塞后续插件和任务最终清理。

因此，公共插件尤其应让 `ext.task.after-finish` 保持快速、有界、幂等并自行处理可恢复错误。不要把插件间依赖建立在恰好相同的默认 `Order` 上。

### 7.3 同步阶段与异步阶段

以下阶段是同步阶段：

- `ext.preset.before-apply`
- `ext.preset.after-apply`
- `ext.preset.before-capture`
- `ext.preset.after-capture`
- `ext.queue.before-add`
- `ext.command.before-build`
- `ext.command.after-build`

同步阶段的回调必须立即返回已经完成的 `ValueTask`。如果回调开始异步等待，宿主会报错。不要用`.Result`、`.Wait()` 或 `GetAwaiter().GetResult()` 在同步阶段阻塞 I/O。

其余 `task.*` 和 `process.*` 阶段是异步阶段，可以等待文件、网络和外部进程，并应传递取消令牌。

### 7.4 C# 与 VB.NET 回调写法

C# 可以直接使用 `async ValueTask`：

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

VB.NET 的 `Async Function` 不能直接声明为 `ValueTask`，使用适配器：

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

<a id="declarative-arguments"></a>

### 7.5 v2.3 声明式 FFmpeg 参数

能表达为 FFmpeg 参数的扩展应使用 `IExtPluginCommandRegistry.RegisterParameterProvider`，不要再解析和拼接整段 `CommandLine`。宿主会在每次命令构建时调用同步回调，并把结果放入准确位置：

| `ExtPluginCommandArgumentPosition` | 插入位置 |
|---|---|
| `Global` | `-hide_banner` 之前，只放 FFmpeg 全局选项。 |
| `BeforeInput` | 原生输入选项之后、主输入 `-i` 之前。 |
| `AfterInput` | 主输入和全部附加输入之后、输出选项之前。 |
| `BeforeOutput` | 原生输出选项之后、输出目标之前。 |
| `AfterOutput` | 输出目标之后。 |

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

参数提供器先按“插件管理”的全局顺序，再按提供器 `Order`、插件 ID 和提供器 ID；同一提供器返回的参数按参数自己的 `Order` 排序。尚未手动设置全局顺序时，所有插件处于同一全局位置，因此行为与旧版的提供器 `Order` 优先规则一致。宿主自动申请 `ext.command.arguments` 的 `OrderedTransform` 租约。回调可能因参数预览、预设列表、任务准备、重建和二次编码反复执行，必须纯计算、快速、幂等，不能在这里启动进程、访问网络或产生一次性文件。

`ExtPluginCommandContext` 提供 `PluginId`、完整 `PresetJson`、已从 `插件扩展数据[PluginId]` 提取的 `PluginStateJson`、输入/输出路径、任务 ID、阶段名、`IsPreview` 和可扩展 `Properties`。参数文本中的 `<输入文件>` / `<输出文件>` 会按原有通配规则替换。宿主不会对 `Text` 自动加引号；插件必须生成合法的 FFmpeg 参数片段。

参数面板总览、预设命令模板、队列命令快照和真正执行都调用同一提供器，因此不会再出现“插件 UI 有选项，但预览看不到”或“预览与实际执行不同”的分叉。旧的 `ext.command.before-build` / `after-build` 继续兼容，并包围声明式构建：结构化预设变换先运行，声明式参数随后加入，最终原始字符串变换最后运行。

“完全自己写”模式无法可靠猜测任意命令结构。v2.3 支持在模板中显式放置 `ExtFFmpegFreeUICommandPlaceholders` 的五个标记：`<ext:global>`、`<ext:before-input>`、`<ext:after-input>`、`<ext:before-output>`、`<ext:after-output>`。旧模板没有标记时，宿主会兼容性推断：全局/输入前参数放到开头，输入后/输出前参数优先插入 `<输出文件>` 前，输出后参数放到末尾；新模板应显式写标记以避免歧义。

<a id="declarative-steps"></a>

### 7.6 v2.3 插件自定义命令步骤

插件需要在编码前后运行独立程序时，应通过 `RegisterStepProvider` 声明步骤，不要在命令预览回调中直接 `Process.Start`：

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

步骤的身份是“插件 ID + 提供器 ID + 步骤 ID”；同一回调内步骤 ID 必须非空且唯一。`BeforeNative` 在全部原生 FFmpeg 步骤前执行，`AfterNative` 在全部原生步骤后执行。需要先用 ffprobe 取得掐头去尾总时长时，宿主会先只执行探测并重建计划，防止前置插件步骤执行两次。

队列以 `UseShellExecute=false` 直接启动 `ProcessFileName`，不会通过 `cmd`/PowerShell解释，也不会套用“替代 FFmpeg 程序”或“覆盖参数传递”。需要 shell 语法时插件必须明确把 `cmd.exe` 或 PowerShell 作为进程，并负责正确转义。宿主会：

- 在参数模板和预览中显示进程及参数；
- 捕获标准输出/错误并写入当前步骤日志；
- 统一支持暂停、恢复、停止和取消；
- 在每个步骤外继续触发 `ext.process.before-start` / `after-exit`，并在上下文中提供 `isPluginStep`、`pluginId`、`pluginProviderId`、`pluginStepId`；
- 把非零退出码视为步骤失败，随后按正常任务错误链处理；
- 仅在 `ParseFFmpegProgress=true` 时把输出交给 FFmpeg 进度解析器。

步骤回调本身仍是同步、可重复的计划生成器；真正工作只由队列执行。外部工具不存在、启动失败或回调抛错都会明确使任务准备/执行失败。原来在 `ext.task.after-complete` 中自行启动子进程的插件继续可用，但那类进程不会自动进入命令模板，也不会自动经过逐步骤日志与 `process.*`；能改成声明式步骤时应优先改用步骤提供器。

<a id="behavior-extension"></a>

## 8. 深度定制：原生行为点与 UI 替换

行为点适合修改一段明确、稳定的原生逻辑。执行顺序固定为：

```text
BeforeNative（按插件全局顺序、Order、插件 ID、处理器 ID）
→ 原生实现，或唯一的 ReplaceNative
→ AfterNative（按插件全局顺序、Order、插件 ID、处理器 ID）
```

当前公开行为点：

| 常量 / ID | 稳定属性键 | 能改变什么 |
|---|---|---|
| `ParametersVideoQualityModeChanged` / `ext.parameters.video.quality.mode.changed` | `selectedChoiceId`、`nativeChoiceId`、`parameterName`、`qualityValue` | 修改质量模式变化时参数名和质量值的联动；`AfterNative` 可校正原生结果，`ReplaceNative` 可完整代替这一段联动。 |

C# 有序变换示例：

```csharp
_registrations.Add(host.Behaviors.Register(new ExtPluginBehaviorHandler(
    "normalize-quality-name",
    ExtFFmpegFreeUIBehaviors.ParametersVideoQualityModeChanged,
    ExtPluginBehaviorPhase.AfterNative,
    context =>
    {
        if (context.Properties.TryGetValue("parameterName", out var name))
        {
            context.Properties["parameterName"] = name?.Trim();
        }
    })
{
    Order = 100
}));
```

深度插件把 `Phase` 改成 `ReplaceNative` 即可接管此行为点。宿主自动为替换处理器申请该行为资源的 `Exclusive` 租约；已有其他插件的有序变换或替换时，注册会抛出包含双方插件/声明 ID 的冲突异常。独占替换必须实现完整语义，并考虑空值、原生选项和所有安全插件选项。

### 替换原生 UI

确实需要整套自定义界面时，可以使用 `ExtPluginUiExtensionMode.ReplaceAnchor`。必须同时设置：

```csharp
Mode = ExtPluginUiExtensionMode.ReplaceAnchor,
ResourceId = ExtFFmpegFreeUIPluginResources.ParametersVideoQualityModeControl,
ResourceAccess = ExtPluginResourceAccess.Exclusive
```

宿主隐藏并禁用原生锚点，把插件控件放入相同布局位置；注销时恢复原生控件。`ReplaceAnchor` 只适用于装饰型原生控件锚点，且资源必须与锚点匹配；插入位置应继续使用默认模式。整个质量模式控件资源是 `mode.items` 和 `mode.behavior` 的父资源，因此替换整控件会与其他插件的安全下拉项和行为变换冲突。

若缺少所需行为点，可向开发者申请增加行为合同。

<a id="pipeline-lifecycle"></a>

## 9. 处理链生命周期与全部阶段

### 9.1 总体时序

```text
加载预设到参数面板：
  ext.preset.before-apply
    → FFmpegFreeUI 把 PresetJson 映射到原生控件
    → 恢复各插件 StateJson，并触发 StateRestored
    → ext.preset.after-apply

从参数面板捕获预设：
  预取当前插件 StateJson
    → ext.preset.before-capture
    → FFmpegFreeUI 从全部原生控件捕获预设字段
    → 再次捕获插件 StateJson
    → ext.preset.after-capture

加入编码队列：
  ext.queue.before-add
    → 任务进入队列

任务实际启动：
  ext.task.before-prepare
    → 计算输入、输出和一个或多个步骤
    → 每个步骤生成命令：
        ext.command.before-build
          → FFmpegFreeUI 生成该步骤参数
          → 声明式参数提供器写入稳定位置
          → ext.command.after-build
    → 命令步骤提供器把 BeforeNative / AfterNative 步骤合入计划
    → ext.task.after-prepare
    → 如果任务数据变化，重新计算输出并重建全部步骤
    → 每个步骤依次执行：
        ext.process.before-start
          → 启动外部进程并等待退出
          → ext.process.after-exit

全部原生和声明式插件步骤成功：
  ext.task.after-complete
    → 全部成功后任务标记已完成
    → 任一后处理失败则任务转为错误

进入终态：
  错误：ext.task.after-failed
  成功、错误或用户取消：ext.task.after-finish
    → 释放进程和宿主临时状态
    → 成功时发送官方 task.completed，失败时发送官方 task.failed
```

`command.*` 和 `process.*` 会按步骤重复；参数预览、参数总览、任务重建和二次编码也可能重复生成命令。
相应处理器必须幂等，不能在预览中执行计费、上传、删除文件等一次性副作用。

Ext 终态阶段与官方 `task.completed` 是两条有固定先后的处理链，不会被插件管理器交叉重排：所有适用的 Ext `after-complete` / `after-finish` 都先执行，随后才发送官方事件。要建立严格的插件间依赖，相关插件应使用同一条处理链；官方已提供能力时仍优先使用官方 API。

<a id="pipeline-stages"></a>

### 9.2 14 个阶段及其准确作用

| 阶段 | 位置与同步性 | 修改后会被宿主消费的主要内容 | 典型用途和注意事项 |
|---|---|---|---|
| `PresetBeforeApply` / `ext.preset.before-apply` | 同步；预设写入任何原生控件之前 | `PresetJson` | 迁移旧状态、补默认值、把自定义表示转换成原生字段。此时修改会影响随后原生界面映射。 |
| `PresetAfterApply` / `ext.preset.after-apply` | 同步；原生控件和插件状态已经恢复 | 主要作为通知点 | 此时再改 `PresetJson` 不会自动重新映射到界面。插件控件应通过 `StateRestored` 恢复。 |
| `PresetBeforeCapture` / `ext.preset.before-capture` | 同步；宿主尚未从原生控件捕获字段 | 尚未被后续原生捕获覆盖的辅助内容 | 编码器、质量等原生字段随后可能被控件值覆盖；需要最终覆盖时使用 `ext.preset.after-capture`。插件状态还会再次从 UI 捕获。 |
| `PresetAfterCapture` / `ext.preset.after-capture` | 同步；完整原生字段和插件状态均已捕获 | `PresetJson` | 入队前规范化、校验和最终覆盖预设字段的可靠位置。调用频率可能很高，禁止耗时工作。 |
| `QueueBeforeAdd` / `ext.queue.before-add` | 同步；任务对象已创建、尚未进入队列 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine`、`Properties["taskName"]` | 快速修改新任务快照或显示名。预设任务和纯命令行任务都会触发，后者 `PresetJson` 可能为空。 |
| `TaskBeforePrepare` / `ext.task.before-prepare` | 异步；输出名和步骤生成之前 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 媒体探测、网络查询、自动选择参数的首选阶段。修改后宿主据此重算输出并构建步骤；必须响应取消。 |
| `CommandBeforeBuild` / `ext.command.before-build` | 同步；每个步骤开始生成参数之前 | 本次构建使用的 `PresetJson`、`InputPath`、`OutputPath` | 对当前 `PhaseName` 做结构化参数调整。`CommandLine` 此时尚未生成；修改通常只作用于本次命令构建。 |
| `CommandAfterBuild` / `ext.command.after-build` | 同步；当前步骤完整参数字符串已生成 | `CommandLine` | 最后追加、删除或重排参数。字符串处理容易破坏引号、路径和映射，优先在更早阶段改结构化预设。其他字段不会触发本次重建。 |
| `TaskAfterPrepare` / `ext.task.after-prepare` | 异步；全部步骤首次生成、任何进程启动之前 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 最终验证或必要的任务修正。上述任务数据变化时，宿主会应用修改并重建全部步骤，所以 `command.*` 会再次运行。 |
| `ProcessBeforeStart` / `ext.process.before-start` | 异步；进程 `StartInfo` 已创建但尚未 `Start()` | `ProcessFileName`、`CommandLine` | 替换可执行文件、包装命令或做最后一刻调整。不要修改 `PresetJson` 并期待重建。 |
| `ProcessAfterExit` / `ext.process.after-exit` | 异步；每个进程退出、宿主判断步骤成败之前 | `ExitCode` | 读取真实退出码、清理单步骤文件，或按明确的外部工具协议校正退出码。它不是整个任务完成事件。 |
| `TaskAfterComplete` / `ext.task.after-complete` | 异步且一次性；全部原生及声明式插件步骤成功、任务标记完成之前 | `ReportProgress`、`ReportResult`；路径和预设主要供读取 | VMAF、校验和、输出验证等可取消成功后处理的兼容阶段。抛错会让任务转为错误，之后调用 `ext.task.after-failed` 和 `ext.task.after-finish`。回调内自行启动的进程不会经过 `process.*`；需要统一托管时改用命令步骤提供器。 |
| `TaskAfterFailed` / `ext.task.after-failed` | 异步且一次性；任务已确定错误后 | 主要供读取，可 `ReportResult` | 上报失败诊断、保留或清理插件文件。用户取消不触发。使用不可取消令牌，应快速返回；异常只写终态日志，但会中断本阶段后续处理器。 |
| `TaskAfterFinish` / `ext.task.after-finish` | 异步且一次性；成功、错误或取消的专用阶段之后 | `TaskStatus`、路径供读取，可 `ReportResult` | 无论终态如何都执行的最终清理点，适合释放以 `TaskId` 为键的缓存。使用不可取消令牌，不要执行无限或长时间等待。 |

阶段相邻不代表所有调用构成一条只执行一次的直线。`preset.*` 围绕参数面板，`queue.*` 围绕入队，`task.*` 围绕一次实际执行，而 `command.*` / `process.*` 围绕每个步骤。

<a id="pipeline-context"></a>

## 10. `ExtPluginPipelineContext` 全部字段

宿主为每个处理器创建 SDK 上下文，插件通常不需要自行调用其构造函数。该类保留一个只接收进度回调的构造函数，以及一个同时接收进度和结构化结果回调的构造函数，主要供宿主实现、独立适配器或插件单元测试创建上下文；正常管线回调应直接使用宿主传入的实例。

| 字段 | 含义与写入规则 |
|---|---|
| `StageId` | 当前阶段 ID。宿主在调用前设置，插件只读使用。 |
| `PresetJson` | 完整 v6 预设 JSON。替换时必须保留未知字段及其他插件在 `插件扩展数据` 中的键。纯命令行任务可能为空。 |
| `InputPath` | 当前输入路径。是否会影响任务取决于阶段表。 |
| `OutputPath` | 当前输出路径。修改后应考虑自动命名、扩展名和容器一致性。 |
| `CommandLine` | FFmpeg/ffprobe 参数字符串，不包含 `ProcessFileName`。 |
| `ProcessFileName` | 实际启动的程序名，主要在 `ext.process.before-start` 中有效。 |
| `TaskId` | 实际任务标识；预览和纯 UI 上下文可能为空。用于区分并发任务。 |
| `SurfaceId` | 参数面板实例标识，主要在预设/UI 阶段有意义。 |
| `PhaseName` | 当前命令或进程阶段名称，例如普通单次或二次编码步骤。 |
| `IsPreview` | 当前命令生成是否为预览。预览处理器必须避免外部副作用。 |
| `ExitCode` | 可空退出码；`ext.process.after-exit` 中有实际值，并可覆盖宿主随后判断使用的值。 |
| `TaskStatus` | `Unknown`、`Pending`、`Running`、`Paused`、`Succeeded`、`Failed`、`Canceled`。只读使用；赋值不会改变 FFmpegFreeUI 的真实状态。 |
| `Properties` | 不区分大小写的阶段附加字典；处理器应保留不属于自己的键。 |

当前公开的 `Properties` 键：

| 键 | 可用位置 | 含义 |
|---|---|---|
| `taskName` | `ext.queue.before-add` | 任务显示名称；修改会被宿主读取。 |
| `stepCount` | 任务/进程上下文 | 总步骤数；早期准备阶段可能是 `0`。 |
| `stepIndex` | 有当前步骤时 | 从 `0` 开始的步骤索引。 |
| `stepNumber` | 有当前步骤时 | 从 `1` 开始的步骤序号。 |
| `isFinalStep` | 有当前步骤时 | 小写字符串 `true` / `false`。 |
| `commandStage` | `ext.process.before-start`、`ext.process.after-exit` | 宿主命令步骤枚举名。 |
| `isPluginStep` | `ext.process.before-start`、`ext.process.after-exit` | 是否为 v2.3 声明式插件步骤。 |
| `pluginId` / `pluginProviderId` / `pluginStepId` | 同上；仅插件步骤有非空值 | 当前命令步骤来源。 |
| `elapsedMilliseconds` | `ext.task.after-complete`、`ext.task.after-failed`、`ext.task.after-finish` | 当前执行经过的毫秒数。 |

插件可以在 `Properties` 中加入自己的临时键，后面的同阶段处理器能看到，但宿主不会持久化未知键，也不保证在另一个阶段重新提供它们。跨阶段数据应放在插件拥有的预设状态，或放在以 `TaskId` 为键的插件内部线程安全缓存中，并在 `ext.task.after-finish` 清理。

<a id="preset-json"></a>

## 11. 修改 `PresetJson` 的安全方式

`PresetJson` 是整个 v6 预设，不属于单个插件。插件不得把它替换为只包含自己字段的新对象，也不得删除未知字段。

插件 UI 状态在完整预设中的结构类似：

```json
{
  "插件扩展数据": {
    "com.example.my-plugin": "{\"Version\":1,\"Enabled\":true,\"Value\":\"32\"}"
  }
}
```

外层的 `插件扩展数据` 是“插件 ID → JSON 字符串”字典。插件只解释自己的值。

C# 中可使用 `JsonNode` 保留未知字段：

```csharp
var preset = JsonNode.Parse(context.PresetJson)?.AsObject()
    ?? throw new InvalidOperationException("预设 JSON 无效");

// 示例：写入宿主当前公开预设中的原生质量字段。
preset["视频参数_比特率_控制方式"] = 1;
preset["视频参数_质量控制_参数名"] = "crf";
preset["视频参数_质量控制_值"] = "32";

context.PresetJson = preset.ToJsonString(
    new JsonSerializerOptions { WriteIndented = true });
```

字段名属于当前 v6 预设格式，仍可能随宿主预设版本演进。生产插件应验证字段类型、为缺失字段提供默认值，并保留自己的状态版本号以便迁移。

<a id="progress-and-results"></a>

## 12. 进度与结构化结果

### 12.1 `ReportProgress`

```csharp
context.ReportProgress("正在计算质量指标……", 0.25);
context.ReportProgress("质量指标计算完成", 1);
```

- `fraction` 可省略，范围是 `0` 到 `1`；宿主会限制越界值。
- 在实际任务上下文中，它会更新任务进度并向任务日志写入消息。
- UI、预设和预览上下文可能没有实际任务接收器，此时调用不会产生任务显示。

### 12.2 `ReportResult`

```csharp
context.ReportResult("quality.mean", "96.417", "质量均值");
context.ReportResult("output.bytes", "1234567", "输出大小", "bytes");
```

```vb
context.ReportResult("quality.mean", "96.417", "质量均值")
context.ReportResult("bitrate.average", "1842", "平均码率", "kbps")
```

参数：

| 参数 | 含义 |
|---|---|
| `key` | 插件内部稳定键，不能为空。 |
| `value` | 字符串值。 |
| `displayName` | 可选的人类可读标题。 |
| `unit` | 可选单位。 |

宿主按“插件 ID + `key`”隔离结果。因此两个插件都上报 `quality.mean` 不会冲突；同一插件对相同 `key`再次上报会更新原结果。结果会写入当前任务日志和结果摘要，属于当前一次任务执行，任务重新运行时清空。

当前上下文不提供读取其他插件结果集合的 API。插件之间如需协作，应定义明确的外部协议，不能依赖任务结果摘要作为实时通信总线。

<a id="post-processing"></a>

## 13. 成功后处理示例

需要在全部原生及声明式插件步骤成功后计算质量分数、校验和或生成报告时，使用`ext.task.after-complete`，不要用 `ext.process.after-exit` 猜测“最后一个进程”。

```csharp
private static async ValueTask VerifyOutputAsync(
    ExtPluginPipelineContext context,
    CancellationToken cancellationToken)
{
    if (!File.Exists(context.OutputPath))
    {
        throw new FileNotFoundException("输出文件不存在", context.OutputPath);
    }

    context.ReportProgress("正在校验输出……", 0.5);
    await using var stream = new FileStream(
        context.OutputPath,
        FileMode.Open,
        FileAccess.Read,
        FileShare.Read,
        128 * 1024,
        FileOptions.Asynchronous | FileOptions.SequentialScan);

    var hash = await SHA256.HashDataAsync(stream, cancellationToken)
        .ConfigureAwait(false);
    context.ReportResult(
        "output.sha256",
        Convert.ToHexString(hash).ToLowerInvariant(),
        "SHA-256");
    context.ReportProgress("输出校验完成", 1);
}
```

后处理必须：

- 把取消令牌传给异步 I/O 和外部进程等待；
- 用户停止任务时结束插件启动的整棵子进程树；
- 使用唯一临时文件名，最好包含插件 ID、`TaskId` 或随机 GUID；
- 在 `Finally` 中清理临时文件；
- 明确失败策略：处理器抛错会让原本编码成功的任务进入错误状态，但已经生成的输出文件不会自动删除。

VB.NET 中调用外部工具并解析 VMAF 的完整实现见[VB.NET 综合示例](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/VbVmafPlugin.Pipeline.vb)。

<a id="concurrency"></a>

## 14. 取消、并发与线程安全

### 14.1 取消令牌

- `ext.task.before-prepare`、`ext.task.after-prepare`、`ext.process.before-start`、`ext.process.after-exit` 和
  `ext.task.after-complete` 接收当前任务取消令牌。
- 用户取消后应尽快停止插件的文件、网络和子进程工作。
- `ext.task.after-failed` 和 `ext.task.after-finish` 为保证清理而接收不可取消令牌；它们必须只做有界工作。
- 用户取消不会触发 `ext.task.after-failed`，但会触发 `ext.task.after-finish`，此时 `TaskStatus=Canceled`。

### 14.2 同一任务与不同任务

- 同一任务、同一阶段的插件处理器串行执行。
- 多个编码任务可以并行，所以同一个插件回调可能同时处理不同 `TaskId`。
- 不要用未加锁的全局字段保存“当前文件”“当前进程”或“当前分数”。
- 推荐使用 `ConcurrentDictionary<string, TaskState>`，以 `TaskId` 为键，并在 `ext.task.after-finish` 删除。
- 预览可能没有 `TaskId`，预览处理器不应创建必须依赖任务终态清理的长期状态。

### 14.3 UI 线程

UI 控件工厂和 UI 事件运行在宿主 UI 线程。任务/进程处理器不保证在 UI 线程；如果必须更新插件控件，应使用该控件的 `InvokeRequired` / `BeginInvoke` 切回创建线程。不要在 UI 事件中同步等待异步任务。

<a id="resource-coordination"></a>

## 15. 冲突协调：资源声明与租约

`IExtPluginResourceRegistry` 在注册阶段协调同一宿主资源的访问。三种访问模式如下：

| 模式 | 能否与 `Observe` 共存 | 能否与其他 `OrderedTransform` 共存 | 能否与其他插件的 `Exclusive` 共存 |
|---|---:|---:|---:|
| `Observe` | 是 | 是 | 是；观察者不得写入资源 |
| `OrderedTransform` | 是 | 是，按各自 API 的稳定顺序组合 | 否 |
| `Exclusive` | 是 | 否 | 否 |

安全下拉项、行为处理器和多数处理链阶段会自动申请资源租约：

- `RegisterChoice` 自动申请对应下拉项集合的 `OrderedTransform`；若会覆盖/禁用字段，还申请质量字段资源。
- `BeforeNative` / `AfterNative` 自动申请行为资源的 `OrderedTransform`。
- `ReplaceNative` 自动申请行为资源的 `Exclusive`。
- 预设、命令和任务后处理阶段分别自动映射到 `ext.preset.document`、`ext.command.line`、`ext.task.after-processing`。
- 声明式参数/步骤提供器分别自动申请 `ext.command.arguments` / `ext.command.plan` 的 `OrderedTransform`。
- `ReplaceAnchor` 要求插件显式指定父资源并使用 `Exclusive`。
- 直接通过 `AnchorControl` 修改原生控件时，插件必须用控件描述符的 `ResourceId` 手动 `Claim`；宿主无法从任意用户代码自动推断所有写操作。

资源冲突只比较不同插件。同一插件可以把一项功能拆成多个内部处理器；它们仍按 `Order` 执行。声明冲突会使后加载插件初始化失败，并显示资源 ID、双方插件 ID 和声明 ID，不会静默覆盖。

示例：原始控件只读监听声明 `Observe`；会设置质量值的按钮声明：

```csharp
_registrations.Add(host.Resources.Claim(new ExtPluginResourceClaim(
    "write-quality-fields",
    ExtFFmpegFreeUIPluginResources.ParametersVideoQualityFields,
    ExtPluginResourceAccess.OrderedTransform)
{
    Purpose = "用户点击按钮时写入质量参数名和值"
}));
```

租约解决的是“谁被允许修改”，不能自动合并所有业务语义。可组合处理器仍应保留未知 JSON/字典键；处理器异常仍会中止同一阶段剩余处理器；外部文件应使用插件 ID + `TaskId` + GUID 隔离，并对网络、子进程和锁设置超时。

插件与 FFmpegFreeUI 在同一进程、同一用户权限下运行，不是安全沙箱。只安装可信插件；插件崩溃、死锁或修改共享文件都有可能影响宿主。

<a id="stage-selection"></a>

## 16. 处理阶段选择速查

- 只保存 UI 设置：使用 `StateJson`，通常不需要处理器。
- 加载旧预设前迁移字段：`ext.preset.before-apply`。
- 原生控件完成捕获后最终修正预设：`ext.preset.after-capture`。
- 每个文件入队时快速改任务名或任务快照：`ext.queue.before-add`。
- 需要媒体探测、网络查询或外部工具后再决定编码参数：`ext.task.before-prepare`。
- 只需向 FFmpeg 稳定位置追加参数：v2.3 `RegisterParameterProvider`。
- 需要在原生编码前后执行且应进入预览/队列管理的外部程序：v2.3 `RegisterStepProvider`。
- 需要结构化调整当前步骤参数：`ext.command.before-build`。
- 只能修改最终参数字符串：`ext.command.after-build`。
- 全部步骤生成后必须做最终验证：`ext.task.after-prepare`。
- 必须替换实际启动程序：`ext.process.before-start`。
- 必须观察或校正真实进程退出码：`ext.process.after-exit`。
- 全部编码步骤成功后做耗时评测或校验：`ext.task.after-complete`。
- 只处理错误任务：`ext.task.after-failed`。
- 无论成功、错误还是取消都释放任务缓存：`ext.task.after-finish`。

<a id="build-deploy"></a>

## 17. 构建、部署与调试

### 17.1 构建

使用 NuGet `PackageReference` 的插件首次构建时会自动从 NuGet.org 获取 SDK。也可以显式拆分还原和编译，以便区分网络、依赖与编译错误：

```powershell
dotnet restore .\MyCompany.MyPlugin.csproj
dotnet build .\MyCompany.MyPlugin.csproj -c Debug --no-restore
```

VB.NET 项目把扩展名改为 `.vbproj`。

### 17.2 一键部署

仓库提供 `ExtDeployFFmpegFreeUIPlugin` MSBuild 目标，作用类似 Maven 的插件部署阶段：它先执行 `Build`，再把入口 `*.3fui.dll`、`ReferenceCopyLocalPaths` 中的插件依赖、运行时资源、标记为复制到输出目录的内容，以及可选 PDB 增量复制到目标程序的 `Plugin` 目录。

NuGet `PackageReference` 会从包的 `buildTransitive` 目录自动导入该目标，不需要修改插件项目。使用 `ProjectReference` 或 DLL 引用时，才需要在插件项目末尾手动导入：

```xml
<Import Project="路径\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />
```

然后配置 FFmpegFreeUI 根目录。只对当前 PowerShell 会话生效的写法是：

```powershell
$env:EXT_FFMPEGFREEUI_INSTALL_DIR = "D:\Apps\FFmpegFreeUI-API-Extended-Edition"
```

如果希望 Visual Studio、Rider 和以后打开的终端长期使用同一路径，可以写入当前用户环境变量：

```powershell
[Environment]::SetEnvironmentVariable(
  "EXT_FFMPEGFREEUI_INSTALL_DIR",
  "D:\Apps\FFmpegFreeUI-API-Extended-Edition",
  "User")
```

写入后需要重启已经打开的 IDE 和终端。不要把个人绝对路径提交到公共插件仓库。

使用 NuGet 包时，一条命令即可完成首次还原、编译和部署：

```powershell
dotnet build .\MyCompany.MyPlugin.csproj `
  -c Debug -t:ExtDeployFFmpegFreeUIPlugin
```

也可以不设置环境变量，直接传 MSBuild 属性：

```powershell
dotnet build .\MyCompany.MyPlugin.csproj `
  -c Release -t:ExtDeployFFmpegFreeUIPlugin `
  -p:ExtFFmpegFreeUIInstallDir="D:\Apps\FFmpegFreeUI-API-Extended-Edition"
```

如果希望在 IDE 中每次普通构建后自动部署，可在只供本机使用的项目配置中加入：

```xml
<PropertyGroup>
  <ExtFFmpegFreeUIAutoDeploy>true</ExtFFmpegFreeUIAutoDeploy>
</PropertyGroup>
```

环境变量适合固定安装位置；`ExtFFmpegFreeUIInstallDir` 命令行属性适合同时测试多个安装目录。Debug 默认部署 PDB，Release 默认不部署；可用 `ExtFFmpegFreeUIDeploySymbols=true/false` 覆盖。

部署目标的安全规则：

- 要求目标根目录存在 `FFmpegFreeUI.exe`、匹配的 Ext SDK 和 PluginHost，防止复制到错误目录；
- 要求插件 `AssemblyName` 以 `.3fui` 结尾；
- 不复制 SDK、PluginHost、FFmpegFreeUI 主程序集或 LakeUI 的插件私有副本；
- 不清空 `Plugin`，也不删除其他插件，只覆盖本次同名输出并跳过未变化文件；
- 依赖被删除或改名后，旧文件不会自动清理，需要开发者确认目标后手动移除；
- 部署前应退出 FFmpegFreeUI，否则正在使用的 DLL 可能被锁定并导致复制失败。

两个仓库示例已经导入该目标，可以直接用于验证：

```powershell
dotnet build .\Samples\FFmpegFreeUI.Ext.PluginApi.Sample\FFmpegFreeUI.Ext.PluginApi.Sample.csproj `
  -c Release -t:ExtDeployFFmpegFreeUIPlugin `
  -p:ExtFFmpegFreeUIInstallDir="D:\Apps\FFmpegFreeUI-API-Extended-Edition"
```

### 17.3 手动安装

1. 完全退出 FFmpegFreeUI。
2. 确认程序根目录存在匹配版本的 `FFmpegFreeUI.Ext.PluginHost.dll` 和
   `FFmpegFreeUI.Ext.PluginSdk.dll`。
3. 只把 `MyCompany.MyPlugin.3fui.dll` 和插件独有依赖复制到 `Plugin`。
4. 重新启动 FFmpegFreeUI。

不要把示例或插件输出目录中的 SDK 再复制一份到 `Plugin`。
安装后可在主页面“插件管理”核对接口类型、版本和加载状态。把新的 DLL 放入正在运行的程序后可点击“刷新”查看，但为了避免默认程序集加载上下文和官方事件订阅残留，新插件、启用/禁用以及 DLL 替换都在重启后生效。

### 17.4 调试

推荐在 IDE 中将启动程序设置为 `FFmpegFreeUI.exe`，在下面位置设置断点：

- 插件 `Initialize`；
- UI 控件工厂；
- `StateRestored`；
- 各管线回调；
- 外部进程启动和取消处理。

`host.Log` 当前通过 `Debug.WriteLine` 输出，可在调试器“输出”窗口查看。任务阶段的
`ReportProgress` / `ReportResult` 可在编码队列任务日志中查看。

发布包应说明：

- 所需 FFmpegFreeUI 和 Ext Plugin API 版本；
- 安装及卸载方法；
- 插件自己的托管和原生依赖；
- 是否启动网络请求或外部程序；
- 临时文件和隐私策略；
- 插件以及第三方库各自适用的许可证。

<a id="faq"></a>

## 18. 常见问题

### 插件完全没有加载

依次检查：

1. 文件名是否以 `.3fui.dll` 结尾；
2. DLL 是否位于程序根目录下的 `Plugin`；
3. 根目录是否同时存在兼容的 PluginHost 和 SDK；
4. 入口是否公开、非抽象、实现 `IExtFFmpegFreeUIPlugin` 并有公共无参构造函数；
5. 插件 ID 是否为空或与其他插件重复；
6. 插件自己的依赖是否齐全；
7. `Initialize` 是否抛出异常。

### 没有 PluginSdk 时为什么不报错

这是预期行为。FFmpegFreeUI 在加载插件程序集之前读取其程序集引用表；发现插件依赖 SDK 而 v2 宿主不可用时，
直接跳过该插件，避免触发类型加载错误。

### UI 注册成功但页面没有出现控件

- 确认注册的是当前宿主提供的锚点；
- 打开“参数面板 → 视频参数｜质量”让相应界面实例创建；
- 插入型工厂必须返回一个新控件；
- 装饰型工厂必须返回空，它不会自动显示新的一行；
- 检查工厂是否抛出异常；
- 不要复用已经属于另一个父容器的控件实例。

### LakeUI 5 页面为什么出现黑块、重复文字或滚动拖影

先检查插件是否把 `BackColor=Transparent` 的原生 WinForms `Label`、`Panel`、`UserControl` 或 `TableLayoutPanel` 放在 LakeUI GPU 控件或 `ModernPanel1` 背景映射上。原生透明会触发父级 GDI 重绘，它与各自拥有 HWND/swap-chain 的 LakeUI 5 控件是两条合成路径；旧 GDI 帧可能覆盖已经正确 present 的 GPU 帧。

需要透明文字时改用 `HtmlColorLabel` 等 LakeUI GPU 控件；动态控件组使用 `ModernPanel` 作为 GPU 根，让组根映射宿主背景、子控件映射组根，并移除夹在两者之间的透明原生布局容器。无需透明时给 WinForms 控件设置明确的不透明背景。不要靠延时、Timer 或循环 `Invalidate` 修复。最后在实际 FFmpegFreeUI 中分别开启和关闭个性化背景，用桌面捕获验证首次进入、切换、滚动、缩放和最小化恢复；普通 GDI 截屏可能捕获不到 flip-model swap-chain，不能单独作为通过依据。

### 为什么添加原生下拉项后预设变成“未选择”

不要直接修改 `AnchorControl.Items`。改用 `RegisterChoice` 并给出稳定 `choiceId` 和原生 `nativeFallbackChoiceId`。宿主会让原生联动、预设捕获、插件状态恢复和注销清理使用同一语义映射。

### 两个插件都要修改同一个原生逻辑怎么办

只需校正输入/输出时，都注册 `BeforeNative` 或 `AfterNative`，宿主按稳定顺序串行组合。必须完整代替原生实现时使用 `ReplaceNative`；它会取得独占租约，第二个深度插件会在加载时收到明确冲突，而不是运行时随机覆盖。

### 没有我需要的行为点，能否直接注入私有方法

不建议。先在 FFmpegFreeUI 核心增加一个只暴露必要属性的稳定行为点，再由插件注册处理器。反射私有成员或 IL 补丁绕过版本合同、资源冲突和注销回滚，更新宿主后很容易失效。

### 为什么 `ext.preset.before-capture` 写入的质量值消失了

该阶段之后宿主才从原生控件捕获质量等字段，因此会被控件当前值覆盖。改为直接协调公开的原生控件，或在`ext.preset.after-capture` 对完整预设做最终修正。

### 为什么 `ext.preset.after-apply` 修改 JSON 后界面没变化

原生映射已经结束，不会自动执行第二遍。需要改变加载到原生控件的字段时使用`ext.preset.before-apply`；需要恢复插件控件时监听 `StateRestored`。

### 为什么同步阶段提示处理器不能异步等待

预设、入队和命令构建阶段要求返回已经完成的 `ValueTask`。把耗时或异步工作移到`ext.task.before-prepare`、`ext.task.after-prepare` 或其他异步任务阶段。

### 为什么 `command.*` 执行很多次

参数预览、总览、任务准备、任务重建、ffprobe 和二次编码都会生成命令。检查 `IsPreview` 和`PhaseName`，保持修改幂等，不要在这些阶段执行一次性外部副作用。

### 插件参数为什么没有出现在预览或命令模板

不要只在按钮点击后私下保存一段字符串，也不要只在 `process.before-start` 临时改参数。把状态写入 `StateJson`，调用 `RequestParameterRefresh()`，再由 `RegisterParameterProvider` 根据 `PluginStateJson` 返回参数。三条链路会得到同一结果。“完全自己写”模板应加入对应的 `<ext:...>` 位置标记。

### 插件私有参数为什么只在当前参数面板总览显示，预设管理器里不显示

不要只装饰 `MTB_预设参数总览` 或从当前页面的 `StateJson` 生成文本。使用 v2.5 `host.PresetOverview.RegisterRowProvider`，根据回调中的 `PluginStateJson` 返回总览行。这个状态来自本次正在查看的完整 `PresetJson`，所以当前参数面板、预设管理器选中项和其他宿主总览会显示同一份插件参数。

### 插件要执行自定义命令，应该在哪个回调启动

需要作为编码流程一部分的命令不要在预览、`command.*` 或 UI 回调中启动，应由 `RegisterStepProvider` 返回 `ExtPluginCommandStep`。只有不能表示为固定前/后步骤的复杂成功后处理才继续使用 `ext.task.after-complete` 自行管理进程；后者需要插件自己处理输出、取消、超时和清理。

### 如何给音频参数页或其他页面增加控件

直接从 `host.ParameterPanel.AvailablePages` 找到页面，再把普通 `ExtPluginUiExtension` 注册到 `TopAnchorId` 或 `BottomAnchorId`。需要修改已有控件时从 `AvailableControls` 找描述符，并注册到其 `AnchorId`；不要反射宿主私有字段。

### 如何把完整插件页面放在左侧或参数面板选项卡的指定位置

使用 v2.4 `host.PageEntries.RegisterPage`，选择 `ExtFFmpegFreeUIPageTargets` 中的原生目标，再用 `Before` / `After` 表示上方/下方。同一插件可以重复注册不同 `Id`，页面数量不受限。普通追加到左侧插件区域末尾时，仍优先使用官方 `SetHost_AddCustomWinformPanel` / `SetHost_AddCustomWpfPanel`。

### 如何在编码队列顶部按钮旁增加控件

使用 `host.EncodingQueueToolbar.RegisterControl`，从 `ExtFFmpegFreeUIToolbarTargets` 选择按钮；横向工具栏中的 `Before` / `After` 分别是左侧/右侧。工厂可返回任意普通 WinForms 控件，宿主统一高度并重新居中，插件应控制宽度且不要阻塞 UI 线程。

### 插件只有设置页面，怎么避免占用主导航

使用 `host.PluginSettings.RegisterPage`。插件加载并成功注册后，插件管理详情卡片中的齿轮会变为可用；点击后在插件管理页面内部显示设置页。每个 Ext 插件只能注册一个，退出设置页时控件会被释放，插件自己的全局配置应自行持久化。

### 编码完成后计算 VMAF 或校验和用哪个阶段

使用 `ext.task.after-complete`。它在全部原生及声明式插件步骤成功后调用一次，并在后处理成功之前不把任务标记为完成。使用 `ReportProgress` 展示进度，使用 `ReportResult` 发布最终分数。

### 多个 `ext.task.after-finish` 插件会并发吗

对同一任务不会。未手动设置全局顺序时，它们保持旧规则，按 `Order`、插件 ID、处理器 ID 串行执行；在“插件管理”调整后，先按列表中的插件顺序，再按处理器 `Order`、插件 ID、处理器 ID。一个插件异常会中止该阶段剩余插件，一个插件长时间等待也会阻塞后续插件。不同编码任务仍可能并行执行同一处理器。

### 为什么插件开关不能立即热卸载

官方插件没有统一的停止、取消订阅和释放页面协议，插件程序集也已进入默认加载上下文。强行隐藏页面并不能撤销静态事件、线程或原生资源，反而容易产生“看似禁用、实际仍在运行”的状态。因此开关只写入 `Plugin/ExtPluginManager.json`，重启后才决定是否加载；处理顺序不需要卸载程序集，会立即用于下一次事件或阶段调用。

### 官方 `task.completed` 与 Ext 完成阶段能混合排序吗

不能。Ext 的 `ext.task.after-complete`、终态 `ext.task.after-finish` 和清理先执行，之后才发送官方 `task.completed`。插件管理器只在各自处理链内部排序。需要严格先后关系的插件应选择同一条链；官方回调若自行启动后台任务后立即返回，宿主也无法把该后台任务纳入顺序等待。

### 修改 `TaskStatus` 能改变任务结果吗

不能。该属性只用于读取宿主状态，宿主不会把插件赋值复制回真实任务。需要让成功后处理失败时，将异常抛出；需要校正单个外部进程结果时，只能在有明确协议的情况下修改 `ext.process.after-exit` 的 `ExitCode`。

### 能否读取其他插件通过 `ReportResult` 发布的结果

当前不能。结果按插件 ID 隔离并供任务日志/摘要展示，管线上下文没有暴露结果集合。

### 插件可以用 VB.NET 编写吗

可以。任何能够生成兼容 .NET 程序集并实现 SDK 接口的语言原则上都可用。VB.NET 的主要差异是异步`ValueTask` 回调需要使用本指南中的 `Task` 适配器。

<a id="type-index"></a>

## 附录. 公共类型索引

不知道某个类型属于哪项能力时，可以在下表中查找，再跳到对应正文。编辑器中的 XML 文档负责成员级提示，这里只说明类型在整体结构中的位置。

| 分类 | 类型 | 核心用途 | 详细说明 |
|---|---|---|---|
| 入口与宿主 | `IExtFFmpegFreeUIPlugin` | 插件入口：`Id`、`DisplayName`、`Initialize`。 | [第 4 节](#plugin-entry) |
| 入口与宿主 | `IExtFFmpegFreeUIHost` | 版本、日志以及十类能力注册表的总入口。 | [第 5 节](#host-interface) |
| 入口与宿主 | `ExtPluginLogLevel` | `Trace`、`Information`、`Warning`、`Error`。 | [第 5 节](#host-interface) |
| 入口与宿主 | `ExtFFmpegFreeUIPluginApi` | 当前 SDK 声明的 API `Version`。 | [第 5 节](#host-interface) |
| 参数与 UI | `IExtPluginParameterPanelCatalog` | 枚举当前全部参数页和原生控件描述符。 | [参数面板目录](#parameter-panel-catalog) |
| 参数与 UI | `ExtPluginParameterPageDescriptor` / `ExtPluginParameterControlDescriptor` | 页面插槽、控件锚点、类型、默认值属性和资源 ID。 | [参数面板目录](#parameter-panel-catalog) |
| 参数与 UI | `ExtPluginControlAccess` | 不依赖 LakeUI，按公开属性读取或修改控件。 | [参数面板目录](#parameter-panel-catalog) |
| 参数与 UI | `IExtPluginUiRegistry` | 查询锚点并注册普通 UI 或安全下拉选项。 | [第 6 节](#ui-extension) |
| 参数与 UI | `ExtPluginUiExtension` / `ExtPluginUiExtensionMode` | 插入、装饰或替换 UI；定义锚点、顺序、工厂、清理和资源声明。 | [普通 UI 扩展](#ui-extension) |
| 参数与 UI | `IExtPluginUiContext` | 当前 UI 实例、原生控件、插入容器、`StateJson` 和刷新。 | [UI 上下文](#ui-context) |
| 参数与 UI | `ExtPluginUiChoiceExtension` / `IExtPluginUiChoiceContext` | 稳定下拉项、原生回退、选中状态、字段覆盖和持久化。 | [安全下拉选项](#safe-choice-extension) |
| 参数与 UI | `ExtFFmpegFreeUIUiAnchors` | 6 个 v2.2 兼容 UI 锚点和 `All` 集合。 | [传统 UI 锚点](#ui-extension) |
| 参数与 UI | `ExtFFmpegFreeUIParameterPanelIds` | v2.3 页面插槽、控件锚点和动态资源 ID 规则。 | [参数面板目录](#parameter-panel-catalog) |
| 参数与 UI | `ExtFFmpegFreeUIUiChoiceAnchors` / `ExtFFmpegFreeUIUiChoices` | 可安全扩展的下拉框与原生选项稳定 ID。 | [安全下拉选项](#safe-choice-extension) |
| 页面入口 | `IExtPluginPageEntryRegistry` | 枚举页面目标并注册主导航或参数导航页面入口。 | [页面入口](#page-entries) |
| 页面入口 | `ExtPluginPageExtension` / `IExtPluginPageContext` | 描述完整页面入口，并提供页面状态和刷新上下文。 | [页面入口](#page-entries) |
| 页面入口 | `ExtPluginPageTargetDescriptor` / `ExtFFmpegFreeUIPageTargets` | 当前宿主公开的页面目标及全部稳定目标 ID。 | [页面入口](#page-entries) |
| 页面入口 | `ExtPluginPageEntryArea` | 区分主导航和参数面板一级导航。 | [页面入口](#page-entries) |
| 编码队列工具栏 | `IExtPluginEncodingQueueToolbarRegistry` | 枚举顶栏目标并注册自定义控件。 | [编码队列工具栏](#encoding-queue-toolbar) |
| 编码队列工具栏 | `ExtPluginToolbarControlExtension` / `IExtPluginToolbarContext` | 在原生按钮左侧或右侧插入自定义控件。 | [编码队列工具栏](#encoding-queue-toolbar) |
| 编码队列工具栏 | `ExtPluginToolbarTargetDescriptor` / `ExtFFmpegFreeUIToolbarTargets` | 当前宿主公开的顶栏目标及全部稳定目标 ID。 | [编码队列工具栏](#encoding-queue-toolbar) |
| 页面入口与工具栏 | `ExtPluginRelativePosition` | 页面中表示上/下，横向工具栏中表示左/右。 | [第 6.9 节](#page-entry-and-toolbar) |
| 队列列表右键菜单 | `IExtPluginContextMenuRegistry`、`ExtPluginContextMenuItem`、`ExtPluginContextMenuReplacement` | 增加菜单项或替换原生项。 | [右键菜单](#encoding-queue-context-menu) |
| 队列选区快照 | `ExtPluginEncodingQueueMenuContext`、`ExtPluginEncodingQueueMenuTask`、`ExtFFmpegFreeUIEncodingQueueMenuTargets` | 读取打开菜单时的选区、单个任务和原生项 ID。 | [右键菜单](#encoding-queue-context-menu) |
| 插件设置页 | `IExtPluginSettingsRegistry` | 在插件管理器中注册当前插件唯一的可选设置页。 | [插件管理内设置页](#plugin-settings-page) |
| 插件设置页 | `ExtPluginSettingsPageExtension` / `IExtPluginSettingsPageContext` | 定义设置页工厂、清理逻辑，并提供当前插件和页面实例。 | [插件管理内设置页](#plugin-settings-page) |
| 预设总览 | `IExtPluginPresetOverviewRegistry` | 注册基于完整预设快照的插件总览行提供器。 | [预设总览行提供器](#preset-overview) |
| 预设总览 | `ExtPluginPresetOverviewRowProvider` / `ExtPluginPresetOverviewRowCallback` | 定义提供器 ID、顺序和同步生成回调。 | [预设总览行提供器](#preset-overview) |
| 预设总览 | `ExtPluginPresetOverviewContext` | 提供完整 `PresetJson`、隔离后的 `PluginStateJson` 和输出 `Rows`。 | [预设总览行提供器](#preset-overview) |
| 预设总览 | `ExtPluginPresetOverviewRow` / `ExtPluginPresetOverviewRowLevel` | 定义文本、行内顺序及普通/警告/错误显示级别。 | [预设总览行提供器](#preset-overview) |
| 声明式命令 | `IExtPluginCommandRegistry` | 注册 FFmpeg 参数提供器和外部命令步骤提供器。 | [第 7 节](#pipeline-and-commands) |
| 声明式命令 | `ExtPluginCommandParameterCallback` / `ExtPluginCommandStepCallback` | 参数或步骤提供器使用的同步、可重复调用回调。 | [参数](#declarative-arguments) / [步骤](#declarative-steps) |
| 声明式命令 | `ExtPluginCommandParameterProvider` / `ExtPluginCommandStepProvider` | 定义提供器 ID、顺序以及可重复调用的计划生成回调。 | [参数](#declarative-arguments) / [步骤](#declarative-steps) |
| 声明式命令 | `ExtPluginCommandContext` | 提供预设、插件状态、路径、阶段、预览标记及参数/步骤输出集合。 | [声明式参数](#declarative-arguments) |
| 声明式命令 | `ExtPluginCommandArgument` / `ExtPluginCommandArgumentPosition` | FFmpeg 参数片段及五个稳定插入位置。 | [声明式参数](#declarative-arguments) |
| 声明式命令 | `ExtPluginCommandStep` / `ExtPluginCommandStepPlacement` | 队列托管的前置或后置外部进程步骤。 | [外部命令步骤](#declarative-steps) |
| 声明式命令 | `ExtFFmpegFreeUICommandPlaceholders` | “完全自己写”模板中的五个声明式参数插槽。 | [声明式参数](#declarative-arguments) |
| 处理链 | `IExtPluginPipelineRegistry` | 查询可用阶段并注册处理器。 | [处理链注册](#pipeline-registration) |
| 处理链 | `ExtPluginPipelineHandler` / `ExtPluginPipelineCallback` | 处理器 ID、阶段、顺序、资源声明和返回 `ValueTask` 的回调。 | [处理链注册](#pipeline-registration) |
| 处理链 | `ExtPluginPipelineContext` | 预设、路径、命令、进程、任务、属性、进度和结果。 | [上下文字段](#pipeline-context) |
| 处理链 | `ExtPluginPipelineProgress` / `ExtPluginTaskResult` | 向任务日志报告进度与结构化结果。 | [进度与结果](#progress-and-results) |
| 处理链 | `ExtPluginTaskStatus` | `Unknown`、`Pending`、`Running`、`Paused`、`Succeeded`、`Failed`、`Canceled`。 | [上下文字段](#pipeline-context) |
| 处理链 | `ExtFFmpegFreeUIPipelineStages` | 14 个稳定处理阶段和 `All` 集合。 | [全部阶段](#pipeline-stages) |
| 行为与冲突 | `IExtPluginBehaviorRegistry` | 查询行为点并注册原生逻辑前置、后置或替换处理器。 | [第 8 节](#behavior-extension) |
| 行为与冲突 | `ExtPluginBehaviorCallback` | 接收 `ExtPluginBehaviorContext` 的同步行为回调。 | [第 8 节](#behavior-extension) |
| 行为与冲突 | `ExtPluginBehaviorHandler` / `ExtPluginBehaviorPhase` | `BeforeNative`、`AfterNative` 或独占 `ReplaceNative`。 | [第 8 节](#behavior-extension) |
| 行为与冲突 | `ExtPluginBehaviorContext` | 行为点定义的稳定键值上下文。 | [第 8 节](#behavior-extension) |
| 行为与冲突 | `IExtPluginResourceRegistry` | 查询共享资源并声明访问方式。 | [第 15 节](#resource-coordination) |
| 行为与冲突 | `ExtPluginResourceClaim` / `ExtPluginResourceAccess` | 资源 ID、用途以及 `Observe`、`OrderedTransform`、`Exclusive` 访问模式。 | [第 15 节](#resource-coordination) |
| 行为与冲突 | `ExtFFmpegFreeUIBehaviors` | 可组合或独占替换的原生行为点 ID。 | [第 8 节](#behavior-extension) |
| 行为与冲突 | `ExtFFmpegFreeUIPluginResources` | 可进行冲突协调的共享资源 ID。 | [第 15 节](#resource-coordination) |

建议先编译并运行仓库中的 C# 或 VB.NET 综合示例，再从最接近自己用途的 UI 扩展和处理阶段逐步删减，这样最容易保持正确的生命周期、取消和并发行为。
