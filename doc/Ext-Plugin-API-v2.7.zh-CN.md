# FFmpegFreeUI Ext Plugin API v2.7 插件开发指南

> 本文适用于 `v6.6.20-ext.1+v2.7`。主程序使用 .NET 11 和 LakeUI `5.608.0`。Ext SDK `2.7.0` 继续面向 .NET 10，程序集版本保持 `2.0.0.0`。开发主题控件和背景映射插件只需引用 SDK。
>
> [全部版本](Ext-Plugin-API-v2.zh-CN.md) · [v2.7 主题控件和背景映射示例](../Samples/FFmpegFreeUI.Ext.ThemedControls/README.md) · [C# v2.6 综合示例](../Samples/FFmpegFreeUI.Ext.PluginApi.Sample/README.md) · [LakeUI 背景测试插件](../Samples/FFmpegFreeUI.Ext.BackgroundTest/README.md) · [VB.NET v2.2 兼容基线示例](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/README.md)
>
> **从 v2.6 升级时重点看这四处**
> 1. [主题控件](#themed-controls)让宿主负责控件样式、字体、缩放和字段换行。
> 2. [背景映射](#backdrop)让已有布局单独接入宿主背景，也能只对当前页面使用实色。
> 3. [预设恢复](#silent-restore)可以临时停发编辑器的值变更通知，避免回写预设。
> 4. [队列右键菜单](#encoding-queue-context-menu)增加 `LocateInput`，可在「定位输入」上下插入操作或替换此项。
>
> 本文按接口选型、最小项目、能力模块、构建部署与类型索引组织。阅读第 1、2、4 节并结合所需能力模块即可完成开发，无需通读全部章节。

## 快速目录

- **基础必读**
  - [1. 接口选型与架构概览](#quick-selection)（官方与 Ext 分工 · 按需求选型 · 数据流 · 常见组合 · 严格顺序选择）
  - [2. 最小插件项目与入口](#minimal-skeleton)（目录与默认启用 · 环境与 NuGet 创建 · 入口与双入口 · 插件元数据 · 宿主总入口 · 插件管理与顺序）
- **按需选读（能力模块）**
  - [模块 A：导航页面、队列工具栏、队列右键菜单与插件设置页](#module-a-navigation-menus)
    - [A.1 页面入口 (`host.PageEntries`)](#page-entries)
    - [A.2 编码队列工具栏 (`host.EncodingQueueToolbar`)](#encoding-queue-toolbar)
    - [A.3 编码队列列表右键菜单 (`host.ContextMenus`)](#encoding-queue-context-menu)
    - [A.4 插件管理内设置页 (`host.PluginSettings`)](#plugin-settings-page)
    - [A.5 主题控件与自适应布局](#themed-controls) · [宿主控件对照表](#control-map) · [框内前缀与占位文字](#control-prefix) · [字段布局](#field-layout) · [静默恢复预设](#silent-restore)
      - [带值的下拉框](#choice-box) · [圆角底板、信息图标与禁用](#surfaces) · [表格与列表](#tables)
      - [文本视图与参数总览](#text-viewer) · [开关、滑块和进度条](#value-controls) · [二级侧栏与弹出菜单](#secondary-tabs)
    - [A.6 背景映射](#backdrop)
    - [A.7 直接使用 LakeUI 的 GPU 合成规则](#lakeui5-rendering)
  - [模块 B：参数面板扩展、预设状态与统一预设总览](#module-b-parameters)
    - [B.1 预设总览行提供器 (`host.PresetOverview`)](#preset-overview)
    - [B.2 参数面板目录、任意页插控件与原生控件访问](#parameter-panel-catalog)
    - [B.3 安全下拉选项与 6 个传统锚点](#safe-choice-extension)
    - [B.4 `IExtPluginUiContext`、状态持久化与安全修改 `PresetJson`](#preset-json)
  - [模块 C：声明式 FFmpeg 参数与队列托管外部步骤](#module-c-commands)
    - [C.1 声明式 FFmpeg 参数 (`RegisterParameterProvider`)](#declarative-arguments)
    - [C.2 队列托管外部命令步骤 (`RegisterStepProvider`)](#declarative-steps)
  - [模块 D：任务处理链、生命周期、进度结果与并发控制](#module-d-pipeline)
    - [D.1 注册与 C#/VB.NET 回调](#pipeline-registration) · [D.2 14 个阶段详表](#pipeline-stages) · [D.3 阶段反查](#stage-selection) · [D.4 上下文与属性](#pipeline-context) · [D.5 进度结果与后处理](#post-processing) · [D.6 顺序、取消与并发](#concurrency)
  - [模块 E：原生行为点、UI 替换与资源冲突协调](#module-e-behaviors)
- **部署与参考**
  - [4. 构建、一键部署与调试](#build-deploy)
  - [5. 常见问题与公共类型索引](#reference)

---

<a id="quick-selection"></a>

## 1. 接口选型与架构概览

本指南用 `ui` 简写已判空的 `host.ControlFactory`。

### 1.1 官方 API 与 Ext API 的分工

Ext SDK 用于补充官方插件 API 尚未提供的能力，不替代官方接口。同一个 `*.3fui.dll` 可以同时使用官方 `Entry` / `SetHost_*` 和 Ext `IExtFFmpegFreeUIPlugin`。

| 功能需求 | 优先选用 | 说明 |
|---|---|---|
| 使用宿主样式创建控件或在自定义布局中接入背景 | **Ext API** (`host.ControlFactory` / `host.Backdrop`) | 两项可选服务可独立使用。 |
| 在主窗口最左侧插件区域末尾普通追加独立页面 | **官方 API** (`SetHost_AddCustomWinformPanel` / `SetHost_AddCustomWpfPanel`) | 普通追加优先走官方入口（插件管理位于插件区域之前）。 |
| 主动向队列添加命令/预设任务、调用媒体流可视化选择器、轻量同步队列事件 | **官方 API** (`SetHost_*`) | 官方已原生覆盖。 |
| 在主导航或参数导航的**指定原生选项卡上/下方**插页 | **Ext API** (`host.PageEntries`) | 支持任意数量页面、相对定位与参数预设状态同步。 |
| 仅提供一个插件设置页，不占用最左侧导航 | **Ext API** (`host.PluginSettings`) | 点亮插件管理详情卡片齿轮。 |
| 在编码队列顶部按钮旁插控件，或扩展/替换队列右键菜单 | **Ext API** (`host.EncodingQueueToolbar` / `host.ContextMenus`) | 提供稳定目标 ID、选区快照与优先级裁决。 |
| 在参数页内加控件、读写原生控件、存预设私有状态、输出统一预设总览 | **Ext API** (`host.ParameterPanel` / `host.Ui` / `host.PresetOverview`) | 随 v6 预设保存，参数面板与预设管理显示一致。 |
| 追加 FFmpeg 参数且预览/模板/执行一致，或执行编码前后外部 EXE | **Ext API** (`host.Commands`) | 无需手拼命令行或自管进程树，取消与日志由队列统一管理。 |
| 严格异步顺序、任务准备探测、取消令牌、进度与结构化结果、原生行为改写 | **Ext API** (`host.Pipeline` / `host.Behaviors` / `host.Resources`) | 同阶段串行 `await`，加载期拦截多插件冲突。 |
| 在插件管理详情卡片展示描述、作者、许可证和下载/反馈链接 | **通用约定**（嵌入 `plugin-metadata.json`） | 官方和 Ext 插件均可使用，停用时宿主也能读取。 |

### 1.2 按需求选择接口

| 分类 | 功能需求 | 首选接口 / 成员 | 参考章节 |
|---|---|---|---|
| **导航与队列交互** | 在主导航或参数面板一级导航任意位置插入一个或多个页面 | `host.PageEntries.RegisterPage` | [模块 A · A.1](#page-entries) |
| **导航与队列交互** | 在编码队列顶部按钮左侧/右侧插入控件 | `host.EncodingQueueToolbar.RegisterControl` | [模块 A · A.2](#encoding-queue-toolbar) |
| **导航与队列交互** | 在编码队列列表右键菜单增加操作、改名或替换原生点击行为 | `host.ContextMenus.RegisterItem` / `ReplaceItem` | [模块 A · A.3](#encoding-queue-context-menu) |
| **导航与队列交互** | 只需要一个设置页，不想占用最左侧导航 | `host.PluginSettings.RegisterPage` | [模块 A · A.4](#plugin-settings-page) |
| **插件界面** | 创建主题按钮、下拉框、字段组或整页 | `host.ControlFactory` | [模块 A · A.5](#themed-controls) |
| **插件界面** | 让下拉框选项有独立值、提示、分组或禁用状态 | `host.ControlFactory.CreateChoiceBox` | [增强选项](#choice-box) |
| **插件界面** | 分区底色、圆角、标题旁带圈的 i | `Surface`、`SurfaceColor`、`ToolTip` | [卡片和提示](#surfaces) |
| **插件界面** | 显示文件、任务、预设或日志 | `ui.CreateTable`、`CreateListBox`、`CreateTextViewer` | [列表](#tables) · [文本视图](#text-viewer) |
| **插件界面** | 在一个入口下放多个子页，或从按钮弹出多级菜单 | `ui.CreateTabList`、`ui.CreatePopupMenu` | [导航与菜单](#secondary-tabs) |
| **插件界面** | 下拉框和单行文本框内的常驻名称、空值提示 | `PrefixText`、`Placeholder` | [两种写法](#control-prefix) |
| **插件界面** | 不使用主题控件，只要背景底板 | `host.Backdrop.CreatePanel()` | [模块 A · A.6](#backdrop) |
| **插件界面** | 恢复预设，避免控件变更回写 | `SuppressValueNotifications()` | [静默更新](#silent-restore) |
| **导航与队列交互** | 自行编写 LakeUI 页面和背景链 | `ModernPanel1` + LakeUI 5 合成规则 | [模块 A · A.7](#lakeui5-rendering) |
| **参数与预设** | 在参数面板、预设管理等全部总览中展示插件私有参数 | `host.PresetOverview.RegisterRowProvider` | [模块 B · B.1](#preset-overview) |
| **参数与预设** | 在音频/编码器等任意参数页顶/底部加控件，或读写现有原生控件 | `host.ParameterPanel` + `host.Ui.Register` + `ExtPluginControlAccess` | [模块 B · B.2](#parameter-panel-catalog) |
| **参数与预设** | 给原生质量下拉框增加稳定安全选项 | `host.Ui.RegisterChoice` | [模块 B · B.3](#safe-choice-extension) |
| **参数与预设** | 保存插件状态随 v6 预设恢复，或安全修改完整 `PresetJson` | `StateJson` / `StateRestored` / `JsonNode` | [模块 B · B.4](#preset-json) |
| **命令与外部工具** | 给 FFmpeg 增加参数，且预览、命令模板和实际执行一致 | `host.Commands.RegisterParameterProvider` | [模块 C · C.1](#declarative-arguments) |
| **命令与外部工具** | 在编码前后运行外部 EXE（VMAF/探测/旁车），交给队列统一管理 | `host.Commands.RegisterStepProvider`（`BeforeNative`/`AfterNative`） | [模块 C · C.2](#declarative-steps) |
| **任务处理链** | 在入队、任务准备、进程启停、完成、失败、结束时执行代码 | `host.Pipeline.Register` | [模块 D](#module-d-pipeline) |
| **任务处理链** | 编码成功后在代码内算校验和/报告并上报进度与结构化结果 | `ext.task.after-complete` + `ReportProgress` / `ReportResult` | [模块 D · D.5](#post-processing) |
| **深度定制与资料** | 修改原生质量联动，或独占替换原生控件/行为 | `host.Behaviors.Register` / `ReplaceAnchor` + `host.Resources.Claim` | [模块 E](#module-e-behaviors) |
| **深度定制与资料** | 在插件管理页展示描述、作者、贡献者、许可证及下载/反馈链接 | 嵌入 `plugin-metadata.json` | [第 2.4 节](#plugin-metadata) |

### 1.3 系统架构与数据流

```text
FFmpegFreeUI 宿主（插件管理：默认启用控制 / 详情元数据 / 全局排序 / 设置齿轮）
 └─ 扫描 Plugin\*.3fui.dll -> 读取 plugin-metadata.json（停用时也能展示）
     └─ 启用后调用 IExtFFmpegFreeUIPlugin.Initialize(host)
         │
         ├─ [1. 导航与队列交互层]
         │     host.PageEntries · host.EncodingQueueToolbar · host.ContextMenus · host.PluginSettings
         │     host.ControlFactory 创建控件和页面 · host.Backdrop 单独创建背景底板
         │     （全局配置自行存独立文件；支持预设状态的页面接入 StateJson）
         │
         ├─ [2. 参数面板与预设状态层]
         │     host.ParameterPanel + host.Ui
         │     用户操作控件 -> 写入 StateJson（隔离保存在 v6 预设“插件扩展数据[PluginId]”）
         │     加载预设     <- 触发 StateRestored 恢复控件
         │
         ├─ [3. 纯函数投影层 · 读任意完整 PresetJson + PluginStateJson]
         │     ├─ host.PresetOverview          -> 参数面板总览 / 预设管理总览 / 队列参数查看（一致）
         │     ├─ host.Commands 参数提供器      -> 参数预览 / 命令模板 / 实际 FFmpeg 命令（一致）
         │     └─ host.Commands 步骤提供器      -> BeforeNative / AfterNative 外部进程交给队列托管
         │
         ├─ [4. 任务处理链层] host.Pipeline（14 个阶段，按插件管理顺序 → Order 串行执行）
         │     预设(同步) -> 入队(同步) -> 准备(异步) -> 命令构建(同步)
         │     -> 进程启停(异步，含插件步骤) -> 成功后处理(异步) -> 终态清理(异步)
         │     ▲ 期间用 ReportProgress / ReportResult 输出进度与结构化结果
         │
         └─ [5. 行为与冲突协调层] host.Behaviors + host.Resources（Observe / OrderedTransform / Exclusive）
```

### 1.4 常见插件结构组合

| 插件类型 | 典型场景 | 数据流与接口组合 | 必读章节 | 可略过 |
|---|---|---|---|---|
| **参数扩展型插件** | 加开关/输入框 → 参数总览展示 → 自动追加 FFmpeg 参数 | `ParameterPanel`/`Ui`（或参数区 `PageEntries`）→ `StateJson` → `PresetOverview` + `Commands.RegisterParameterProvider` | 第 2 节 + **模块 B** + **模块 C（C.1）** + 第 4 节 | 模块 A（若不用新页面）、D、E |
| **外部工具前后处理插件** | 编码前旁车准备、编码后 VMAF/校验、成功后删源 | `Ui`/`PluginSettings` → `StateJson` → `PresetOverview` + `Commands.RegisterStepProvider`（可选 `after-complete` + `ReportResult`） | 第 2 节 + **模块 B（B.1/B.4）** + **模块 C（C.2）** + **模块 D（D.5）** + 第 4 节 | 模块 E |
| **队列操作增强插件** | 右键批量导出路径/信息、替换原生右键操作、顶栏快捷按钮 | `ContextMenus` / `EncodingQueueToolbar` → 读取 `ClickedTask` & `SelectedTasks` 快照 | 第 2 节 + **模块 A（A.2/A.3）** + 第 4 节 | 模块 B、C、D、E |
| **独立工作台 / 仅设置页插件** | 独立功能页、后台通知服务、全局工具配置 | 官方入口 或 `PageEntries` / `PluginSettings`（自有配置文件）+ 可选 `ControlFactory` / `Backdrop` | 第 2 节 + **模块 A（A.1/A.4/A.5/A.6）** + 第 4 节 | 模块 B、C、D、E |
| **深度定制与替换插件** | 替换原生参数控件、接管原生质量模式联动 | `ParameterPanel` + `ReplaceAnchor` / `Behaviors(ReplaceNative)` + `Resources.Claim(Exclusive)` | 第 2 节 + **模块 B** + **模块 E** + 第 4 节 | 模块 A、C、D |

<a id="strict-order-api-choice"></a>

### 1.5 对执行顺序要求严格时如何选择 API

**直接结论：严格顺序的任务处理优先使用 Ext API；官方 API 继续用于普通独立页面和轻量通知。** 同一个插件可以混用两套接口。

| 场景 | 优先选择 | 宿主保证 |
|---|---|---|
| 仅在 `task.completed` 后同步写日志/更新页面 | 官方 `task.*` 事件 | 按插件全局顺序依次调用；**不会等待**回调内自启的后台任务。 |
| 需等待文件、网络或异步计算，且后续插件必须等它完成 | `host.Pipeline.Register` 的同一异步 `StageId` | 对同一任务按全局插件顺序逐个 `await`，上一个成功返回才进入下一个。 |
| 运行 VMAF、校验工具或其他 EXE 作为编码计划一部分 | `host.Commands.RegisterStepProvider` | 按计划逐步执行并等待进程退出，日志、退出码、暂停、停止和取消由队列统一管理。 |
| 修改原生行为的前后关系 | `host.Behaviors.Register` | 先保持 `BeforeNative → ReplaceNative → AfterNative`，各阶段内再按全局顺序和 `Order`。 |

严格顺序必须同时满足三条规则：
1. 互相依赖的插件必须选择**同一条处理链、同一个阶段**；插件管理器**不会**把官方 `task.completed` 与 Ext `ext.task.after-complete` 交叉重排。
2. Ext 回调必须返回代表真实工作的 `ValueTask` 并在内部 `await` 全部工作；禁止 `async void`，禁止 `_ = Task.Run(...)` 后提前返回。
3. 顺序保证是“**同一任务、同一阶段**”内的；多个编码任务仍可并行调用同一插件（若全局外部资源只允许单任务使用，请插件自行用 `SemaphoreSlim` 限流）。

> 例：“评分完成后才删除源文件”：若评分是外部程序，最稳妥做法是将评分注册为 `AfterNative` 命令步骤、删除放到 `ext.task.after-complete`（评分失败则任务转错，不进入删除）；若两者都是管线回调，则都注册到 `ext.task.after-complete` 并在插件管理中把评分排在删除之前。

<details>
<summary><strong>Ext 命名隔离规则（一般插件开发无需细读）</strong></summary>

- 程序集：`FFmpegFreeUI.Ext.PluginSdk.dll`、`FFmpegFreeUI.Ext.PluginHost.dll`；
- 命名空间：`FFmpegFreeUI.Ext.PluginSdk`；
- 公开契约类型统一以 `Ext` 开头；稳定锚点、选项、行为、资源、目标和阶段 ID 统一以 `ext.` 开头；
- 官方兼容 API（`Entry`、`SetHost_*` 与官方队列事件名）保持原样。

</details>

---

<a id="minimal-skeleton"></a>

## 2. 最小插件项目与入口

### 2.1 运行时组成、安装目录与默认启用规则

| 组件 | 作用 | 放置位置 |
|---|---|---|
| `FFmpegFreeUI.exe` | 宿主核心；只保留不直接引用 SDK 的桥接逻辑 | 程序根目录 |
| `FFmpegFreeUI.Ext.PluginHost.dll` | v2.7 宿主实现；把 SDK 契约连接到界面和任务系统 | 程序根目录 |
| `FFmpegFreeUI.Ext.PluginSdk.dll` | 插件编译时引用的公共契约 | 程序根目录 |

```text
FFmpegFreeUI.exe
FFmpegFreeUI.Ext.PluginHost.dll
FFmpegFreeUI.Ext.PluginSdk.dll
Plugin\
├─ MyCompany.MyPlugin.3fui.dll
├─ MyCompany.MyPlugin.Dependency.dll
└─ ExtPluginManager.json
```

关键运行时与安全规则：
- 只从 `Plugin\` 发现匹配 `*.3fui.dll` 的入口程序集；`PluginHost`、`PluginSdk`、`LakeUI.dll` 与宿主自带依赖**不得**放进 `Plugin\`。
- **默认启用与首次安全提示**：手动复制到 `Plugin\` 的新插件**默认禁用**——打开“插件管理”页刷新、选中后点击「启用插件」并重启生效；拖放到插件管理页新装的插件默认启用，替换已有插件沿用原启用状态。初次启用或安装会启用的插件时会弹出安全提示（插件与 FFmpegFreeUI 拥有相同系统权限）。
- **缺少 Ext 组件时的降级**：根目录缺少 `PluginSdk` 或 `PluginHost`，或版本不兼容/初始化失败时，Ext v2 安全禁用，宿主按官方逻辑查找 `{AssemblyName}.Entry` 加载；无官方入口的纯 Ext 插件或实际依赖缺失组件的插件会在管理页报告加载错误，主程序与其他插件继续运行。
- 主程序、PluginHost 与 PluginSdk 应来自同一个发行包。v2.7 使用 `2.7.x` SDK 和 `2.7.x` Host。桥接层会校验 Host 和 SDK 的能力版本，主次版本不匹配时停用 Ext。固定的 SDK `AssemblyVersion` 不参与这个判断。

> 相关源码参考：[`ExtPluginCoreContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginCoreContracts.cs)、[`ExtPluginPageEntryContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginPageEntryContracts.cs)、[`ExtPluginEncodingQueueToolbarContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginEncodingQueueToolbarContracts.cs)、[`ExtPluginContextMenuContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginContextMenuContracts.cs)、[`ExtPluginSettingsContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginSettingsContracts.cs)、[`ExtPluginPresetOverviewContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginPresetOverviewContracts.cs)、[`Ext插件扩展桥接.vb`](../FFmpegFreeUI/功能/Ext插件扩展桥接.vb)、[`Ext插件扩展宿主.vb`](../FFmpegFreeUI/功能/Ext插件扩展宿主.vb)、[`FFmpegFreeUI.Ext.PluginHost.vbproj`](../FFmpegFreeUI.Ext.PluginHost/FFmpegFreeUI.Ext.PluginHost.vbproj)。

### 2.2 开发环境与创建项目

- 仅引用 Ext SDK 的插件（含主题控件和背景映射）可使用 .NET 10 或 .NET 11 SDK，目标框架选 `net10.0-windows10.0.17763.0`。运行 v2.7 宿主需 .NET 11 Desktop Runtime。
- 构建主程序或插件直接使用宿主同版 LakeUI `5.608.0` 时需 .NET 11 SDK。使用旧插件时，SDK 契约兼容和 LakeUI 渲染兼容应分别验证。
- 检查本机 SDK：`dotnet --list-sdks`。在完整源码仓库首次构建：`dotnet restore .\FFmpegFreeUI-API-Extended-Edition.slnx` → `dotnet build .\FFmpegFreeUI-API-Extended-Edition.slnx -c Debug --no-restore`。

#### 方式一　引用已发布的 NuGet 包

下列命令适用于 NuGet.org 已提供 `2.7.0` 时。开发期请改用下一节的项目引用或本地包。

```powershell
dotnet new classlib -lang C# -n MyCompany.MyPlugin -f net10.0
cd MyCompany.MyPlugin
dotnet add package FFmpegFreeUI.Ext.PluginSdk --version 2.7.0
```

确认 `.csproj`：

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
                      Version="2.7.0"
                      PrivateAssets="all"
                      ExcludeAssets="runtime" />
  </ItemGroup>
</Project>
```

VB.NET 类库（`dotnet new classlib -lang VB -n MyCompany.MyPlugin -f net10.0`）的 `.vbproj` 同样引用 `Version="2.7.0"`（带 `PrivateAssets="all"` 和 `ExcludeAssets="runtime"`），并开启 `<OptionExplicit>On</OptionExplicit>`、`<OptionInfer>On</OptionInfer>`、`<OptionStrict>On</OptionStrict>`。

> `PrivateAssets="all"` 防止 SDK 传递；`ExcludeAssets="runtime"` 防止把 SDK 私有副本复制到插件输出。包内自动提供 `FFmpegFreeUI.Ext.PluginSdk.xml` 中文提示，并通过 `buildTransitive` 自动导入 `ExtDeployFFmpegFreeUIPlugin` 一键部署目标。不要引用 `FFmpegFreeUI.exe` 或 `FFmpegFreeUI.Ext.PluginHost.dll`。

#### 方式二：源码联调、离线 DLL 与本地 SDK 打包联调

```xml
<!-- 与 SDK 源码联调（需显式导入部署目标） -->
<ItemGroup>
  <ProjectReference Include="..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.csproj">
    <Private>false</Private>
  </ProjectReference>
</ItemGroup>
<Import Project="..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />

<!-- 离线开发（将同版本 .dll、.xml、.Deploy.targets 放于 libs 目录）
<ItemGroup>
  <Reference Include="FFmpegFreeUI.Ext.PluginSdk">
    <HintPath>libs\FFmpegFreeUI.Ext.PluginSdk.dll</HintPath>
    <Private>false</Private>
  </Reference>
</ItemGroup>
<Import Project="libs\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />
-->
```

测试未发布契约可在仓库根目录打本地包。先将插件项目的 `PackageReference` 版本同步为 `2.7.0-local.1`，再用本地源还原插件项目。
```powershell
dotnet pack .\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.csproj `
  -c Release -o .\artifacts\packages -p:PackageVersion=2.7.0-local.1
dotnet restore .\MyCompany.MyPlugin.csproj `
  --source "D:\src\FFmpegFreeUI-API-Extended-Edition\artifacts\packages" `
  --source "https://api.nuget.org/v3/index.json" --no-http-cache
```

### 2.3 实现插件入口、双入口协同与向下兼容

<a id="official-api-first"></a>

入口类型必须实现 `IExtFFmpegFreeUIPlugin`、非抽象、提供公共无参构造函数（建议公开类），并返回非空且全局唯一的 `Id`。一个程序集通常只保留一个入口。

**双入口插件加载顺序**（Ext 可用时）：① 查找 `Entry`（先按 `{AssemblyName}.Entry`，未找到时接受程序集中唯一非嵌套的 `Entry`；多候选则拒绝加载）并注入官方 `SetHost_*` 回调 → ② 调用 `IExtFFmpegFreeUIPlugin.Initialize(host)` → ③ 调用官方静态 `Entry()`。
- 若需兼容纯官方版或无 Ext DLL 的扩展版，必须使用精确的 `{AssemblyName}.Entry` 类型名（文件名可为 `MyPlugin.3fui.dll`，程序集名 `MyPlugin`、类型 `MyPlugin.Entry`），并把所有引用 Ext SDK 类型的代码隔离到独立类型，避免 JIT 在官方路径提前解析缺失的程序集。
- 需要兼容旧宿主时，请把新接口和类型隔离在单独的非内联方法中。在 `Initialize` 中先检查版本，再调用该方法。详见 [v2.7 示例](#themed-controls)。

#### C# 入口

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
        if (host.ApiVersion < new Version(2, 7, 0))
            throw new NotSupportedException("需要 Ext Plugin API 2.7 或更高版本");

        host.Log(ExtPluginLogLevel.Information,
            $"插件已初始化；API={host.ApiVersion}，FFmpegFreeUI={host.HostVersion}");
    }
}
```

#### VB.NET 入口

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
        If host.ApiVersion < New Version(2, 7, 0) Then
            Throw New NotSupportedException("需要 Ext Plugin API 2.7 或更高版本")
        End If

        host.Log(ExtPluginLogLevel.Information,
            $"插件已初始化；API={host.ApiVersion}，FFmpegFreeUI={host.HostVersion}")
    End Sub
End Class
```

> `Initialize` 仅做版本检查和轻量注册，禁止耗时 I/O 或联网。返回的 `IDisposable` 注册句柄由宿主自动跟踪并在作用域释放时逆序注销；当前无热重载。

<a id="plugin-metadata"></a>

### 2.4 插件详情元数据 (`plugin-metadata.json`，v2.6 新增，官方/Ext 通用)

官方 API 插件和 Ext 插件均可把 UTF-8 JSON 嵌入 `*.3fui.dll`（大小上限 **64 KiB**；根值必须为 JSON 对象，全部字段可选，`{}` 亦有效）。宿主在扫描 DLL 时直接读取，因此**停用的插件也能展示详情**。

在 `.csproj` / `.vbproj` 中加入：

```xml
<ItemGroup>
  <EmbeddedResource Include="plugin-metadata.json" LogicalName="plugin-metadata.json" />
</ItemGroup>
```

#### 字段规范

| 层级 | 字段 | 类型 / 格式 | 详情卡片显示 |
|---|---|---|---|
| **根对象** | `description` | 字符串（支持 `\n` 换行） | 插件描述。 |
| **根对象** | `authors` / `contributors` | 人员条目数组 | 按数组顺序显示作者 / 贡献者；条目可为纯字符串（如 `"Alice"`）或对象 `{ "name": "必填非空", "contact": { ... } }`（个人链接标签附带姓名）。 |
| **根对象** | `license` | 字符串或字符串数组 | 许可证标识（如 `"MIT"` 或 `["MIT"]`）。 |
| **根对象** | `contact` | 联系对象 | 项目可点击链接（根对象、作者、贡献者共用以下字段）。 |
| **联系对象** | `email` | 电子邮件地址 | 「联系邮箱」，点击打开默认邮件应用。 |
| **联系对象** | `homepage` / `download` / `issues` / `sources` / `discord` | 带协议的 HTTP/HTTPS 绝对网址 | 分别显示为「项目主页」「下载地址」「问题反馈」「源码」「Discord」。 |
| **联系对象** | 自定义字段名（如 `Forum`） | 带协议的 HTTP/HTTPS 绝对网址 | 直接以字段名显示。 |

规则：根对象和人员对象使用小写键名，联系对象内置键名不区分大小写；旧 `update` 字段会被忽略，发布地址统一填在 `contact.download`。未知根字段、类型不匹配字段、无名人员条目与无效链接会被忽略；JSON 语法错误、根值非对象或超过 64 KiB 会在卡片显示元数据错误。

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
      "contact": { "sources": "https://example.org/chris" }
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

#### 与项目文件属性的对应规则

插件管理页以 `plugin-metadata.json` 为准，NuGet 打包属性由项目文件提供；建议两处保持一致：

| 信息 | 插件管理页来源 | 项目文件 NuGet 属性 |
|---|---|---|
| 作者 / 描述 | `authors` / `description` | `<Authors>` / `<PackageDescription>`（默认 `<Description>`） |
| 许可证 | `license` | `<PackageLicenseExpression>` 或 `<PackageLicenseFile>` |
| 项目主页 / 源码 | `contact.homepage` / `contact.sources` | `<PackageProjectUrl>` / `<RepositoryUrl>` |

插件名称读取优先级：Ext 入口 `DisplayName` → DLL `<Product>` → 文件名；插件版本读取优先级：产品版本 → 文件版本 → 程序集版本（通常设 `<Version>`）。管理页同时展示处理顺序、启停和加载状态、接口类型、文件路径、程序集版本、SDK 引用版本、推断最低 API 版本、Ext `Id` 与错误。

<a id="host-interface"></a>

### 2.5 宿主总入口 `IExtFFmpegFreeUIHost`（v2.7 全景）

| 成员 | 引入版本 | 用途 |
|---|---|---|
| `ApiVersion` / `HostVersion` | v2.2 | 检查实际 API 版本（`2.7.0`）与宿主版本字符串。 |
| `ControlFactory` | **v2.7** | [主题控件、页面与分区](#themed-controls)，可为 `null`。 |
| `Backdrop` | **v2.7** | [独立背景底板](#backdrop)，可为 `null`。 |
| `ContextMenus` | **v2.6** | 编码队列列表右键菜单注册表（宿主不支持时为 `null`）。 |
| `PresetOverview` | v2.5 | 基于完整预设快照生成插件私有参数总览行。 |
| `PageEntries` | v2.4 | 主导航与参数面板一级导航中的页面入口注册表。 |
| `EncodingQueueToolbar` | v2.4 | 编码队列顶部工具栏控件注册表。 |
| `PluginSettings` | v2.4 | 插件管理详情卡片中的可选插件设置页注册表。 |
| `ParameterPanel` | v2.3 | 全部参数页与原生控件稳定锚点目录。 |
| `Commands` | v2.3 | 声明式 FFmpeg 参数与队列托管外部命令步骤。 |
| `Ui` | v2.2 | 参数页插槽/控件扩展与安全下拉选项。 |
| `Pipeline` | v2.2 | 14 阶段有序处理链。 |
| `Behaviors` | v2.2 | 原生稳定行为点扩展。 |
| `Resources` | v2.2 | 共享资源访问声明与冲突协调。 |
| `Log(level, message, exception)` | v2.2 | 写插件调试日志（`Trace`/`Information`/`Warning`/`Error`；任务日志用 `ReportProgress`/`ReportResult`）。 |

<a id="plugin-manager-order"></a>

### 2.6 插件管理、启用状态与全局顺序

主页面“插件管理”管理 `Plugin\` 中所有 `*.3fui.dll`（配置存于 `Plugin/ExtPluginManager.json`）：
- **重启生效，无热卸载**：启用/禁用、拖放安装与 DLL 替换均在重启后生效，避免默认加载上下文残留。
- **全局顺序立即生效**：拖动或上下移调整顺序后，下一次调用立即按新顺序执行——适用于官方 `task.*` 事件、Ext 管线处理器、`Commands` 提供器、`PresetOverview` 提供器、`ContextMenus` 替换命中裁决与同侧新增顺序，以及 `Behaviors` 各阶段内部；**不影响**页面入口、工具栏和参数页 UI 扩展的自身 `Order` 布局。从未手动排序时沿用旧版 `Order → PluginId → Id` 规则。

---

## 3. 按需选读的能力模块

> 以下章节按功能域拆分，可根据第 1.4 节确定的范围按需阅读。

<a id="module-a-navigation-menus"></a>

### 模块 A：导航页面、队列工具栏、队列右键菜单与插件设置页

> **何时阅读**：需要增加完整导航页、编码队列顶栏按钮、队列列表右键菜单、插件管理内设置页，或适配 LakeUI 5 个性化背景。
> **核心接口**　`host.PageEntries`、`host.EncodingQueueToolbar`、`host.ContextMenus`、`host.PluginSettings`、`host.ControlFactory` 和 `host.Backdrop`。
> **与 `host.Ui` 分工**：在现有参数页**内部**插入控件用模块 B；新增完整导航页、工具栏控件、右键菜单或设置页用本模块。

先枚举宿主当前公开的目标，再用 SDK 常量注册：
- `ExtPluginRelativePosition.Before` / `After`：对纵向导航页与右键菜单分别表示**上方 / 下方**；对横向编码队列工具栏分别表示**左侧 / 右侧**。

| 区域 | 稳定目标常量 |
|---|---|
| 左侧主导航 (`MainTabList`) | `ExtFFmpegFreeUIPageTargets`: `MainStart`、`MainEncodingQueue`、`ParametersOverview`、`MainParameters`、`MainAgent`、`MainStudios`、`MainMediaInfo`、`MainDebugPlayer`、`MainPerformance`、`MainIntegratedTools`、`MainSettings`、`MainSupporters`、`MainPluginManager` |
| 参数面板一级导航 (`ParameterPanelTabList`) | `ExtFFmpegFreeUIPageTargets`: `ParametersPresets`、`MainPrepareFiles`、`ParametersOutput`、`ParametersDecoder`、`ParametersVideoEncoder`、`ParametersVideoFrame`、`ParametersVideoQuality`、`ParametersColor`、`ParametersFrameServer`、`ParametersAudio`、`ParametersTrim`、`ParametersFilterOrder`、`ParametersCustom`、`ParametersStreamControl`、`ParametersAdditional` |
| 编码队列顶栏 | `ExtFFmpegFreeUIToolbarTargets`: `EncodingQueueTaskMenu`、`EncodingQueueStart`、`EncodingQueuePause`、`EncodingQueueResume`、`EncodingQueueStop`、`EncodingQueueRemove`、`EncodingQueueReset`、`EncodingQueueLocate` |
| 编码队列右键菜单 (**v2.6**) | `ExtFFmpegFreeUIEncodingQueueMenuTargets`: `OpenTaskLog`（打开任务日志）、`LocateInput`（定位输入，**v2.7**）、`LocateOutput`（定位输出）、`CopyCommandLine`（复制命令行）、`ViewTaskParameters`（查看任务参数） |

> **导航位置与预设状态提示**：`ParametersOverview` 位于主导航但仍支持预设状态（`SupportsPresetState = true`）；`MainPrepareFiles` 位于参数面板“预设管理”下方但仍仅会话状态（`SupportsPresetState = false`）。始终以 `context.SupportsPresetState` 和 `AvailableTargets` 为准，勿按 ID 前缀或 `Area` 猜测。

<a id="page-entries"></a>

#### A.1 注册任意数量的页面入口 (`host.PageEntries`)

```csharp
if (host.PageEntries.AvailableTargets.Any(x =>
        x.TargetId == ExtFFmpegFreeUIPageTargets.MainEncodingQueue))
{
    _registrations.Add(host.PageEntries.RegisterPage(new ExtPluginPageExtension(
        id: "score-dashboard",
        targetId: ExtFFmpegFreeUIPageTargets.MainEncodingQueue,
        position: ExtPluginRelativePosition.After,
        title: "评分面板",
        createPage: _ => new ScoreDashboard { Dock = DockStyle.Fill })
    { Order = 100 }));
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
    { Order = 100 }));
}
```

- `CreatePage` 在 UI 线程调用，每次必须返回未被占用的新控件（例如 `ui.CreatePage().Control`、`UserControl` 或 `Panel`），宿主设为 `DockStyle.Fill`。同一目标同侧按 `Order → PluginId → Id` 排列。
- `IExtPluginPageContext`：`PluginId`、`ExtensionId`、`TargetId`、`Area`、`Position`、`PageControl`（工厂执行期间为 `null`，返回后可在 `Cleanup` 读取）、`SupportsPresetState`、`StateJson`、`StateRestored`、`RequestParameterRefresh()`。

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
            createControl: _ =>
            {
                var button = new Button { AutoSize = false, Width = 96, Text = "评分报告" };
                button.Click += (_, _) => OpenScoreReport();
                return button;
            })
        { Order = 100 }));
}
```

- 宿主统一高度为 `context.RecommendedHeight`、清除外边距并重新居中按钮组；插件控制合理宽度（可用 `context.DeviceDpi` 缩放）。`ToolbarControl`/`TargetControl` 只读布局信息，勿修改或重挂；`ExtensionControl` 在工厂期间为 `null`，可在 `Cleanup` 使用。
- 主题按钮用 `ui.CreateButton("评分报告", new() { Style = ExtButtonStyle.Toolbar })`，在工厂内返回 `button.Control`。不要自己再套一层透明 `FlowLayoutPanel`。

<a id="encoding-queue-context-menu"></a>

#### A.3 编码队列列表右键菜单 (`host.ContextMenus`，v2.6 新增)

上游 6.6.16 增加「定位输入」，Ext API v2.7 将它作为第 5 个可注册目标开放。ID 为 `ext.context-menu.encoding-queue.locate-input`。原来的 `LocateOutput` 继续对应「定位输出」。插件应检查 `menus.AvailableTargets`，避免依赖菜单序号。仅需插件自己弹出的菜单请看 [CreatePopupMenu](#secondary-tabs)。

`RegisterItem` 新增菜单项（指定 `TargetId` 按 `Position` 插在原生项上/下方，省略则追加到末尾）；`ReplaceItem` 可修改原生项文字、替换点击回调或同时替换两者（只填 `Text` 保留原生点击操作）：

```csharp
if (host.ApiVersion >= new Version(2, 6, 0) && host.ContextMenus is { } menus)
{
    const string input = ExtFFmpegFreeUIEncodingQueueMenuTargets.LocateInput;
    const string copy = ExtFFmpegFreeUIEncodingQueueMenuTargets.CopyCommandLine;
    bool hasInput = menus.AvailableTargets.Contains(input);

    _registrations.Add(menus.RegisterItem(new ExtPluginContextMenuItem(
        "copy-input-paths", "复制输入文件路径",
        context => Clipboard.SetText(string.Join(Environment.NewLine,
            context.SelectedTasks.Select(t => t.InputPath))))
    {
        TargetId = hasInput ? input : copy,
        Position = hasInput ? ExtPluginRelativePosition.After : ExtPluginRelativePosition.Before,
        IsVisible = context => context.SelectedTasks.Any(t => t.InputPath.Length > 0)
    }));

    if (hasInput)
        _registrations.Add(menus.ReplaceItem(input,
            new ExtPluginContextMenuReplacement { Text = "定位输入文件" }));
}
```

以上代码用 v2.7 SDK 编译。v2.6 宿主没有 `LocateInput` 时，「复制输入文件路径」放在「复制命令行」上方，跳过改名。已有 v2.6 插件无需重新编译。需要兼容更早的宿主时，将涉及 v2.6 类型的代码放入独立的非内联方法。

- **能力发现与唯一性**：先检查 `menus.AvailableTargets`；同插件可注册多个不同 `Id` 的新增项，但对同一个原生目标最多注册一次替换。
- **选区快照 (`ExtPluginEncodingQueueMenuContext`)**：每次右键打开菜单时重新评估 `IsVisible` 和 `When`。`ClickedTask` 是鼠标下方任务（点空白处为 `null`）；`SelectedTasks` 是宿主完成本次右键选中后的只读任务列表，每条 `ExtPluginEncodingQueueMenuTask` 包含 `TaskId`、`DisplayName`、`InputPath`、`OutputPath`、`Status`。点击回调与条件判断收到同一份快照。
- **优先级裁决**：多个插件替换同一原生项时，按**插件管理页从上到下**选用第一个 `When` 满足的替换（同优先级按文件名序）；同目标同侧的新增项也按此顺序，同插件新增项按注册顺序显示。
- **线程与注销**：条件和点击回调均在 UI 线程执行，保持轻量；释放返回的 `IDisposable` 后，下次打开菜单即生效。

<a id="plugin-settings-page"></a>

#### A.4 插件管理内设置页 (`host.PluginSettings`)

```csharp
_registrations.Add(host.PluginSettings.RegisterPage(
    new ExtPluginSettingsPageExtension(_ =>
        new MyPluginSettingsControl { Dock = DockStyle.Fill })
    {
        Cleanup = _ => { /* 解绑外部事件订阅；不要再次 Dispose PageControl */ }
    }));
```

- 每个 `IExtFFmpegFreeUIPlugin.Id` **最多注册一个**，点亮插件详情卡片右上角设置齿轮（纯官方插件不可注册，双入口插件由 Ext 入口注册）。
- 点击齿轮时在 UI 线程调用 `CreatePage`，返回新控件；返回插件详情时宿主释放控件并调用 `Cleanup`；释放注册句柄会使齿轮立即变灰并关闭当前设置页。
- 全局插件配置由插件自行写入独立配置文件，**不要**写入随编码预设保存的 `StateJson`；耗时扫描/联网须异步。

<a id="themed-controls"></a>

#### A.5 主题控件和自适应布局（v2.7）

**先选你要交给宿主的部分。** 想复用 3FUI 的按钮、输入框和字段排列，用 `host.ControlFactory`。已经用 WinForms 或其他库写好页面，只想在空白区域显示宿主背景，直接看 [A.6 背景映射](#backdrop)。两者均只需引用 Ext SDK，C# 和 VB.NET 用同一份契约。

| 目标 | 创建 | 交给哪个注册接口 |
|---|---|---|
| 带二级侧栏的页面 | `ui.CreateTabList()`，用 `AddPage` 加子页 | 在入口或设置页工厂里返回 `tabs.Control` |
| 完整主题页面 | `ui.CreatePage()`，用 `AddSection` 加分区 | 需要相对位置时用 `host.PageEntries.RegisterPage` |
| 插件管理中的设置页 | `ui.CreatePage()` 或 `host.Backdrop.CreatePanel()` | `host.PluginSettings.RegisterPage` |
| 给原生参数页加几个字段 | `ui.CreateSection("标题")` | `host.Ui.Register` 的插入型锚点 |
| 在队列顶栏放按钮 | `ui.CreateButton("操作", new() { Style = ExtButtonStyle.Toolbar })` | `host.EncodingQueueToolbar.RegisterControl` |
| 在原生下拉框中加选项 | 继续使用原生安全选项 | [`host.Ui.RegisterChoice`](#safe-choice-extension) |

**创建与注册分开。** 注册回调返回 `.Control`，读取值、改文字和订阅事件用对应的 SDK 包装对象。每次回调都创建新实例，界面操作在 UI 线程完成。已挂载的控件随父容器释放。绑定了外部事件的插件还需在 `Cleanup` 解除订阅。不要强转宿主内部的控件类型，也不要改写宿主管理的颜色、尺寸、停靠或父容器。

**最小设置页**只占用插件详情卡片的齿轮。下列方法放进第 2.3 节的插件类，替换原有 `Initialize`。示例使用了 `using System.Runtime.CompilerServices;`。

```csharp
public void Initialize(IExtFFmpegFreeUIHost host)
{
    if (host.ApiVersion >= new Version(2, 7, 0))
        RegisterSettings(host);
    // 旧宿主可在此继续注册原有功能。
}

[MethodImpl(MethodImplOptions.NoInlining)]
private static void RegisterSettings(IExtFFmpegFreeUIHost host)
{
    if (host.ControlFactory is not { } ui) return;

    host.PluginSettings.RegisterPage(new ExtPluginSettingsPageExtension(_ =>
    {
        var page = ui.CreatePage(new() { AccessibleName = "评分设置" });
        var section = ui.CreateSection("评分", new() { Help = "这里只演示控件联动。" });
        var enabled = ui.CreateCheckBox("计算评分", new() { Checked = true });
        section.AddEditor(enabled);
        var group = section.AddFieldGroup();
        var metric = ui.CreateComboBox(["VMAF", "SSIM"]);
        metric.SelectedIndex = 0;
        group.AddField(metric, new() { Caption = "指标" });
        var limit = ui.CreateTextBox(new() { Placeholder = "自动" });
        var field = group.AddField(limit, new() { Caption = "线程数", Width = ExtFieldWidth.Compact });
        var clear = ui.CreateButton("清空");
        clear.Click += (_, _) => limit.Text = "";
        field.AddTrailingAction(clear);
        enabled.CheckedChanged += (_, _) => group.Enabled = enabled.Checked;
        page.AddSection(section);
        return page.Control;
    }));
}
```

兼容 v2.6 及更早版本时，把所有新类型放在独立的非内联方法内。即使先写了版本判断，JIT 也可能在进入同一个方法前解析 `get_ControlFactory` 或 `get_Backdrop`，报 `MissingMethodException`。旧入口类的字段、基类和方法签名也应尽量只使用旧版已提供的类型。宿主实现可单独提供两项能力，请分别判断是否为 `null`。只支持 v2.7 的插件可直接检查能力。

<a id="control-map"></a>

##### 主题控件与宿主对照表

`ui` 代表 `host.ControlFactory`。下表列出当前宿主内部使用的 LakeUI 控件，方便对照 3FUI 界面。插件只需引用 Ext SDK，使用表中第一列的接口。宿主换肤或更换底层控件时，由宿主维护这些样式。

| 插件调用 | 当前宿主控件 | 在 3FUI 里看哪里 |
|---|---|---|
| `ui.CreateButton(...)` | `ModernButton` | 常规样式参考「质量」的「插入预制条目」。`Compact` 参考「准备文件」的「添加文件」，`Toolbar` 参考编码队列的「开始」。 |
| `ui.CreateLabel(...)` | `HtmlColorLabel` | 「质量」的比特率、缓冲区等文字说明。SDK 按纯文本显示，颜色用 `Tone`。 |
| `ui.CreateTextBox(...)` | `ModernTextBox` | 「质量」的缓冲区输入框，或「视频参数 → 编码器」的 `-threads` 前缀输入框。也可以多行或只读。 |
| `ui.CreateComboBox(...)` | `ModernComboBox` | 「视频参数 → 编码器」的媒体类型、「流控制」的元数据选项。默认从列表选择，也可允许自由输入。 |
| `ui.CreateCheckBox(...)` | `ModernCheckBox` | 默认参考「输出文件设置」的「保留创建时间」。`Master` 参考「动态模糊」总开关。 |
| `ui.CreateChoiceBox(...)` | `ModernComboBox` | 与普通下拉框共用外观，扩展分组、独立值、选项说明和禁用状态。 |
| `ui.CreateListBox(...)` | `ModernListBox` | 「预设管理」中的预设列表。 |
| `ui.CreateTable(...)` | `UltraDetailListView` | 「准备文件」的圆角表格或「编码队列」的透明表格。 |
| `ui.CreateTextViewer(...)` | 只读 `ModernTextBox` | 参数总览、命令行模板和任务日志。 |
| `ui.CreateSwitch(...)` | `BooleanSwitch` | 视频帧服务器中的 VapourSynth 开关。 |
| `ui.CreateSlider(...)` | `ExcellentTrackBar` | 「平滑断层」的数值滑块。 |
| `ui.CreateProgressBar(...)` | `ExcellentProgressBar` | 调试播放器的进度条。 |
| `ui.CreateTabList()` | `ModernTabListControl` | 参数面板、设置、集成工具的二级侧栏。 |
| `ui.CreatePopupMenu(...)` | `ModernContextMenu` | 输出文件设置的后缀菜单或质量页的预制条目菜单。 |
| `ui.CreatePage(...)` | 名为 `ModernPanel1` 的 `ModernPanel` | 类似参数页的整页底板，带纵向滚动、分区排列和[背景映射](#backdrop)。 |
| `ui.CreateSection(...)` | `ModernPanel` 和 `HtmlColorLabel` | 参数分区或带圆角底板的卡片。 |
| `host.Backdrop.CreatePanel()` | 名为 `ModernPanel1` 的 `ModernPanel` | 与整页相同的背景底板，内部布局由插件负责。 |

`AddFieldGroup`、`AddField` 和 `AddEditor` 负责排列已有控件，不会额外创建一层输入框。原生参数页已有的下拉框需要追加选项时，使用 [`RegisterChoice`](#safe-choice-extension)。

##### 控件选项和返回值

| 创建方法 | 可以设置什么 | 如何读取结果 |
|---|---|---|
| `CreatePage(options)` | `AccessibleName`，自动纵向排列、滚动和映射背景 | `AddSection(section)`，背景状态见 [A.6](#backdrop) |
| `CreateSection(title, options)` | 标题、`Description`、`Help`、`ToolTip`、`Surface`、`SurfaceColor` | 组合字段、说明、操作或自定义控件 |
| `CreateButton(text, options)` | `Style` 可选 `Default`、`Compact`、`Toolbar`。还可指定 `Tone` 和 `ToolTip` | `Click`，运行中可更改 `Text` 和 `Tone` |
| `CreateLabel(text, options)` | `Text` 为可换行的纯文本，`Tone` 为语义色，`ToolTip` 控制信息图标 | 动态更改文本会触发重新测量 |
| `CreateTextBox(options)` | 单行 `PrefixText`、`Placeholder`、`ReadOnly`、`Multiline`，多行用 `PreferredLineCount` 指定 1～100 行，默认 4 行 | `Text` 和 `TextChanged` |
| `CreateComboBox(items, options)` | `PrefixText`、`Editable`、`Placeholder`，`SetItems` 一次替换选项 | `Items`、`Text`、`SelectedIndex`、`SelectedItem`、`TextChanged`、`SelectedIndexChanged` |
| `CreateCheckBox(text, options)` | `Checked`、`Description`、`Style`（`Default` / `Master`） | `Text`、`Checked`、`CheckedChanged` |
| `CreateChoiceBox(items, options)` | `ExtChoice` 的 `Text`、`Value`、`ToolTip`、`Enabled`、`IsHeader` | `SelectedValue`、`SelectedValueChanged`、`Choices`、`SetChoices()` |
| `CreateListBox(items, height)` | 文字列表、高度 | `SelectedIndex`、`SelectedItem`、`SelectedIndexChanged` |
| `CreateTable(columns, options)` | `Style`、`Height`、`MultiSelect` | `Rows`、`SelectedKeys`、`SelectionChanged`、`RowDoubleClick` |
| `CreateTextViewer(options)` | `Style`、`PreferredLineCount`、`WordWrap`、`ShowLineNumbers` | `Text`、`SetOverview()`、`AppendText()`、`AppendLine()` |
| `CreateSlider(minimum, maximum, step)` | 默认 0～100，步长 1 | `Value`、`ValueChanged` |
| `CreateSwitch(isChecked)` | 默认关闭 | `Checked`、`CheckedChanged` |
| `CreateProgressBar(maximum)` | 默认上限 100 | `Value` |
| `CreateTabList()` | `AddPage(title, page)` | `SelectedIndex`、`SelectedIndexChanged` |
| `CreatePopupMenu(items)` | `ExtPopupMenuItem` 树 | `ShowBelow()`、`ShowAt()`、`Close()`、`Dispose()` |

- `ExtControlTone` 可选 `Default`、`Primary`、`Success`、`Warning`、`Danger`、`Secondary`。宿主根据主题解释这些用途，同时管理字体、动画和缩放。插件不应依赖固定色值和像素尺寸。标题和标签直接写普通文字，尖括号、换行和 `&` 会按字面显示。
- 下拉框初始索引为 `-1`，写入 `-1` 清空选择。对 `Text` 精确匹配首项。可编辑下拉框允许自定义值，此时索引为 `-1`，`SelectedItem` 为 `null`。只读下拉框只接受列表内的文字或空文本。`SetItems` 复制传入列表，按原文字重新匹配并保留可编辑的自定义输入。

<a id="control-prefix"></a>

##### 两种下拉框写法与单行文本框前缀

| 想显示在哪里 | 设置什么 | 选中或输入以后 |
|---|---|---|
| 框内左侧，像「媒体类型」 | 创建控件时设 `PrefixText` | 名称保留，值显示在右侧 |
| 仅在框内没有值时，像「元数据选项」 | 创建控件时设 `Placeholder` | 提示消失，清空后再次出现 |
| 框外上方，像一行字段标题 | 添加字段时设 `ExtFieldOptions.Caption` | 标题保留，输入区宽度不受标题影响 |

对照宿主源码时，SDK 的 `PrefixText` 对应 LakeUI 的同名属性，`Placeholder` 对应 `WaterText`。`Caption` 由宿主另外绘制为字段标题。

下面的代码可以放进上面的设置页回调，在 `page.AddSection(section)` 之前使用已有的 `ui` 和 `section`。

```csharp
var row = section.AddFieldGroup();
var media = ui.CreateComboBox(["", "视频", "图片"], new() { PrefixText = "媒体类型" });
row.AddField(media);
media.SelectedIndex = 1; // 框内显示「媒体类型  视频」，media.Text 只返回「视频」

var metadata = ui.CreateComboBox(["", "保留元数据", "清除元数据", "保留更多元数据"],
    new() { Placeholder = "元数据选项" });
row.AddField(metadata);

var threads = ui.CreateTextBox(new() { PrefixText = "-threads", Placeholder = "自动" });
row.AddField(threads);
```

两种下拉框都能设 `Editable = true`。前缀和占位文字可以同时使用。输入线程数后，`-threads` 保留，「自动」消失。多行文本框不显示前缀，需要常驻标题时用 `Caption`。

运行中可写 `media.PrefixText = "类型"`，写入 `""` 即可去掉前缀。更改前缀不会改动 `Text`、`Items`、`SelectedIndex` 和 `SelectedItem`，也不会触发值变化事件。下拉列表顶部的前缀只作提示，不占选项索引。示例中的空字符串是供用户清空选择的选项，可以省略。

前缀颜色和间距跟随宿主。当前深色主题下，下拉框前缀采用「媒体类型」的橙色，单行文本框采用 `-threads` 的紫色。字段组按字体和缩放为前缀预留空间，较长的名称建议用 `ExtFieldWidth.Wide` 或移到 `Caption`。

<a id="choice-box"></a>

##### 分组、提示和禁用选项

`CreateComboBox` 适合字符串列表或自由输入。需要把界面上的「软件编码」和配置里保存的 `cpu` 分开时，使用 `CreateChoiceBox`。下面的代码放在上方示例的 `page.AddSection(section)` 之前。

```csharp
var device = ui.CreateChoiceBox([
    new("视频编码") { IsHeader = true },
    new("软件编码", "cpu") { ToolTip = "使用处理器编码" },
    new("硬件编码", "gpu") { Enabled = false, ToolTip = "当前设备不可用" },
    new("自动选择", "auto")
], new() { Placeholder = "选择设备" });

section.AddEditor(device, new() { Caption = "设备", ToolTip = "保存选项值，显示名称可随语言变化。" });
var result = ui.CreateLabel("");
section.AddLabel(result);
device.SelectedValueChanged += (_, _) => result.Text = device.SelectedValue ?? "未选择";
device.SelectedValue = "cpu";
```

- 每行的 `Text` 非空且唯一。省略 `Value` 时使用 `Text`，可选项和禁用项的值不可重复。填写 `ToolTip` 后，对应选项可以给出说明。分组标题不占业务值。
- 索引从 0 开始，包含标题和禁用行。可通过鼠标、滚轮和方向键选择可用行。代码不能选中禁用项或标题。设 `SelectedValue = null` 或 `SelectedIndex = -1` 清空选择。增强下拉框只允许从选项里选，不能打开 `Editable`。
- `SetChoices(...)` 按值保留选择。选项消失或变为禁用时清空。仅改名或排序不会触发 `SelectedValueChanged`。它在值确定时通知，原有 `SelectedIndexChanged` 可能在下拉层关闭时才送达。用 `SetItems(...)` 会把所有行换成只含文字的选项。
- 给宿主已有下拉框增加选项时仍用 [`host.Ui.RegisterChoice`](#safe-choice-extension)。

<a id="surfaces"></a>

##### 圆角底板、信息图标和禁用状态

```csharp
var card = ui.CreateSection("高级选项", new() {
    Surface = ExtSurfaceStyle.Card, ToolTip = "这里的设置只影响本页"
});
var master = ui.CreateCheckBox("启用限速", new() { Style = ExtCheckBoxStyle.Master });
card.AddEditor(master);
var speed = card.AddEditor(ui.CreateTextBox(new() { Placeholder = "自动" }),
    new() { Caption = "速度上限", ToolTip = "留空表示自动调整" });
speed.Enabled = master.Checked;
master.CheckedChanged += (_, _) => speed.Enabled = master.Checked;
page.AddSection(card);
```

| 底板 | 用在什么地方 |
|---|---|
| `Transparent`（默认） | 常规参数分区，背景直接跟随页面 |
| `Card` | 与插件详情、Agent 面板相同层级的圆角底板 |
| `Subtle` | 比常规卡片更淡，适合轻量分组 |
| `Contrast` | 性能监控式的高对比度面板 |
| `SurfaceColor = System.Drawing.Color.FromArgb(52, 80, 140, 200)` | 自定义底色，优先于 `Surface`。颜色作为深色主题基准，随宿主规则映射，建议保留透明度 |

非透明底板自带圆角和内边距。整页背景由 [`page.Mode`](#backdrop) 决定。底板颜色不切换全局背景，也不要求安装支持者组件。

给标签、分区标题或字段 `Caption` 设置 `ToolTip` 会出现带圈的 i。标签可在运行时通过 `label.ToolTip = null` 移除图标。按钮的 `ToolTip` 使用常规悬浮提示。控件、字段或组设为 `Enabled = false` 会禁用交互并显示禁用样式。`Master` 只改变复选框的外观，联动由插件决定。

<a id="tables"></a>

##### 表格、列表和选中项

```csharp
var table = ui.CreateTable([
    new("文件名", 140, Fill: true), new("编码", 100), new("大小", 100)
], new() { MultiSelect = true, Height = 180 });
table.SetRows([
    new("a", ["片头.mp4", "H.264", "28 MB"]),
    new("b", ["正片.mkv", "AV1", "1.2 GB"])
]);
var message = ui.CreateLabel("请选择文件");
table.SelectionChanged += (_, _) => message.Text = $"选中 {table.SelectedKeys.Count} 项";
table.RowDoubleClick += (_, e) => message.Text = e.Row.Cells[0];
section.AddEditor(table);
section.AddLabel(message);

var sizes = ui.CreateListBox(["原始尺寸", "1920 × 1080", "1280 × 720"], height: 120);
section.AddEditor(sizes, new() { Caption = "尺寸" });
sizes.SelectedIndex = 0;
```

- 表格默认采用「准备文件」式圆角底板。设 `Style = ExtTableStyle.Flat` 获得编码队列式透明背景。两者共享只读表格与选择事件，任务状态、排序及文件操作由插件处理。
- 列宽、列表和表格的高度使用 100% 缩放下的逻辑像素。最多一列可设 `Fill: true`，其宽度是最小值，空间不足时可以横向滚动。行键唯一且非空，单元格数量必须等于列数。
- `SetRows` 保存快照，刷新后按键保留选择。赋值 `table.SelectedKeys = ["b"]` 选中指定行，赋值 `[]` 清除。默认单选。双击事件提供 `Row` 和 `ColumnIndex`。
- 单列表使用 `SetItems` 按文字恢复首个匹配项。通过 `SelectedItem`、`SelectedIndex` 和 `SelectedIndexChanged` 读取选择。

<a id="text-viewer"></a>

##### 只读文本、参数总览和日志

| `ExtTextViewerStyle` | 显示行为 |
|---|---|
| `Plain`（默认） | 纯文本，可选取和复制 |
| `Overview` | 默认显示行号，复用参数总览对视频、音频、通用名称和警告的高亮 |
| `CommandLine` | 复用宿主 FFmpeg 语法高亮，替换文本后从顶部查看 |
| `Log` | 复用 FFmpeg 输出高亮，追加时默认跟随末行 |

```csharp
var overview = ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.Overview, PreferredLineCount = 3 });
overview.SetOverview([
    new("视频编码：AV1", ExtOverviewCategory.Video),
    new("音频编码：AAC", ExtOverviewCategory.Audio),
    new("封装：Matroska")
]);
section.AddEditor(overview);
var command = ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.CommandLine, PreferredLineCount = 2 });
command.Text = "ffmpeg -i input.mp4 -c:v libsvtav1 output.mkv";
section.AddEditor(command, new() { Caption = "命令行预览" });
var log = ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.Log });
section.AddEditor(log);
log.AppendLine("准备就绪");
```

`PreferredLineCount` 取 1～100，默认 6 行。可指定 `WordWrap` 和 `ShowLineNumbers`。用 `Text` 替换全文，`AppendText` 原样追加，`AppendLine` 追加一行不含换行符的文字，`scrollToEnd` 可覆盖跟随行为。另有 `ScrollToTop()`、`ScrollToBottom()`。

`SetOverview` 仅用于 `Overview`，用中文冒号区分名称和值。多行值仅第一行标记名称。需要给**宿主自己的**参数总览加行，请用 [`host.PresetOverview`](#preset-overview)。显示命令不会执行它。

<a id="value-controls"></a>

##### 开关、滑块和进度条

```csharp
var row = section.AddFieldGroup();
var active = ui.CreateSwitch(true);
var slider = ui.CreateSlider(minimum: 0, maximum: 100, step: 1);
var progress = ui.CreateProgressBar(100);
row.AddField(active, new() { Caption = "启用", Width = ExtFieldWidth.Compact });
row.AddField(slider, new() { Caption = "调整" });
row.AddField(progress, new() { Caption = "进度" });
active.CheckedChanged += (_, _) => slider.Enabled = active.Checked;
slider.ValueChanged += (_, _) => progress.Value = (int)slider.Value;
slider.Value = 42;
```

滑块的 `Value` 为 `double`，初始为最小值，步长最小为 0.001。进度条的 `Value` 为 0 至 `Maximum` 的整数。后台工作更新界面前要切回 UI 线程。

<a id="secondary-tabs"></a>

##### 二级侧栏和按钮弹出菜单

一级入口继续用 [`host.PageEntries`](#page-entries)。在入口或设置页的创建回调中，可以返回 `tabs.Control`，让插件内的多个页面共用一个入口。首个页面默认选中，使用 `SelectedIndex` 和 `SelectedIndexChanged` 切换、观察子页。导航接管所有加入的页面，包括从未打开的页面。

```csharp
var tabs = ui.CreateTabList();
var first = ui.CreatePage();
var formats = ui.CreateSection("输出格式");
var suffix = ui.CreateButton("选择后缀", new() { Style = ExtButtonStyle.Compact });
var menu = ui.CreatePopupMenu([
    new("选择输出容器") { IsHeader = true },
    new("MP4", () => suffix.Text = ".mp4"),
    new("MKV", () => suffix.Text = ".mkv"),
    new("") { IsSeparator = true },
    new("更多格式") { Children = [
        new("WebM", () => suffix.Text = ".webm"),
        new("MOV", () => suffix.Text = ".mov")
    ] }
]);
suffix.Click += (_, _) => menu.ShowBelow(suffix);
first.Control.Disposed += (_, _) => menu.Dispose();
formats.AddAction(suffix);
first.AddSection(formats);
tabs.AddPage("容器", first);
var second = ui.CreatePage();
second.AddSection(ui.CreateSection("文件名"));
tabs.AddPage("命名", second);
return tabs.Control;
```

弹出菜单适合像「输出文件设置」的后缀按钮那样，让用户点一次就执行操作。常驻选中值适合用下拉框。菜单项指定回调、`Children`、`IsHeader` 或 `IsSeparator` 其中一种。可设 `Enabled = false` 或 `Checked = true`，勾选标记不会自行翻转。使用 `ShowAt(control, e.Location)` 从控件的客户区位置弹出，`Close()` 只关闭弹层，页面释放时调用 `Dispose()`。扩展编码队列的原生右键菜单请用 [`host.ContextMenus`](#encoding-queue-context-menu)。

<a id="field-layout"></a>

##### 字段布局与换行

- `AddEditor(editor, options)` 加独立字段。`AddFieldGroup().AddField(editor, options)` 将相关字段横排，空间不足时整列换行。两者都返回 `IExtField`。框上方的标题用 `ExtFieldOptions.Caption`，下方说明用 `Description`。宽度 `Default` 让独立字段填满，组内使用常规宽度。另有 `Compact`、`Wide`、`Fill`。
- `AddLeadingAction` 和 `AddTrailingAction` 在输入框前后添加按钮。窄窗中按钮会移至输入框下方。`section.AddLabel` 按添加顺序插入说明，`section.AddAction` 放到分区底部。`AddCustomControl(control, preferredHeight)` 接管一个新的自定义子控件，横向填满，可选高度用逻辑单位，省略时取首选高度。
- 字段、组和控件的 `Visible`、`Enabled` 分别保存自己的选择。隐藏组会收起整组，重新启用不会覆盖单个字段的禁用状态。需要替换控件时请新建，避免在多个实例间重用同一个 `Control`。
- 参数面板插槽自动识别 SDK 控件和传统 WinForms 控件。一个锚点的 `ContainerControl` 引用保持稳定，容器具体类型由宿主选择。直接返回 `section.Control`，避免自行将子项加入容器。透明原生容器包裹主题控件会被拒绝。队列按钮直接交给宿主，空间不足时顶栏按原顺序换行。

<a id="silent-restore"></a>

##### 恢复预设时避免事件回写

插件可以正常监听控件变化，把用户编辑写入 `context.StateJson`。加载已有状态时，用 `using` 包住赋值。下面的片段放在 [参数面板插入回调](#parameter-panel-catalog)中，`ReadNote`、`SaveNote` 由插件按自己的状态结构实现。完整 JSON 读写见[可编译示例](../Samples/FFmpegFreeUI.Ext.ThemedControls/ThemedControlsPlugin.cs)。

```csharp
var section = ui.CreateSection("备注");
var note = ui.CreateTextBox();
section.AddEditor(note);
void Restore()
{
    using (section.SuppressValueNotifications())
        note.Text = ReadNote(context.StateJson);
}
note.TextChanged += (_, _) => context.StateJson = SaveNote(context.StateJson, note.Text);
context.StateRestored += (_, _) => Restore();
Restore();
return section.Control;
```

`page`、`section` 和单个编辑器均支持 `SuppressValueNotifications()`，范围覆盖该对象及其已挂载的主题编辑器。允许嵌套，退出时不补发值事件。下拉选择通知可能在关闭动画结束后才到达，宿主会按恢复后的文字和索引去重。需要刷新预览时请显式调用一次自己的刷新函数。不要跨 `await` 持有静默范围。按钮点击、背景事件及第三方控件的原生事件仍会触发。

<a id="backdrop"></a>

#### A.6 背景映射（v2.7）

`ui.CreatePage()` 已实现 `IExtBackdropPanel`，可以直接设置 `page.Mode`，无需再套一层底板。独立的 `host.Backdrop.CreatePanel()` 只提供底板，内部布局和子控件由插件自行安排。例如在另一个需要自定义布局的插件中，可以这样注册设置页。

```csharp
if (host.Backdrop is not { } backdrop) return;
host.PluginSettings.RegisterPage(new ExtPluginSettingsPageExtension(_ =>
{
    var panel = backdrop.CreatePanel();
    var toggle = new System.Windows.Forms.Button
    {
        Text = "切换本页背景", Dock = System.Windows.Forms.DockStyle.Top,
        AutoSize = true, UseVisualStyleBackColor = false,
        BackColor = System.Drawing.Color.DimGray, ForeColor = System.Drawing.Color.White
    };
    toggle.Click += (_, _) => panel.Mode = panel.Mode == ExtBackdropMode.Inherit
        ? ExtBackdropMode.Solid : ExtBackdropMode.Inherit;
    panel.Control.Controls.Add(toggle);
    return panel.Control;
}));
```

| 成员 | 行为 |
|---|---|
| `Mode` | 本页的选择。默认 `Inherit` 跟随宿主，`Solid` 只关闭本页的映射。 |
| `EffectiveMode` | 实际状态。尚无来源、未启用个性化或无法映射时为 `Solid`。切换到 `Inherit` 不会替用户启用全局个性化。 |
| `Color` | 实色模式及回退时的底色。`Color.Empty` 采用宿主主题底色。自定义颜色必须完全不透明，并自行检查深浅主题对比度。 |
| `BackgroundChanged` | 实际模式、背景来源或生效底色改变时在 UI 线程通知。订阅后先读取一次当前状态。请求改变但显示相同时不保证触发。 |

宿主负责设置底板的 `BackgroundSource`。普通页从主窗体采样，插件管理内的设置页从设置内容区采样。修改一页的 `Mode` 不会修改宿主设置、其他页面或支持者授权。设置页每次打开都会新建，想保留选择时由插件自己保存。

其他 .NET 语言只需能引用 SDK、提供 WinForms `Control`。第三方 UI 库可以把可嵌入的控件放到底板上。其不透明区域会遮住底板，设置原生 `BackColor = Transparent` 也不能让独立的渲染窗口自动采样 GPU 背景。此接口不导出壁纸、像素缓冲区或跨进程渲染句柄。

[基础控件与布局](../FFmpegFreeUI.Ext.PluginSdk/ControlFactoryContracts.cs) · [选项、表格和列表](../FFmpegFreeUI.Ext.PluginSdk/ControlSelectionContracts.cs) · [文本和数值控件](../FFmpegFreeUI.Ext.PluginSdk/ControlDisplayContracts.cs) · [导航和菜单](../FFmpegFreeUI.Ext.PluginSdk/ControlNavigationContracts.cs) · [背景契约](../FFmpegFreeUI.Ext.PluginSdk/BackdropContracts.cs) · [示例安装和验证](../Samples/FFmpegFreeUI.Ext.ThemedControls/README.md)

<a id="lakeui5-rendering"></a>

#### A.7 直接使用 LakeUI 5.608 的 GPU 合成规则

仅使用 SDK 的插件可跳过本节。已有 LakeUI 插件可继续使用原来的 `ModernPanel1` 约定。

- **普通 WinForms 插件（最稳妥、不依赖 LakeUI）**：为页面、容器、工具栏控件和标签设置**明确的不透明背景色**，不引入 LakeUI 依赖。
- **直接创建 LakeUI 控件的页面/设置页**：将插件目标设为 `net11.0-windows10.0.17763.0`（SDK 仍可引用现有 .NET 10 包），并添加与宿主一致的**仅编译期** LakeUI 引用（不得向 `Plugin\` 复制 `LakeUI.dll`）：
  ```xml
  <PackageReference Include="LakeUI"
                    Version="[5.608.0]"
                    PrivateAssets="all"
                    ExcludeAssets="runtime" />
  ```
- **GPU 合成约束**（LakeUI 5 每个 GPU 控件有独立 HWND/swap-chain；原生 WinForms `BackColor=Transparent` 触发父级 GDI/`WM_PAINT` 重绘，会与 GPU 画面冲突产生黑块、重影和滚动拖影）：
  1. 整页或设置页以精确名为 `ModernPanel1`、`DockStyle.Fill` 的 `LakeUI.ModernPanel` 作为根底板（可直接返回或包在不透明 `UserControl` 内）；动态插入宿主页面的一组控件也以一个 `ModernPanel` 作为组 GPU 根。
  2. 组根 `BackgroundSource` 指向宿主底板，组内 LakeUI 控件（如需要透明文字用 `HtmlColorLabel`）的 `BackgroundSource` 再指向该组根。
  3. **禁止**在 LakeUI 控件与 GPU 根之间夹入透明的原生 `Panel`、`FlowLayoutPanel`、`TableLayoutPanel`、`UserControl` 或 `Label`。LakeUI 5.608 的 `ModernPanel` 等控件按逻辑单位布局，不要再手动乘 DPI。与原生控件或像素列宽混用时，用 `DeviceLayout` 访问设备像素，按需用 `D3D_D2DInterop.GetCurrentDpiScale(control)` 取得包含应用缩放的比例。
  4. **禁止**用延时、`Timer`、循环 `Invalidate` 或反复切 `Visible` 掩盖旧帧。
  5. 首次打开复杂页面 0～50 ms 内的过渡不直接判为缺陷；`ModernComboBox` 关闭动画默认约 300 ms，`SelectedIndexChanged` 在动画结束后到达，勿用 Timer 猜测结果。
  6. 完整双模式示范见 [LakeUI 背景测试插件](../Samples/FFmpegFreeUI.Ext.BackgroundTest/README.md)；验证时务必在真实 FFmpegFreeUI 中同时开关个性化背景，并用桌面捕获检查 DX11/DX12、缩放、滚动与最小化恢复。

---

<a id="module-b-parameters"></a>

### 模块 B：参数面板扩展、预设状态与统一预设总览

> **何时阅读**：需要在参数页加控件、读写原生参数控件、给质量下拉框加安全选项、持久化 `StateJson`、安全修改 `PresetJson`，或在参数面板与预设管理等所有总览中展示插件私有参数。
> **核心接口**：`host.PresetOverview`、`host.ParameterPanel`、`ExtPluginControlAccess`、`host.Ui`。

<a id="preset-overview"></a>

#### B.1 预设总览行提供器 (`host.PresetOverview`)

不要只装饰当前参数面板的 `MTB_预设参数总览`（那样在预设管理器切换其他预设时无法正确显示）。使用 `RegisterRowProvider`，宿主每次传入**本次正在查看的完整预设快照**：

```csharp
_registrations.Add(host.PresetOverview.RegisterRowProvider(
    new ExtPluginPresetOverviewRowProvider("private-options", context =>
    {
        var state = JsonSerializer.Deserialize<MyPresetState>(context.PluginStateJson)
                    ?? new MyPresetState();

        if (state.Enabled)
            context.Rows.Add(new ExtPluginPresetOverviewRow($"插件质量策略：CRF {state.Crf}") { Order = 10 });

        if (state.DeleteSourceAfterComplete)
            context.Rows.Add(new ExtPluginPresetOverviewRow("编码完成后删除源文件")
            {
                Order = 20,
                Level = ExtPluginPresetOverviewRowLevel.Warning
            });
    })
    { Order = 100 }));
```

- `context.PresetJson` 为只读完整 v6 预设 JSON；`context.PluginStateJson` 为宿主提取并规范化的本插件私有 JSON（无状态或损坏时为 `{}`），优先解析它。
- 每个 `ExtPluginPresetOverviewRow` 为一行（换行压为空格，空文本忽略）；`Level` 支持 `Normal`、`Warning`、`Error`。
- 跨插件按**插件管理全局顺序 → 提供器 `Order` → `PluginId` → `ProviderId`** 排列；回调必须同步、轻量、无副作用（不依赖当前页面控件）。单插件抛异常时宿主跳过其输出并追加一条错误级别行，不影响其他插件。

<a id="parameter-panel-catalog"></a>

#### B.2 参数面板目录、任意页插控件与原生控件访问

`host.ParameterPanel` 暴露 `AvailablePages`（`PageId`、`DisplayName`、`TopAnchorId`、`BottomAnchorId`）与 `AvailableControls`（`ControlId`、`PageId`、`ControlPath`、`ControlName`、`ControlTypeName`、`AnchorId`、`ResourceId`、`ValuePropertyName`）。ID 规则由 `ExtFFmpegFreeUIParameterPanelIds` 定义；始终枚举目录并使用描述符自带的 `ResourceId`（勿自行拼接）。

**1）在任意参数页顶部或底部增加控件：**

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

**2）装饰/读写任意原生控件并用 `Cleanup` 还原：**

目录只提供元数据，取得每个面板实例中的真实控件仍通过 `host.Ui.Register(...)`：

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

**3）无 LakeUI 读写控件 (`ExtPluginControlAccess`)**：在 UI 线程调用 `TryGetValue`/`TrySetValue`（按默认语义属性）或 `TryGetProperty`/`TrySetProperty`（`Text`/`Checked`/`Value`/`Enabled`/`Visible` 等公开属性及类型转换）；改动会影响原生预设捕获时调用 `context.RequestParameterRefresh()`。

<a id="safe-choice-extension"></a>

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
    SelectionChanged = (ctx, selected) => ctx.StateJson = WriteEnabled(ctx.StateJson, selected)
};
choice.ValueOverrides[ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityParameterName] = "-crf";
choice.ValueOverrides[ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityValue] = "";
choice.DisabledAnchors.Add(ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityValue);

_registrations.Add(host.Ui.RegisterChoice(choice));
```

- `choiceId` 须全局唯一且稳定；`nativeFallbackChoiceId` 取自 `ExtFFmpegFreeUIUiChoices`（`None`/`Crf`/`Vbr`/`Cqp`/`Cbr`/`Tpe`）；禁止直接增删原生下拉框 `Items` 或保存 `SelectedIndex`。
- 6 个 v2.2 传统锚点（`ExtFFmpegFreeUIUiAnchors`，均在“视频参数｜质量”）：`ParametersVideoQualityMode`（装饰）、`ParametersVideoQualityParameterName`（装饰）、`ParametersVideoQualityValue`（装饰）、`ParametersVideoQualityAfterGlobal`（插入）、`ParametersVideoQualityBeforeAdvanced`（插入）、`ParametersVideoQualityPageBottom`（插入）。

<a id="preset-json"></a>

#### B.4 `IExtPluginUiContext`、状态持久化与安全修改 `PresetJson`

`IExtPluginUiContext` 提供：`PluginId`、`ExtensionId`、`AnchorId`、`SurfaceId`、`AnchorControl`、`ContainerControl`、`GetAnchorControl(anchorId)`、`StateJson`（按 `PluginId` 隔离存于 `插件扩展数据[PluginId]`，默认 `{}`，非法 JSON 抛错）、`StateRestored` 与 `RequestParameterRefresh()`。

`ContainerControl` 属于宿主，装饰型锚点返回 `null`。请勿强制转换成 `TableLayoutPanel`、手动添加子控件或释放它。插入主题控件时返回工厂创建的 `.Control`。

```csharp
private sealed class PluginState { public int Version { get; set; } = 1; public bool Enabled { get; set; } public string Value { get; set; } = "32"; }

private static Control CreateQualityOptions(IExtPluginUiContext context)
{
    var row = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = false };
    var enabled = new CheckBox { AutoSize = true, Text = "启用插件质量值" };
    var value = new TextBox { Width = 100 };
    var refresh = new Button { AutoSize = true, Text = "刷新预览" };
    row.Controls.AddRange(new Control[] { enabled, value, refresh });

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
    refresh.Click += (_, _) => context.RequestParameterRefresh();
    EventHandler restored = (_, _) => Restore();
    context.StateRestored += restored;
    row.Disposed += (_, _) => context.StateRestored -= restored;
    Restore();
    return row;
}
```

安全修改完整 `PresetJson`（保留未知字段及其他插件扩展数据）：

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

> **何时阅读**：需要给 FFmpeg 追加参数（预览、命令模板、实际执行三处一致），或在编码前后运行独立 EXE 并交给队列统一管理。
> **核心接口**：`host.Commands`、`ExtPluginCommandParameterProvider`、`ExtPluginCommandStepProvider`、`ExtPluginCommandContext`。

<a id="declarative-arguments"></a>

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
            {
                Order = 100,
                Description = "写入插件标记"
            });
        }
    })
    { Order = 100 }));
```

| `ExtPluginCommandArgumentPosition` | 插入位置 | “完全自己写”模板标记 (`ExtFFmpegFreeUICommandPlaceholders`) |
|---|---|---|
| `Global` | `-hide_banner` 之前（仅全局选项） | `<ext:global>` |
| `BeforeInput` | 原生输入选项后、主输入 `-i` 前 | `<ext:before-input>` |
| `AfterInput` | 全部输入后、输出选项前 | `<ext:after-input>` |
| `BeforeOutput` | 原生输出选项后、输出目标前 | `<ext:before-output>` |
| `AfterOutput` | 输出目标之后 | `<ext:after-output>` |

要点：参数总览、命令模板、队列快照与实际执行共享同一回调；回调须同步、快速、幂等、无副作用；`<输入文件>`/`<输出文件>` 自动替换但**不自动加引号**；宿主自动申请 `ext.command.arguments` 的 `OrderedTransform` 租约。排序先按插件管理全局顺序再按提供器 `Order`；旧 `ext.command.before-build`/`after-build` 包围声明式构建继续兼容。

<a id="declarative-steps"></a>

#### C.2 队列托管外部命令步骤 (`RegisterStepProvider`)

6.6.20 宿主启用分段编码时，`BeforeNative` 在探测前执行一次，`AfterNative` 在合并视频和处理音频成功后执行一次。输入短于分段门槛时，两者仍只在普通编码前后各执行一次。预览会列出分段模板，执行时探测、编码各段、校验和最终合并共用一个原生步骤索引。每次启动进程都会触发进程回调，内部探测、分段及校验的 `isFinalStep` 均为 `"false"`。需要等整个任务成功时请订阅 `ext.task.after-complete`。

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

- 步骤身份为 `PluginId + ProviderId + StepId`（同回调内 `Id` 唯一非空）。需要先用 ffprobe 探测掐头去尾总时长时，宿主先单独探测再重建计划，避免前置插件步骤跑两次。
- 队列以 `UseShellExecute = false` 直接启动（不经 `cmd`/PowerShell，不套用“替代 FFmpeg 程序”或“覆盖参数传递”）；自动进入命令预览与模板、捕获 stdout/stderr 到步骤日志、统一支持暂停/恢复/停止/取消、继续触发 `ext.process.before-start`/`after-exit`（带 `isPluginStep`、`pluginId`、`pluginProviderId`、`pluginStepId`），非零退出码视为步骤失败；仅 `ParseFFmpegProgress = true` 时交给 FFmpeg 进度解析器。宿主自动申请 `ext.command.plan` 的 `OrderedTransform` 租约。

---

<a id="module-d-pipeline"></a>

### 模块 D：任务处理链、生命周期、进度结果与并发控制

> **何时阅读**：需要在 14 个生命周期阶段执行逻辑（如 `before-prepare` 探测媒体、`after-complete` 代码级后处理、`after-finish` 清理缓存），或需要精准掌控进度、结果、取消与并发。
> **核心接口**：`host.Pipeline`、`ExtPluginPipelineHandler`、`ExtPluginPipelineContext`、`ExtFFmpegFreeUIPipelineStages`。

<a id="pipeline-registration"></a>

#### D.1 注册与 C# / VB.NET 回调写法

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

- **C#**：直接写 `async ValueTask PrepareQualityAsync(ExtPluginPipelineContext ctx, CancellationToken ct)`。
- **VB.NET**：返回 `New ValueTask(PrepareQualityCoreAsync(ctx, ct))`（`Async Function ... As Task` 适配器）。

<a id="pipeline-stages"></a>

#### D.2 总体时序与 14 个阶段详表

```text
加载预设：ext.preset.before-apply -> 原生映射 -> StateJson & StateRestored -> ext.preset.after-apply
捕获预设：预取 StateJson -> ext.preset.before-capture -> 捕获原生 -> 再捕获 StateJson -> ext.preset.after-capture
加入队列：ext.queue.before-add -> 入队

任务执行：
  ext.task.before-prepare (异步)
    -> 计算输入/输出与原生步骤
    -> 每步生成命令：ext.command.before-build -> 原生生成 -> 声明式参数提供器 -> ext.command.after-build
    -> 声明式命令步骤提供器合入 BeforeNative / AfterNative 步骤
    -> ext.task.after-prepare (异步；若任务数据变化，重算输出并重建全部步骤)
    -> 逐步骤执行：ext.process.before-start (异步) -> 启动进程并等待 -> ext.process.after-exit (异步)

全部原生及声明式插件步骤成功：
  ext.task.after-complete (异步且一次性；全成功标记完成，抛错则转错误)

进入终态：
  错误：ext.task.after-failed (异步且一次性；用户取消不触发)
  所有终态：ext.task.after-finish (异步且一次性) -> 清理 -> 发送官方 task.completed / task.failed
```

> **同步阶段（7 个）**：`preset.*`、`queue.*`、`command.*` 必须返回已完成 `ValueTask`，禁止异步等待或 `.Result`/`.Wait()` 阻塞 I/O。**异步阶段（7 个）**：`task.*`、`process.*` 可异步等待。

| 阶段常量 / ID | 同步性 | 宿主消费的主要修改 | 典型用途与注意事项 |
|---|---|---|---|
| `PresetBeforeApply` / `ext.preset.before-apply` | 同步 | `PresetJson` | 迁移旧状态、补默认值（影响随后原生控件映射）。 |
| `PresetAfterApply` / `ext.preset.after-apply` | 同步 | 仅通知 | 改 `PresetJson` 不重新映射界面；恢复插件控件用 `StateRestored`。 |
| `PresetBeforeCapture` / `ext.preset.before-capture` | 同步 | 辅助内容 | 原生字段随后会被控件覆盖；最终覆盖用 `after-capture`。 |
| `PresetAfterCapture` / `ext.preset.after-capture` | 同步 | `PresetJson` | 规范化、校验和最终覆盖预设的可靠位置；禁耗时操作。 |
| `QueueBeforeAdd` / `ext.queue.before-add` | 同步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine`、`Properties["taskName"]` | 改新任务快照或显示名；纯命令行任务 `PresetJson` 可能为空。 |
| `TaskBeforePrepare` / `ext.task.before-prepare` | 异步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 媒体探测、网络查询、自动选参首选阶段；须响应取消。 |
| `CommandBeforeBuild` / `ext.command.before-build` | 同步 | 本次构建的 `PresetJson`、`InputPath`、`OutputPath` | 按 `PhaseName` 结构化调参；加参数优先用 `RegisterParameterProvider`。 |
| `CommandAfterBuild` / `ext.command.after-build` | 同步 | `CommandLine` | 最后修补参数字符串（慎防破坏引号与路径）。 |
| `TaskAfterPrepare` / `ext.task.after-prepare` | 异步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 全步骤生成后最终验证；数据变更会重建全部步骤并重跑 `command.*`。 |
| `ProcessBeforeStart` / `ext.process.before-start` | 异步 | `ProcessFileName`、`CommandLine` | 替换可执行文件或包装命令；改 `PresetJson` 不触发重建。 |
| `ProcessAfterExit` / `ext.process.after-exit` | 异步 | `ExitCode` | 读取或按工具协议校正单步退出码、清理单步临时文件。 |
| `TaskAfterComplete` / `ext.task.after-complete` | 异步 | `ReportProgress` / `ReportResult` | 代码级可取消成功后处理；抛错使任务转错误；外部 EXE 优先用 `AfterNative` 步骤。 |
| `TaskAfterFailed` / `ext.task.after-failed` | 异步 | 只读，可 `ReportResult` | 失败诊断与清理；用户取消不触发；不可取消令牌，须快速返回。 |
| `TaskAfterFinish` / `ext.task.after-finish` | 异步 | 只读，可 `ReportResult` | 任何终态均执行的最终清理（如释放 `TaskId` 缓存）；不可取消令牌，须快速有界。 |

<a id="stage-selection"></a>

#### D.3 阶段选择速查

- 只存 UI 设置 → `StateJson`；加 FFmpeg 参数 → `RegisterParameterProvider`；编码前后跑 EXE → `RegisterStepProvider`。
- 迁移旧预设 → `ext.preset.before-apply`；最终修正捕获预设 → `ext.preset.after-capture`；改入队任务名 → `ext.queue.before-add`。
- 媒体探测/动态决策 → `ext.task.before-prepare`；全步骤后终审 → `ext.task.after-prepare`。
- 替换实际程序 → `ext.process.before-start`；校正单步退出码 → `ext.process.after-exit`。
- 代码级成功后处理 → `ext.task.after-complete`；失败处理 → `ext.task.after-failed`；全终态释放缓存 → `ext.task.after-finish`。

<a id="pipeline-context"></a>

#### D.4 `ExtPluginPipelineContext` 字段与全部公开 `Properties`

上下文字段：`StageId`、`PresetJson`、`InputPath`、`OutputPath`、`CommandLine`、`ProcessFileName`、`TaskId`、`SurfaceId`、`PhaseName`、`IsPreview`（预览禁副作用）、`ExitCode`、`TaskStatus`（`Unknown`/`Pending`/`Running`/`Paused`/`Succeeded`/`Failed`/`Canceled`，只读）、`Properties`。

| 公开 `Properties` 键 | 可用位置 | 含义 |
|---|---|---|
| `taskName` | `ext.queue.before-add` | 任务显示名称（可修改）。 |
| `stepCount` / `stepIndex` / `stepNumber` / `isFinalStep` | 任务/步骤上下文 | 总步骤数、0 起索引、1 起序号、`"true"`/`"false"`。 |
| `commandStage` | `ext.process.before-start` / `after-exit` | 宿主命令步骤枚举名。 |
| `isPluginStep` / `pluginId` / `pluginProviderId` / `pluginStepId` | `ext.process.before-start` / `after-exit` | 是否为声明式插件步骤及其来源标识。 |
| `elapsedMilliseconds` | `ext.task.after-complete` / `after-failed` / `after-finish` | 本次执行耗时毫秒数。 |

> 宿主不跨阶段持久化插件自定义 `Properties` 键；跨阶段数据应存于预设 `StateJson` 或按 `TaskId` 索引的内存缓存并在 `after-finish` 删除。

<a id="post-processing"></a>

#### D.5 进度、结构化结果与成功后处理示例

- `context.ReportProgress(message, fraction?)`：更新任务进度与日志（`fraction` 为 `0`～`1`，越界自动截断；预览上下文忽略）。
- `context.ReportResult(key, value, displayName?, unit?)`：按 `PluginId + key` 隔离发布结构化结果到任务日志与摘要，同 `key` 重复上报更新原值，任务重跑时清空；暂不可读取其他插件结果。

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

> VB.NET 调用 `ffmpeg`/`libvmaf` 的完整示例见 [`VbVmafPlugin.Pipeline.vb`](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/VbVmafPlugin.Pipeline.vb)。后处理务必传递取消令牌、取消时终止子进程树、用唯一临时文件并在 `finally` 清理；抛错会使任务转错但不会自动删除已生成的输出文件。

<a id="concurrency"></a>

#### D.6 同阶段顺序、失败即停、取消与并发

- **同阶段顺序**：同一任务同一阶段按**插件管理全局顺序 → `Order` → `PluginId` → `HandlerId`** 串行 `await`，前一个的修改复制给下一个；必须真实 `await`，禁止 `_ = Task.Run(...)` 后提前返回。
- **失败即停**：抛异常中止本阶段剩余处理器；普通阶段异常导致任务失败；终态阶段异常记日志但不改变终态（仍会中断后续处理器）。
- **取消与并发**：任务/进程异步阶段接收任务取消令牌；`after-failed`/`after-finish` 接收不可取消令牌（用户取消不触发 `after-failed`，但触发 `after-finish` 且 `TaskStatus = Canceled`）。**多任务可并行**，使用 `ConcurrentDictionary<string, TaskState>` 按 `TaskId` 隔离并在 `after-finish` 清理；切回 UI 线程须用 `InvokeRequired`/`BeginInvoke`。

---

<a id="module-e-behaviors"></a>

### 模块 E：原生行为点、UI 替换与资源冲突协调

> **何时阅读**：需要调整或独占接管原生质量联动、替换原生参数控件，或通过 `AnchorControl` 直接改写原生控件。
> **核心接口**：`host.Behaviors`、`host.Resources`、`ExtPluginUiExtensionMode.ReplaceAnchor`。

#### E.1 原生行为点 (`host.Behaviors`)

固定顺序：`BeforeNative` → 原生实现（或唯一 `ReplaceNative`） → `AfterNative`（各阶段内按插件管理全局顺序 → `Order` → `PluginId` → `HandlerId`）。公开行为点：`ExtFFmpegFreeUIBehaviors.ParametersVideoQualityModeChanged`（属性键：`selectedChoiceId`、`nativeChoiceId`、`parameterName`、`qualityValue`）。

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

`ReplaceNative` 自动申请行为资源 `Exclusive` 租约，独占接管时须完整处理空值、原生项和所有安全插件选项。

#### E.2 替换原生 UI (`ReplaceAnchor`)

仅用于装饰型控件锚点；同时设 `Mode = ReplaceAnchor`、`ResourceId`（取自控件描述符或传统资源常量）和 `ResourceAccess = Exclusive`。宿主隐藏原控件并置入插件控件，注销时恢复。注意 `ParametersVideoQualityModeControl` 是 `mode.items` 和 `mode.behavior` 的父资源，替换整控件会与其他插件的下拉项和行为变换冲突。

<a id="resource-coordination"></a>

#### E.3 共享资源租约 (`host.Resources`)

| 模式 | 与 `Observe` 共存 | 与 `OrderedTransform` 共存 | 与 `Exclusive` 共存 |
|---|---:|---:|---:|
| `Observe` | 是 | 是 | 是（不可写入） |
| `OrderedTransform` | 是 | 是（按序组合） | 否 |
| `Exclusive` | 是 | 否 | 否 |

- **自动租约**：`RegisterChoice`、`Behaviors`、`RegisterParameterProvider`（`ext.command.arguments`）、`RegisterStepProvider`（`ext.command.plan`）以及预设/命令/后处理管线均自动申请对应租约。
- **手动 `Claim`**：通过 `AnchorControl` 直接写原生控件时，使用描述符 `ResourceId`（或 9 个 `ExtFFmpegFreeUIPluginResources` 常量之一）显式 `Claim`。冲突只比较不同插件，后加载插件初始化时报错并明确列出资源 ID 和双方插件/声明 ID。

---

<a id="build-deploy"></a>

## 4. 构建、一键部署与调试

### 4.1 构建与一键部署 (`ExtDeployFFmpegFreeUIPlugin`)

NuGet `PackageReference` 已自动导入部署目标（源码/DLL 引用按第 2.2 节导入 `.targets`）。先设置宿主安装目录：

```powershell
# 仅当前会话
$env:EXT_FFMPEGFREEUI_INSTALL_DIR = "D:\Apps\FFmpegFreeUI-API-Extended-Edition"

# 或写入用户环境变量（写入后重启 IDE 与终端；不要将个人绝对路径提交进仓库）
[Environment]::SetEnvironmentVariable(
  "EXT_FFMPEGFREEUI_INSTALL_DIR",
  "D:\Apps\FFmpegFreeUI-API-Extended-Edition",
  "User")
```

**完全退出 FFmpegFreeUI 后**，一条命令还原、编译并增量部署到 `Plugin\`：

```powershell
dotnet build .\MyCompany.MyPlugin.csproj -c Debug -t:ExtDeployFFmpegFreeUIPlugin

# 或不设环境变量，按次指定目标目录：
dotnet build .\MyCompany.MyPlugin.csproj -c Release -t:ExtDeployFFmpegFreeUIPlugin `
  -p:ExtFFmpegFreeUIInstallDir="D:\Apps\FFmpegFreeUI-API-Extended-Edition"
```

可选本机自动部署：在本地项目配置加入 `<ExtFFmpegFreeUIAutoDeploy>true</ExtFFmpegFreeUIAutoDeploy>`；符号文件 Debug 默认部署、Release 默认不部署（可用 `-p:ExtFFmpegFreeUIDeploySymbols=true/false` 覆盖）。部署目标校验根目录完整三件套与 `.3fui` 命名，自动跳过 SDK/PluginHost/LakeUI 私有副本且不清空其他插件（已删/改名的旧依赖需手动清理）。

### 4.2 手动安装、首次启用与调试

1. 完全退出 FFmpegFreeUI，确认根目录有 `2.7.x` 的 `PluginHost` 与 `PluginSdk`。
2. 仅复制 `*.3fui.dll` 及插件独有依赖进 `Plugin\`（或拖放至插件管理页安装）。
3. **手动复制的新插件首次默认禁用**：启动宿主后到“插件管理”页点刷新，启用插件并确认首次安全提示，再重启生效（拖放新装默认启用，重启生效）。
4. **IDE 调试**：启动程序指向 `FFmpegFreeUI.exe`，在 `Initialize`、UI/菜单工厂、命令提供器与管线回调打断点；`host.Log` 看调试器“输出”窗口，`ReportProgress`/`ReportResult` 看编码队列任务日志。
5. **发布包自查清单**：说明所需宿主与 Ext API 版本（`v2.7`）、安装/卸载步骤、第三方依赖与各自许可证、网络/外部程序调用及临时文件/隐私策略，建议嵌入 `plugin-metadata.json`。

---

<a id="reference"></a>
<a id="faq"></a>

## 5. 常见问题与公共类型索引

### 5.1 常见问题速查

#### 加载、启用与兼容
- **插件完全未加载**：核对 ① 文件名以 `.3fui.dll` 结尾；② 在 `Plugin\` 目录；③ **手动复制的新插件需先在“插件管理”页启用并重启**；④ 根目录存在匹配的 `PluginHost` + `PluginSdk`；⑤ 入口公有非抽象、实现 `IExtFFmpegFreeUIPlugin` 且有无参构造；⑥ `Id` 非空且唯一；⑦ 依赖齐全、`Initialize` 无异常。
- **没有 Ext DLL 时为什么还能跑官方入口 / 为什么报错**：6.5.1+ 起缺少 Ext 组件会按官方 `{AssemblyName}.Entry` 尝试加载；双入口插件须隔离 Ext 类型避免 JIT 提前解析，纯 Ext 插件会在插件管理页显示加载错误而不影响宿主运行。
- **为什么插件开关不能热卸载**：官方插件无统一停止与释放协议，默认加载上下文无法安全卸载程序集；启停与替换重启生效，仅顺序调整立即生效。
- **兼容 v2.6 和 v2.7**　[先判断版本再调用独立方法](#themed-controls)。插件管理页的最低版本是基于 DLL 元数据的推断，无法识别插件写的运行时降级分支。

#### UI、背景渲染与右键菜单
- **页面只有纯色**　检查 `Mode` 和 `EffectiveMode`，确认宿主个性化已开启并直接返回底板。见[背景映射](#backdrop)。
- **LakeUI 5 页面出现黑块、重影或滚动拖影**：不要把 `BackColor=Transparent` 的原生 WinForms 控件/容器叠在 LakeUI GPU 控件或 `ModernPanel1` 上。透出背景请按[模块 A · A.7](#lakeui5-rendering) 使用 `ModernPanel1` + `HtmlColorLabel` + 完整 `BackgroundSource` 链；否则给 WinForms 控件设明确不透明背景；禁止用延时/Timer/循环 `Invalidate` 掩盖。
- **添加下拉项后预设变“未选择”**：改用 `RegisterChoice` 指定 `choiceId` 和 `nativeFallbackChoiceId`，勿直接改 `Items`。
- **插件私有参数只在当前参数面板总览显示，预设管理器不显示**：改用 `host.PresetOverview.RegisterRowProvider`，直接读取回调传入的 `PluginStateJson`。
- **UI 注册成功但页面无控件 / 装饰型报错**：检查目标锚点/页面是否存在、插入型返回全新未占用控件、装饰型必须返回 `null`。

#### 声明式命令、处理链与顺序
- **插件参数未出现在预览或命令模板**：把状态写入 `StateJson` → 调 `RequestParameterRefresh()` → 用 `RegisterParameterProvider` 输出；“完全自己写”模板加入 `<ext:...>` 标记。
- **外部命令应该用 `RegisterStepProvider` 还是 `ext.task.after-complete`**：能作为编码前/后步骤的外部 EXE 优先用 `RegisterStepProvider`；不能表示为固定步骤的复杂代码级后处理再使用 `ext.task.after-complete`。
- **官方 `task.completed` 与 Ext `after-complete` 能混合排序吗**：不能。宿主先跑完所有 Ext 终态阶段再发官方事件，排序只在各自链内生效。
- **同步阶段报错不可异步 / `command.*` 执行多次 / `before-capture` 被覆盖 / `after-apply` 改 JSON 无效**：同步阶段须立即返回且幂等无副作用；耗时工作移到 `ext.task.before-prepare`；最终改预设用 `ext.preset.after-capture`；加载前改原生控件值用 `ext.preset.before-apply`，恢复插件控件监听 `StateRestored`。
- **修改 `TaskStatus` 或读其他插件 `ReportResult`**：均不支持。后处理失败请抛异常；校正单步退出码请改 `ext.process.after-exit` 的 `ExitCode`。

<a id="type-index"></a>

### 5.2 v2.7 公共类型索引

| 分类 | 类型（命名空间 `FFmpegFreeUI.Ext.PluginSdk`） | 核心用途 | 详见 |
|---|---|---|---|
| 入口与宿主 | `IExtFFmpegFreeUIPlugin`、`IExtFFmpegFreeUIHost`、`ExtPluginLogLevel`、`ExtFFmpegFreeUIPluginApi`（`2.7.0`） | 插件入口、宿主总入口、日志级别与 API 版本常量。 | [第 2 节](#minimal-skeleton) |
| 主题控件 | `IExtPluginControlFactory`、`IExtControl`、`IExtValueNotificationScope`、`IExtEditor`、`IExtButton`、`IExtLabel`、`IExtTextBox`、`IExtComboBox`、`IExtCheckBox`、`ExtButtonOptions`、`ExtLabelOptions`、`ExtTextBoxOptions`、`ExtComboBoxOptions`、`ExtCheckBoxOptions`、`ExtButtonStyle`、`ExtControlTone`、`ExtCheckBoxStyle` | 创建控件、编辑值与管理事件。 | [A.5](#themed-controls) |
| 选择与列表 | `ExtChoice`、`IExtChoiceBox`、`IExtListBox`、`ExtTableColumn`、`ExtTableRow`、`ExtTableOptions`、`ExtTableStyle`、`IExtTable`、`ExtTableRowEventArgs` | 选项、表格与多选。 | [下拉框](#choice-box) · [表格](#tables) |
| 文本与进度 | `ExtTextViewerStyle`、`ExtTextViewerOptions`、`IExtTextViewer`、`ExtOverviewLine`、`ExtOverviewCategory`、`IExtSwitch`、`IExtSlider`、`IExtProgressBar` | 总览、日志、进度和数值。 | [文本](#text-viewer) · [数值](#value-controls) |
| 导航和菜单 | `IExtTabList`、`IExtPopupMenu`、`ExtPopupMenuItem` | 插件自己的子页和菜单。 | [二级导航](#secondary-tabs) |
| 页面与字段 | `ExtSurfaceStyle`、`IExtPage`、`IExtSection`、`IExtField`、`IExtFieldGroup`、`ExtPageOptions`、`ExtSectionOptions`、`ExtFieldOptions`、`ExtFieldWidth` | 分区、字段换行、操作和自定义控件。 | [A.5](#themed-controls) |
| 背景映射 | `IExtPluginBackdropService`、`IExtBackdropPanel`、`ExtBackdropMode` | 底板、实际模式和背景通知。 | [A.6](#backdrop) |
| 队列右键菜单 (**v2.6**) | `IExtPluginContextMenuRegistry`、`ExtPluginContextMenuItem`、`ExtPluginContextMenuReplacement`、`ExtPluginEncodingQueueMenuContext`、`ExtPluginEncodingQueueMenuTask`、`ExtFFmpegFreeUIEncodingQueueMenuTargets` | 编码队列右键菜单增项和替换、选区快照。v2.6 开放 4 项，v2.7 新增 `LocateInput` 后共 5 项。 | [模块 A · A.3](#encoding-queue-context-menu) |
| 页面入口与工具栏 | `IExtPluginPageEntryRegistry`、`ExtPluginPageExtension`、`IExtPluginPageContext`、`ExtPluginPageTargetDescriptor`、`ExtFFmpegFreeUIPageTargets`、`ExtPluginPageEntryArea`、`ExtPluginRelativePosition`、`IExtPluginEncodingQueueToolbarRegistry`、`ExtPluginToolbarControlExtension`、`IExtPluginToolbarContext`、`ExtPluginToolbarTargetDescriptor`、`ExtFFmpegFreeUIToolbarTargets` | 主导航/参数导航页面入口与编码队列顶栏控件。 | [模块 A](#module-a-navigation-menus) |
| 插件设置页 | `IExtPluginSettingsRegistry`、`ExtPluginSettingsPageExtension`、`IExtPluginSettingsPageContext` | 插件管理详情卡片中的可选设置页。 | [模块 A · A.4](#plugin-settings-page) |
| 预设总览 | `IExtPluginPresetOverviewRegistry`、`ExtPluginPresetOverviewRowProvider`、`ExtPluginPresetOverviewRowCallback`、`ExtPluginPresetOverviewContext`、`ExtPluginPresetOverviewRow`、`ExtPluginPresetOverviewRowLevel` | 基于完整预设快照输出统一的参数总览行。 | [模块 B · B.1](#preset-overview) |
| 参数目录与 UI | `IExtPluginParameterPanelCatalog`、`ExtPluginParameterPageDescriptor`、`ExtPluginParameterControlDescriptor`、`ExtFFmpegFreeUIParameterPanelIds`、`ExtPluginControlAccess`、`IExtPluginUiRegistry`、`ExtPluginUiExtension`、`ExtPluginUiExtensionMode`、`IExtPluginUiContext`、`ExtPluginUiChoiceExtension`、`IExtPluginUiChoiceContext`、`ExtFFmpegFreeUIUiAnchors`、`ExtFFmpegFreeUIUiChoiceAnchors`、`ExtFFmpegFreeUIUiChoices` | 全部参数页/控件发现、插槽、装饰清理与安全下拉选项。 | [模块 B](#module-b-parameters) |
| 声明式命令 | `IExtPluginCommandRegistry`、`ExtPluginCommandParameterProvider`、`ExtPluginCommandParameterCallback`、`ExtPluginCommandStepProvider`、`ExtPluginCommandStepCallback`、`ExtPluginCommandContext`、`ExtPluginCommandArgument`、`ExtPluginCommandArgumentPosition`、`ExtPluginCommandStep`、`ExtPluginCommandStepPlacement`、`ExtFFmpegFreeUICommandPlaceholders` | 声明式 FFmpeg 参数（5 位置 + 模板标记）与队列托管外部命令步骤。 | [模块 C](#module-c-commands) |
| 处理链 | `IExtPluginPipelineRegistry`、`ExtPluginPipelineHandler`、`ExtPluginPipelineCallback`、`ExtPluginPipelineContext`、`ExtPluginPipelineProgress`、`ExtPluginTaskResult`、`ExtPluginTaskStatus`、`ExtFFmpegFreeUIPipelineStages` | 14 阶段处理链、进度、结构化结果与状态枚举。 | [模块 D](#module-d-pipeline) |
| 行为与资源 | `IExtPluginBehaviorRegistry`、`ExtPluginBehaviorHandler`、`ExtPluginBehaviorPhase`、`ExtPluginBehaviorCallback`、`ExtPluginBehaviorContext`、`ExtFFmpegFreeUIBehaviors`、`IExtPluginResourceRegistry`、`ExtPluginResourceClaim`、`ExtPluginResourceAccess`、`ExtFFmpegFreeUIPluginResources` | 原生行为点前后插桩/替换与共享资源冲突协调。 | [模块 E](#module-e-behaviors) |
