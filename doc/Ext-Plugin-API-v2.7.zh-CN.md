# FFmpegFreeUI Ext Plugin API v2.7 插件开发指南

> **适用范围**：Ext Plugin API `2.7.0` · 对应宿主 `v6.6.20-ext.1+v2.7`（主程序运行于 .NET 11 + LakeUI `5.608.0` DX11/DX12；插件只需引用 Ext SDK `2.7.0`，可继续面向 `.NET 10`） · `AssemblyVersion = 2.0.0.0`（兼容已发布的 v2.2～v2.6 插件）。
>
> **快捷入口**：[按界面效果查图文教程](#ui-cookbook) · [按功能需求选接口](#choose) · [主题控件完全图鉴](#themed-controls) · [背景映射完全指南](#backdrop) · [宿主控件对照表](#control-map) · [公共类型索引](#type-index) · [插件 UI 设计规范](Plugin-UI-Guidelines.zh-CN.md) · [其他版本指南](Ext-Plugin-API-v2.zh-CN.md)
>
> **可运行配套工程**：[文件名预览入门示例](../Samples/FFmpegFreeUI.Ext.NamePreview/README.md) · [全套主题控件与背景示例](../Samples/FFmpegFreeUI.Ext.ThemedControls/README.md) · [原生参数行四向插入示例](../Samples/FFmpegFreeUI.Ext.ParameterInsertions/README.md) · [C# v2.6 综合示例](../Samples/FFmpegFreeUI.Ext.PluginApi.Sample/README.md) · [VB.NET v2.2 兼容示例](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/README.md)

**v2.7 最大的变化是什么？**
以前想让插件界面长得像 FFmpegFreeUI 原生页面、支持深浅主题切换和毛玻璃/图片背景映射，插件必须手动引用 LakeUI 5 并自己维护 `ModernPanel1` 与 `BackgroundSource` GPU 采样链，踩坑成本很高。
从 **v2.7** 开始，只需引用轻量的 `FFmpegFreeUI.Ext.PluginSdk`（**零 LakeUI 依赖**），即可通过以下能力搞定界面：
1. **`host.ControlFactory`（主题控件与组合布局工厂）**：直接创建与 3FUI 原生一致的页面、圆角卡片分区、横排/竖排/二维网格组合布局、自动换行字段组、文本框、下拉框、分组禁用选择框、复选框、按钮、标签、开关、滑块、进度条、不确定进度环、单列列表、多列表格（支持行内说明、原位更新与点击命中）、语法高亮文本视图、二级侧栏导航与多级弹出菜单——**字体、深浅主题（含自定义文字/前缀色的浅色自动转换）、DPI/应用缩放、控件动画和背景映射全部由宿主接管**。
2. **`host.Backdrop`（独立背景映射服务）**：如果你已有现成的 WinForms 或自定义布局，不想重写控件，也可以只向宿主申请一块可映射背景的底板，在保留原界面的同时接入宿主个性化背景，并支持单页独立切换纯色。
3. **参数面板与队列深度增强**：支持直接向**原生参数行的左右或配对组上下相对插入插件控件**（`host.ParameterInsertions`）；支持即时读取未保存的完整预设快照与打开可往返临时子页（`context.GetParameterPanel()` → `CapturePresetJson()` / `CreateSubPage()`）；新增批量恢复值时的 `SuppressValueNotifications()` 静默范围；编码队列右键菜单新增第 5 个原生目标 `ExtFFmpegFreeUIEncodingQueueMenuTargets.LocateInput`（定位输入）。

---

<a id="ui-cookbook"></a>
<a id="contents"></a>

## 想做出哪种界面效果？看这里直接找图和代码

如果你已经熟悉插件结构，只想快速查**“某个控件怎么写、长什么样”**，直接点下面对应的条目：

| 我想做出的界面效果 | 对应接口 / 属性 | 直接看图与代码 |
|---|---|---|
| 5 分钟跑通第一个主题设置页（C# / VB.NET） | `host.PluginSettings` + `CreatePage` | [C# 最小设置页](#first) · [VB.NET 背景开关页](#vb) |
| 搞懂整页如何组装（页面 → 分区 → 字段 → 控件） | `CreatePage` → `CreateSection` → `AddFieldGroup` | [整页结构解剖图](#layout) |
| 透明分区、淡卡片、标准圆角卡片、高对比底板、自定义半透明底色 | `CreateSection` + `Surface` / `SurfaceColor` | [分区与四种圆角底板](#surfaces) |
| 一排字段按宽度自动排布、窄窗自动整组换行、输入框左右挂按钮 | `AddFieldGroup` + `ExtFieldWidth` + `AddTrailingAction` | [字段宽度、换行与同行按钮](#width) |
| 标题居中、按比例分列、表格自动填满剩余高度（横排 / 竖排 / 网格） | `CreateHorizontalLayout` / `CreateVerticalLayout` / `CreateGridLayout` + `page.SetLayout` | [自由组合布局](#box-layout) |
| 单行输入框、带**常驻前缀**的参数框、多行编辑框、只读框 | `CreateTextBox`（`PrefixText` / `Placeholder` / `Multiline`） | [文本框 4 种用法](#textbox) |
| 普通下拉框、**常驻前缀** vs **灰色空值提示**、可自由输入下拉 | `CreateComboBox`（`PrefixText` / `Placeholder` / `Editable`） | [下拉框与框内前缀](#control-prefix) |
| 带**蓝色分组标题**、**灰色禁用项**、逐项悬浮提示和稳定业务值的下拉框 | `CreateChoiceBox` + `ExtChoice` | [带业务值与分组的下拉框](#choice-box) |
| 普通复选框、**大号总开关**复选框（带双行说明），并联动禁用整组字段 | `CreateCheckBox`（`Master`）+ `group.Enabled` | [复选框与主控联动](#checkbox) |
| 滑动开关、带数值气泡的滑块、确定进度条与**未知耗时进度环** | `CreateSwitch` / `CreateSlider` / `CreateProgressBar` / `CreateProgressRing` | [开关、滑块与进度](#monitor) · [进度环](#progress-ring) |
| 6 种语义色按钮（默认/主操作/成功/警告/危险/次要）与 3 种位置样式 | `CreateButton`（`ExtButtonStyle` × `ExtControlTone`） | [按钮样式与六种语义色](#tones) |
| 纯文本自动换行说明、左右居中对齐、语义着色状态行、带圈 `i` 信息图标 | `CreateLabel`（`TextAlign` / `Tone` / `ToolTip`） | [标签、对齐与信息图标](#label) |
| 自定义正文颜色、框内前缀色、复选框说明色、字号并一键恢复默认 | `ForeColor` / `PrefixForeColor` / `DescriptionForeColor` / `FontSizeInPoints` | [自定义文字颜色与字号](#text-appearance) |
| 单列选择列表、多列表格（圆角/透明、**单元格语义色、行内说明、原位更新、右键命中**） | `CreateListBox` / `CreateTable`（`CellTones` / `Details` / `UpdateRow` / `HitTest`） | [单列列表](#listbox) · [多列表格](#tables) · [行内说明与命中](#row-details) |
| 只读纯文本、带行号分类着色的总览、FFmpeg 高亮命令行、自动滚底日志 | `CreateTextViewer`（4 种 `ExtTextViewerStyle`） | [四种只读文本视图](#text-viewer) |
| 在一个插件入口内提供左侧二级导航和多个子页 | `CreateTabList` + `AddPage` | [二级侧栏导航](#secondary-tabs) |
| 点击按钮弹出带分组标题、分割线、勾选标记与二级子菜单的悬浮菜单 | `CreatePopupMenu` + `ExtPopupMenuItem` | [多级弹出菜单](#menus) |
| 恢复预设或点击“恢复默认”时批量改值，不触发事件回写 | `SuppressValueNotifications()` | [静默恢复控件值](#silent-restore) |
| 让页面透出宿主图片/毛玻璃背景，或只关闭本页映射切换纯色 | `IExtBackdropPanel`（`Mode` / `EffectiveMode` / `Color`） | [主题页背景开关与三态图](#page-background) |
| 保留现有 WinForms / 自定义布局，只套一层宿主背景底板 | `host.Backdrop.CreatePanel()` / `AddCustomControl` | [给已有界面换底板](#custom-background) |
| 把主题控件插进宿主原生参数页，随预设保存并在预设管理总览显示 | `host.Ui.Register` + `StateJson` + `host.PresetOverview` | [用途备注实战闭环](#preset) |
| 直接在原生参数控件的**左/右侧**或配对参数组的**上/下方**插入快捷下拉框、按钮或只读状态 | `host.ParameterInsertions`（`GetPositions` / `RegisterControl`） | [原生参数行四向相对插入](#parameter-insertions) |
| 在参数面板即时读取未保存的完整预设 JSON，或打开可往返临时子页 | `context.GetParameterPanel()` → `CapturePresetJson()` / `CreateSubPage()` | [未保存快照与临时子页](#parameter-subpage) |
| 在编码队列顶部按钮旁插主题按钮，或在队列右键「定位输入」旁插操作 | `host.EncodingQueueToolbar` / `host.ContextMenus` | [队列顶栏](#encoding-queue-toolbar) · [队列右键菜单](#encoding-queue-context-menu) |

### 完整目录

- **第 1 部分：接口选型与架构概览**
  - [1.1 官方 API 与 Ext API 的分工](#quick-selection) · [1.2 按需求选择接口](#choose) · [1.3 系统架构与数据流](#data-flow) · [1.4 常见插件结构组合](#combinations) · [1.5 严格执行顺序怎么选](#strict-order-api-choice)
- **第 2 部分：环境配置与起步工程**
  - [2.1 运行时目录与插件默认启用规则](#installation) · [2.2 开发环境与 SDK 引用方式](#sdk-reference) · [2.3 C# 5 分钟起步（最小设置页）](#first) · [2.4 VB.NET 起步（带背景开关的设置页）](#vb) · [2.5 直接运行仓库自带的 v2.7 示例](#run) · [2.6 入口规范、双入口协同与向下兼容](#official-api-first) · [2.7 插件详情元数据 (`plugin-metadata.json`)](#plugin-metadata) · [2.8 宿主总入口 `IExtFFmpegFreeUIHost`](#host-interface) · [2.9 插件管理与全局顺序](#plugin-manager-order)
- **第 3 部分：按需选读的能力模块**
  - [模块 A：页面入口、队列交互、主题控件与背景映射](#module-a-navigation-menus)
    - [A.1 页面入口 (`host.PageEntries`)](#page-entries) · [A.2 编码队列顶栏 (`host.EncodingQueueToolbar`)](#encoding-queue-toolbar) · [A.3 编码队列右键菜单 (`host.ContextMenus`)](#encoding-queue-context-menu) · [A.4 插件管理内设置页 (`host.PluginSettings`)](#plugin-settings-page)
    - **[A.5 主题控件与自动布局完全图鉴 (`host.ControlFactory`)](#themed-controls)**（核心：含[自由组合布局](#box-layout) · [文字配色与字号](#text-appearance) · [进度环](#progress-ring) · [表格增强与命中](#row-details)）
    - **[A.6 背景映射完全指南 (`host.Backdrop` 与 `IExtBackdropPanel`)](#backdrop)**（核心）
    - [A.7 直接使用 LakeUI 5.608 的 GPU 合成规则](#lakeui5-rendering)
  - [模块 B：参数面板扩展、预设状态与统一预设总览](#module-b-parameters)
    - [B.1 实战：主题分区写入预设并在总览显示](#preset-overview) · [B.2 参数面板目录、原生参数行相对插入与控件访问](#parameter-panel-catalog)（[四向插入](#parameter-insertions)） · [B.3 安全下拉选项 (`RegisterChoice`)](#safe-choice-extension) · [B.4 未保存参数快照与临时子页](#parameter-subpage) · [B.5 状态持久化与安全修改 `PresetJson`](#preset-json)
  - [模块 C：声明式 FFmpeg 参数与队列托管外部步骤](#module-c-commands)
    - [C.1 声明式 FFmpeg 参数](#declarative-arguments) · [C.2 队列托管外部命令步骤](#declarative-steps)
  - [模块 D：任务处理链、生命周期、进度结果与并发控制](#module-d-pipeline)
    - [D.1 注册与回调](#pipeline-registration) · [D.2 14 个阶段详表](#pipeline-stages) · [D.3 阶段反查](#stage-selection) · [D.4 上下文与属性](#pipeline-context) · [D.5 进度与结构化结果](#post-processing) · [D.6 顺序、取消与并发](#concurrency)
  - [模块 E：原生行为点、UI 替换与资源冲突协调](#module-e-behaviors)
    - [E.1 原生行为点](#native-behaviors) · [E.2 替换原生 UI](#replace-anchor) · [E.3 共享资源租约](#resource-coordination)
- **第 4 部分：[构建、一键部署与调试](#build-deploy)**
- **第 5 部分：[常见问题按现象排查](#faq) · [v2.7 公共类型索引](#type-index)**

---

<a id="quick-selection"></a>

## 1. 接口选型与架构概览

### 1.1 官方 API 与 Ext API 的分工

官方插件 API 是首选；Ext API 只补充官方 API 尚未提供的能力，不替代官方接口。同一个 `*.3fui.dll` 可以同时实现官方 `Entry` / `SetHost_*` 与 Ext `IExtFFmpegFreeUIPlugin`。

| 功能需求 | 优先选用 | 说明 |
|---|---|---|
| 在主窗口最左侧插件区域末尾普通追加一个页面 | **官方 API** (`SetHost_AddCustomWinformPanel` / `SetHost_AddCustomWpfPanel`) | 普通追加优先走官方入口（插件管理位于插件区域之前）。 |
| 主动向队列添加命令/预设任务、调用媒体流选择器、轻量同步队列通知 | **官方 API** (`SetHost_*`) | 官方已原生覆盖。 |
| 在主导航或参数导航的**指定原生选项卡上/下方**插页 | **Ext API** (`host.PageEntries`) | 支持多页面、相对定位与参数预设状态同步。 |
| 只需要一个低频设置页，不想占用最左侧主导航 | **Ext API** (`host.PluginSettings`) | 点亮插件管理详情卡片右上角的齿轮按钮。 |
| 不引用 LakeUI，写出与 3FUI 风格统一的主题界面与背景映射 | **Ext API v2.7** (`host.ControlFactory` / `host.Backdrop`) | 宿主统一处理字体、深浅主题、缩放、换行与 GPU 背景映射。 |
| 在参数面板的原生字段旁添加按钮、下拉框 | **Ext API** ([`host.ParameterInsertions`](#parameter-insertions)) | 查询支持的位置，按目标注册，空间不足时换行。 |
| 在编码队列顶部按钮旁插控件，或扩展/替换队列右键菜单 | **Ext API** (`host.EncodingQueueToolbar` / `host.ContextMenus`) | 提供稳定目标 ID（v2.7 新增 `LocateInput`）、选区快照与优先级裁决。 |
| 在参数页内加控件、读写原生控件、存预设私有状态、输出统一预设总览 | **Ext API** (`host.ParameterPanel` / `host.Ui` / `host.PresetOverview`) | 随 v6 预设保存，参数面板与预设管理展示一致。 |
| 追加 FFmpeg 参数且预览/模板/执行一致，或执行编码前后外部 EXE | **Ext API** (`host.Commands`) | 无需手拼命令行或自管进程树，取消与日志由队列统一管理。 |
| 严格异步顺序、任务准备探测、取消令牌、进度与结构化结果、原生行为改写 | **Ext API** (`host.Pipeline` / `host.Behaviors` / `host.Resources`) | 同一任务同一阶段串行 `await`，加载期拦截冲突。 |
| 在插件管理详情卡片展示描述、作者、许可证和下载/反馈链接 | **通用约定**（嵌入 `plugin-metadata.json`） | 官方和 Ext 插件均可使用，停用时宿主也能无加载读取。 |

> **命名约定提示**：下文代码中的 `ui` 均表示已判空的 `host.ControlFactory`（类型 `IExtPluginControlFactory`）；`backdrop` 表示已判空的 `host.Backdrop`（类型 `IExtPluginBackdropService`）。两者为独立的可选服务，请分别检查、按需使用。

<a id="choose"></a>

### 1.2 按需求选择接口

| 分类 | 功能需求 | 首选接口 / 成员 | 参考章节 |
|---|---|---|---|
| **官方入口** | 只需在左侧插件区域末尾追加普通页面、入队或同步监听队列事件 | `SetHost_AddCustomWinformPanel` / `SetHost_*` / `task.*` | [双入口协同](#official-api-first) |
| **导航与队列** | 在主导航或参数面板一级导航的指定原生页上/下方插页 | `host.PageEntries.RegisterPage` | [模块 A · A.1](#page-entries) |
| **导航与队列** | 在编码队列顶部按钮左侧/右侧插入主题按钮或原生控件 | `host.EncodingQueueToolbar.RegisterControl` | [模块 A · A.2](#encoding-queue-toolbar) |
| **导航与队列** | 在编码队列列表右键菜单增加操作、改名或替换原生点击行为（含 `LocateInput`） | `host.ContextMenus.RegisterItem` / `ReplaceItem` | [模块 A · A.3](#encoding-queue-context-menu) |
| **导航与队列** | 只需要插件设置页，不占最左侧导航 | `host.PluginSettings.RegisterPage` | [模块 A · A.4](#plugin-settings-page) |
| **主题界面 (v2.7)** | 创建整页、圆角卡片分区、自动换行字段组、常规输入与按钮 | `host.ControlFactory`（`CreatePage`/`CreateSection`/`AddFieldGroup` 等） | [模块 A · A.5](#themed-controls) |
| **主题界面 (v2.7)** | 下拉框带稳定业务值、分组标题、禁用项或逐项提示 | `ui.CreateChoiceBox` + `ExtChoice` | [带值下拉框](#choice-box) |
| **主题界面 (v2.7)** | 展示单列列表、多列表格（含行内说明、原位更新与右键定位），或只读文本视图 | `ui.CreateListBox`、`CreateTable`（`Details`/`UpdateRow`/`HitTest`）、`CreateTextViewer` | [列表](#listbox) · [表格与命中](#tables) · [文本视图](#text-viewer) |
| **主题界面 (v2.7)** | 开关、滑块、进度条、不确定进度环、二级侧栏导航、多级弹出菜单 | `CreateSwitch`/`CreateSlider`/`CreateProgressBar`/`CreateProgressRing`/`CreateTabList`/`CreatePopupMenu` | [数值与进度](#monitor) · [导航](#secondary-tabs) · [菜单](#menus) |
| **组合布局与外观 (v2.7)** | 按权重横排/竖排/网格布局、填满整页剩余高度、自定义文字/前缀配色与字号 | `CreateHorizontalLayout`/`CreateVerticalLayout`/`CreateGridLayout`、`ForeColor`/`PrefixForeColor`/`FontSizeInPoints` | [自由组合布局](#box-layout) · [文字配色与字号](#text-appearance) |
| **参数面板 (v2.7)** | 在原生参数控件左/右侧或配对参数组上/下方插入主题控件（窄窗自动换行） | `host.ParameterInsertions`（`GetPositions` / `RegisterControl`） | [原生参数行相对插入](#parameter-insertions) |
| **参数面板 (v2.7)** | 保存前即时捕获完整未保存预设 JSON，或在参数面板打开可往返临时子页 | `context.GetParameterPanel()` → `CapturePresetJson()` / `CreateSubPage()` | [未保存快照与临时子页](#parameter-subpage) |
| **主题界面 (v2.7)** | 恢复预设或批量重置时避免控件事件回写 | `SuppressValueNotifications()` | [静默恢复值](#silent-restore) |
| **背景映射 (v2.7)** | 主题页跟随宿主背景或单页切纯色；或给现有 WinForms 页面加可映射底板 | `IExtBackdropPanel` / `host.Backdrop.CreatePanel()` | [模块 A · A.6](#backdrop) |
| **自绘 LakeUI** | 自行引用 LakeUI 5.608 并接入 `ModernPanel1` GPU 合成链 | `ModernPanel1` + `BackgroundSource` | [模块 A · A.7](#lakeui5-rendering) |
| **参数与预设** | 在参数面板、预设管理等全部总览中统一展示插件私有参数 | `host.PresetOverview.RegisterRowProvider` | [模块 B · B.1](#preset-overview) |
| **参数与预设** | 在音频/编码器等任意参数页顶/底部加控件，或读写原生控件 | `host.ParameterPanel` + `host.Ui.Register` + `ExtPluginControlAccess` | [模块 B · B.2](#parameter-panel-catalog) |
| **参数与预设** | 给原生质量下拉框增加稳定安全选项 | `host.Ui.RegisterChoice` | [模块 B · B.3](#safe-choice-extension) |
| **参数与预设** | 随 v6 预设保存插件状态，或安全修改完整 `PresetJson` | `StateJson` / `StateRestored` / `JsonNode` | [模块 B · B.5](#preset-json) |
| **命令与工具** | 追加 FFmpeg 参数且预览、命令模板和实际执行三处一致 | `host.Commands.RegisterParameterProvider` | [模块 C · C.1](#declarative-arguments) |
| **命令与工具** | 在编码前后运行外部 EXE（VMAF/探测/旁车），交由队列托管 | `host.Commands.RegisterStepProvider`（`BeforeNative`/`AfterNative`） | [模块 C · C.2](#declarative-steps) |
| **任务处理链** | 在预设、入队、准备、进程启停、完成、失败、终态执行代码并上报结果 | `host.Pipeline.Register` + `ReportProgress` / `ReportResult` | [模块 D](#module-d-pipeline) |
| **深度定制与资料** | 修改原生质量联动、替换原生控件、冲突协调与插件详情卡片 | `host.Behaviors` / `ReplaceAnchor` / `host.Resources` / `plugin-metadata.json` | [模块 E](#module-e-behaviors) · [元数据](#plugin-metadata) |

<a id="data-flow"></a>

### 1.3 系统架构与数据流

```text
FFmpegFreeUI 宿主（插件管理：默认启用控制 / 详情元数据 / 全局排序 / 设置齿轮）
 └─ 扫描 Plugin\*.3fui.dll -> 读取嵌入的 plugin-metadata.json（停用时也能展示详情）
     └─ 启用并重启后调用 IExtFFmpegFreeUIPlugin.Initialize(host)
         │
         ├─ [1. 界面挂载与主题渲染层]
         │     入口：host.PageEntries · host.EncodingQueueToolbar · host.ContextMenus · host.PluginSettings
         │     构建：host.ControlFactory（零 LakeUI 依赖的主题页面/分区/控件）
         │          host.Backdrop（仅需背景底板，保留原有 WinForms/自定义布局）
         │     （全局偏好存插件自有配置文件；支持预设状态的页面通过 StateJson 接入预设）
         │
         ├─ [2. 参数面板与预设状态层]
         │     host.ParameterPanel + host.Ui（支持直接返回 ui.CreateSection(...).Control）
         │     用户操作控件 -> 写入 StateJson（隔离保存于 v6 预设「插件扩展数据[PluginId]」）
         │     切换/加载预设 <- 触发 StateRestored -> 在 SuppressValueNotifications() 内静默恢复界面
         │
         ├─ [3. 纯函数投影层 · 按本次完整 PresetJson + PluginStateJson 生成]
         │     ├─ host.PresetOverview          -> 参数面板总览 / 预设管理总览 / 队列参数查看（三处一致）
         │     ├─ host.Commands 参数提供器      -> 参数预览 / 命令模板 / 实际 FFmpeg 命令（三处一致）
         │     └─ host.Commands 步骤提供器      -> BeforeNative / AfterNative 外部进程交由队列托管
         │
         ├─ [4. 任务处理链层] host.Pipeline（14 个阶段，同一任务同一阶段按插件全局顺序和 Order 串行）
         │     预设(同步) -> 入队(同步) -> 准备(异步) -> 命令构建(同步)
         │     -> 进程启停(异步，含插件步骤) -> 成功后处理(异步) -> 终态清理(异步)
         │     ▲ 期间调用 ReportProgress / ReportResult 输出进度与结构化结果
         │
         └─ [5. 行为与冲突协调层] host.Behaviors + host.Resources（Observe / OrderedTransform / Exclusive）
```

<a id="combinations"></a>

### 1.4 常见插件结构组合

| 想做的插件 | 典型场景 | 推荐接口组合 | 必读章节 |
|---|---|---|---|
| **纯工具 / 偏好页插件** | 独立工作台、辅助面板、工具偏好设置 | `PageEntries` 或 `PluginSettings` + `ControlFactory`（整页/二级导航）+ 自有配置文件 | 第 2 节 + **模块 A（A.1/A.4/A.5/A.6）** + 第 4 节 |
| **参数扩展型插件** | 在编码器/质量页加参数 → 总览显示 → 生成 FFmpeg 参数 | `ParameterPanel`/`Ui` + `ControlFactory.CreateSection` → `StateJson` → `PresetOverview` + `Commands.RegisterParameterProvider` | 第 2 节 + **模块 A.5** + **模块 B** + **模块 C.1** |
| **外部工具前后处理插件** | 编码前探测、编码后 VMAF/校验、成功后清理 | `Ui`/`PluginSettings` → `StateJson` → `PresetOverview` + `Commands.RegisterStepProvider`（或 `after-complete` + `ReportResult`） | 第 2 节 + **模块 B（B.1/B.4）** + **模块 C.2** + **模块 D.5** |
| **队列操作增强插件** | 右键批量导出路径/报告、替换原生菜单项、顶栏快捷按钮 | `ContextMenus`（读取 `ClickedTask`/`SelectedTasks`）+ `EncodingQueueToolbar`（`ExtButtonStyle.Toolbar`） | 第 2 节 + **模块 A（A.2/A.3）** + 第 4 节 |
| **已有 WinForms 界面改造** | 保留原表格/图表/工具条，让空白底板跟随宿主壁纸 | `host.Backdrop.CreatePanel()` 或在主题分区中使用 `section.AddCustomControl(...)` | 第 2 节 + **模块 A.6** + 第 4 节 |
| **深度替换型插件** | 独占替换原生参数控件或改写原生质量联动 | `ParameterPanel` + `ReplaceAnchor` / `Behaviors(ReplaceNative)` + `Resources.Claim(Exclusive)` | 第 2 节 + **模块 B** + **模块 E** |

<a id="strict-order-api-choice"></a>

### 1.5 对执行顺序要求严格时如何选择 API

**直接结论：同一任务中多个插件存在先后依赖时，必须放进同一条 Ext 异步处理链或命令步骤；官方队列事件仅用于轻量同步通知。**

| 场景 | 优先选择 | 宿主保证 |
|---|---|---|
| 仅在 `task.completed` 后同步写日志/更新轻量状态 | 官方 `task.*` 事件 | 按插件全局顺序依次调用；**不会等待**回调内自启的后台任务。 |
| 需等待文件、网络或异步计算，且下一个插件必须等它完成 | `host.Pipeline.Register` 的同一异步 `StageId` | 对同一任务按全局插件顺序逐个 `await`，上一个成功返回才进入下一个。 |
| 运行 VMAF、校验工具或其他 EXE 作为编码计划的一部分 | `host.Commands.RegisterStepProvider` | 按计划逐步执行并等待进程退出，日志、退出码、暂停、停止和取消由队列统一管理。 |
| 调整原生行为的前后顺序 | `host.Behaviors.Register` | 先保证 `BeforeNative → ReplaceNative → AfterNative`，各阶段内按全局顺序与 `Order`。 |

严格顺序必须同时满足三条规则：
1. 互相依赖的插件必须位于**同一条处理链、同一个阶段**；插件管理器**不会**把官方 `task.completed` 与 Ext `ext.task.after-complete` 交叉重排。
2. Ext 回调必须返回代表真实工作的 `ValueTask` 并在内部完整 `await`；禁止 `async void`，禁止 `_ = Task.Run(...)` 后提前返回。
3. 顺序保证仅针对**同一任务、同一阶段**；多个编码任务仍可并行调用同一插件（若全局外部资源仅允许单任务独占，请在插件内部使用 `SemaphoreSlim` 限流）。

> **例子（“评分完成后才允许删除源文件”）**：若评分是外部程序，最稳妥的做法是把评分注册为 `AfterNative` 命令步骤、删除放在 `ext.task.after-complete`（评分失败会让任务转错，根本不会进入删除）；若两者都是代码级回调，则都注册在 `ext.task.after-complete`，在插件管理页中把评分插件排在删除插件之前。

<details>
<summary><strong>Ext 命名隔离规则（一般插件开发无需细读）</strong></summary>

- 程序集：`FFmpegFreeUI.Ext.PluginSdk.dll`、`FFmpegFreeUI.Ext.PluginHost.dll`；
- 命名空间：`FFmpegFreeUI.Ext.PluginSdk`；
- 公开契约类型统一以 `Ext` 开头；稳定锚点、选项、行为、资源、目标和阶段 ID 统一以 `ext.` 开头；
- 官方兼容 API（`Entry`、`SetHost_*` 与官方队列事件名）保持原样。

</details>

---

<a id="minimal-skeleton"></a>

## 2. 环境配置与起步工程

<a id="installation"></a>

### 2.1 运行时目录与插件加载规则

| 组件 | 作用 | 放置位置 |
|---|---|---|
| `FFmpegFreeUI.exe` | 宿主核心；仅保留不直接引用 SDK 的桥接逻辑 | 程序根目录 |
| `FFmpegFreeUI.Ext.PluginHost.dll` | v2.7 宿主实现；把 SDK 契约连接到 3FUI 界面与任务系统 | 程序根目录 |
| `FFmpegFreeUI.Ext.PluginSdk.dll` | 插件编译时引用的公共契约（无 LakeUI 依赖） | 程序根目录 |

```text
FFmpegFreeUI.exe                    ← 确认版本尾部的 +v2.7
FFmpegFreeUI.Ext.PluginHost.dll     ← 与主程序、SDK 配套部署
FFmpegFreeUI.Ext.PluginSdk.dll      ← AssemblyVersion 固定 2.0.0.0，功能版本看 host.ApiVersion
Plugin\
├─ MyCompany.MyPlugin.3fui.dll      ← 宿主只扫描 *.3fui.dll 作为插件入口
├─ MyCompany.MyPlugin.Dependency.dll← 插件独有的第三方依赖可同放此处
└─ ExtPluginManager.json            ← 宿主保存的启停状态与全局排序
```

请务必记住以下四条加载规则：
- **只扫描 `Plugin\*.3fui.dll`**：插件项目必须把 `<AssemblyName>` 设为 `xxx.3fui`。不要把宿主自带的 `FFmpegFreeUI.exe`、`FFmpegFreeUI.Ext.PluginHost.dll`、`FFmpegFreeUI.Ext.PluginSdk.dll` 或 `LakeUI.dll` 复制进 `Plugin\`。
- **新插件默认禁用与首次安全提示**：手动复制或使用部署命令首次写入 `Plugin\` 的插件**默认禁用**——需要打开「插件管理」选中插件、点击「启用插件」、阅读首次安全提示并**重启生效**。在插件管理页拖放新装的插件默认启用，替换已有插件沿用原状态，同样需要重启生效。部署命令不会改写已保存的启用状态。
- **三件套版本配对与安全降级**：`FFmpegFreeUI.exe`、`PluginHost.dll`、`PluginSdk.dll` 需使用同一套构建（v2.7 使用 `2.7.x` Host 搭配 `2.7.x` SDK）。若根目录缺少任一 Ext DLL、主次版本不匹配或初始化失败，宿主会停用 Ext 并按官方规则回退查找 `{AssemblyName}.Entry`；纯 Ext 插件或缺失依赖的插件会在管理页报告错误，不影响主程序与其他插件。
- **程序集版本 vs 能力版本**：为保证已编译旧插件的二进制兼容，SDK 的 `AssemblyVersion` 固定为 `2.0.0.0`。代码里判断功能版本**一律使用 `host.ApiVersion`**，不要看程序集引用版本号。

<a id="source-layout"></a>

**仓库源码导航**

主程序在 [`Ext插件扩展桥接.vb`](../FFmpegFreeUI/功能/Ext插件扩展桥接.vb) 中加载可选宿主，[`Ext插件元数据解析.vb`](../FFmpegFreeUI/功能/Ext插件元数据解析.vb) 负责读取插件说明。开发插件只需引用 SDK。下表中的目录用于组织源码，公开类型仍使用 `FFmpegFreeUI.Ext.PluginSdk` 命名空间。

| 功能 | PluginSdk 公开契约 | PluginHost 宿主实现 |
|---|---|---|
| 插件加载、作用域与任务执行 | [核心契约](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginCoreContracts.cs) | [宿主入口](../FFmpegFreeUI.Ext.PluginHost/Ext插件扩展宿主.vb) 与 [Runtime](../FFmpegFreeUI.Ext.PluginHost/Runtime) 下的[插件作用域](../FFmpegFreeUI.Ext.PluginHost/Runtime/Ext插件作用域.vb)、[执行管线与行为](../FFmpegFreeUI.Ext.PluginHost/Runtime/Ext插件执行管线与行为.vb)、[资源声明](../FFmpegFreeUI.Ext.PluginHost/Runtime/Ext插件资源声明.vb) |
| 页面入口、插件设置和队列扩展 | [Integration](../FFmpegFreeUI.Ext.PluginSdk/Integration) | [页面与工具栏](../FFmpegFreeUI.Ext.PluginHost/Integration/Ext插件页面与工具栏宿主.vb)、[设置页](../FFmpegFreeUI.Ext.PluginHost/Integration/Ext插件设置页.vb)、[队列右键菜单](../FFmpegFreeUI.Ext.PluginHost/Integration/Ext编码队列右键菜单宿主.vb) |
| 命令参数、命令步骤和预设总览 | [命令契约](../FFmpegFreeUI.Ext.PluginSdk/ExtPluginCoreContracts.cs) 和 [预设总览契约](../FFmpegFreeUI.Ext.PluginSdk/Integration/ExtPluginPresetOverviewContracts.cs) | [命令与预设总览](../FFmpegFreeUI.Ext.PluginHost/Integration/Ext插件命令与预设总览.vb) |
| 参数面板、临时子页和相对插入 | [ParameterPanel](../FFmpegFreeUI.Ext.PluginSdk/ParameterPanel) | [面板上下文](../FFmpegFreeUI.Ext.PluginHost/ParameterPanel/Ext参数面板上下文.vb)、[锚点目录与状态](../FFmpegFreeUI.Ext.PluginHost/ParameterPanel/Ext参数锚点目录与状态.vb)、[控件插入与替换](../FFmpegFreeUI.Ext.PluginHost/ParameterPanel/Ext参数控件插入与替换.vb)、[行布局](../FFmpegFreeUI.Ext.PluginHost/ParameterPanel/Ext参数行.vb)、[安全下拉项](../FFmpegFreeUI.Ext.PluginHost/ParameterPanel/Ext参数安全下拉项.vb) |
| 主题控件工厂与背景映射 | [控件契约](../FFmpegFreeUI.Ext.PluginSdk/Controls/ControlFactoryContracts.cs) 和 [背景契约](../FFmpegFreeUI.Ext.PluginSdk/Controls/BackdropContracts.cs) | [Controls](../FFmpegFreeUI.Ext.PluginHost/Controls) 下分为 [布局](../FFmpegFreeUI.Ext.PluginHost/Controls/Layout)、[输入](../FFmpegFreeUI.Ext.PluginHost/Controls/Input)、[展示](../FFmpegFreeUI.Ext.PluginHost/Controls/Display) 和 [导航](../FFmpegFreeUI.Ext.PluginHost/Controls/Navigation) |

<a id="environment"></a>
<a id="sdk-reference"></a>

### 2.2 开发环境与 SDK 引用方式

| 用途 | 环境要求 | 确认方法 |
|---|---|---|
| 编译纯 Ext SDK 插件（含 v2.7 主题控件和背景映射） | **.NET 10 或 11 SDK**（Windows 桌面开发） | `dotnet --list-sdks`；项目目标 `net10.0-windows10.0.17763.0` 即可 |
| 直接引用 LakeUI `5.608.0` 或从源码构建宿主 | **.NET 11 SDK** | 根目录有 `FFmpegFreeUI-API-Extended-Edition.slnx` |
| 运行框架依赖版 v2.7 宿主 | **.NET 11 Desktop Runtime**（与主程序同架构） | `dotnet --list-runtimes` 含 `Microsoft.WindowsDesktop.App 11.x` |
| 编写代码与断点调试 | Visual Studio 或支持 C# 的编辑器 | 输入 `ui.` 能看到完整的中文 XML 提示 |

根据你当前的开发场景，**只选一种** SDK 引用方式：

| 场景 | 引用方式 | 一键部署目标 (`ExtDeployFFmpegFreeUIPlugin`) 来源 |
|---|---|---|
| 已发布 `2.7.0` NuGet 包（推荐独立插件） | `PackageReference` | NuGet 自动通过 `buildTransitive` 导入，无需手动 `Import` |
| 仓库内联调 / 跟着本指南练习 | `ProjectReference` | 手动 `<Import Project="...\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />` |
| 离线只有 SDK 文件 | 本地 DLL `<Reference>`（同目录保留 `.xml`） | 手动 `<Import Project="libs\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />` |
| 测试尚未推送到 NuGet.org 的开发版 SDK | 本地 `dotnet pack` + 本地源 `PackageReference` | NuGet 自动导入 |

#### 方式一：引用已发布的 NuGet 包（推荐）

```powershell
dotnet new classlib -lang C# -n MyCompany.MyPlugin -f net10.0
cd MyCompany.MyPlugin
dotnet add package FFmpegFreeUI.Ext.PluginSdk --version 2.7.0
```

确认 `.csproj` 包含以下关键配置（`PrivateAssets="all"` 与 `ExcludeAssets="runtime"` 避免把 SDK 副本带进 `Plugin\`）：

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

#### 方式二：源码联调 / 离线 DLL / 本地 NuGet 包

- **源码联调**：见下一节 [C# 5 分钟起步](#first) 的完整 `.csproj`（`ProjectReference` 带 `Private="false"` + 手动 `Import` 部署目标）。
- **离线 DLL**（将同版 `.dll`、`.xml`、`.Deploy.targets` 放入项目 `libs\` 目录）：
  ```xml
  <ItemGroup>
    <Reference Include="FFmpegFreeUI.Ext.PluginSdk">
      <HintPath>libs\FFmpegFreeUI.Ext.PluginSdk.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>
  <Import Project="libs\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />
  ```
- **本地打包测试开发版 SDK**：
  ```powershell
  # 在扩展版仓库根目录执行
  dotnet pack .\FFmpegFreeUI.Ext.PluginSdk\FFmpegFreeUI.Ext.PluginSdk.csproj `
    -c Release -o .\artifacts\packages -p:PackageVersion=2.7.0-local.1

  # 切到你的插件目录，把 PackageReference Version 改为 2.7.0-local.1 后还原
  dotnet restore .\MyCompany.MyPlugin.csproj `
    --source "D:\src\FFmpegFreeUI-API-Extended-Edition\artifacts\packages" `
    --source "https://api.nuget.org/v3/index.json" --no-http-cache
  ```

---

<a id="first"></a>

### 2.3 C# 5 分钟起步：从空目录写出第一个主题设置页

这个最小插件只需要 **2 个文件**，完成后在「插件管理 → 我的第一个插件」点右上角齿轮，就能打开一个带**紫色前缀输入框**与**实时预览标签**的原生风格设置页。

![最小设置页运行效果：顶部由宿主自动提供返回按钮和标题，正文是带紫色前缀“片名”的文本框和实时更新的预览标签](images/plugin-ui/first-page.png)

*图 2-1　5 分钟起步示例的实机效果。顶部「← 返回插件详情 / 我的第一个插件 插件设置」由宿主自动生成，插件只负责构造正文区。*

#### 第 1 步：创建项目文件 `MyPlugin.csproj`

在扩展版仓库同级新建 `MyPlugin\` 目录（若已发布 `2.7.0` NuGet 包，也可直接用上一节的 `PackageReference` 写法）：

```text
工作目录
├─ FFmpegFreeUI-API-Extended-Edition
│  └─ FFmpegFreeUI.Ext.PluginSdk
└─ MyPlugin
   ├─ MyPlugin.csproj
   └─ Plugin.cs
```

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows10.0.17763.0</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <AssemblyName>MyPlugin.3fui</AssemblyName>
    <ExtSdkDir>..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk</ExtSdkDir>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="$(ExtSdkDir)\FFmpegFreeUI.Ext.PluginSdk.csproj" Private="false" />
  </ItemGroup>
  <Import Project="$(ExtSdkDir)\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />
</Project>
```

#### 第 2 步：编写插件代码 `Plugin.cs`

```csharp
using System.Runtime.CompilerServices;
using FFmpegFreeUI.Ext.PluginSdk;

namespace MyPlugin;

public sealed class Plugin : IExtFFmpegFreeUIPlugin
{
    public string Id => "example.my-first-page";
    public string DisplayName => "我的第一个插件";

    public void Initialize(IExtFFmpegFreeUIHost host)
    {
        // 先检查 API 版本，再进入独立非内联方法访问 v2.7 新成员（兼容旧宿主）
        if (host.ApiVersion >= new Version(2, 7, 0))
            Register(host);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Register(IExtFFmpegFreeUIHost host)
    {
        if (host.ControlFactory is not { } ui) return;

        // 注册到插件详情右上角的齿轮入口，不占用最左侧主导航
        host.PluginSettings.RegisterPage(new ExtPluginSettingsPageExtension(_ =>
        {
            var page = ui.CreatePage(new() { AccessibleName = "文件名设置" });
            var section = ui.CreateSection("输出文件名");

            var title = ui.CreateTextBox(new() { PrefixText = "片名", Placeholder = "请输入片名" });
            var result = ui.CreateLabel("请填写片名");

            section.AddEditor(title);
            section.AddLabel(result);

            title.TextChanged += (_, _) =>
                result.Text = string.IsNullOrWhiteSpace(title.Text)
                    ? "请填写片名"
                    : $"预览  {title.Text.Trim()}.mp4";

            page.AddSection(section);
            return page.Control; // 只有最终交给宿主注册时才取 .Control
        }));
    }
}
```

#### 第 3 步：一键部署并查看效果

先关闭测试目录里的 FFmpegFreeUI，再把 `$install` 指向含 `FFmpegFreeUI.exe` 的目录执行构建部署：

```powershell
$install = 'D:\Apps\3FUI-Test'
dotnet build .\MyPlugin.csproj -c Debug -t:ExtDeployFFmpegFreeUIPlugin "-p:ExtFFmpegFreeUIInstallDir=$install"
```

启动 FFmpegFreeUI → 打开「插件管理」→ 选中「我的第一个插件」→ 点击「启用插件」并重启 → 再次点详情标题旁的齿轮，输入「样片」，即可看到图 2-1 的效果。

> **为什么把 `Register` 标成 `[MethodImpl(MethodImplOptions.NoInlining)]`？**
> 如果你的插件希望同时在 v2.2～v2.6 的旧宿主上不报错、优雅降级，必须把 `host.ControlFactory`、`host.Backdrop` 及所有 v2.7 类型隔离在独立非内联方法里，并在 `Initialize` 先判断 `host.ApiVersion >= new Version(2, 7, 0)`；否则 JIT 可能在进入版本判断前就解析缺失成员导致 `MissingMethodException`。若只面向 v2.7+ 宿主，直接判空即可。

---

<a id="vb"></a>

### 2.4 VB.NET 起步：带背景开关的齿轮设置页

VB.NET 插件同样零 LakeUI 依赖。下面 2 个文件演示了在 VB.NET 中使用 `CreatePage`、`CreateSection`（标准圆角卡片 `Card`）、`CreateSwitch` 与单页背景开关。

![VB.NET 设置页在浅色图片背景下的实机效果：圆角卡片内包含“跟随宿主”开关和实际背景状态提示](images/plugin-ui/vb-settings.png)

*图 2-2　VB.NET 齿轮设置页在浅色图片背景下的实际效果。*

#### `BackgroundDemo.vbproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows10.0.17763.0</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <OptionExplicit>On</OptionExplicit>
    <OptionStrict>On</OptionStrict>
    <OptionInfer>On</OptionInfer>
    <AssemblyName>BackgroundDemo.3fui</AssemblyName>
    <ExtSdkDir>..\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk</ExtSdkDir>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="$(ExtSdkDir)\FFmpegFreeUI.Ext.PluginSdk.csproj" Private="false" />
  </ItemGroup>
  <Import Project="$(ExtSdkDir)\FFmpegFreeUI.Ext.PluginSdk.Deploy.targets" />
</Project>
```

#### `Plugin.vb`

```vb
Option Strict On

Imports System.Runtime.CompilerServices
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk

Public NotInheritable Class Plugin
    Implements IExtFFmpegFreeUIPlugin

    Public ReadOnly Property Id As String = "example.my-vb-page" Implements IExtFFmpegFreeUIPlugin.Id
    Public ReadOnly Property DisplayName As String = "背景练习" Implements IExtFFmpegFreeUIPlugin.DisplayName

    Public Sub Initialize(host As IExtFFmpegFreeUIHost) Implements IExtFFmpegFreeUIPlugin.Initialize
        If host.ApiVersion >= New Version(2, 7, 0) Then Register(host)
    End Sub

    <MethodImpl(MethodImplOptions.NoInlining)>
    Private Shared Sub Register(host As IExtFFmpegFreeUIHost)
        Dim ui = host.ControlFactory
        If ui Is Nothing Then Return
        host.PluginSettings.RegisterPage(New ExtPluginSettingsPageExtension(
            Function(context) CreateSettings(ui)))
    End Sub

    Private Shared Function CreateSettings(ui As IExtPluginControlFactory) As Control
        Dim page = ui.CreatePage(New ExtPageOptions With {.AccessibleName = "背景练习"})
        Dim card = ui.CreateSection("本页背景", New ExtSectionOptions With {.Surface = ExtSurfaceStyle.Card})
        Dim follow = ui.CreateSwitch(page.Mode = ExtBackdropMode.Inherit)
        Dim status = ui.CreateLabel("")

        card.AddEditor(follow, New ExtFieldOptions With {.Caption = "跟随宿主"})
        card.AddLabel(status)
        page.AddSection(card)

        Dim refresh As Action =
            Sub()
                status.Text = If(page.EffectiveMode = ExtBackdropMode.Inherit,
                                 "正在使用宿主背景", "当前使用主题底色")
            End Sub

        AddHandler page.BackgroundChanged, Sub(sender, e) refresh()
        AddHandler follow.CheckedChanged,
            Sub(sender, e)
                page.Mode = If(follow.Checked, ExtBackdropMode.Inherit, ExtBackdropMode.Solid)
                refresh()
            End Sub

        refresh()
        Return page.Control
    End Function
End Class
```

---

<a id="run"></a>
<a id="deploy"></a>

### 2.5 直接运行仓库自带的 v2.7 完整示例

仓库的 `Samples` 目录提供了三个开箱即用的 v2.7 插件工程，均只引用 Ext SDK（零 LakeUI 依赖），可单独编译部署：

- **[FFmpegFreeUI.Ext.NamePreview（文件名预览）](../Samples/FFmpegFreeUI.Ext.NamePreview/README.md)**：精简实战示例，覆盖左侧主页面、纯 WinForms 接入背景底板的设置页，以及原生视频质量页的「用途备注」+ 预设总览闭环。
- **[FFmpegFreeUI.Ext.ThemedControls（全套主题控件示例）](../Samples/FFmpegFreeUI.Ext.ThemedControls/README.md)**：控件全家福，通过二级侧栏演示「参数设置」「文件与列表」「输出与日志」「组合布局」4 个子页，同时覆盖进度环、文字与前缀配色、表格行内说明与右键命中、队列顶栏按钮、设置页底板、质量备注以及临时参数快照子页。
- **[FFmpegFreeUI.Ext.ParameterInsertions（原生参数行四向插入示例）](../Samples/FFmpegFreeUI.Ext.ParameterInsertions/README.md)**：不新增导航入口，直接在「解码设置」CPU 线程数左右插入快捷下拉框与填入按钮，并在「剪辑区间」入点/出点整组上下插入单位选择与实时时长计算。

如果还没有现成的 v2.7 测试程序，可在仓库根目录先打包一份框架依赖单文件宿主（注意该脚本会重建 `artifacts\FrameworkDependentSingleFile\win-x64` 目录，请确保里面没有需要保留的配置）：

```powershell
.\Tools\发布框架依赖单文件.ps1
$install = (Resolve-Path .\artifacts\FrameworkDependentSingleFile\win-x64).Path
```

关闭正在运行的测试实例后，一键构建并部署任意示例（已有测试目录时直接将 `$install` 改成你的宿主目录）：

```powershell
# 部署「文件名预览」示例
dotnet build .\Samples\FFmpegFreeUI.Ext.NamePreview\FFmpegFreeUI.Ext.NamePreview.csproj `
  -c Release -t:ExtDeployFFmpegFreeUIPlugin "-p:ExtFFmpegFreeUIInstallDir=$install"

# 或部署「全套主题控件」示例
dotnet build .\Samples\FFmpegFreeUI.Ext.ThemedControls\FFmpegFreeUI.Ext.ThemedControls.csproj `
  -c Release -t:ExtDeployFFmpegFreeUIPlugin "-p:ExtFFmpegFreeUIInstallDir=$install"

# 或部署「原生参数行四向插入」示例
dotnet build .\Samples\FFmpegFreeUI.Ext.ParameterInsertions\FFmpegFreeUI.Ext.ParameterInsertions.csproj `
  -c Release -t:ExtDeployFFmpegFreeUIPlugin "-p:ExtFFmpegFreeUIInstallDir=$install"
```

<a id="verify-sample"></a>

在「插件管理」启用并重启后，可用下表快速验收「文件名预览」的三处界面联动：

![已启用的文件名预览插件，插件详情标题右侧的蓝色齿轮即设置页入口](images/plugin-ui/settings-entry.png)

*图 2-3　在插件管理页启用插件后，标题旁的蓝色齿轮会点亮；描述信息来自嵌入的 `plugin-metadata.json`。*

| 验证位置 | 执行动作 | 预期效果 |
|---|---|---|
| 主导航 → 插件管理下方「文件名预览」 | 用途选「归档」、封装格式选 `mkv` | 绿色预览实时变为 `夏日片段-archive.mkv`；关闭总开关则回退为 `夏日片段.mp4` |
| 插件管理 → 文件名预览 → 右上角齿轮 | 勾选/取消「设置页跟随宿主背景」 | 仅切换设置页底板背景，不影响主页面和其他页面 |
| 参数面板 → 视频参数 → 质量 → 用途备注 | 输入「客户审片」并点击「应用备注」 | 主导航「参数总览」与「预设管理」右侧总览均出现 `用途备注：客户审片` |

---

<a id="official-api-first"></a>

### 2.6 插件入口、双入口协同与纯后台模板

入口类型必须实现 `IExtFFmpegFreeUIPlugin`、非抽象、提供公共无参构造函数（建议 `public sealed`），并返回非空且全局唯一的 `Id`。一个插件程序集通常只保留一个入口类。

**双入口插件加载顺序**（当 Ext Host 可用时）：
1. 查找官方 `Entry`（优先精确匹配 `{AssemblyName}.Entry`；未找到时接受程序集中唯一非嵌套的 `Entry`，存在多个候选则拒绝加载），并注入官方 `SetHost_*` 回调；
2. 调用 `IExtFFmpegFreeUIPlugin.Initialize(host)`；
3. 调用官方静态 `Entry()`。

> **兼容纯官方宿主或缺失 Ext DLL 时的降级要求**：必须使用精确的 `{AssemblyName}.Entry` 类型名（例如输出 `MyPlugin.3fui.dll`、程序集名 `MyPlugin.3fui` 或 `MyPlugin` 时与之对应），并将所有引用 Ext SDK 类型的代码隔离到独立类型中，避免 JIT 在纯官方路径提前解析不存在的 `FFmpegFreeUI.Ext.PluginSdk`。

如果插件不需要 UI，仅需注册命令、处理链或菜单，可使用以下极简入口骨架（后文模块中的 `_registrations` 均指此处保存的注册句柄列表）：

#### C# 入口骨架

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

#### VB.NET 入口骨架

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

> `Initialize` 仅做版本检查和轻量注册，禁止执行耗时 I/O 或网络请求。所有注册方法返回的 `IDisposable` 会由宿主自动跟踪并在卸载作用域时逆序注销；**切勿**在 `Initialize` 里用 `using` 包裹注册句柄，否则方法退出时注册立刻被撤销。

---

<a id="plugin-metadata"></a>

### 2.7 插件详情元数据（`plugin-metadata.json`，官方与 Ext 通用，自 v2.6 起）

官方 API 插件和 Ext 插件均可把 UTF-8 JSON 嵌入 `*.3fui.dll`（大小上限 **64 KiB**；根值必须为 JSON 对象，全部字段可选，`{}` 也合法）。宿主扫描 DLL 时直接读取资源，**停用的插件也能在插件管理页展示完整详情**。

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
| **根对象** | `authors` / `contributors` | 人员条目数组 | 按数组顺序显示；条目可为纯字符串（如 `"Alice"`）或 `{ "name": "必填非空", "contact": { ... } }`（个人链接标签会附带姓名）。 |
| **根对象** | `license` | 字符串或字符串数组 | 许可证标识（如 `"MIT"` 或 `["MIT"]`）。 |
| **根对象** | `contact` | 联系对象 | 项目可点击链接（根对象、作者、贡献者共用下列键）。 |
| **联系对象** | `email` | 电子邮件地址 | 「联系邮箱」，点击打开默认邮件应用。 |
| **联系对象** | `homepage` / `download` / `issues` / `sources` / `discord` | 带协议的 HTTP/HTTPS 绝对网址 | 分别显示为「项目主页」「下载地址」「问题反馈」「源码」「Discord」。 |
| **联系对象** | 自定义字段名（如 `Forum`） | 带协议的 HTTP/HTTPS 绝对网址 | 直接按字段名显示。 |

> 根对象与人员对象使用小写键名，联系对象内置键名不区分大小写；旧 `update` 字段会被忽略，下载/发布页统一填在 `contact.download`。未知字段或无效链接会被忽略；JSON 语法错误、根值非对象或超过 64 KiB 会在卡片提示元数据错误。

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

插件管理页以 `plugin-metadata.json` 为准，NuGet 打包由项目文件属性提供；建议保持一致：

| 信息 | 插件管理页来源 | 项目文件 NuGet 属性 |
|---|---|---|
| 作者 / 描述 | `authors` / `description` | `<Authors>` / `<PackageDescription>`（默认 `<Description>`） |
| 许可证 | `license` | `<PackageLicenseExpression>` 或 `<PackageLicenseFile>` |
| 项目主页 / 源码 | `contact.homepage` / `contact.sources` | `<PackageProjectUrl>` / `<RepositoryUrl>` |

插件名称优先级：Ext 入口 `DisplayName` → DLL `<Product>` → 文件名；版本优先级：产品版本 → 文件版本 → 程序集版本（通常配置 `<Version>`）。

---

<a id="host-interface"></a>

### 2.8 宿主总入口 `IExtFFmpegFreeUIHost`（v2.7 全景）

| 成员 | 引入版本 | 用途 |
|---|---|---|
| `ApiVersion` / `HostVersion` | v2.2 | 检查实际功能版本（`2.7.0`）与宿主版本字符串。 |
| `ControlFactory` | **v2.7** | [主题控件与自适应布局工厂](#themed-controls)（宿主不支持时为 `null`）。 |
| `Backdrop` | **v2.7** | [独立背景映射底板服务](#backdrop)（宿主不支持时为 `null`）。 |
| `ParameterInsertions` | **v2.7** | [在原生参数控件左右或配对参数组上下相对插入插件控件](#parameter-insertions)（宿主不支持时为 `null`）。 |
| `ContextMenus` | v2.6 | [编码队列列表右键菜单注册表](#encoding-queue-context-menu)（v2.7 新增 `LocateInput`；不支持时为 `null`）。 |
| `PresetOverview` | v2.5 | [基于完整预设快照生成插件私有参数总览行](#preset-overview)。 |
| `PageEntries` | v2.4 | [主导航与参数面板一级导航的页面入口注册表](#page-entries)。 |
| `EncodingQueueToolbar` | v2.4 | [编码队列顶部工具栏控件注册表](#encoding-queue-toolbar)。 |
| `PluginSettings` | v2.4 | [插件管理详情卡片右上角的可选设置页注册表](#plugin-settings-page)。 |
| `ParameterPanel` | v2.3 | [全部参数页与原生控件稳定锚点目录](#parameter-panel-catalog)。 |
| `Commands` | v2.3 | [声明式 FFmpeg 参数与队列托管外部命令步骤](#module-c-commands)。 |
| `Ui` | v2.2 | [参数页插槽/控件扩展与安全下拉选项](#module-b-parameters)。 |
| `Pipeline` | v2.2 | [14 阶段有序任务处理链](#module-d-pipeline)。 |
| `Behaviors` | v2.2 | [原生稳定行为点扩展](#native-behaviors)。 |
| `Resources` | v2.2 | [共享资源访问声明与冲突协调](#resource-coordination)。 |
| `Log(level, message, exception)` | v2.2 | 输出插件调试日志（`Trace`/`Information`/`Warning`/`Error`；编码任务日志请用 `ReportProgress`/`ReportResult`）。 |

<a id="plugin-manager-order"></a>

### 2.9 插件管理、启用状态与全局顺序

主页面「插件管理」统一管理 `Plugin\` 中所有 `*.3fui.dll`（配置保存于 `Plugin\ExtPluginManager.json`）：
- **重启生效，无热卸载**：启用/禁用、拖放安装与 DLL 替换都在重启后生效，避免默认加载上下文残留。
- **全局顺序立即生效**：拖动或上下移调整顺序后，下一次调用立即生效——适用于官方 `task.*` 事件、Ext 管线处理器、`Commands` 提供器、`PresetOverview` 提供器、`ContextMenus` 替换命中裁决与同侧新增顺序，以及 `Behaviors` 各阶段内部；**不影响**页面入口、工具栏和参数页 UI 扩展的自身 `Order` 布局。未手动排序时沿用 `Order → PluginId → Id` 规则。

---

<a id="modules"></a>

## 3. 按需选读的能力模块

<a id="module-a-navigation-menus"></a>

### 模块 A：页面入口、队列交互、主题控件与背景映射

> **本模块解决两件事**：① 插件界面**挂到宿主的哪里**（A.1～A.4）；② 挂上去的界面**怎么画得和 3FUI 原生一模一样、且完美支持背景映射**（A.5～A.7）。

#### 界面挂载位置速查

| 你的界面用途 | 注册方法 | 工厂应返回什么 |
|---|---|---|
| 常用独立工作页，插在某个原生导航项旁 | `host.PageEntries.RegisterPage` | `page.Control`、`tabs.Control` 或 `panel.Control` |
| 低频偏好设置，不占用左侧主导航 | `host.PluginSettings.RegisterPage` | `page.Control`、`tabs.Control` 或 `panel.Control`（每插件最多 1 个） |
| 给原生参数页（质量/视频/音频等）加一组参数 | `host.Ui.Register`（插入型锚点） | `section.Control`（不要包 `CreatePage`，外层滚动由原生页负责） |
| 编码队列顶栏上的快捷操作按钮 | `host.EncodingQueueToolbar.RegisterControl` | `button.Control`（`Style = ExtButtonStyle.Toolbar`） |
| 只需在左侧最下方插件区普通追加一页 | 优先用官方 `SetHost_AddCustomWinformPanel` | 官方回调要求的页面控件 |

注册相对位置时，先检查 `AvailableTargets`，再用稳定目标常量。`ExtPluginRelativePosition.Before` / `After` 在纵向导航与右键菜单中表示**上方 / 下方**，在横向编码队列顶栏中表示**左侧 / 右侧**：

| 区域 | 稳定目标常量 |
|---|---|
| 左侧主导航 (`MainTabList`) | `ExtFFmpegFreeUIPageTargets`: `MainStart`、`MainEncodingQueue`、`ParametersOverview`、`MainParameters`、`MainAgent`、`MainStudios`、`MainMediaInfo`、`MainDebugPlayer`、`MainPerformance`、`MainIntegratedTools`、`MainSettings`、`MainSupporters`、`MainPluginManager` |
| 参数面板一级导航 (`ParameterPanelTabList`) | `ExtFFmpegFreeUIPageTargets`: `ParametersPresets`、`MainPrepareFiles`、`ParametersOutput`、`ParametersDecoder`、`ParametersVideoEncoder`、`ParametersVideoFrame`、`ParametersVideoQuality`、`ParametersColor`、`ParametersFrameServer`、`ParametersAudio`、`ParametersTrim`、`ParametersFilterOrder`、`ParametersCustom`、`ParametersStreamControl`、`ParametersAdditional` |
| 编码队列顶栏 | `ExtFFmpegFreeUIToolbarTargets`: `EncodingQueueTaskMenu`、`EncodingQueueStart`、`EncodingQueuePause`、`EncodingQueueResume`、`EncodingQueueStop`、`EncodingQueueRemove`、`EncodingQueueReset`、`EncodingQueueLocate` |
| 编码队列右键菜单 | `ExtFFmpegFreeUIEncodingQueueMenuTargets`: `OpenTaskLog`（打开任务日志）、`LocateInput`（定位输入，**v2.7 新增**）、`LocateOutput`（定位输出）、`CopyCommandLine`（复制命令行）、`ViewTaskParameters`（查看任务参数） |

> **导航位置与预设状态提示**：`ParametersOverview` 位于主导航但仍支持预设状态（`SupportsPresetState = true`）；`MainPrepareFiles` 位于参数面板「预设管理」下方但仅会话状态（`SupportsPresetState = false`）。请始终读取 `context.SupportsPresetState`，不要按目标 ID 前缀或 `Area` 猜测。

---

<a id="page-entries"></a>
<a id="mount"></a>

#### A.1 在主导航或参数面板中注册页面 (`host.PageEntries`)

同一个插件可以注册任意多个页面入口，每个入口在插件内使用唯一稳定的 `id`：

```csharp
// 示例 1：在左侧主导航「插件管理」下方插入一页主题控件页面
const string mainTarget = ExtFFmpegFreeUIPageTargets.MainPluginManager;
if (host.PageEntries.AvailableTargets.Any(t => t.TargetId == mainTarget))
{
    _registrations.Add(host.PageEntries.RegisterPage(new ExtPluginPageExtension(
        id: "my-workbench",
        targetId: mainTarget,
        position: ExtPluginRelativePosition.After,
        title: "我的工作台",
        createPage: _ => CreateWorkbenchPage(ui))
    { Order = 100 }));
}

// 示例 2：在参数面板「音频参数」下方插入一页支持预设状态的页面
const string audioTarget = ExtFFmpegFreeUIPageTargets.ParametersAudio;
if (host.PageEntries.AvailableTargets.Any(t => t.TargetId == audioTarget))
{
    _registrations.Add(host.PageEntries.RegisterPage(new ExtPluginPageExtension(
        id: "audio-score-options",
        targetId: audioTarget,
        position: ExtPluginRelativePosition.After,
        title: "音频评分",
        createPage: context => CreateAudioScorePage(ui, context))
    { Order = 100 }));
}
```

- `CreatePage` 在 UI 线程调用，每次必须返回**尚未挂载到其他容器的新控件**，宿主自动设为 `DockStyle.Fill`。同一目标同侧按 `Order → PluginId → Id` 排列。
- `IExtPluginPageContext` 提供：`PluginId`、`ExtensionId`、`TargetId`、`Area`、`Position`、`PageControl`（工厂执行期间为 `null`，可在 `Cleanup` 中读取）、`SupportsPresetState`、`StateJson`、`StateRestored` 与 `RequestParameterRefresh()`。
- **三种数据别放混**：
  - **界面临时输入**：留在当前页面对象里；
  - **插件全局偏好**（如默认开关、外部工具路径）：写入插件自己的配置文件，不要写入宿主 `Settings.json`；
  - **随编码预设变化的参数**：仅在 `context.SupportsPresetState == true` 时写入 `context.StateJson`（为 `false` 时仅在当前页面实例存活期有效）。

---

<a id="encoding-queue-toolbar"></a>
<a id="queue"></a>

#### A.2 在编码队列顶栏插入按钮 (`host.EncodingQueueToolbar`)

![编码队列真实顶栏：扩展的蓝色“标记”按钮插在“定位”按钮右侧，样式与原生按钮完全融合](images/plugin-ui/toolbar.png)

*图 A-1　使用 `ExtButtonStyle.Toolbar` 插入的「标记」按钮，常态透明底板、悬停/按下与原生顶栏按钮一致。*

##### 写法 1：推荐用 v2.7 主题按钮（与原生完全一致，自动适配字体与缩放）

```csharp
const string target = ExtFFmpegFreeUIToolbarTargets.EncodingQueueLocate;
if (host.EncodingQueueToolbar.AvailableTargets.Any(t => t.TargetId == target))
{
    _registrations.Add(host.EncodingQueueToolbar.RegisterControl(
        new ExtPluginToolbarControlExtension(
            id: "mark",
            targetId: target,
            position: ExtPluginRelativePosition.After,
            createControl: _ =>
            {
                var button = ui.CreateButton("标记", new()
                {
                    Style = ExtButtonStyle.Toolbar,
                    Tone = ExtControlTone.Primary
                });
                button.Click += (_, _) =>
                {
                    bool marked = button.Text == "标记";
                    button.Text = marked ? "已标记" : "标记";
                    button.Tone = marked ? ExtControlTone.Success : ExtControlTone.Primary;
                };
                return button.Control; // 直接返回，不要外包透明原生 Panel
            })
        { Order = 100 }));
}
```

- 顶栏空间不足时，按钮组会按原顺序自动折行；宿主按 `context.RecommendedHeight` 统一高度、清除外边距并居中按钮组。
- `Style = ExtButtonStyle.Toolbar` 仅决定按钮视觉样式，插入位置完全由 `TargetId` + `Position` + `Order` 决定。

##### 写法 2：返回原生 WinForms 控件（需自行按 DPI 设宽并使用不透明背景）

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
                int width = (int)Math.Round(96 * (context.DeviceDpi / 96.0));
                var button = new Button
                {
                    AutoSize = false, Width = width, Text = "评分报告",
                    UseVisualStyleBackColor = false,
                    BackColor = Color.FromArgb(48, 48, 48), ForeColor = Color.White
                };
                button.Click += (_, _) => OpenScoreReport();
                return button;
            })
        { Order = 100 }));
}
```

> `ToolbarControl` 与 `TargetControl` 只用于读取布局信息，切勿修改或重新挂载；`ExtensionControl` 在工厂期间为 `null`，可在 `Cleanup` 中使用。

---

<a id="encoding-queue-context-menu"></a>

#### A.3 编码队列列表右键菜单 (`host.ContextMenus`)

v2.7 将原生「定位输入」开放为第 5 个稳定目标 `ExtFFmpegFreeUIEncodingQueueMenuTargets.LocateInput`（`ext.context-menu.encoding-queue.locate-input`），原有 `LocateOutput` 仍对应「定位输出」。如需在插件自己页面里弹菜单，请看 [A.5.3 多级弹出菜单](#menus)。

```csharp
if (host.ApiVersion >= new Version(2, 6, 0) && host.ContextMenus is { } menus)
{
    const string input = ExtFFmpegFreeUIEncodingQueueMenuTargets.LocateInput;
    const string copy = ExtFFmpegFreeUIEncodingQueueMenuTargets.CopyCommandLine;
    bool hasInput = menus.AvailableTargets.Contains(input);

    // 1. 新增菜单项：有 LocateInput 时插在其下方，旧 v2.6 宿主则插在「复制命令行」上方
    _registrations.Add(menus.RegisterItem(new ExtPluginContextMenuItem(
        Id: "copy-input-paths",
        Text: "复制输入文件路径",
        Execute: context => Clipboard.SetText(string.Join(
            Environment.NewLine,
            context.SelectedTasks.Select(t => t.InputPath))))
    {
        TargetId = hasInput ? input : copy,
        Position = hasInput ? ExtPluginRelativePosition.After : ExtPluginRelativePosition.Before,
        IsVisible = context => context.SelectedTasks.Any(t => t.InputPath.Length > 0)
    }));

    // 2. 替换原生项：仅填 Text 时保留原生点击操作；也可只填 Execute 或同时替换
    if (hasInput)
    {
        _registrations.Add(menus.ReplaceItem(input,
            new ExtPluginContextMenuReplacement { Text = "定位输入文件" }));
    }
}
```

- **能力发现与唯一性**：务必先查 `menus.AvailableTargets`；同插件可注册多个不同 `Id` 的新增项（省略 `TargetId` 追加到末尾），但对同一原生目标最多注册一次替换。
- **选区快照 (`ExtPluginEncodingQueueMenuContext`)**：每次右键打开菜单时重新求值 `IsVisible` 和 `When`；`ClickedTask` 为鼠标所在任务（空白处为 `null`），`SelectedTasks` 为右键选中后的只读列表（含 `TaskId`、`DisplayName`、`InputPath`、`OutputPath`、`Status`），点击回调收到同一份快照。
- **优先级裁决**：多插件替换同一目标时，按**插件管理页从上到下**选用第一个 `When` 满足的替换（同优先级按文件名序）；同目标同侧的新增项也按此顺序。回调均在 UI 线程执行，释放返回的 `IDisposable` 后下次右键立即生效。

---

<a id="plugin-settings-page"></a>

#### A.4 插件管理内设置页 (`host.PluginSettings`)

插件只需要低频偏好设置时，优先用齿轮入口，无需占领最左侧主导航（入口效果见[图 2-3](#verify-sample)，完整主题设置页见[图 2-1](#first) 和 [图 2-2](#vb)）：

```csharp
_registrations.Add(host.PluginSettings.RegisterPage(
    new ExtPluginSettingsPageExtension(_ => CreateMySettingsPage(ui))
    {
        Cleanup = _ => { /* 在此处解除对外部服务的事件订阅；不要再次 Dispose PageControl */ }
    }));
```

- 每个 `IExtFFmpegFreeUIPlugin.Id` **最多注册一个**，点亮详情卡片右上角齿轮（纯官方插件不可注册，双入口插件由 Ext 入口注册）。
- **每次点击齿轮都会调用 `CreatePage` 创建新实例**，点击「返回插件详情」时宿主释放该控件并调用 `Cleanup`；因此不能复用旧控件实例，且设置状态必须由插件自行持久化（读回再赋初值）。释放注册句柄会立即灰显齿轮并关闭当前设置页。

---

<a id="themed-controls"></a>

#### A.5 主题控件与自动布局完全图鉴 (`host.ControlFactory`，v2.7 核心)

本节采用**「先懂整页骨架 → 再逐个控件看图抄代码 → 最后查总表」**的方式编写。每张实拍图下方都给出**直接对应这张图的完整代码**，确保你看到什么效果就能立刻写出什么效果。

> 除 [二级导航](#secondary-tabs) 直接返回 `tabs.Control` 外，下列控件片段均假定位于工厂回调中，已拿到非空的 `IExtPluginControlFactory ui` 和新建的 `var page = ui.CreatePage();`，最后 `return page.Control;`。完整合集也可直接对照 [`ThemedControlsPlugin.cs`](../Samples/FFmpegFreeUI.Ext.ThemedControls/ThemedControlsPlugin.cs)。

---

<a id="layout"></a>

##### A.5.0 先建立心智模型：一页 3FUI 界面是如何拼出来的？

先看一张完整运行的插件页面实拍图（来自 [`PreviewPage.cs`](../Samples/FFmpegFreeUI.Ext.NamePreview/PreviewPage.cs)）：

![完整主题页面的实机效果：上方是透明分区“输出文件名”，包含标题描述与信息图标、带紫色前缀的片名输入框、绿色总开关复选框、同行并排的命名标记与封装格式下拉框、绿色预览标签和恢复默认按钮；下方是圆角卡片“本页背景”，包含跟随宿主开关与状态文字](images/plugin-ui/preview-page.png)

*图 A-2　一页标准 v2.7 主题插件界面的全景解剖样本。整页自动适配深浅主题、应用缩放、纵向滚动与背景映射。*

从图 A-2 自上而下拆解，v2.7 主题 UI 只有**极其干净的 4 层树状结构**，你完全不需要手算 `Location`、`Size` 或 DPI：

```text
CreatePage（整页根容器：负责外边距 20、纵向滚动、整页背景映射）
 │
 ├─ AddSection("输出文件名", Transparent)         ← ① 透明分区（无底板框，直接透出页面背景）
 │   ├─ [标题行]  输出文件名  仅预览，不会修改文件 (i)  ← Title + Description + ToolTip
 │   ├─ AddEditor(title)                          ← ② 独立字段：默认占满整行宽度
 │   ├─ AddEditor(include)                        ← ② 独立字段：Master 复选框 + 双行 Description
 │   ├─ AddFieldGroup()                           ← ③ 同行字段组：宽度够就横排，不够按完整字段折行
 │   │   ├─ AddField(purpose, Caption="命名标记")  ←    带 (i) 图标 + 橙色前缀 ChoiceBox
 │   │   └─ AddField(format,  Caption="封装格式")  ←    带灰色水印 Placeholder 的 ComboBox
 │   ├─ AddLabel(result)                          ← ④ 说明标签（绿色 Success 语义色）
 │   └─ AddAction(reset)                          ← ⑤ 分区底部操作行（自动横排折行）
 │
 └─ AddSection("本页背景", Card)                  ← ① 圆角卡片分区（宿主自动在卡片间插入 20px 透明间距）
     ├─ [标题行]  本页背景 (i)
     ├─ AddEditor(follow, Caption="跟随宿主")     ← ② Switch 滑动开关
     └─ AddLabel(status)                          ← ④ 当前背景生效状态提示
```

**图 A-2 每一块对应的代码速览**：

| 你在图 A-2 里看到的元素 | 对应的 SDK 调用 |
|---|---|
| 最外层整页（带毛玻璃背景和纵向滚动条） | `var page = ui.CreatePage(new() { AccessibleName = "文件名预览" });` |
| `输出文件名  仅预览，不会修改文件 (i)` | `ui.CreateSection("输出文件名", new() { Description = "仅预览，不会修改文件", ToolTip = "..." })` |
| 整行宽的 `[片名  夏日片段]` 紫色前缀输入框 | `names.AddEditor(ui.CreateTextBox(new() { PrefixText = "片名", Placeholder = "请输入片名" }))` |
| 绿色大号勾选框 + 第二行小字说明 | `names.AddEditor(ui.CreateCheckBox("自定义用途和格式", new() { Style = ExtCheckBoxStyle.Master, Description = "..." }))` |
| 同行并排的「命名标记 `(i)`」和「封装格式」 | `var group = names.AddFieldGroup();` 再先后 `group.AddField(purpose, ...)` 和 `group.AddField(format, ...)` |
| 绿色的 `预览 夏日片段-review.mp4` | `var result = ui.CreateLabel(""); result.Tone = ExtControlTone.Success; names.AddLabel(result);` |
| 底部的「恢复默认」按钮 | `names.AddAction(ui.CreateButton("恢复默认"));` |
| 下方带圆角半透明边框的「本页背景 `(i)`」卡片 | `ui.CreateSection("本页背景", new() { Surface = ExtSurfaceStyle.Card, ToolTip = "..." })` |

**动手写之前，牢记这 4 条黄金法则**：
1. **组装传包装对象，交付才取 `.Control`**：`page.AddSection(section)`、`section.AddEditor(textBox)`、`group.AddField(combo)`、`field.AddTrailingAction(button)` 一律传 SDK 接口对象；**只有最后返回给 `RegisterPage` / `RegisterControl` / `host.Ui.Register` 时，才返回 `page.Control` / `tabs.Control` / `section.Control` / `button.Control`**。
2. **一个控件实例只能挂载一次**：不能把同一个按钮或分区同时加到两个地方，也不能缓存旧控件在下次打开设置页时复用——抽出创建函数按需新建即可。
3. **全部在 UI 线程创建与修改**：不要在后台线程直接改 `label.Text` 或 `progress.Value`（后台任务更新界面的安全写法见[第 ⑨ 节](#monitor)）。挂载后的控件随父容器自动释放；外部事件订阅记得在 `Cleanup` 或 `page.Control.Disposed` 解绑。
4. **不要破坏宿主渲染链**：不要强转内部 LakeUI 类型，不要手工改写 `Dock`/`Size`/`Location`，更不要在主题控件外包一层透明的原生 WinForms `Panel` / `FlowLayoutPanel` / `TableLayoutPanel`（宿主会在挂载时直接拦截报错）。

---

##### A.5.1 容器与布局骨架

<a id="surfaces"></a>

###### ① 分区与 4 种圆角底板 (`CreateSection`)

`CreateSection` 是组织表单和信息块的基本单元。无论你以什么顺序调用，分区内部始终保持统一清晰的视觉结构：

```text
┌────────────────────────────────────────────────────────┐ ← Surface 有底色时圆角 10px、内边距 15px
│ Title（13pt）  Description（淡字）  (i)                │ ← Title 和 Description 都为空时自动隐藏
│────────────────────────────────────────────────────────│
│ 按调用顺序依次排列的内容块：                             │
│   AddEditor / AddFieldGroup / AddLabel / AddCustomControl │
│────────────────────────────────────────────────────────│
│ Help（底部辅助说明文字，非空时显示）                    │
│ [按钮 1]  [按钮 2]  [按钮 3]   ← AddAction 永远在最底部  │
└────────────────────────────────────────────────────────┘ ← 透明分区尾部留白 20px；卡片之间自动插 20px 间距
```

**4 种内置底板层级 (`ExtSurfaceStyle`) 深浅对比**：

| 普通背景 · 深色主题 | 图片背景 · 浅色主题 |
|---|---|
| ![深色主题下的 Transparent、Subtle、Card、Contrast 四种分区底板效果](images/plugin-ui/surface-dark.png) | ![浅色图片背景下的 Transparent、Subtle、Card、Contrast 四种分区底板效果](images/plugin-ui/surface-light.png) |

*图 A-3　四种 `ExtSurfaceStyle` 在深色普通背景（左）与浅色图片背景（右）中的实机对比。*

**完全对应图 A-3 的代码**：

```csharp
// 依次创建图中展示的 4 种底板分区
foreach (var (name, surface) in new[]
{
    ("Transparent", ExtSurfaceStyle.Transparent),
    ("Subtle",      ExtSurfaceStyle.Subtle),
    ("Card",        ExtSurfaceStyle.Card),
    ("Contrast",    ExtSurfaceStyle.Contrast)
})
{
    var section = ui.CreateSection(name, new() { Surface = surface });
    section.AddLabel(ui.CreateLabel("输出目录将沿用源文件所在位置。"));
    page.AddSection(section);
}
```

| `ExtSurfaceStyle` | 基准视觉效果 | 推荐使用场景 |
|---|---|---|
| `Transparent`（默认） | 完全透明，无边框无卡片内边距，正文与页面左边齐平 | 页面主表单、连续参数区，以及插入到原生参数页内部的分区 |
| `Subtle` | 较淡的半透明圆角底板（深色 Alpha 20） | 轻度分组、次要选项、原生质量页里的嵌入式提示区 |
| `Card` | 标准圆角卡片（深色 Alpha 40），与插件详情、Agent 面板同级 | 独立功能块、结果面板、背景开关卡片 |
| `Contrast` | 强对比圆角底板（深色偏黑 Alpha 120，浅色自动反相提亮） | 复杂壁纸下需要高可读性的监控/状态重点区 |

**完整配置与自定义半透明着色 (`SurfaceColor`)**：

```csharp
// 完整分区属性：标题 + 行内说明 + 信息图标 + 底部帮助 + 标准卡片
var output = ui.CreateSection("输出文件", new()
{
    Surface = ExtSurfaceStyle.Card,
    Description = "只影响新任务",
    ToolTip = "已有任务保留入队时的设置。",
    Help = "留空时将沿用源文件所在目录。"
});
output.AddEditor(ui.CreateTextBox(new() { Placeholder = "选择输出目录" }));
page.AddSection(output);

// 自定义半透明卡片着色：SurfaceColor 优先级高于 Surface
// 以深色主题为基准设置 ARGB（Alpha 范围 0~255），浅色主题由宿主自动映射
var tint = ui.CreateSection("补充说明", new()
{
    SurfaceColor = System.Drawing.Color.FromArgb(40, 78, 141, 208)
});
tint.AddLabel(ui.CreateLabel("这张卡片带有一层淡蓝色半透明底板。"));
page.AddSection(tint);
```

> **注意**：若将 `SurfaceColor` 设为 Alpha 为 `0` 的全透明色，分区会自动退回无圆角、无内边距的透明布局；不要用 `Alpha = 0` 来凑卡片内边距。另外，在原生参数页通过 `host.Ui.Register` 插入控件时，直接返回 `section.Control` 即可，不要在外层再包 `CreatePage`。

---

<a id="field-layout"></a>
<a id="width"></a>

###### ② 字段组、四档宽度、自动换行、同行按钮与禁用态 (`AddEditor` / `AddFieldGroup` / `AddField`)

**什么时候用 `AddEditor`，什么时候用 `AddFieldGroup()`？**
- **`section.AddEditor(editor, options)`**：放一个**独占整行**的独立字段（例如长片名、主开关、大表格、命令行预览）。此时 `Width = ExtFieldWidth.Default` 会自动铺满整行。
- **`var group = section.AddFieldGroup(); group.AddField(...)`**：把多个相关字段排在**同一行**，窗口变窄或缩放变大时，每个字段的「**标题 + 编辑器 + 左右同行按钮 + 下方说明**」作为**不可拆散的整体**自动换到下一行！

| 宽窗口（三个字段与「清空」按钮排在同一行） |
|---|
| ![宽布局：封装格式(Compact)、编码标准(Wide)、文件名(Fill)与清空按钮排成一行](images/plugin-ui/field-wide.png) |

| 窄窗口 / 高缩放（文件名字段连同标题与「清空」按钮整体折到第二行） |
|---|
| ![窄布局：文件名字段连同标题和清空按钮整体换到下一行](images/plugin-ui/field-wrapped.png) |

*图 A-4　同一段布局代码在宽屏（上）和逻辑宽度不足（下）时的自适应排版实拍。*

**完全对应图 A-4 的代码**：

```csharp
var row = ui.CreateSection("视频输出", new() { Surface = ExtSurfaceStyle.Card });
var group = row.AddFieldGroup();

// 1. 短选项：Compact（约 120 逻辑像素）
var format = ui.CreateComboBox(["MP4", "MKV"]);
format.SelectedIndex = 0;
group.AddField(format, new() { Caption = "封装格式", Width = ExtFieldWidth.Compact });

// 2. 长选项：Wide（约 350 逻辑像素）
var codec = ui.CreateComboBox(["AV1", "H.264"]);
codec.SelectedIndex = 0;
group.AddField(codec, new() { Caption = "编码标准", Width = ExtFieldWidth.Wide });

// 3. 行尾弹性填满：Fill（占满本行剩余宽度）+ 同行后置按钮
var name = ui.CreateTextBox(new() { Placeholder = "沿用片名" });
var field = group.AddField(name, new() { Caption = "文件名", Width = ExtFieldWidth.Fill });
var clear = ui.CreateButton("清空");
clear.Click += (_, _) => name.Text = "";
field.AddTrailingAction(clear); // 挂在字段上，换行时“清空”永远跟着“文件名”

page.AddSection(row);
```

**字段宽度 (`ExtFieldWidth`) 与同行按钮排布规则**：

| `ExtFieldWidth` | 起始参考宽度（100% 逻辑像素） | 适用场景 |
|---|---|---|
| `Compact` | 约 120 | 短数字、开关、帧率、封装格式 |
| `Default` | 独立字段自动填满整行；字段组内约 200 | 常规下拉框、普通输入框 |
| `Wide` | 约 350 | 较长名称、设备列表、路径选择 |
| `Fill` | 至少 120，空间足够时占满本行剩余宽度 | 行尾的文件名、目录、备注（通常放本组最后一个） |

```text
一个 IExtField 的内部排布：
  宽屏时：   Caption (i)
            [前置按钮] [====== 编辑器 ======] [后置按钮]
            Description 补充说明

  极窄时：   Caption (i)                          ← 编辑器宽度被压到最小输入宽以下时，
            [============= 编辑器 =============]     前置/后置按钮自动落到编辑器下方折行，
            [前置按钮] [后置按钮]                     不会把输入框挤扁
            Description 补充说明
```

- **按钮放哪里？** 只影响单个输入框的「浏览」「清空」「后缀」，用 `field.AddLeadingAction(btn)`（框左）或 `field.AddTrailingAction(btn)`（框右）；影响整个分区的「应用」「恢复默认」，用 `section.AddAction(btn)`（分区最底部）。
- **同一行高度对齐**：同一行所有字段的 `Caption` 会按该行最高标题对齐，即使有的字段没写标题、有的写了长标题，下方的输入框顶边依然严格对齐。

**分层启用 (`Enabled`) 与显隐 (`Visible`) + 禁用态外观**：

![四宫格实拍：图片背景与普通背景下的“视频格式 (i) + 编码标准”字段启用与禁用状态对比](images/plugin-ui/disabled.png)

*图 A-5　字段标题旁的 `(i)` 信息图标，以及在图片背景/普通背景中启用与禁用态的外观对比。*

```csharp
var section = ui.CreateSection("编码选项");
var group = section.AddFieldGroup();

var encoder = ui.CreateComboBox(["H.264", "AV1"], new() { PrefixText = "编码标准" });
encoder.SelectedIndex = 0;

// 给字段设置 Caption + ToolTip 会在标题旁自动画出带圈的 (i) 图标
var field = group.AddField(encoder, new()
{
    Caption = "视频格式",
    ToolTip = "前缀在选择后仍保留，灰色提示会随选中消失。"
});

// 三层独立开关，互不覆盖各自意愿：
field.Enabled = false;  // 同时禁用标题、编辑器和该字段挂的前后按钮
group.Enabled = false;  // 同时禁用整组所有字段；恢复 true 时，原本自己禁用的子控件仍保持禁用
group.Visible = false;  // 彻底隐藏并折叠所占空间，不留空白行
```

> **什么时候用 `Enabled = false`，什么时候用 `Visible = false`？**
> 想让用户知道「这个选项存在，只是当前前提未打开」（如关掉总开关），设 `Enabled = false`（保留原值、变暗不可点）；如果另一种工作模式完全用不到这组字段，设 `Visible = false` 折叠掉空间。

---

<a id="box-layout"></a>
<a id="grid-layout"></a>

###### ③ 自由组合布局：横排、竖排与二维网格 (`CreateHorizontalLayout` / `CreateVerticalLayout` / `CreateGridLayout`)

**什么时候用 `CreateSection + AddFieldGroup`，什么时候用自由组合布局？**
- 常规参数表单（从上到下分段、字段按四档宽度换行）：用 `CreateSection` + `AddFieldGroup()` 最省事；
- **工作台 / 工具页**（例如顶部三栏「左按钮 + 绝对居中标题 + 右按钮」、中间按 `44 : 56` 比例分配宽度的两列参数、下方表格自动**吃满整页剩余高度**、最底端贴着状态栏与进度环）：用自由组合布局！你只声明**嵌套顺序、拉伸权重和最小/最大逻辑像素约束**，宿主负责测量文字、换算一次 DPI/缩放和响应窗口拉伸。

先看完整实拍图（来自 [`ThemedControlsPlugin.cs`](../Samples/FFmpegFreeUI.Ext.ThemedControls/ThemedControlsPlugin.cs) 的「组合布局」页）与它的布局骨架解剖：

![自由组合布局实机效果：顶部三等分网格放置左按钮、绝对居中的 13pt 标题与右按钮，中间按 44:56 权重并排两个可换行输入控件，下方多列表格自动填满剩余高度，底部为状态提示栏](images/plugin-ui/auto-layout.png)

*图 A-6　`page.SetLayout(root)` 搭配竖排、三列网格、权重横排与表格弹性占满剩余高度的实机效果。*

```text
root = CreateVerticalLayout(Padding = 20, Spacing = 10)  ← 通过 page.SetLayout(root) 填满整页
 │
 ├─ header = CreateGridLayout()                          ← 默认 3 列等分，左右按钮字长不同也不会把标题推偏！
 │   ├─ (0,0) [演示进度环]   HorizontalAlignment = Start
 │   ├─ (0,1)  样本对比      TextAlign = Center, FontSize = 13pt
 │   └─ (0,2) [恢复配色]     HorizontalAlignment = End
 │
 ├─ options = CreateHorizontalLayout(Wrap = true)        ← 宽时按 44:56 分宽，窄到低于 MinimumWidth 整块换行
 │   ├─ 评分指标 [VMAF]      stretch = 44, MinimumWidth = 190
 │   └─ 目标分数 [95]        stretch = 56, MinimumWidth = 170
 │
 ├─ more = CreateCheckBox("显示行内说明")                 ← stretch = 0（按内容首选高度）
 ├─ table = CreateTable(...)                             ← stretch = 1, MinimumHeight = 140（自动吃满剩余高度！）
 └─ footer = CreateHorizontalLayout()                    ← 紧贴底部：进度环 + stretch = 1 状态标签
```

**完全对应图 A-6 布局结构的代码**（颜色定制详解见[第 ⑫ 节](#text-appearance)，表格行内说明与进度环交互见[第 ⑮ 节](#row-details)）：

```csharp
var page = ui.CreatePage();
var root = ui.CreateVerticalLayout(new() { Padding = new Padding(20), Spacing = 10 });

// 1. 顶部三等分网格：无论左右按钮多长，中间标题始终严格居中
var header = ui.CreateGridLayout();
var toggle = ui.CreateButton("演示进度环", new() { ForeColor = Color.CornflowerBlue });
var title  = ui.CreateLabel("样本对比", new() { FontSizeInPoints = 13, TextAlign = HorizontalAlignment.Center });
var reset  = ui.CreateButton("恢复配色");
header.Add(toggle, row: 0, column: 0, options: new() { HorizontalAlignment = ExtLayoutAlignment.Start });
header.Add(title,  row: 0, column: 1);
header.Add(reset,  row: 0, column: 2, options: new() { HorizontalAlignment = ExtLayoutAlignment.End });
root.Add(header);

// 2. 按 44:56 分配宽度的可换行横排（窄窗低于最小宽度时自动整项换行）
var options = ui.CreateHorizontalLayout(new() { Wrap = true });
var mode = ui.CreateComboBox(["VMAF", "XPSNR"], new() { PrefixText = "评分指标", PrefixForeColor = Color.DeepSkyBlue });
mode.SelectedIndex = 0;
var score = ui.CreateTextBox(new() { PrefixText = "目标分数", PrefixForeColor = Color.Orange, ForeColor = Color.PaleGreen });
score.Text = "95";
options.Add(mode,  stretch: 44, options: new() { MinimumWidth = 190 });
options.Add(score, stretch: 56, options: new() { MinimumWidth = 170 });
root.Add(options);

// 3. 普通高度行 + stretch = 1 弹性吃满整页剩余高度的表格
var more = ui.CreateCheckBox("显示行内说明", new()
{
    Checked = true, Description = "示例数据，不会执行编码",
    ForeColor = Color.LightSkyBlue, DescriptionForeColor = Color.Silver
});
root.Add(more);

var table = ui.CreateTable([new("文件", Fill: true), new("状态"), new("分数")], new() { MultiSelect = true });
table.SetRows([
    new("demo", ["片头.mkv", "已完成", "95.3"])
    {
        CellTones = new Dictionary<int, ExtControlTone> { [1] = ExtControlTone.Success },
        Details = [new("预计 16 秒，输出 12 MB", ExtControlTone.Secondary)]
    },
    new("waiting", ["正片.mkv", "等待", "—"])
]);
root.Add(table, stretch: 1, options: new() { MinimumHeight = 140 });

// 4. 底部横排状态栏
var footer = ui.CreateHorizontalLayout();
var ring = ui.CreateProgressRing();
ring.Visible = false;
var status = ui.CreateLabel("右键点击任务行查看文件名", new() { ForeColor = Color.LightSteelBlue });
footer.Add(ring);
footer.Add(status, stretch: 1);
root.Add(footer, options: new() { MinimumHeight = 28 });

page.SetLayout(root); // 填满整页客户区；窗口过矮时保住 MinimumHeight 并自动滚动
return page.Control;
```

**常用微模式：两端推开 (`AddStretch`) 与跨列网格 (`SetColumnStretch` / `columnSpan`)**：

```csharp
// A. 把“返回”推到最左、“开始”推到最右，中间留弹性空白（不会多创建一个控件）
var bar = ui.CreateHorizontalLayout();
bar.Add(ui.CreateButton("返回"));
bar.AddStretch();                                   // 弹性空位，默认 stretch = 1
bar.Add(ui.CreateButton("开始", new() { Tone = ExtControlTone.Success }));

// B. 1:2 不等宽两列网格 + 第二行跨两列提示（隐藏整行所有项时该行自动收起，不留空隙）
var grid = ui.CreateGridLayout();
grid.SetColumnStretch(0, 1);
grid.SetColumnStretch(1, 2);
grid.Add(ui.CreateLabel("评分模型"), 0, 0);
grid.Add(ui.CreateComboBox(["Auto", "vmaf_v0.6.1neg"], new() { Editable = true }), 0, 1);
grid.Add(ui.CreateLabel("该设置只影响样本对比任务"), row: 1, column: 0, columnSpan: 2);
section.AddLayout(grid); // 也可以直接嵌进常规分区卡片里！
```

**4 种挂载方式怎么选**：

| 想要的效果 | 挂载写法 | 高度与留白规则 |
|---|---|---|
| 整页工作台，让表格/日志自动占满窗口剩余高度 | `page.SetLayout(root)` | **必须用于空白页**，且不能与 `AddSection`/`AddLayout` 混用；页面清空自带 20px 外边距，改由 `root.Padding` 自行留白；窗口极矮放不下固定项和 `MinimumHeight` 时自动开启纵向滚动 |
| 在可滚动的常规页面里插一段自定义排布 | `page.AddLayout(layout)` | 与 `AddSection` 按顺序混排，沿用页面 20px 外边距，高度按内容计算 |
| 在圆角卡片分区里放一组精细对齐的控件 | `section.AddLayout(layout)` | 沿用分区内边距，按调用顺序排版，高度按内容计算 |
| 直接插入原生参数页插槽 (`host.Ui.Register`) | 工厂直接返回 `layout.Control` | 可通过 `Padding` 控制顶部留白（如 `new Padding(0, 10, 0, 0)`） |

**配置项、约束与边界速查**：
- **放什么进布局**：可放 `IExtEditor`、`IExtButton`、`IExtLabel` 或嵌套子 `IExtLayout`（组合布局本身也是 `IExtControl` + `IExtValueNotificationScope`，支持整块隐藏/禁用/静默）；**不能**把 `IExtSection`、`IExtPage`、`IExtTabList` 放进布局（反过来可把布局放进页面或分区），原生控件请走 `section.AddCustomControl`。
- **`ExtLayoutOptions`**：`Spacing`（默认 `10` 逻辑像素，运行时可改）、`Padding`（默认无留白，运行时可改）、`Wrap`（**仅横向布局支持**，给竖排设 `Wrap = true` 会抛 `ArgumentException`）。需要额外固定间距可调用 `AddSpacing(size)`。
- **`ExtLayoutItemOptions`（加入时做快照复制，改原对象不影响已加入项）**：`Width` / `Height`（固定正逻辑像素）、`MinimumWidth` / `MinimumHeight`（默认 `0`）、`MaximumWidth` / `MaximumHeight`、`HorizontalAlignment` / `VerticalAlignment`（`Fill` 默认 / `Start` / `Center` / `End`；注意对齐文字内容本身请用标签的 `TextAlign`）。
- **网格规则**：`row`、`column` 从 `0` 起，`rowSpan`/`columnSpan >= 1`，单元格不可重叠（否则抛 `ArgumentException`）；未调用 `SetColumnStretch` 时默认所有可见列等宽；一旦对任意列设置了权重，其余未设权重的列改为按内容宽度计算，剩余空间按权重分配；行高默认按内容计算，用 `SetRowStretch` 分配剩余高度。所有尺寸均为 100% 逻辑像素，切勿再手动乘 DPI。

---

<a id="tabs"></a>
<a id="secondary-tabs"></a>

###### ④ 二级侧栏导航：一个入口容纳多个子页 (`CreateTabList`)

如果你的插件功能较多（例如分为「参数设置」「文件与列表」「输出与日志」「组合布局」），不要在宿主主导航上塞一堆入口，直接用 `ui.CreateTabList()` 在自己页面里建一个和 3FUI 参数面板完全同款的二级侧栏：

![主题控件示例的实机效果：左侧是二级侧栏（参数设置 / 文件与列表 / 输出与日志），右侧是当前子页内容区](images/plugin-ui/secondary-nav.png)

*图 A-7　`CreateTabList()` 的实机效果（同时展示了右侧子页中的圆角表格、`Subtle` 分区卡片、`ListBox`、`ChoiceBox`、`Compact` 按钮与带 `(i)` 图标的 `Label`）。*

```csharp
// 在 RegisterPage 或 PluginSettings 的 createPage 回调里直接返回 tabs.Control
private static Control CreateWorkbench(IExtPluginControlFactory ui)
{
    var tabs = ui.CreateTabList();

    // 每个子页都是一个独立的 IExtPage，自动拥有纵向滚动和背景继承
    var paramsPage = ui.CreatePage(new() { AccessibleName = "参数设置" });
    var pSec = ui.CreateSection("基础参数");
    pSec.AddEditor(ui.CreateTextBox(new() { PrefixText = "片名", Placeholder = "请输入片名" }));
    paramsPage.AddSection(pSec);

    var filesPage = ui.CreatePage(new() { AccessibleName = "文件与列表" });
    var fSec = ui.CreateSection("待处理文件", new() { Description = "演示数据" });
    fSec.AddEditor(ui.CreateListBox(["片头.mp4", "正片.mkv"], height: 140));
    filesPage.AddSection(fSec);

    var logPage = ui.CreatePage(new() { AccessibleName = "输出与日志" });
    var lSec = ui.CreateSection("运行记录", new() { Surface = ExtSurfaceStyle.Card });
    lSec.AddEditor(ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.Log, PreferredLineCount = 4 }));
    logPage.AddSection(lSec);

    tabs.AddPage("参数设置", paramsPage); // 第 1 页默认自动选中
    tabs.AddPage("文件与列表", filesPage);
    tabs.AddPage("输出与日志", logPage);

    tabs.SelectedIndexChanged += (_, _) =>
    {
        // 可监听子页切换；空容器 SelectedIndex 为 -1，赋值仅接受 [0, 页数-1]
        int current = tabs.SelectedIndex;
    };

    return tabs.Control; // 注意：不要再把子页重复注册到宿主主导航
}
```

- 容器销毁时会自动释放所有已添加的子页（即使某个子页从头到尾都没被点开过）。
- `IExtTabList` 实现了 `IExtBackdropPanel` 与 `IExtValueNotificationScope`，二级导航与子页的背景继承关系见 [A.6 背景映射](#backdrop)。

---

##### A.5.2 输入与选择控件

<a id="textbox"></a>

###### ⑤ 文本框：单行、前缀、多行与只读 (`CreateTextBox`)

`CreateTextBox` 覆盖 4 种常见输入形态（单行前缀外观见[图 2-1](#first) 和 [图 A-2](#layout) 的「`片名` 夏日片段」，无前缀输入框见[图 A-4](#width) 的「`沿用片名`」）：

```csharp
var section = ui.CreateSection("文本输入示例");
var group = section.AddFieldGroup();

// 1. 单行 + 紫色常驻前缀 + 灰色空值提示（适合明确参数名，与 3FUI 原生 -threads 框一致）
var threads = ui.CreateTextBox(new()
{
    PrefixText = "-threads",
    Placeholder = "自动"
});
group.AddField(threads, new() { Width = ExtFieldWidth.Compact });

// 2. 单行 + 框外 Caption + 灰色空值提示
var outputName = ui.CreateTextBox(new() { Placeholder = "留空沿用源文件名" });
group.AddField(outputName, new() { Caption = "输出文件名", Width = ExtFieldWidth.Fill });

// 3. 多行可编辑文本框（默认自动换行，PreferredLineCount 范围 1~100，默认 4 行）
var filterArgs = ui.CreateTextBox(new()
{
    Multiline = true,
    PreferredLineCount = 4,
    Placeholder = "每行一条附加滤镜说明……"
});
section.AddEditor(filterArgs, new() { Caption = "附加说明" });

// 4. 只读可复制文本框（禁止用户编辑，但代码仍可写入 Text，用户可选中复制）
var summary = ui.CreateTextBox(new()
{
    Multiline = true,
    ReadOnly = true,
    PreferredLineCount = 2
});
section.AddEditor(summary, new() { Caption = "当前拼接结果" });

void SyncSummary() =>
    summary.Text = $"线程：{(string.IsNullOrWhiteSpace(threads.Text) ? "自动" : threads.Text.Trim())}\r\n文件名：{outputName.Text}";

threads.TextChanged += (_, _) => SyncSummary();
outputName.TextChanged += (_, _) => SyncSummary();
SyncSummary();

page.AddSection(section);
```

- **前缀特性**：单行模式下的 `PrefixText` 默认在深色主题下显示为紫色（可用 `PrefixForeColor` 覆盖深色设计值，详见[第 ⑫ 节](#text-appearance)），**不会拼进 `Text` 属性里**，动态修改 `threads.PrefixText = ""` 或改色都**不会触发 `TextChanged`**；多行模式下不参与单行前缀布局，请用框外 `Caption`。
- **只读文本框 vs `CreateTextViewer`**：只需要简单的可复制结果预览，用 `ReadOnly = true` 的文本框即可；如果需要**行号、参数总览流分类着色、FFmpeg 命令语法高亮或日志自动滚底**，直接用 [CreateTextViewer](#text-viewer)。

---

<a id="control-prefix"></a>
<a id="combo"></a>

###### ⑥ 下拉框：常驻前缀、空值水印与可编辑输入 (`CreateComboBox`)

很多开发者分不清 `Caption`、`PrefixText` 和 `Placeholder` 的视觉效果，直接看下面两张实拍对比一目了然：

| 选择前（`SelectedIndex == -1`） | 选择后（分别选中 `AV1` 与 `保留`） |
|---|---|
| ![选择前：左框内橙色“编码标准”常驻，右框内灰色“元数据选项”作水印提示](images/plugin-ui/combo-empty.png) | ![选择后：左框保留橙色“编码标准”并紧跟“AV1”，右框水印消失只显示“保留”](images/plugin-ui/combo-picked.png) |

*图 A-8　`PrefixText`（常驻前缀）与 `Placeholder`（空值提示）在选中前后的实际区别。*

**完全对应图 A-8 的代码**：

```csharp
var boxes = ui.CreateSection("两种下拉框");
var group = boxes.AddFieldGroup();

// 左框：橙色常驻前缀，选中后依然保留，读取 codec.Text 得到 "AV1"（不含“编码标准”）
var codec = ui.CreateComboBox(["H.264", "AV1"], new() { PrefixText = "编码标准" });

// 右框：灰色空值提示，选中后水印消失；设 SelectedIndex = -1 可清空并重新露出水印
var metadata = ui.CreateComboBox(["保留", "清除"], new() { Placeholder = "元数据选项" });

group.AddField(codec, new() { Caption = "常驻前缀" });
group.AddField(metadata, new() { Caption = "空值提示" });
page.AddSection(boxes);
```

**进阶：允许用户自由输入列表外的值 (`Editable = true`) 与刷新选项 (`SetItems`)**：

```csharp
// 可编辑下拉框（例如帧率：既可以从列表选，也可以手输 29.97）
var fps = ui.CreateComboBox(["23.976", "25", "30", "60"], new()
{
    Editable = true,
    PrefixText = "帧率",
    Placeholder = "自动"
});

// 坑点提醒：可编辑下拉框手输自定义值时，SelectedIndex 为 -1、SelectedItem 为 null，
// 务必读取 fps.Text，并订阅 fps.TextChanged！
fps.TextChanged += (_, _) =>
{
    string currentFps = fps.Text.Trim();
};

// 动态替换候选列表：会按原文字尝试重选；可编辑模式下会保留用户手输的自定义文字
fps.SetItems(["23.976", "24", "25", "30", "50", "60"]);
```

- **三类标签怎么选**：
  - 框上方 `Caption`：字段标题，最稳妥，选中后用户依然知道这个框代表什么；
  - 框内橙色 `PrefixText`：省空间的常驻标签，不占 `Items` 索引，也不改变 `Text` / `SelectedItem`；
  - 框内灰色 `Placeholder`（对应 LakeUI `WaterText`）：只做空值引导，实际文本仍为空字符串；如果想允许用户自行清空，可在候选项里放一个 `""`。
- **事件时机**：普通下拉框的 `SelectedIndexChanged` 可能在下拉弹层关闭动画（默认约 300 ms）结束时才到达，不要用固定延时猜测事件；只读下拉框赋值列表外非空文字会抛 `ArgumentException`。

---

<a id="edit"></a>
<a id="choice-box"></a>

###### ⑦ 带业务值、分组标题与禁用项的下拉框 (`CreateChoiceBox`)

当下拉框需要**把「给用户看的中文文案」和「写入预设/命令的稳定值」分开**，或者需要**蓝色分组标题、灰色不可选项、逐项悬浮提示**时，用 `CreateChoiceBox` 替代 `CreateComboBox`：

![四宫格实拍：CreateChoiceBox 在 DX11 普通深浅色与 DX12 图片深浅色中的展开效果，蓝色为不可选的“视频编码”分组标题，灰色为不可选的“硬件编码”禁用项](images/plugin-ui/choices.png)

*图 A-9　`CreateChoiceBox` 在四种背景与主题组合下的实机展开效果。*

**完全对应图 A-9 的代码**：

```csharp
var section = ui.CreateSection("编码设备选择");
var device = ui.CreateChoiceBox([
    new("视频编码") { IsHeader = true },                                   // 蓝色分组标题，不可选
    new("软件编码", "cpu") { ToolTip = "使用处理器进行编码" },               // 显示“软件编码”，业务值 "cpu"
    new("硬件编码", "gpu") { Enabled = false, ToolTip = "未检测到可用硬件" }, // 灰色禁用项，键盘/滚轮自动跳过
    new("自动选择", "auto")                                                 // 显示“自动选择”，业务值 "auto"
], new() { PrefixText = "设备", Placeholder = "选择设备" });

var info = ui.CreateLabel("当前值：未选择");
section.AddEditor(device, new() { Caption = "编码设备", Width = ExtFieldWidth.Wide });
section.AddLabel(info);

// 推荐订阅 SelectedValueChanged：选中后立即触发，无需等待下拉弹层关闭动画！
device.SelectedValueChanged += (_, _) =>
{
    info.Text = $"显示：{device.Text}   业务值：{device.SelectedValue ?? "(空)"}";
};

// 从旧配置/预设安全恢复业务值（写入不存在或已禁用的值会抛 ArgumentException，先检查再赋）
string? savedValue = "auto";
bool canSelect = device.Choices.Any(item =>
    !item.IsHeader && item.Enabled && (item.Value ?? item.Text) == savedValue);
device.SelectedValue = canSelect ? savedValue : null;

page.AddSection(section);
```

**`CreateComboBox` vs `CreateChoiceBox` 选型速查**：

| 需求 | 选择 | 读取与订阅 |
|---|---|---|
| 显示文字本身就是值（如 `mp4` / `mkv`） | `CreateComboBox` | `SelectedItem` + `SelectedIndexChanged` |
| 既可选列表又允许手输自由文字（如帧率） | `CreateComboBox(..., Editable = true)` | `Text` + `TextChanged` |
| 需要分组标题、禁用项、逐项悬浮提示、多语言文案与稳定业务值分离 | `CreateChoiceBox`（不可 `Editable`） | `SelectedValue` + `SelectedValueChanged` |
| 往宿主**已有**的原生质量下拉框里加一项 | [`host.Ui.RegisterChoice`](#safe-choice-extension) | 走安全下拉项契约 |

> **关键细节**：
> - `ExtChoice` 的 `Text` 必须非空且唯一；非标题项的 `Value`（省略时默认等于 `Text`）必须唯一。
> - `SelectedIndex` **会计入分组标题与禁用项**，所以千万别把 `SelectedIndex` 存进预设，一律存 `SelectedValue`！
> - 刷新选项请调用 `SetChoices(...)`：只要原 `SelectedValue` 在新列表里仍然可用，即使换了显示文案或调了顺序也会保留选中、且不重复触发 `SelectedValueChanged`；如果原值消失或被禁用则自动清空。调用继承的 `SetItems(...)` 会退回普通文本选项。

---

<a id="checkbox"></a>
<a id="link-fields"></a>

###### ⑧ 复选框与主控开关联动 (`CreateCheckBox`)

`CreateCheckBox` 支持两种外观：`ExtCheckBoxStyle.Default`（普通 22px 勾选框）和 `ExtCheckBoxStyle.Master`（略大的 24px 组总开关），并可选配第二行 `Description` 说明文字。

| 勾选总开关（下方字段组启用，预览拼接标记与格式） | 取消总开关（下方整组变暗禁用，保留已选值但预览回退默认） |
|---|---|
| ![Master 复选框勾选，下方命名标记与封装格式处于启用状态，预览为旅行日记-archive.mkv](images/plugin-ui/field-edited.png) | ![Master 复选框取消勾选，下方字段组整体变暗禁用，预览回退为旅行日记.mp4](images/plugin-ui/field-disabled.png) |

*图 A-10　`ExtCheckBoxStyle.Master` 总开关与下方 `AddFieldGroup()` 联动启用/禁用的实机对比。*

**完全对应图 A-10 的代码**：

```csharp
var names = ui.CreateSection("输出文件名", new()
{
    Description = "仅预览，不会修改文件",
    ToolTip = "用途使用固定的英文标记，切换显示语言不会改变文件名。"
});

var title = ui.CreateTextBox(new() { PrefixText = "片名", Placeholder = "请输入片名" });
title.Text = "旅行日记";
names.AddEditor(title);

// 把 Master 总开关放在它控制的字段组之外，否则禁用字段组后会把自己也锁死！
var include = ui.CreateCheckBox("自定义用途和格式", new()
{
    Style = ExtCheckBoxStyle.Master,
    Checked = true,
    Description = "关闭后只保留片名和原后缀 .mp4"
});
names.AddEditor(include);

var group = names.AddFieldGroup();
var purpose = ui.CreateChoiceBox([
    new("常用用途") { IsHeader = true },
    new("审片", "review"),
    new("归档", "archive"),
    new("交付", "delivery") { Enabled = false }
], new() { PrefixText = "用途" });
purpose.SelectedValue = "archive";

var format = ui.CreateComboBox(["mp4", "mkv", "webm"], new() { Placeholder = "保留原后缀" });
format.SelectedIndex = 1; // mkv

group.AddField(purpose, new() { Caption = "命名标记", ToolTip = "审片为 review，归档为 archive。" });
group.AddField(format, new() { Caption = "封装格式" });

var result = ui.CreateLabel("");
names.AddLabel(result);
names.AddAction(ui.CreateButton("恢复默认"));
page.AddSection(names);

void RefreshName()
{
    group.Enabled = include.Checked; // Master 只改样式，联动逻辑由插件显式控制
    string stem = title.Text.Trim();
    if (stem.Length == 0)
    {
        result.Tone = ExtControlTone.Warning;
        result.Text = "请填写片名";
        return;
    }
    string tag = include.Checked && purpose.SelectedValue is { } v ? "-" + v : "";
    string ext = include.Checked ? format.SelectedItem ?? "mp4" : "mp4";
    result.Tone = ExtControlTone.Success;
    result.Text = $"预览  {stem}{tag}.{ext}";
}

title.TextChanged += (_, _) => RefreshName();
include.CheckedChanged += (_, _) => RefreshName();
purpose.SelectedValueChanged += (_, _) => RefreshName();
format.SelectedIndexChanged += (_, _) => RefreshName();
RefreshName();
```

---

<a id="monitor"></a>
<a id="value-controls"></a>

###### ⑨ 滑动开关、数值滑块、进度条与不确定进度环 (`CreateSwitch` / `CreateSlider` / `CreateProgressBar` / `CreateProgressRing`)

![卡片分区“界面状态 (i)”内，记录日志开关、值为 65 的蓝色滑块和绿色进度条同行排列，下方显示“进度 65%  正在处理片头.mp4”](images/plugin-ui/monitor.png)

*图 A-11　`CreateSwitch`、`CreateSlider` 与 `CreateProgressBar` 同行组合的实机效果。*

**完全对应图 A-11 的代码**：

```csharp
var section = ui.CreateSection("界面状态", new()
{
    Surface = ExtSurfaceStyle.Card,
    ToolTip = "用于演示开关、滑块与进度条联动。"
});

var group = section.AddFieldGroup();
var record   = ui.CreateSwitch(isChecked: true);                // 布尔滑动开关
var slider   = ui.CreateSlider(minimum: 0, maximum: 100, step: 1); // 范围滑块，初始等于 minimum
var progress = ui.CreateProgressBar(maximum: 100);              // 进度条，范围 0~maximum
var status   = ui.CreateLabel("");

group.AddField(record,   new() { Caption = "记录日志", Width = ExtFieldWidth.Compact });
group.AddField(slider,   new() { Caption = "调整进度" });
group.AddField(progress, new() { Caption = "当前进度", Width = ExtFieldWidth.Fill });
section.AddLabel(status);
page.AddSection(section);

void UpdateProgress()
{
    int percent = (int)Math.Round(slider.Value);
    progress.Value = percent;
    status.Text = $"进度 {percent}%   正在处理片头.mp4";
}

slider.ValueChanged += (_, _) => UpdateProgress();
slider.Value = 65; // 同步设置滑块与初始进度展示
UpdateProgress();
```

**三个控件的边界与选型提示**：
- **`CreateSwitch` vs `CreateCheckBox`**：需要「拨动即刻生效」的独立功能开关（如跟随背景、开启日志）优先用 `CreateSwitch`（建议配合 `Caption`）；需要多条可组合的参数规则或第二行长说明时用 `CreateCheckBox`。
- **`CreateSlider(minimum, maximum, step)`**：`Value` 是 `double`；`minimum`、`maximum` 必须为有限数且 `maximum > minimum`，步长 `step >= 0.001`。写入越界或 `NaN` 会抛 `ArgumentOutOfRangeException`。
- **`CreateProgressBar(maximum)`**：`maximum >= 1`，`Value` 为 `[0, Maximum]` 的整数。
- **真实后台任务安全更新进度条模板**：不要在工作线程直接改 `progress.Value` 或 `status.Text`，务必切回 UI 线程并检查页面是否已销毁：
  ```csharp
  void ReportFromWorker(int percent, string message)
  {
      var hostControl = page.Control;
      if (hostControl.IsDisposed || !hostControl.IsHandleCreated) return;
      hostControl.BeginInvoke(() =>
      {
          if (hostControl.IsDisposed) return;
          progress.Value = Math.Clamp(percent, 0, progress.Maximum);
          status.Text = message;
      });
  }
  ```

<a id="progress-ring"></a>

**耗时未知时改用不确定进度环 (`CreateProgressRing`)**

扫描目录、探测硬件编码器、连接远端接口等**无法预先知道百分比**的工作，不要硬凑假进度条，直接用 `ui.CreateProgressRing(diameter)`（默认逻辑直径 `24`，实机旋转效果见[图 A-16](#row-details) 左下角蓝色圆环）：

```csharp
var row   = ui.CreateHorizontalLayout();
var busy  = ui.CreateProgressRing(diameter: 24); // 默认 IsRunning = false（静止）
var state = ui.CreateLabel("等待扫描");
busy.Visible = false;                            // 平时隐藏并折叠占位
row.Add(busy);
row.Add(state, stretch: 1);
section.AddLayout(row);

async Task RunScanAsync(Func<Task> scanAsync)
{
    busy.Visible = true;
    busy.IsRunning = true;
    state.Text = "正在扫描硬件编码器……";
    try
    {
        await scanAsync();
        if (!state.Control.IsDisposed) state.Text = "扫描完成";
    }
    catch
    {
        if (!state.Control.IsDisposed) state.Text = "扫描失败";
        throw;
    }
    finally
    {
        if (!busy.Control.IsDisposed)
        {
            busy.IsRunning = false;
            busy.Visible = false;
        }
    }
}
```

- **`IsRunning` 与 `Visible` 相互独立**：`IsRunning` 表达是否需要播放旋转动画，`Visible` 表达是否留在布局中占位。
- **自动节能暂停**：当进度环自身隐藏/禁用、所在祖先布局或面板禁用、或主窗口最小化时，宿主会自动停止底层动画；恢复显示和启用后，按 `IsRunning` 自动续播，无需插件手动管理定时器。

---

##### A.5.3 按钮、说明标签、文字配色与多级弹出菜单

<a id="tones"></a>
<a id="button-styles"></a>

###### ⑩ 按钮：3 种位置样式 × 6 种语义色 (`CreateButton`)

在 v2.7 中，**`Style` 决定按钮放在哪儿（尺寸与底板形态），`Tone` 表达按钮的业务含义（由宿主自动适配深浅主题配色）**。

| 深色主题 | 浅色主题（图片背景） |
|---|---|
| ![深色主题下六种语义按钮：取消、应用设置、开始、暂停、停止、查看说明](images/plugin-ui/tones-dark.png) | ![浅色图片背景下同样的六种语义按钮](images/plugin-ui/tones-light.png) |

*图 A-12　全部 6 种 `ExtControlTone` 在深色（左）与浅色图片背景（右）中的实机对比。*

**完全对应图 A-12 的代码**：

```csharp
var section = ui.CreateSection("按钮", new()
{
    Description = "操作含义用文字和颜色一起表达"
});

var cancel = ui.CreateButton("取消",     new() { Tone = ExtControlTone.Default });
var apply  = ui.CreateButton("应用设置", new() { Tone = ExtControlTone.Primary, ToolTip = "将当前修改写入配置" });
var start  = ui.CreateButton("开始",     new() { Tone = ExtControlTone.Success });
var pause  = ui.CreateButton("暂停",     new() { Tone = ExtControlTone.Warning });
var stop   = ui.CreateButton("停止",     new() { Tone = ExtControlTone.Danger });
var help   = ui.CreateButton("查看说明", new() { Tone = ExtControlTone.Secondary });

// AddAction 会按添加顺序横排在分区底部，宽度不够时自动折行
section.AddAction(cancel);
section.AddAction(apply);
section.AddAction(start);
section.AddAction(pause);
section.AddAction(stop);
section.AddAction(help);

// 运行时可动态切换文字和语义色（按钮宽度会自动重新测量）
apply.Click += (_, _) =>
{
    apply.Text = "已应用";
    apply.Tone = ExtControlTone.Success;
};

page.AddSection(section);
```

**三种位置样式 (`ExtButtonStyle`) 与六种语义色 (`ExtControlTone`) 选型表**：

| `ExtButtonStyle` | 高度/圆角参考 | 用在什么地方 | 实机图参考 |
|---|---|---|---|
| `Default`（默认） | 最小高 32，圆角 10，半透明实底 | 分区底部的常规操作（`section.AddAction`） | [图 A-12](#tones) |
| `Compact` | 最小高 30，圆角 8，更紧凑 | 字段左右的短按钮（`field.AddLeadingAction` / `AddTrailingAction`） | [图 A-7](#secondary-tabs) 中的「后缀」按钮 |
| `Toolbar` | 最小高 35，圆角 10，11pt，常态透明底板 | 编码队列顶栏（`host.EncodingQueueToolbar.RegisterControl`） | [图 A-1](#encoding-queue-toolbar) 中的「标记」按钮 |

| `ExtControlTone` | 典型语义 | 示例按钮 |
|---|---|---|
| `Default` | 普通操作、取消、返回、重置 | 取消、恢复默认 |
| `Primary` | 当前区块的主操作（同一操作区建议只突出一个） | 应用设置、应用备注 |
| `Success` | 启动、完成、验证通过 | 开始、已标记 |
| `Warning` | 暂停、需留意或待确认状态 | 暂停、重试 |
| `Danger` | 停止、删除或不可逆危险操作 | 停止、清空队列 |
| `Secondary` | 低频辅助操作、次要说明 | 查看说明、高级 |

---

<a id="label"></a>

###### ⑪ 说明标签、文字对齐与信息图标 (`CreateLabel`)

`CreateLabel` 创建可自动换行的纯文本说明标签（见[图 A-2](#layout) 绿色 `预览 夏日片段-review.mp4`、[图 A-6](#box-layout) 居中 13pt 标题 `样本对比` 与[图 A-7](#secondary-tabs) 左下角带 `(i)` 图标的 `请选择设备和输出后缀`）：

```csharp
var section = ui.CreateSection("状态提示");

// 1. 普通多行说明（按纯文本显示，哪怕包含 <tag> 尖括号也不会被当成 HTML 解析）
var tip = ui.CreateLabel("输出模板支持 <输入文件名> 占位符，将按纯文本原样显示。",
    new() { Tone = ExtControlTone.Secondary });

// 2. 居中大字号标题（配合组合布局或分区整行使用，TextAlign 支持 Left / Center / Right）
var heading = ui.CreateLabel("样本对比", new()
{
    FontSizeInPoints = 13,
    TextAlign = HorizontalAlignment.Center
});

// 3. 带圈 (i) 信息图标的语义状态标签
var state = ui.CreateLabel("等待检查 FFmpeg 环境", new()
{
    Tone = ExtControlTone.Warning,
    ToolTip = "点击下方按钮将检测当前选中的 FFmpeg 版本是否包含所需滤镜。"
});

section.AddLabel(tip);
section.AddLabel(heading);
section.AddLabel(state);

// 运行时更新文字、语义色、对齐方式或动态移除 (i) 图标（长度变化会自动触发重排）
state.Text = "环境检查通过：支持 libsvtav1";
state.Tone = ExtControlTone.Success;
state.ToolTip = null; // 设为 null 或空字符串即可移除带圈 (i) 图标

page.AddSection(section);
```

> **提示图标统一规则**：在 `CreateSection` 的标题、`AddField`/`AddEditor` 的 `Caption` 或 `CreateLabel` 上设置非空 `ToolTip`，宿主会自动在文字右侧渲染带圈的 `(i)` 图标与悬浮气泡；在 `CreateButton` 上设置 `ToolTip` 则是鼠标悬停按钮时的常规提示。

---

<a id="text-appearance"></a>

###### ⑫ 自定义文字颜色、框内前缀色与字号 (`IExtTextAppearance` / `IExtInputAppearance`)

默认情况下，建议优先使用宿主主题与 `ExtControlTone`。当页面里需要区分不同字段前缀、强调特定数值或放大居中标题时，可以直接设置**深色主题设计值**——切换到浅色主题或禁用状态时，宿主会自动完成对比度映射，**你不需要为深浅主题各写一套配色**：

| 深色主题（按你设定的深色基准色显示） | 浅色主题（同一段代码，由宿主自动转换为可读浅色） |
|---|---|
| ![深色主题下的青蓝色评分指标前缀、橙色目标分数前缀、浅绿输入值与浅蓝复选框](images/plugin-ui/auto-layout.png) | ![浅色主题下同一组自定义设计色被宿主自动调整明暗以保持高对比度](images/plugin-ui/auto-layout-light.png) |

*图 A-13　同一组深色设计值（`DeepSkyBlue`、`Orange`、`PaleGreen`、`LightSkyBlue`、`CornflowerBlue`）在深浅主题下的自动映射实机对比。*

**完全对应图 A-13 配色的代码**（需引入 `using System.Drawing;`）：

```csharp
// 1. 框内前缀与正文分别着色（前缀、输入值、空值提示三者互不干扰）
var metric = ui.CreateComboBox(["VMAF", "XPSNR"], new()
{
    PrefixText = "评分指标",
    PrefixForeColor = Color.DeepSkyBlue
});
var score = ui.CreateTextBox(new()
{
    PrefixText = "目标分数",
    PrefixForeColor = Color.Orange,
    ForeColor = Color.PaleGreen,
    Placeholder = "自动"
});
score.Text = "95";

// 2. 标签字号、居中对齐与按钮/复选框自定义文字色
var title = ui.CreateLabel("样本对比", new()
{
    FontSizeInPoints = 13,
    TextAlign = HorizontalAlignment.Center
});
var action = ui.CreateButton("演示进度环", new() { ForeColor = Color.CornflowerBlue });
var check = ui.CreateCheckBox("显示行内说明", new()
{
    ForeColor = Color.LightSkyBlue,
    Description = "示例数据，不会执行编码",
    DescriptionForeColor = Color.Silver
});
var plain = ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.Plain, ForeColor = Color.Wheat });

// 3. 随时恢复宿主默认样式：将对应属性设为 null（VB 为 Nothing）或 Color.Empty
metric.PrefixForeColor = null;    // 下拉框前缀恢复默认橙色
score.PrefixForeColor  = null;    // 文本框前缀恢复默认紫色
score.ForeColor        = null;    // 正文恢复主题默认前景色
check.ForeColor        = null;
check.DescriptionForeColor = null;
title.FontSizeInPoints = null;    // 恢复宿主预设字号

// 按钮/标签：ForeColor 优先级高于 Tone；把 ForeColor 清为 null 后立刻恢复当前 Tone！
action.Tone = ExtControlTone.Success;
action.ForeColor = null;          // 此时按钮立刻显示 Success 绿色
```

**各控件支持的外观属性与清除后恢复行为总表**：

| 控件类型 | 支持的外观属性（创建选项与运行时属性同名） | 设为 `null` / `Color.Empty` 后恢复为 |
|---|---|---|
| 单行文本框 (`IExtTextBox`) | `PrefixForeColor`、`ForeColor`、`FontSizeInPoints` | 前缀恢复 `MediumPurple`，正文与字号恢复主题默认 |
| 多行 / 只读文本框 (`IExtTextBox`) | `ForeColor`、`FontSizeInPoints` | 正文与字号恢复主题默认（多行框不绘制前缀） |
| 下拉框 / 带值选择框 (`IExtComboBox` / `IExtChoiceBox`) | `PrefixForeColor` | 前缀恢复 `Orange`（下拉正文与弹层始终由宿主着色） |
| 按钮 (`IExtButton`) | `ForeColor`、`FontSizeInPoints` | 正文恢复当前 `Tone`（`Toolbar` 按钮按下边框同步跟随） |
| 标签 (`IExtLabel`) | `ForeColor`、`FontSizeInPoints`、`TextAlign` | 正文恢复当前 `Tone`，字号恢复预设 10pt |
| 复选框 (`IExtCheckBox`) | `ForeColor`、`DescriptionForeColor`、`FontSizeInPoints` | 主文字、第二行说明和字号各自恢复默认 |
| 只读文本视图 (`IExtTextViewer`) | `FontSizeInPoints`；**仅 `Plain` 模式支持 `ForeColor`** | 恢复主题默认（给 `Overview`/`CommandLine`/`Log` 设 `ForeColor` 会抛 `InvalidOperationException`） |

**4 条关键约束**：
1. **读回永远是原始设计色**：切到浅色主题后读取 `score.PrefixForeColor`，返回的仍是你设置的 `Color.Orange`（避免再次保存或切主题时发生二次映射失真）。
2. **改外观零副作用**：修改颜色、字号或对齐不会改变输入文本、选区索引，也**绝不触发** `TextChanged` / `SelectedValueChanged` 等值事件。
3. **字号范围 `1`～`96` 磅**：仅改字号，字体家族、DPI 与应用缩放仍统一由宿主管理；非法值（`<= 0`、`> 96`、`NaN`）抛 `ArgumentOutOfRangeException`。
4. **表单校验提示建议**：SDK 不提供专用校验红框，校验失败时在输入框附近放一个 `Tone = ExtControlTone.Danger` 的 `CreateLabel` 说明如何修改即可。

---

<a id="menus"></a>

###### ⑬ 点击按钮弹出多级菜单 (`CreatePopupMenu`)

当某个按钮点击后需要展开一组「选完立刻执行」的快捷动作（如输出后缀菜单、预设快速动作）时，使用 `CreatePopupMenu`。弹层的圆角、毛玻璃模糊、深浅主题配色与字体全部自动跟随宿主：

![普通深色与图片浅色两种背景下的多级弹出菜单：包含分组说明“选择输出容器”、MP4/MKV、分割线和展开 WebM/MOV 的二级子菜单“更多格式”](images/plugin-ui/popup.png)

*图 A-14　`CreatePopupMenu` 在普通深色（左）与图片浅色（右）背景下的实机效果，含一级与二级子菜单。*

**完全对应图 A-14 的代码**：

```csharp
var section = ui.CreateSection("输出格式");
var suffix = ui.CreateButton("后缀", new() { Style = ExtButtonStyle.Compact });

void Choose(string ext) => suffix.Text = $"后缀 .{ext}";

var menu = ui.CreatePopupMenu([
    new("选择输出容器") { IsHeader = true },              // 顶部灰色分组说明（不可点击）
    new("MP4", () => Choose("mp4")),                     // 普通动作项
    new("MKV", () => Choose("mkv")),
    new("") { IsSeparator = true },                      // 分割线
    new("更多格式")                                       // 含子菜单的父项（不能同时设 Execute）
    {
        Children = [
            new("WebM", () => Choose("webm")),
            new("MOV",  () => Choose("mov"))
        ]
    }
]);

// 展开方式 1：紧贴按钮左下方展开
suffix.Click += (_, _) => menu.ShowBelow(suffix);

// 展开方式 2：在控件客户区的指定像素坐标展开（例如右键点击位置）
// menu.ShowAt(anchorControl, e.Location);

// 关键：菜单独立于控件树，务必在页面释放时手动 Dispose！
// 切勿在创建方法里写 using var menu = ...，否则页面还没显示菜单就被销毁了！
page.Control.Disposed += (_, _) => menu.Dispose();

section.AddAction(suffix);
page.AddSection(section);
```

**`ExtPopupMenuItem` 构造与踩坑速查**：
- **角色四选一（互斥）**：① 可执行动作（`Execute != null`）；② 子菜单父项（`Children != null`，不可同时设 `Execute`）；③ 分组说明（`IsHeader = true`）；④ 分割线（`IsSeparator = true`）。违反互斥规则或传入空菜单/循环引用会抛出 `ArgumentException`。
- **禁用项与勾选标记**：`Enabled = false` 会以灰字说明展示且无法点击（有 `Children` 时也不会展开子菜单）；`Checked = true` 显示勾选标记，点击后**不会自动翻转**，如需切换勾选状态请重新创建菜单或反映在按钮文字上。
- **关闭弹层 vs 释放资源**：临时收起弹层调用 `menu.Close()`（菜单可再次弹出）；页面销毁时调用 `menu.Dispose()` 清理底层窗口资源。
- **与队列右键菜单的区别**：`CreatePopupMenu` 仅用于插件自己页面里的按钮/控件；想扩展编码队列列表自带的右键菜单请用 [A.3 `host.ContextMenus`](#encoding-queue-context-menu)。

---

##### A.5.4 数据列表、多列表格与只读文本视图

<a id="recipes"></a>
<a id="listbox"></a>

###### ⑭ 单列选择列表 (`CreateListBox`)

当用户只需要从一列名称里单选一项（如预设名、分辨率档位）时，`CreateListBox` 比表格更简洁（实机外观见[图 A-7](#secondary-tabs) 下方 `输出选项` 卡片左侧的「尺寸」列表）：

```csharp
var section = ui.CreateSection("输出选项", new() { Surface = ExtSurfaceStyle.Subtle });

// 第 2 参数为 100% 缩放下的逻辑高度（默认 180）
var sizes = ui.CreateListBox(["保持原始尺寸", "1920 × 1080", "1280 × 720"], height: 115);
sizes.SelectedIndex = 0;

var picked = ui.CreateLabel($"当前尺寸：{sizes.SelectedItem}");
sizes.SelectedIndexChanged += (_, _) =>
    picked.Text = $"当前尺寸：{sizes.SelectedItem ?? "未选择"}";

section.AddEditor(sizes, new() { Caption = "尺寸" });
section.AddLabel(picked);
page.AddSection(section);

// 动态刷新数据时，SetItems 会按原文字自动重选第一个匹配项；找不到则变为 -1
// sizes.SetItems(["1920 × 1080", "3840 × 2160", "保持原始尺寸"]);
```

---

<a id="table"></a>
<a id="tables"></a>

###### ⑮ 多列表格 (`CreateTable`)

需要让用户同时对比多列属性（如文件名、编码格式、文件大小、状态）并支持单选/多选与双击操作时，使用 `CreateTable`。表格内置两种风格：
- **`ExtTableStyle.Default`（默认）**：圆角半透明底板，类似 3FUI 的「准备文件」页；
- **`ExtTableStyle.Flat`**：透明无圆角底板，类似「编码队列」页，适合已经放在 `Card` 里或全屏密集列表。

![浅色图片背景下两张表格对比：上方为圆角 Default 风格，下方为透明 Flat 风格，均选中了“正片.mkv”](images/plugin-ui/tables.png)

*图 A-15　`ExtTableStyle.Default`（上）与 `ExtTableStyle.Flat`（下）两种表格外观实机对比。*

**完全对应图 A-15 的代码**：

```csharp
var files = ui.CreateSection("文件和任务");

// 定义列：Width 为 100% 下的逻辑像素；最多允许 1 列设 Fill: true（此时 Width 为最小宽度，自动吃掉剩余空间）
ExtTableColumn[] columns = [
    new("文件名", Width: 150, Fill: true),
    new("格式",   Width: 120),
    new("大小",   Width: 100)
];

// 定义行：Key 必须唯一且非空；Cells 数量必须与列数一致
ExtTableRow[] rows = [
    new("intro", ["片头.mp4", "H.264", "28 MB"]),
    new("main",  ["正片.mkv", "AV1",   "1.2 GB"])
];

// 1. 圆角 Default 表格（支持多选）
var defaultTable = ui.CreateTable(columns, new()
{
    Style = ExtTableStyle.Default,
    Height = 160,
    MultiSelect = true
});
defaultTable.SetRows(rows);
defaultTable.SelectedKeys = ["main"]; // 按稳定 Key 选中；赋 [] 可清空选择

// 2. 透明 Flat 表格
var flatTable = ui.CreateTable(columns, new()
{
    Style = ExtTableStyle.Flat,
    Height = 160
});
flatTable.SetRows(rows);
flatTable.SelectedKeys = ["main"];

var status = ui.CreateLabel("选择文件或双击一行");
defaultTable.SelectionChanged += (_, _) =>
    status.Text = $"已选 {defaultTable.SelectedKeys.Count} 项：{string.Join("、", defaultTable.SelectedKeys)}";

defaultTable.RowDoubleClick += (_, e) =>
{
    // 双击行尾空白处时 e.ColumnIndex 可能为 -1，索引列前务必检查！
    string col = e.ColumnIndex >= 0 ? defaultTable.Columns[e.ColumnIndex].Title : "空白区";
    status.Text = $"双击了 {e.Row.Cells[0]}（列：{col}）";
};

files.AddEditor(defaultTable, new() { Caption = "Default" });
files.AddEditor(flatTable,    new() { Caption = "Flat" });
files.AddLabel(status);
page.AddSection(files);
```

- **按稳定 `Key` 保持选中**：调用 `SetRows(...)` 刷新数据时，只要原先选中的 `Key` 依然存在（即使行序变动），表格会自动保持选中该行，不会像传统索引列表那样错选到别的行。
- **输入约束**：表格只读；单选模式（`MultiSelect = false`）给 `SelectedKeys` 传多于 1 个键，或传入不存在的键都会抛 `ArgumentException`。

---

<a id="row-details"></a>

**进阶：单元格语义色 (`CellTones`)、跨列行内说明 (`Details`)、原位更新 (`UpdateRow`) 与右键定位 (`HitTest`)**

做任务列表或检测结果表时，经常需要把状态列标绿/标红、在行下方展示跨列耗时或输出详情、高频刷新单行进度而不打断用户选区，以及在用户右键某一行时精准知道点中了哪一行：

![实机效果：表格第一行“片头.mkv”保持选中，状态列为绿色“已完成”且下方带一行跨列灰色说明“预计 16 秒，输出 12 MB”；右键点击选区外的第二行“正片.mkv”后，底部进度环旁显示“点击了 正片.mkv”而原选区不变](images/plugin-ui/row-hit-ring.png)

*图 A-16　`CellTones`、`Details` 行内说明、`UpdateRow` 与右键 `HitTest`（搭配左下角旋转中的 `CreateProgressRing`）的实机效果。*

**完全对应图 A-16 的代码**（顺带演示了把 `HitTest` 与 `CreatePopupMenu.ShowAt` 组合做右键菜单的标准写法）：

```csharp
var table = ui.CreateTable(
    [new("文件", Fill: true), new("状态"), new("分数")],
    new() { MultiSelect = true });

var demoRow = new ExtTableRow("demo", ["片头.mkv", "已完成", "95.3"])
{
    // 1. 按 0 起列号覆盖语义色（第 1 列“状态”标为 Success 绿色）
    CellTones = new Dictionary<int, ExtControlTone> { [1] = ExtControlTone.Success },
    // 2. 跨列显示在行下方的纯文本附加说明（可多条）
    Details = [new("预计 16 秒，输出 12 MB", ExtControlTone.Secondary)]
};
table.SetRows([demoRow, new("waiting", ["正片.mkv", "等待", "—"])]);
table.SelectedKeys = ["demo"];

// 3. 按 Key 原位更新单行（不破坏当前选区、不触发 SelectionChanged，也不重建其他行）
//    提示：传入完整新行，省略 Details 即清除原行内说明；键不存在则抛 KeyNotFoundException
void ToggleDetails(bool showDetails) =>
    table.UpdateRow(showDetails ? demoRow : demoRow with { Details = null });

// 4. 右键命中查询（HitTest 接收表格客户区像素坐标，不需要乘 DPI）
var status = ui.CreateLabel("右键点击任务行查看文件名");
table.Control.MouseUp += (_, e) =>
{
    if (e.Button != MouseButtons.Right) return;
    // 点击行本体或下方的 Details 说明区都会返回该行；点表头或空白区返回 null，且绝不改变选区
    if (table.HitTest(e.Location) is not { } row) return;

    status.Text = $"点击了 {row.Cells[0]}";

    // 如需弹出自定义右键菜单，直接把同一坐标传给 menu.ShowAt(table, e.Location)：
    // 若菜单面向多选操作，可先判断 table.SelectedKeys.Contains(row.Key) 决定操作当前多选还是单行！
};
```

- **什么时候用 `SetRows`，什么时候用 `UpdateRow`？** 新增、删除或重排行时用 `SetRows`；单行状态/进度/说明刷新一律用 `UpdateRow`（高频进度请先去重或节流后再更新；更新前读出的 `table.Rows` 仍保持原有快照不变）。
- **非法参数校验**：`CellTones` 传入越界列号或非法枚举、或 `Details` 含 `null` 项会抛 `ArgumentException`，且失败前不污染已有行数据。

---

<a id="viewer"></a>
<a id="text-viewer"></a>

###### ⑯ 只读文本视图：纯文本 / 总览 / FFmpeg 命令行 / 日志 (`CreateTextViewer`)

`CreateTextViewer` 提供与 3FUI 原生参数总览、命令行模板、任务日志完全一致的只读可选取复制视图，内置 4 种预设样式 (`ExtTextViewerStyle`)：

![四种只读文本视图全家福：左上为 Plain 纯文本，右上为带行号和蓝绿紫分类着色的 Overview 参数总览，中间为 FFmpeg 语法高亮的 CommandLine，底部为实时高亮输出进度的 Log](images/plugin-ui/text-viewers.png)

*图 A-17　全部 4 种 `ExtTextViewerStyle` 实机效果对比。*

**完全对应图 A-17 的代码**（顺带演示了把两个 `TextViewer` 放进 `AddFieldGroup()` 并排显示的写法）：

```csharp
var section = ui.CreateSection("文本视图");

// 第一行：左边 Plain，右边 Overview 并排显示
var topRow = section.AddFieldGroup();

var plain = ui.CreateTextViewer(new()
{
    Style = ExtTextViewerStyle.Plain,
    PreferredLineCount = 3
});
plain.Text = "输入文件：片头.mp4\r\n使用当前预设";
topRow.AddField(plain, new() { Caption = "Plain", Width = ExtFieldWidth.Wide });

var overview = ui.CreateTextViewer(new()
{
    Style = ExtTextViewerStyle.Overview, // 默认自动开启 ShowLineNumbers = true
    PreferredLineCount = 3
});
// SetOverview 仅限 Overview 模式；中文冒号“：”前按分类着色（Video 蓝 / Audio 绿 / General 紫）
overview.SetOverview([
    new("编码标准：AV1", ExtOverviewCategory.Video),
    new("采样率：48000", ExtOverviewCategory.Audio),
    new("封装：Matroska")
]);
topRow.AddField(overview, new() { Caption = "Overview", Width = ExtFieldWidth.Fill });

// 第二行：CommandLine（复用宿主 FFmpeg 语法高亮器，替换 Text 后自动滚到开头）
var command = ui.CreateTextViewer(new()
{
    Style = ExtTextViewerStyle.CommandLine,
    PreferredLineCount = 2
});
command.Text = "ffmpeg -i input.mp4 -c:v libsvtav1 -crf 28 -c:a aac output.mkv";
section.AddEditor(command, new() { Caption = "CommandLine" });

// 第三行：Log（FFmpeg 输出语法高亮，AppendLine/AppendText 默认自动滚到底部）
var log = ui.CreateTextViewer(new()
{
    Style = ExtTextViewerStyle.Log,
    PreferredLineCount = 3
});
log.AppendLine("开始处理片头.mp4");
log.AppendLine("frame=  160 fps= 32 q=28.0 time=00:00:05.33 speed=1.06x");
log.AppendLine("已完成");
section.AddEditor(log, new() { Caption = "Log" });

page.AddSection(section);
```

**4 种样式特性对照表**：

| `ExtTextViewerStyle` | 行号默认 | 语法高亮 | 滚动默认行为 | 关键用法与注意 |
|---|---|---|---|---|
| `Plain` | 关 | 无 | 替换全文回顶部 | 适合多行静态结果、摘要报告，可复制 |
| `Overview` | **开** | 流分类着色 + 警告高亮 | `SetOverview` 回顶部 | **唯一支持 `SetOverview(...)` 的模式**；多行值仅首行标记名称；普通 `Text` 按 `General` 行处理 |
| `CommandLine` | 关 | FFmpeg 命令行高亮 | 替换 `Text` 回顶部 | 仅做本页展示；要修改实际编码命令请用 [模块 C](#declarative-arguments) |
| `Log` | 关 | FFmpeg 日志输出高亮 | 追加默认自动滚底 | 单行追加用 `AppendLine`（**禁止含 `\r`/`\n`**，走增量路径不拷贝整段）；多行用 `AppendText`；如果用户正在向上翻看历史日志，可传 `scrollToEnd: false` |

- 四种样式均可自定义 `PreferredLineCount`（1～100，默认 6）、`WordWrap`（默认 `true`）、`ShowLineNumbers`（`bool?` 可覆盖默认），并随时调用 `ScrollToTop()` / `ScrollToBottom()`。
- **区分职责**：`CreateTextViewer(Overview)` 只在**插件自己页面里**展示总览；想让参数出现在宿主自带的「参数总览」和「预设管理」右侧总览，请注册 [`host.PresetOverview.RegisterRowProvider`](#preset-overview)。

---

<a id="silent-restore"></a>

##### A.5.5 批量赋值与恢复预设：静默更新 (`SuppressValueNotifications`)

当你点击「恢复默认」一次性重置 4 个字段，或在 `StateRestored` 里把一份预设写回界面时，如果每个控件赋值都立刻触发 `TextChanged` / `SelectedIndexChanged` / `CheckedChanged`，就会导致**反复刷新**甚至把**刚恢复一半的旧值写回 `StateJson`**！

用 `SuppressValueNotifications()` 把批量赋值包起来即可完美解决：

```csharp
void ResetToDefaults()
{
    // 在 using 作用域内修改值，暂停所有子孙 SDK 主题编辑器的值变更事件
    using (page.SuppressValueNotifications())
    {
        title.Text = "夏日片段";
        include.Checked = true;
        purpose.SelectedValue = "review";
        format.SelectedIndex = -1;
    }
    // 退出作用域时不会补发被拦截的事件，因此最后手动统一刷新一次即可
    RefreshName();
}
```

**4 条使用规则**：
1. **粒度灵活且可嵌套**：`IExtPage`、`IExtTabList`、`IExtSection`、`IExtLayout`（横排/竖排/网格）和任意 `IExtEditor` 都实现了 `IExtValueNotificationScope`。只改单个分区或子布局时，局部静默即可，不必静默整页。
2. **禁止跨 `await` 持有**：请始终配合同步 `using (...)` 块在 UI 线程内完成赋值。
3. **不抑制非值事件与原生控件**：按钮 `Click`、`page.BackgroundChanged` 或你自己挂的原生 WinForms 控件事件不在静默范围内。
4. **下拉框延迟通知去重**：即使下拉框的底层索引事件在关闭动画后才到达，宿主也会按退出静默时的已确认文本/索引自动去重，不会误触发。

---

<a id="control-map"></a>

##### A.5.6 主题控件速查总表

###### 1. 插件调用与 3FUI 原生页面对照表

插件只需引用 Ext SDK，未来宿主主题或底层控件演进均由宿主统一适配：

| 插件调用 | 当前宿主底层 LakeUI 控件 | 在 3FUI 原生界面中长什么样（对照参考） |
|---|---|---|
| [`ui.CreatePage(...)`](#layout) | 名为 `ModernPanel1` 的 `ModernPanel` | 参数面板单页底板，带 20px 外边距、纵向滚动与[背景映射](#backdrop)（也支持 `SetLayout` 整页填充） |
| [`ui.CreateHorizontalLayout` / `CreateVerticalLayout` / `CreateGridLayout`](#box-layout) | 透明 `ModernPanel` + Ext 布局轨道引擎 | 居中三栏顶栏、权重分栏、自动换行和表格吃满剩余高度的自由工作台布局 |
| [`ui.CreateTabList()`](#secondary-tabs) | `ModernTabListControl` | 参数面板、设置、集成工具的左侧二级导航栏 |
| [`ui.CreateSection(...)`](#surfaces) | `ModernPanel` + `HtmlColorLabel` | 透明参数分区，或带圆角底板的卡片区 |
| [`ui.CreateTextBox(...)`](#textbox) | `ModernTextBox` | 「质量」的缓冲区框、「视频编码器」的 `-threads` 紫色前缀框（支持 `PrefixForeColor`/`ForeColor`/多行/只读） |
| [`ui.CreateComboBox(...)`](#control-prefix) | `ModernComboBox` | 「视频编码器」的橙色前缀下拉框、「流控制」的灰色提示下拉框（支持 `PrefixForeColor`/自由输入） |
| [`ui.CreateChoiceBox(...)`](#choice-box) | 增强 `ModernComboBox` | 同下拉框外观，增加蓝色分组标题、灰色禁用项、逐项提示、稳定业务值与 `PrefixForeColor` |
| [`ui.CreateCheckBox(...)`](#checkbox) | `ModernCheckBox` | `Default` 参考「保留创建时间」，`Master` 参考「动态模糊」总开关（支持主字/说明自定义色） |
| [`ui.CreateButton(...)`](#tones) | `ModernButton` | `Default` 参考「插入预制条目」，`Compact` 参考「添加文件」，`Toolbar` 参考编码队列「开始」 |
| [`ui.CreateLabel(...)`](#label) | `HtmlColorLabel` | 纯文本说明与居中标题，支持 `TextAlign`、`FontSizeInPoints`、语义色、自定义色与 `(i)` 图标 |
| [`ui.CreateSwitch(...)`](#monitor) | `BooleanSwitch` | 视频帧服务器中的 VapourSynth 滑动开关 |
| [`ui.CreateSlider(...)`](#monitor) | `ExcellentTrackBar` | 「平滑断层」带数值气泡的滑块 |
| [`ui.CreateProgressBar(...)`](#monitor) | `ExcellentProgressBar` | 调试播放器中的确定进度条 |
| [`ui.CreateProgressRing(...)`](#progress-ring) | `ProgressRing` | 耗时未知的旋转忙碌指示环（隐藏/禁用/最小化自动暂停） |
| [`ui.CreateListBox(...)`](#listbox) | `ModernListBox` | 「预设管理」中的单列预设列表 |
| [`ui.CreateTable(...)`](#tables) | `UltraDetailListView` | `Default` 参考「准备文件」圆角表格，`Flat` 参考「编码队列」透明表格（含 `CellTones`/`Details`/`UpdateRow`/`HitTest`） |
| [`ui.CreateTextViewer(...)`](#text-viewer) | 只读 `ModernTextBox` | 参数总览、命令行模板和任务实时日志 |
| [`ui.CreatePopupMenu(...)`](#menus) | `ModernContextMenu` | 输出文件设置的后缀菜单、质量页的预制条目多级菜单 |
| [`host.Backdrop.CreatePanel()`](#custom-background) | 名为 `ModernPanel1` 的 `ModernPanel` | 纯背景映射底板，内部布局与控件完全交由插件自管 |

<a id="control-options"></a>

###### 2. 工厂方法参数、属性与事件速查表

| 创建方法 | 主要配置选项 | 核心读写属性与方法 | 事件 |
|---|---|---|---|
| `CreatePage(options?)` | `AccessibleName` | `AddSection()`、`AddLayout()`、`SetLayout()`、`Mode`、`EffectiveMode`、`Color`、`SuppressValueNotifications()` | `BackgroundChanged` |
| `CreateTabList()` | 无 | `AddPage(title, page)`、`SelectedIndex`、`Mode`、`EffectiveMode`、`Color` | `SelectedIndexChanged`、`BackgroundChanged` |
| `CreateSection(title, options?)` | `Description`、`Help`、`ToolTip`、`Surface`、`SurfaceColor` | `AddEditor()`、`AddFieldGroup()`、`AddLabel()`、`AddAction()`、`AddLayout()`、`AddCustomControl()` | 无 |
| `CreateHorizontalLayout` / `CreateVerticalLayout` | `Spacing`(默认 10)、`Padding`、`Wrap`（仅横排） | `Add()`、`AddStretch()`、`AddSpacing()`、`Spacing`、`Padding`、`SuppressValueNotifications()` | 无 |
| `CreateGridLayout` | `Spacing`(默认 10)、`Padding` | `Add(item, row, col, rowSpan, colSpan, options)`、`SetColumnStretch()`、`SetRowStretch()` | 无 |
| `CreateProgressRing(diameter = 24)` | 逻辑直径 `>= 1` | `IsRunning`、`Diameter` | 无 |
| `CreateTextBox(options?)` | `PrefixText`、`PrefixForeColor`、`ForeColor`、`FontSizeInPoints`、`Placeholder`、`Multiline`、`ReadOnly`、`PreferredLineCount`(1~100) | `Text`、`PrefixText`、`PrefixForeColor`、`ForeColor`、`FontSizeInPoints`、`Placeholder`、`ReadOnly`、`Multiline` | `TextChanged` |
| `CreateComboBox(items, options?)` | `PrefixText`、`PrefixForeColor`、`Placeholder`、`Editable` | `Items`、`Text`、`PrefixText`、`PrefixForeColor`、`Placeholder`、`SelectedIndex`、`SelectedItem`、`SetItems()` | `TextChanged`、`SelectedIndexChanged` |
| `CreateChoiceBox(items, options?)` | `PrefixText`、`PrefixForeColor`、`Placeholder`（禁止 `Editable`）+ `ExtChoice`(`Text`/`Value`/`ToolTip`/`Enabled`/`IsHeader`) | `Choices`、`SelectedValue`、`SetChoices()`（及 `IExtComboBox` 成员） | `SelectedValueChanged`（推荐）、`TextChanged`、`SelectedIndexChanged` |
| `CreateCheckBox(text, options?)` | `Style`(`Default`/`Master`)、`Checked`、`Description`、`ForeColor`、`DescriptionForeColor`、`FontSizeInPoints` | `Text`、`Description`、`Checked`、`ForeColor`、`DescriptionForeColor`、`FontSizeInPoints` | `CheckedChanged` |
| `CreateButton(text, options?)` | `Style`(`Default`/`Compact`/`Toolbar`)、`Tone`、`ToolTip`、`ForeColor`、`FontSizeInPoints` | `Text`、`Style`、`Tone`、`ForeColor`、`FontSizeInPoints` | `Click` |
| `CreateLabel(text, options?)` | `Tone`、`ToolTip`、`TextAlign`、`ForeColor`、`FontSizeInPoints` | `Text`、`Tone`、`ToolTip`、`TextAlign`、`ForeColor`、`FontSizeInPoints` | 无 |
| `CreateSwitch(isChecked = false)` | 初始开关状态 | `Checked` | `CheckedChanged` |
| `CreateSlider(min = 0, max = 100, step = 1)` | 有限递增范围、`step >= 0.001` | `Minimum`、`Maximum`、`Value`(`double`) | `ValueChanged` |
| `CreateProgressBar(maximum = 100)` | `maximum >= 1` | `Maximum`、`Value`(`int`) | 无 |
| `CreateListBox(items, height = 180)` | 选项数组、逻辑高度 | `Items`、`SelectedIndex`、`SelectedItem`、`SetItems()` | `SelectedIndexChanged` |
| `CreateTable(columns, options?)` | `Style`(`Default`/`Flat`)、`Height`(默认 240)、`MultiSelect` | `Columns`、`Rows`、`SelectedKeys`、`SetRows()`、`UpdateRow()`、`HitTest()` | `SelectionChanged`、`RowDoubleClick` |
| `CreateTextViewer(options?)` | `Style`(`Plain`/`Overview`/`CommandLine`/`Log`)、`PreferredLineCount`(1~100)、`WordWrap`、`ShowLineNumbers`、`ForeColor`（仅 Plain）、`FontSizeInPoints` | `Text`、`ForeColor`（仅 Plain）、`FontSizeInPoints`、`SetOverview()`、`AppendText()`、`AppendLine()`、`ScrollToTop()`、`ScrollToBottom()` | 无 |
| `CreatePopupMenu(items)` | `ExtPopupMenuItem`(`Text`/`Execute`/`Children`/`Enabled`/`Checked`/`IsHeader`/`IsSeparator`) | `ShowBelow()`、`ShowAt()`、`Close()`、`Dispose()` | 通过项 `Execute` 回调 |

> SDK 源码契约：[`ControlFactoryContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/Controls/ControlFactoryContracts.cs) · [`ControlLayoutContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/Controls/ControlLayoutContracts.cs) · [`ControlAppearanceContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/Controls/ControlAppearanceContracts.cs) · [`ParameterPanelContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/ParameterPanel/ParameterPanelContracts.cs) · [`ControlSelectionContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/Controls/ControlSelectionContracts.cs) · [`ControlDisplayContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/Controls/ControlDisplayContracts.cs) · [`ControlNavigationContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/Controls/ControlNavigationContracts.cs) · [`BackdropContracts.cs`](../FFmpegFreeUI.Ext.PluginSdk/Controls/BackdropContracts.cs)。

---

<a id="backdrop"></a>
<a id="backdrop-layers"></a>

#### A.6 背景映射完全指南 (`host.Backdrop` 与 `IExtBackdropPanel`，v2.7 核心)

第一次接触 3FUI 背景映射时，最容易把**主题配色**、**页面底板背景**、**分区卡片底色**和**原生控件背景**混为一谈。先看下面这张四层关系图，5 秒理清全部概念：

```text
第 1 层：宿主全局主题与个性化背景（由用户在 3FUI 设置决定，插件绝不篡改）
   │      ├─ 深色 / 浅色主题 → 决定所有主题控件的文字、按钮、卡片自动配色
   │      └─ 支持者毛玻璃/壁纸（启用窗口样式=2 且毛玻璃模式>0）→ 提供可采样的 GPU 背景源
   ▼
第 2 层：页面 / 底板层（IExtBackdropPanel：CreatePage / CreateTabList / host.Backdrop.CreatePanel）
   │      ├─ Mode = Inherit（默认）：请求跟随宿主背景；宿主无图时自动回退到主题实色
   │      ├─ Mode = Solid：只关闭本页映射，使用 Color（Color.Empty 则用主题深/浅实色）
   │      └─ EffectiveMode：告诉你此刻“实际上”有没有映射成功！
   ▼
第 3 层：分区卡片层（CreateSection 的 Surface / SurfaceColor）
   │      └─ 在第 2 层底板之上叠加半透明圆角卡片（Transparent / Subtle / Card / Contrast / ARGB）
   ▼
第 4 层：控件与第三方 UI 边界
          ├─ SDK 主题控件：全部直接接入 GPU 采样链，自动透出底板和卡片
          └─ 原生 WinForms / 第三方自绘控件：自行绘制自己的区域（不透明区域会盖住底图）
```

**怎么选入口？**
- 使用主题控件搭页面：`ui.CreatePage()` 和 `ui.CreateTabList()` **本身就实现了 `IExtBackdropPanel`**，直接读写 `page.Mode` / `page.EffectiveMode` 即可；
- 保留现有 WinForms 或自定义布局，只想要一层会跟着壁纸变化的底板：单独检查 `host.Backdrop` 并调用 `backdrop.CreatePanel()`。

---

<a id="page-background"></a>
<a id="background-state"></a>

##### 场景 1：给主题页面添加「跟随宿主 / 仅本页纯色」开关

先看同一个页面的**三种真实运行状态**，请特别留意开关位置和提示文字的区别：

| ① 开启跟随 + 宿主已开图片背景 | ② 关闭跟随（仅本页切纯色） | ③ 开启跟随 + 宿主未开个性化（回退纯色） |
|---|---|---|
| ![开启跟随且宿主图片可用：卡片内外透出背景图，文字提示正在使用宿主背景](images/plugin-ui/mapping-on.png) | ![关闭跟随后：本页切为纯深色，卡片保留，宿主其他页面仍显示图片](images/plugin-ui/mapping-off.png) | ![宿主未启用个性化时：开关仍在开启位，文字说明已选择跟随、当前使用主题底色](images/plugin-ui/mapping-fallback.png) |

*图 A-18　`Mode`（用户意愿）与 `EffectiveMode`（真实生效结果）的三种状态实拍对比。*

**核心铁律（避免把用户开关写坏）**：
- **`Mode` 代表「用户的选择意愿」**：用 `page.Mode == ExtBackdropMode.Inherit` 初始化和保存开关状态。
- **`EffectiveMode` 代表「此刻实际生效的模式」**：只用于显示状态说明或调整前景对比度，**绝不要把 `EffectiveMode` 反向写回开关或持久化配置**！否则普通模式用户每次重开页面，开关都会被误判为“用户已关闭”。

| 当前真实场景 | `Mode` | `EffectiveMode` | 推荐给用户看的状态提示 |
|---|---|---|---|
| 刚在工厂里创建，宿主还未挂载 | `Inherit` | `Solid` | 已选择跟随，当前使用主题底色 |
| 选择跟随，但宿主未开个性化或无背景源 | `Inherit` | `Solid` | 已选择跟随，当前使用主题底色 |
| 选择跟随，宿主已启用支持者毛玻璃/图片背景 | `Inherit` | `Inherit` | 正在使用宿主背景 |
| 用户主动关闭本页映射 | `Solid` | `Solid` | 已选择纯色，仅本页生效 |

**完全对应图 A-18 的代码**（来自 [`PreviewPage.cs`](../Samples/FFmpegFreeUI.Ext.NamePreview/PreviewPage.cs)）：

```csharp
private static void AddBackgroundCard(IExtPluginControlFactory ui, IExtPage page)
{
    var card = ui.CreateSection("本页背景", new()
    {
        Surface = ExtSurfaceStyle.Card,
        ToolTip = "此开关只影响当前页面，不会修改 3FUI 全局个性化设置。"
    });

    // 开关初始值读 Mode（意愿），不要读 EffectiveMode！
    var follow = ui.CreateSwitch(page.Mode == ExtBackdropMode.Inherit);
    var status = ui.CreateLabel("");
    card.AddEditor(follow, new() { Caption = "跟随宿主" });
    card.AddLabel(status);
    page.AddSection(card);

    void RefreshStatus() => status.Text =
        page.Mode == ExtBackdropMode.Solid
            ? "已选择纯色，仅本页生效"
            : page.EffectiveMode == ExtBackdropMode.Inherit
                ? "正在使用宿主背景"
                : "已选择跟随，当前使用主题底色";

    // 宿主切换壁纸/主题/完成挂载时，会在 UI 线程触发 BackgroundChanged（不逐帧触发）
    page.BackgroundChanged += (_, _) => RefreshStatus();

    follow.CheckedChanged += (_, _) =>
    {
        page.Mode = follow.Checked ? ExtBackdropMode.Inherit : ExtBackdropMode.Solid;
        // 注意：若宿主本来就没开个性化，Inherit 和 Solid 实际都是同一实色，
        // 可能不触发 BackgroundChanged，所以改完 Mode 后务必手动刷新一次文字！
        RefreshStatus();
    };

    RefreshStatus(); // 订阅后先主动同步一次初值
}
```

> **为什么开启了 `Inherit` 却看不到图片？**
> 在当前版本宿主中，`EffectiveMode == Inherit` 需要同时满足：**本页 `Mode == Inherit` + 已挂载到宿主且取得有效背景来源 + 宿主已激活支持者功能 + 使用 LakeUI 窗口样式 + 已开启毛玻璃模式**。`Inherit` 只是“允许采样”，不会也不会越权替用户打开全局个性化。

---

##### 场景 2：二级导航 (`IExtTabList`) 与子页 (`IExtPage`) 的背景继承链

```text
宿主挂载点（主窗体 / 设置内容区）
   └── tabs (IExtTabList)           ← tabs.Mode 控制整个二级导航容器（含左侧二级侧栏）的底板
         ├── page1 (IExtPage)       ← page1.Mode = Inherit：采样 tabs 的底板
         └── page2 (IExtPage)       ← page2.Mode = Solid：只把 page2 单独设为纯色，不影响侧栏和 page1
```

想单独让某一子页使用纯色，只需设置该子页的 `page2.Mode = ExtBackdropMode.Solid`；想让整个插件（含二级侧栏）都改纯色，改 `tabs.Mode = ExtBackdropMode.Solid`。如果 `tabs.Mode` 已经是 `Solid`，子页即使设 `Inherit`，采样到的也是父容器的纯色。

---

<a id="custom-background"></a>

##### 场景 3：保留现有 WinForms 界面，单独接入宿主背景底板 (`host.Backdrop.CreatePanel()`)

如果你的插件已有复杂的 WinForms 布局、用户控件或第三方控件，不想全部用 `ControlFactory` 重写，只需单独检查 `host.Backdrop`（无需依赖 `host.ControlFactory`），把根容器换成 `backdrop.CreatePanel()`：

| 勾选「设置页跟随宿主背景」（上方原生条保持实色，下方透出图片） | 取消勾选（上方原生条不变，下方底板切为主题深色） |
|---|---|
| ![原生 WinForms 工具条使用系统实色，工具条下方区域透出宿主图片背景](images/plugin-ui/native-inherit.png) | ![取消跟随后，工具条下方底板切换为主题纯深色](images/plugin-ui/native-solid.png) |

*图 A-19　`host.Backdrop.CreatePanel()` 的实机对比。刻意保留一条浅灰 WinForms 原生工具条，直观展示原生控件与宿主 GPU 底板的绘制边界。*

**完全对应图 A-19 的代码**（来自 [`SettingsPage.cs`](../Samples/FFmpegFreeUI.Ext.NamePreview/SettingsPage.cs)）：

```csharp
// 在 Register(host) 中独立判断 host.Backdrop
if (host.Backdrop is { } backdrop)
{
    host.PluginSettings.RegisterPage(new ExtPluginSettingsPageExtension(
        _ => CreateWinFormsBackdropPage(backdrop)));
}

private static Control CreateWinFormsBackdropPage(IExtPluginBackdropService backdrop)
{
    var panel = backdrop.CreatePanel();

    // 原生 WinForms 工具条显式使用不透明背景色；工具条下方的留白自然露出宿主背景底板
    var bar = new FlowLayoutPanel
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        WrapContents = true,
        Padding = new Padding(12),
        BackColor = SystemColors.Control,
        ForeColor = SystemColors.ControlText
    };
    var follow = new CheckBox
    {
        Text = "设置页跟随宿主背景",
        AutoSize = true,
        Checked = panel.Mode == ExtBackdropMode.Inherit
    };
    var state = new Label { AutoSize = true, Margin = new Padding(12, 4, 0, 4) };
    bar.Controls.Add(follow);
    bar.Controls.Add(state);
    panel.Control.Controls.Add(bar);

    void RefreshStatus() => state.Text = panel.EffectiveMode == ExtBackdropMode.Inherit
        ? "下方使用宿主背景"
        : "下方使用主题底色";

    panel.BackgroundChanged += (_, _) => RefreshStatus();
    follow.CheckedChanged += (_, _) =>
    {
        panel.Mode = follow.Checked ? ExtBackdropMode.Inherit : ExtBackdropMode.Solid;
        RefreshStatus();
    };

    RefreshStatus();
    return panel.Control;
}
```

---

##### 场景 4：页面实色 `panel.Color` vs 分区半透明 `section.SurfaceColor`

```csharp
// A. 给整页切到自定义实色（注意：自定义颜色必须完全不透明，Alpha 必须等于 255！）
page.Color = System.Drawing.Color.FromArgb(52, 79, 110);
page.Mode = ExtBackdropMode.Solid;

// 恢复跟随宿主背景与默认主题回退色：
page.Color = System.Drawing.Color.Empty;
page.Mode = ExtBackdropMode.Inherit;
```

| 属性 | 允许的颜色值 | 生效范围与行为 |
|---|---|---|
| `IExtBackdropPanel.Color` | `Color.Empty`（跟随主题深 `#181818` / 浅 `White`）或 **`Alpha == 255` 的不透明色**（半透明或 `Color.Transparent` 会抛 `ArgumentException`） | 仅在本页处于 `Solid` 或回退实色时显示；映射生效时只作为备用回退色。用自定义实色时请自行确认深浅主题前景对比度。 |
| `ExtSectionOptions.SurfaceColor` | 任意 ARGB（半透明如 `FromArgb(40, 78, 141, 208)`）；优先级高于 `Surface` | 仅作用于当前圆角卡片分区，以深色为基准自动参与浅色映射；Alpha 为 `0` 时按全透明无内边距布局。 |

---

<a id="third-party"></a>

##### 场景 5：混排第三方/原生控件 (`AddCustomControl`) 与黑块排错

在主题分区里嵌入一个已有的 WinForms 图表、自定义画布或第三方控件时，用 `section.AddCustomControl(view, preferredHeight)`：

```csharp
var section = ui.CreateSection("自定义波形视图", new() { Surface = ExtSurfaceStyle.Card });
var customChart = new MyWaveformControl { BackColor = Color.FromArgb(32, 32, 32) };
// 传入未挂载的新控件；preferredHeight 为 100% 下的逻辑高度（省略时取首选高度），横向自动铺满
section.AddCustomControl(customChart, preferredHeight: 180);
page.AddSection(section);
```

| 你的现有界面形态 | 推荐接入方式 | 哪里能透出宿主壁纸 |
|---|---|---|
| 单个原生图表 / 波形 / 自定义控件 | `section.AddCustomControl(view, preferredHeight: 180)` | 该控件独占一行使用自己的实色，外层分区与页面正常透图 |
| 现有完整 WinForms 表单 / 工具条 | 放入 `backdrop.CreatePanel().Control` | 未被不透明子控件盖住的留白区透图（见[图 A-19](#custom-background)）；若子控件 `Dock = Fill` 且全不透明则会盖住全部底图 |
| 已直接引用 LakeUI 5.608 | 保持 `ModernPanel1` + `BackgroundSource` 链 | 按 GPU 采样链透图，见下一节 [A.7](#lakeui5-rendering) |

> **黑块、残影与挂载报错速查**：
> 1. **禁止用透明的原生 WinForms `Panel` / `FlowLayoutPanel` / `TableLayoutPanel` / `UserControl` 包裹主题控件**：WinForms 的 `BackColor = Transparent` 触发的是 GDI `WM_PAINT`，无法为独立 HWND 的 GPU 子控件传递背景，宿主会在挂载时直接抛出 `InvalidOperationException`！去掉中间容器，直接用 `CreatePage` / `CreateSection` / `Backdrop.CreatePanel` 即可。
> 2. 不要把工厂返回的 `editor.Control`、顶层 `Form` 或已有父控件的对象传给 `AddCustomControl`。
> 3. `host.Backdrop` 不提供跨进程窗口透明合成、原始壁纸像素读取或外部渲染器透明混合。

---

<a id="lakeui5-rendering"></a>

#### A.7 直接使用 LakeUI 5.608 的 GPU 合成规则（高级）

**仅使用 Ext SDK 主题控件或 `host.Backdrop` 的插件可直接跳过本节**——宿主已经帮你处理好了 `ModernPanel1` 与 `BackgroundSource` 链。本节仅面向需要直接手写 LakeUI 5 控件的高级插件或历史插件：

- **普通 WinForms 插件（最稳妥、零 LakeUI 依赖）**：为页面、容器、工具栏控件和标签设置明确的不透明背景色。
- **直接引用 LakeUI 5.608 的插件**：将目标框架设为 `net11.0-windows10.0.17763.0`，添加与宿主一致的**仅编译期**引用（禁止向 `Plugin\` 复制 `LakeUI.dll`）：
  ```xml
  <PackageReference Include="LakeUI"
                    Version="[5.608.0]"
                    PrivateAssets="all"
                    ExcludeAssets="runtime" />
  ```
- **GPU 合成约束**（LakeUI 5 每个 GPU 控件拥有独立 HWND/swap-chain；原生 WinForms `BackColor=Transparent` 触发父级 GDI/`WM_PAINT` 会与 GPU 帧冲突产生黑块、重影或滚动拖影）：
  1. 整页或设置页以精确名为 `ModernPanel1`、`DockStyle.Fill` 的 `LakeUI.ModernPanel` 作为根底板；动态插入原生参数页的一组控件同样以一个 `ModernPanel` 作为组 GPU 根。
  2. 组根的 `BackgroundSource` 指向宿主底板，组内 LakeUI 控件（透明文字用 `HtmlColorLabel`）的 `BackgroundSource` 再指向该组根。
  3. **禁止**在 LakeUI 控件与 GPU 根之间夹入透明的原生 `Panel`/`FlowLayoutPanel`/`TableLayoutPanel`/`UserControl`/`Label`。LakeUI 5.608 按逻辑单位布局，不要再手动乘 DPI；与原生控件或像素列宽混用时，通过 `DeviceLayout` 访问设备像素，按需用 `D3D_D2DInterop.GetCurrentDpiScale(control)` 获取含应用缩放的真实比例。
  4. **禁止**用延时、`Timer`、循环 `Invalidate` 或反复切换 `Visible` 掩盖旧帧。
  5. 首次打开复杂页面 0～50 ms 内的首帧绘制不直接判为缺陷；`ModernComboBox` 关闭动画默认约 300 ms，`SelectedIndexChanged` 在动画结束后到达。
  6. 双模式参考工程见 [LakeUI 背景测试插件](../Samples/FFmpegFreeUI.Ext.BackgroundTest/README.md)；验证时务必在真实 FFmpegFreeUI 中同时测试开启与关闭个性化背景，检查 DX11/DX12、缩放、滚动与最小化恢复。

---

<a id="module-b-parameters"></a>

### 模块 B：参数面板扩展、预设状态与统一预设总览

> **何时阅读**：需要在宿主原生参数页里插入插件参数控件、读写原生参数控件、给质量下拉框加安全选项、把插件数据随 v6 预设保存，或在参数面板、预设管理、队列参数查看等全部总览中展示插件私有参数。
> **核心接口**：`host.Ui`、`host.PresetOverview`、`host.ParameterPanel`、`ExtPluginControlAccess`。

<a id="preset-overview"></a>
<a id="preset"></a>

#### B.1 实战闭环：把主题分区嵌入原生质量页、随预设保存并在总览显示

下面用配套工程的 [`PresetNote.cs`](../Samples/FFmpegFreeUI.Ext.NamePreview/PresetNote.cs) 演示完整的数据流：在「视频参数 → 质量」插入一个 `Subtle` 主题分区「用途备注」，严格区分**当前输入草稿**、**已应用到面板的状态 (`StateJson`)** 以及**预设管理里正在预览的其他预设 (`PluginStateJson`)**。

##### 1. 界面状态与跨预设总览实拍

| 输入草稿（尚未应用：主按钮亮起，提醒切预设会丢草稿） | 点击「应用备注」后（按钮变暗，提醒保存预设落盘） |
|---|---|
| ![编辑后应用备注按钮亮起，下方提示有未应用的修改](images/plugin-ui/note-before.png) | ![应用后按钮禁用变暗，提示保存预设后会在参数总览显示](images/plugin-ui/note-after.png) |

| 在「预设管理」单击「01 审片」（只预览，不加载） | 在「预设管理」单击「02 归档」（实时切换到另一份预设的备注） |
|---|---|
| ![选中 01 审片，右侧总览显示用途备注：客户审片](images/plugin-ui/preset-review.png) | ![选中 02 归档，右侧总览显示用途备注：内部归档](images/plugin-ui/preset-archive.png) |

*图 B-1　在原生质量页插入主题分区（上），并在预设管理中单击不同预设实时展示对应私有总览行（下）。*

##### 2. 注册原生质量页插入区 + 预设总览行提供器

```csharp
// 1. 插入到「视频参数 → 质量」的全局质量控制下方（直接返回 section.Control，不要包 CreatePage）
host.Ui.Register(new ExtPluginUiExtension(
    id: "note",
    anchorId: ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityAfterGlobal,
    createControl: context => CreateNoteSection(ui, context)));

// 2. 注册统一总览行提供器：参数面板总览、预设管理总览、队列参数查看全部复用它
// 注意：回调必须只读本次传入的 context.PluginStateJson，绝不能读当前界面文本框！
host.PresetOverview.RegisterRowProvider(new ExtPluginPresetOverviewRowProvider(
    id: "note-row",
    callback: context =>
    {
        var value = ReadNote(context.PluginStateJson);
        if (value.Length > 0)
            context.Rows.Add(new ExtPluginPresetOverviewRow($"用途备注：{value}"));
    }));
```

<a id="write-note"></a>
<a id="restore-note"></a>

##### 3. 保留同插件其他 JSON 键写入 + 加载预设时静默恢复

| 数据来源 | 所在上下文 | 说明 |
|---|---|---|
| `note.Text` | 界面控件 | 用户正在编辑的草稿，未必已应用 |
| `context.StateJson` | `IExtPluginUiContext` / `IExtPluginPageContext` | 当前参数面板里本插件的隔离 JSON（存在 v6 预设 `插件扩展数据[PluginId]`） |
| `context.PluginStateJson` | `PresetOverview` / `Commands` 提供器 | 宿主从**本次预设快照**提取并规范化后的本插件 JSON（缺失或损坏时为 `{}`） |
| `context.PresetJson` | 总览 / 命令 / 管线上下文 | 当前完整 v6 预设快照（只读或管线内可安全修改） |

```csharp
private static JsonObject? ReadObject(string json)
{
    try { return JsonNode.Parse(json) as JsonObject; }
    catch (JsonException) { return null; }
}

private static string ReadNote(string json) =>
    ReadObject(json)?["note"] is JsonValue v && v.TryGetValue<string>(out var s)
        ? s.Trim() : "";

private static Control CreateNoteSection(IExtPluginControlFactory ui, IExtPluginUiContext context)
{
    var section = ui.CreateSection("用途备注", new() { Surface = ExtSurfaceStyle.Subtle });
    var note = ui.CreateTextBox(new() { Placeholder = "例如，客户审片" });
    var apply = ui.CreateButton("应用备注", new() { Tone = ExtControlTone.Primary });
    section.AddEditor(note).AddTrailingAction(apply);

    var message = ui.CreateLabel("");
    section.AddLabel(message);

    // 路径 A：初始化或切换加载预设 -> 在静默范围内赋回控件，防止触发 TextChanged 误判为草稿
    void Restore()
    {
        using (section.SuppressValueNotifications())
            note.Text = ReadNote(context.StateJson);
        apply.Enabled = false;
        message.Text = "应用后再保存预设，备注会出现在参数总览中。";
    }

    // 路径 B：用户手动编辑 -> 标为未应用草稿
    note.TextChanged += (_, _) =>
    {
        apply.Enabled = true;
        message.Text = "有未应用的修改，切换预设会丢失。";
    };

    // 路径 C：点击应用 -> 先读最新 StateJson 再增量改写 "note"，保留同一插件其他页面写入的键
    apply.Click += (_, _) =>
    {
        var data = ReadObject(context.StateJson);
        if (data is null)
        {
            message.Text = "状态不是 JSON 对象，已保留原数据。";
            return;
        }
        var text = note.Text.Trim();
        if (text.Length == 0) data.Remove("note");
        else data["note"] = text;

        context.StateJson = data.ToJsonString();
        context.RequestParameterRefresh(); // 通知宿主刷新参数总览与命令预览
        Restore();
    };

    EventHandler onRestore = (_, _) => Restore();
    context.StateRestored += onRestore;
    section.Control.Disposed += (_, _) => context.StateRestored -= onRestore;
    Restore();

    return section.Control; // 直接交给宿主插入槽，切勿手动操作 context.ContainerControl
}
```

##### 4. 多行总览的排序、警告级别与异常隔离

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

- 每个 `ExtPluginPresetOverviewRow` 占一行（换行压为空格，空文本忽略）；`Level` 支持 `Normal`、`Warning`、`Error`。
- 跨插件按**插件管理全局顺序 → 提供器 `Order` → `PluginId` → `ProviderId`** 排列；回调须同步、轻量、无副作用；单插件抛异常时宿主自动隔离并追加一条错误级别行。

---

<a id="parameter-panel-catalog"></a>

#### B.2 参数面板目录、插入位置与原生控件访问

`host.ParameterPanel` 暴露全部参数页与原生控件描述符：
- `AvailablePages`：`PageId`、`DisplayName`、`TopAnchorId`、`BottomAnchorId`；
- `AvailableControls`：`ControlId`、`PageId`、`ControlPath`、`ControlName`、`ControlTypeName`、`AnchorId`、`ResourceId`、`ValuePropertyName`。

ID 规则由 `ExtFFmpegFreeUIParameterPanelIds` 定义；**始终枚举目录并使用描述符自带的 `AnchorId` 与 `ResourceId`**，不要手拼控件路径或搜索中文名。

**参数页内怎么挑位置**：

| 我想在原生参数页做什么 | 推荐做法 |
|---|---|
| 在目录中的任意参数页顶部/底部加一块插件设置 | 用 `AvailablePages` 的 `TopAnchorId` / `BottomAnchorId`（视频质量页另保留 [B.3 传统锚点](#safe-choice-extension)），返回 `section.Control` 或 `layout.Control` |
| 在原生参数控件旁或整组上下加控件 | 用 `host.ParameterInsertions.GetPositions` 查询，再用 `RegisterControl` 注册 |
| 在插件自己的输入框左右加按钮 | 用 `section.AddEditor(note)` 返回的 `IExtField` 调用 `AddLeadingAction` / `AddTrailingAction`，窄窗自动折行 |
| 读写、监听或独占替换某个原生控件 | 按 `AvailableControls` 的 `AnchorId` 装饰（返回 `null`），或配 `ReplaceAnchor` + `Exclusive` 租约替换 |

<a id="parameter-insertions"></a>

##### B.2.1 在原生参数行左右或整组上下插入控件 (`host.ParameterInsertions`，v2.7 新增)

以前要在原生参数页加控件，只能插在整页顶部/底部或质量页的 3 个固定插槽；从 v2.7 起，通过 `host.ParameterInsertions` 可以直接把主题按钮、下拉框、只读输入框等精准插到**原生参数控件的左侧/右侧**，或者**配对参数组的整组上方/下方**——不改动原控件的父容器、值、事件或预设行为，且窄窗自动折到组下方、拉宽后自动归位！

```text
四种相对位置示意图（单行原生行 vs 跨两行配对参数组）：

  [ Above ]  ← 整组上方（避开对齐的标题行）
┌──────────────────────────────────────────────────────────┐
│  [ Left ]   [  原生目标控件  ]   [ Right ]               │ ← 宽时同行；放不下时 Left/Right 按序移到 Below
└──────────────────────────────────────────────────────────┘
  [ Below ]  ← 整组下方（避开对齐的说明行；也是左右放不下时的自动折行区）
```

###### 实景 1：在单行原生控件左右同行插入 (`Left` + `Right`)

![实机效果：解码设置页原生“CPU 解码线程数”输入框左侧插入“快捷值 8”下拉框，右侧插入“填入”按钮](images/plugin-ui/decoder-insertions.png)

*图 B-2　「解码设置 → CPU 解码线程数」原生行左右插入的实机效果（来自 [`Samples/FFmpegFreeUI.Ext.ParameterInsertions`](../Samples/FFmpegFreeUI.Ext.ParameterInsertions/Plugin.cs)）。*

**完全对应图 B-2 的代码**（包含 `Find` 唯一目标与方向探测、按 `SurfaceId` 隔离多实例面板、`Cleanup` 清理和 `AnchorControl.Enabled` 守卫）：

```csharp
if (host.ParameterInsertions is not { } slots || host.ControlFactory is not { } ui) return;

// 1. 通用辅助：从控件目录按 PageId + ControlName 查唯一目标，并用 GetPositions 确认支持所需方向
string? FindTarget(string pageId, string controlName, ExtParameterPosition required)
{
    var matches = host.ParameterPanel.AvailableControls
        .Where(c => c.PageId == pageId && c.ControlName == controlName).ToArray();
    if (matches.Length == 1 && slots.GetPositions(matches[0].AnchorId).HasFlag(required))
        return matches[0].AnchorId;
    return null;
}

// 2. 在「解码设置」CPU 解码线程数左右分别插入下拉框（150 逻辑像素）和按钮（80 逻辑像素）
if (FindTarget("decoder", "MTB_CPU解码线程数", ExtParameterPosition.Left | ExtParameterPosition.Right) is { } threadsId)
{
    var choices = new Dictionary<string, IExtComboBox>(); // 按 SurfaceId 隔离同时打开的多个面板

    slots.RegisterControl(new ExtPluginUiExtension("thread-values", threadsId, ctx =>
    {
        var menu = ui.CreateComboBox(["自动", "1", "2", "4", "8", "16"], new() { PrefixText = "快捷值" });
        menu.Text = "8";
        choices[ctx.SurfaceId] = menu;
        return menu.Control;
    }) { Cleanup = ctx => choices.Remove(ctx.SurfaceId) }, ExtParameterPosition.Left, preferredWidth: 150);

    slots.RegisterControl(new ExtPluginUiExtension("apply-threads", threadsId, ctx =>
    {
        var button = ui.CreateButton("填入", new() { ToolTip = "填入所选线程数，选择“自动”将清空原生框。" });
        button.Click += (_, _) =>
        {
            // 注意：禁用原生控件不会自动禁用插件按钮，写回前务必检查 AnchorControl.Enabled！
            if (ctx.AnchorControl.Enabled && choices.TryGetValue(ctx.SurfaceId, out var menu))
                ctx.AnchorControl.Text = menu.Text == "自动" ? "" : menu.Text;
        };
        return button.Control;
    }), ExtParameterPosition.Right, preferredWidth: 80);
}
```

###### 实景 2：在配对参数组整组上下插入 (`Above` + `Below`)

像「剪辑区间 → 入点/出点」「视频质量 → 比特率」「流控制 → 字幕」这类**标题行和输入行分在两行严格对齐**的原生组，宿主只开放 `Above | Below`，避免左右插入把标题与输入框拆散：

![实机效果：剪辑区间页中“时长单位”下拉框插在入点/出点标题行上方，只读“区间时长”文本框插在两个输入框下方](images/plugin-ui/trim-insertions.png)

*图 B-3　「剪辑区间 → 时间点」整组上方与下方插入的实机效果（实时计算两个原生时间框之差，不改写入点/出点）。*

**完全对应图 B-3 的代码**（跨两个插入工厂绑定同一组原生字段并统一在 `Cleanup` 解绑）：

```csharp
if (FindTarget("trim", "MTB_入点", ExtParameterPosition.Above) is { } startId &&
    FindTarget("trim", "MTB_出点", ExtParameterPosition.Below) is { } endId)
{
    var pairs = new Dictionary<string, (Control? Start, Control? End, IExtComboBox? Unit, IExtTextBox? Result, EventHandler? Handler)>();

    void Refresh(string surfaceId)
    {
        if (!pairs.TryGetValue(surfaceId, out var s) || s.Start is null || s.End is null || s.Unit is null || s.Result is null) return;
        s.Result.Text = $"{s.Start.Text.Trim()} → {s.End.Text.Trim()}（单位：{s.Unit.Text}）";
    }

    void Detach(IExtPluginUiContext ctx)
    {
        if (!pairs.Remove(ctx.SurfaceId, out var s) || s.Handler is null) return;
        if (s.Start is not null) s.Start.TextChanged -= s.Handler;
        if (s.End is not null) s.End.TextChanged -= s.Handler;
        if (s.Unit is not null) s.Unit.TextChanged -= s.Handler;
    }

    slots.RegisterControl(new ExtPluginUiExtension("duration-unit", startId, ctx =>
    {
        var unit = ui.CreateComboBox(["时分秒", "秒", "毫秒"], new() { PrefixText = "时长单位" });
        unit.SelectedIndex = 0;
        var s = pairs.TryGetValue(ctx.SurfaceId, out var cur) ? cur : default;
        s.Handler ??= (_, _) => Refresh(ctx.SurfaceId);
        s.Start = ctx.AnchorControl;
        s.Unit = unit;
        pairs[ctx.SurfaceId] = s;
        unit.TextChanged += s.Handler;
        ctx.AnchorControl.TextChanged += s.Handler;
        Refresh(ctx.SurfaceId);
        return unit.Control;
    }) { Cleanup = Detach }, ExtParameterPosition.Above, preferredWidth: 200);

    slots.RegisterControl(new ExtPluginUiExtension("duration-result", endId, ctx =>
    {
        var result = ui.CreateTextBox(new() { PrefixText = "区间时长", ReadOnly = true });
        var s = pairs.TryGetValue(ctx.SurfaceId, out var cur) ? cur : default;
        s.Handler ??= (_, _) => Refresh(ctx.SurfaceId);
        s.End = ctx.AnchorControl;
        s.Result = result;
        pairs[ctx.SurfaceId] = s;
        ctx.AnchorControl.TextChanged += s.Handler;
        Refresh(ctx.SurfaceId);
        return result.Control;
    }) { Cleanup = Detach }, ExtParameterPosition.Below, preferredWidth: 310);
}
```

> 完整的时分秒/毫秒精确解析算法见 [`ClipRange.cs`](../Samples/FFmpegFreeUI.Ext.ParameterInsertions/ClipRange.cs) 与 [`Plugin.cs`](../Samples/FFmpegFreeUI.Ext.ParameterInsertions/Plugin.cs)。

###### 实景 3：使用质量页传统常量 + 旧宿主回退写法

除了通过 `AvailableControls` 查找任意页控件，还可以直接对质量页常量 `ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityValue` 查询方向（[`ThemedControlsPlugin.cs`](../Samples/FFmpegFreeUI.Ext.ThemedControls/ThemedControlsPlugin.cs) 正是用此模式优先把「预览当前参数」放在原生质量值右侧，旧宿主不支持时回退到插件自有字段的 `AddTrailingAction`）：

```csharp
const string qualityValueId = ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityValue;
bool canPlaceBesideValue = host.ParameterInsertions is { } slots &&
                           slots.GetPositions(qualityValueId).HasFlag(ExtParameterPosition.Right);
if (canPlaceBesideValue)
{
    host.ParameterInsertions!.RegisterControl(new ExtPluginUiExtension(
        "quality-inspect", qualityValueId, context =>
        {
            var button = ui.CreateButton("检查参数");
            button.Click += (_, _) =>
            {
                var json = context.GetParameterPanel()!.CapturePresetJson();
                host.Log(ExtPluginLogLevel.Information, $"未保存的预设共 {json.Length} 个字符");
            };
            return button.Control;
        }) { Order = 100 }, ExtParameterPosition.Right, preferredWidth: 110);
}
```

###### 开放范围与 5 条核心规则

| `GetPositions(anchorId)` 返回 | 宿主布局规则与典型页面 |
|---|---|
| `Left \| Right \| Above \| Below` | 常规单行原生控件（按钮、下拉框、文本框、复选框、开关、滑块，如 `MTB_质量值`、`MTB_CPU解码线程数`、`MB_变更名称`）。宽时左右同行，放不下时同方向后续项一起按顺序折到组下方，拉宽自动恢复且保留状态。 |
| `Above \| Below` | 跨两行配对的标题/输入组（质量页比特率、剪辑区间入出点、流控制字幕）及滑块复选框复合单元（色彩、响度）。只在整组上下另起一行，不拆散原对齐。 |
| `None` | 不支持相对插入（应跳过或改用页面顶/底部插槽）：独立弹窗（如动态模糊）、列表内部、预设管理手动三栏、主动等分高度的多行编辑区（如进阶质量控制参数）。开放的一级与内嵌页共 17 个：`presets`、`prepare-files`、`output`、`decoder`、`video-encoder`、`video-frame`、`video-quality`、`color`、`frame-server`、`audio`、`trim`、`filter-order`、`stream-control`、`custom-full`、`metadata`、`chapters`、`attachments`。 |

1. **查询可组合，注册单方向**：`GetPositions` 返回 `[Flags]` 组合，可一次用 `HasFlag` 检查多个方向；但 `RegisterControl` 的 `position` **一次只能传单个受支持的方向**（传组合或 `None` 抛 `ArgumentOutOfRangeException`，传目标不支持的方向抛 `NotSupportedException`）。
2. **与 `host.Ui.Register` 共用 ID，工厂不可返回 `null`**：扩展必须使用 `Default` 模式且返回未挂载的新控件（返回 `null` 抛 `InvalidOperationException`），`ctx.ContainerControl` 为 `null`，不要手动修改父容器或 `Dock`。
3. **逻辑宽度与排序**：`preferredWidth` 单位为 100% 逻辑像素（`0` 为自动测量，范围 `0..65535`，勿再乘 DPI）；同目标同方向按 `Order → PluginId → Id` 排列；若遇旧插件以 `Dock = None` 手动坐标覆盖该原生行，宿主会自动将新增项移至组下方避让。
4. **隐藏跟随，禁用独立**：原生目标隐藏时插件扩展自动跟随隐藏；插件把自身控件设 `Visible = false` 会自动让出同行宽度；但**原生目标禁用不会自动禁用插件按钮**，点击操作原生控件前请自行判断 `ctx.AnchorControl.Enabled`。
5. **自动共享租约与版本兼容**：注册时自动为目标声明 `OrderedTransform` 租约（留空 `ResourceId` 即可），允许多插件共享插入，但与另一插件对该控件的 `Exclusive` 独占替换互斥拦截。需要配套的新版 v2.7 主程序、PluginHost 与 SDK；跨版本兼容请按 [2.3 节](#first) 隔离新类型，服务为空或无所需方向时优雅回退。

**1）在任意参数页顶部或底部插入主题分区（或原生控件）：**

```csharp
var audioPage = host.ParameterPanel.AvailablePages.FirstOrDefault(x => x.PageId == "audio");
if (audioPage is not null && host.ControlFactory is { } ui)
{
    _registrations.Add(host.Ui.Register(new ExtPluginUiExtension(
        "my-audio-options", audioPage.TopAnchorId, _ =>
        {
            var section = ui.CreateSection("音频插件扩展");
            section.AddEditor(ui.CreateCheckBox("启用响度标准化"));
            return section.Control;
        })));
}
```

**2）装饰/读写任意原生控件，并在 `Cleanup` 中完整还原：**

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
            return null; // 装饰型锚点必须返回 null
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

**3）无 LakeUI 读写原生控件属性 (`ExtPluginControlAccess`)**：在 UI 线程调用 `TryGetValue` / `TrySetValue`（按控件默认语义属性）或 `TryGetProperty` / `TrySetProperty`（读写 `Text`/`Checked`/`Value`/`Enabled`/`Visible` 等公开属性）；改动会影响预设捕获时记得调用 `context.RequestParameterRefresh()`。

---

<a id="safe-choice-extension"></a>

#### B.3 安全下拉选项 (`RegisterChoice`) 与质量页锚点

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

- `choiceId` 须全局唯一且发布后保持稳定；`nativeFallbackChoiceId` 取自 `ExtFFmpegFreeUIUiChoices`（`None`/`Crf`/`Vbr`/`Cqp`/`Cbr`/`Tpe`）；禁止直接修改原生下拉框 `Items` 或持久化 `SelectedIndex`。
- 6 个 v2.2 传统锚点（`ExtFFmpegFreeUIUiAnchors`，均位于「视频参数 → 质量」）：`ParametersVideoQualityMode`（装饰）、`ParametersVideoQualityParameterName`（装饰）、`ParametersVideoQualityValue`（装饰）、`ParametersVideoQualityAfterGlobal`（插入）、`ParametersVideoQualityBeforeAdvanced`（插入）、`ParametersVideoQualityPageBottom`（插入）。

---

<a id="parameter-subpage"></a>

#### B.4 即时未保存预设快照与可往返临时子页 (`GetParameterPanel()`，v2.7 新增)

当用户在参数面板里刚改完一堆参数、**还没有保存成预设**，而你的插件希望立即读取这一刻的完整参数（例如做编码预测、参数诊断、一键试算），或者需要在参数面板内部临时钻取一个整页工具（**不想多占一个左侧导航入口**，点「← 返回」能无缝回到原参数页并保留现场）时，使用扩展方法 `context.GetParameterPanel()`：

![实机效果：在视频参数质量页的插件自有“质量备注”框右侧挂接“预览当前参数”按钮，点击后即用临时子页展示当前未保存的完整参数 JSON](images/plugin-ui/parameter-preview.png)

*图 B-4　图中展示插件自有字段 `field.AddTrailingAction(...)` 挂接「预览当前参数」的效果；最新版主题控件示例会优先通过 [`host.ParameterInsertions`](#parameter-insertions) 将按钮插到原生质量值右侧，不支持时自动回退到图中位置。两者都用 `CreateSubPage()` 打开临时子页。*

**导航栈工作方式（保留页面与任务现场）**：

```text
参数面板原界面 (ModernTabListControl1)
   │  detail.Show()  ← 首次 Show 才执行工厂创建控件，自动接入面板背景映射
   ▼
临时子页 1 (IExtParameterSubPage)       ← IsCurrent == true；切主导航再切回，子页仍在！
   │  inner.Show()   ← 支持多层压栈；不可把已在下层的同一页重复 Show
   ▼
临时子页 2 (IExtParameterSubPage)
   │  inner.Back()   ← 按后进先出返回上一层，不销毁子页实例（下次 Show 复用原状态）
   ▼
回到临时子页 1 → detail.Back() → 回到参数面板原界面
```

**完全对应图 B-4 的完整代码**（来自 [`ThemedControlsPlugin.cs`](../Samples/FFmpegFreeUI.Ext.ThemedControls/ThemedControlsPlugin.cs)）：

```csharp
host.Ui.Register(new ExtPluginUiExtension(
    id: "policy",
    anchorId: ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityAfterGlobal,
    createControl: context =>
    {
        var section = ui.CreateSection("质量备注", new() { Description = "随预设保存，不改变编码命令" });
        var note = ui.CreateTextBox(new() { Placeholder = "输入本次测试的说明" });
        var field = section.AddEditor(note);

        // 仅在关联到真实参数面板实例时挂载「预览当前参数」按钮与临时子页
        if (context.GetParameterPanel() is { } panel)
        {
            var inspect = ui.CreateButton("预览当前参数");
            field.AddTrailingAction(inspect);

            IExtParameterSubPage? detail = null;
            IExtTextViewer? preview = null;

            // 懒创建：首次 Show() 才执行工厂；Back() 隐藏保留状态，扩展卸载时自动释放
            detail = panel.CreateSubPage(() =>
            {
                var page = ui.CreatePage();
                var layout = ui.CreateVerticalLayout(new() { Padding = new Padding(20) });

                var back = ui.CreateButton("← 返回");
                back.Click += (_, _) => detail!.Back();

                var header = ui.CreateHorizontalLayout();
                header.Add(back);
                header.Add(ui.CreateLabel("当前参数快照", new() { FontSizeInPoints = 13 }), stretch: 1);
                layout.Add(header);

                preview = ui.CreateTextViewer();
                layout.Add(preview, stretch: 1, options: new() { MinimumHeight = 120 });

                page.SetLayout(layout);
                return page.Control;
            });

            inspect.Click += (_, _) =>
            {
                // 即时捕获当前面板尚未保存的完整 v6 预设 JSON（含原生参数和所有插件 StateJson）
                var snapshot = panel.CapturePresetJson();
                detail.Show();
                preview!.Text = snapshot;
            };
        }

        return section.Control;
    }));
```

**不同场景下“去哪里读参数”一眼分清**：

| 你要读什么数据 | 正确来源 | 说明 |
|---|---|---|
| 原生参数页与原生控件目录 | `host.ParameterPanel` | 枚举 `AvailablePages` / `AvailableControls` |
| 本插件在当前面板的私有状态 | `context.StateJson` | 仅包含当前 `PluginId` 的隔离 JSON |
| 用户在当前面板刚改完、**尚未保存**的完整 v6 预设 | `context.GetParameterPanel()?.CapturePresetJson()` | 同步执行捕获前后处理器，不写磁盘 |
| 预设管理预览、命令模板或队列执行时的目标预设 | 对应回调自带的 `PresetJson` / `PluginStateJson` | 切勿在总览/命令回调里去读当前 UI |

**4 条必须遵守的约束**：
1. **扩展方法适用范围**：`GetParameterPanel()` 位于 `FFmpegFreeUI.Ext.PluginSdk` 命名空间，可用于 `IExtPluginUiContext` 和 `IExtPluginPageContext`（VB.NET 导入同一命名空间即可直接调用 `context.GetParameterPanel()`）。没有关联参数面板的主导航页或旧宿主会返回 `null`。
2. **UI 线程且禁止递归捕获**：`CapturePresetJson()` 必须在参数面板 UI 线程、扩展仍挂载期间调用；因为它会执行 `ext.preset.before-capture` / `after-capture` 处理器，**禁止在捕获处理器内部递归调用**（会抛 `InvalidOperationException`）。后台线程需要参数时，请先在 UI 线程取完快照再传字符串给后台。
3. **子页栈规则**：子页工厂必须返回新的未挂载子控件；仅栈顶当前页（`IsCurrent == true`）调用 `Back()` 才生效；禁止把已在下层的同一子页再次 `Show()`；不再需要时可提前在 UI 线程调用 `Dispose()`，扩展注销时宿主也会自动释放所有由它创建的子页。
4. **配套版本**：该能力需配套更新 v2.7 主程序、`PluginHost` 与 `PluginSdk`；需兼容旧宿主时请先按 [2.3 节](#first) 做好版本判断与 `NoInlining` 隔离。

---

<a id="preset-json"></a>

#### B.5 `IExtPluginUiContext`、原生控件状态持久化与安全修改 `PresetJson`

`IExtPluginUiContext` 提供：`PluginId`、`ExtensionId`、`AnchorId`、`SurfaceId`、`AnchorControl`、`ContainerControl`、`GetAnchorControl(anchorId)`、`StateJson`（按 `PluginId` 隔离存储于 `插件扩展数据[PluginId]`，默认 `{}`，非法 JSON 抛错）、`StateRestored` 与 `RequestParameterRefresh()`。

> `ContainerControl` 归宿主管理，装饰型锚点为 `null`。切勿强转为 `TableLayoutPanel`、手动加子项或释放它；插入主题控件直接返回 `section.Control` 即可。

如插件使用传统 WinForms 控件（非 v2.7 主题控件），需手动用布尔标志防止 `StateRestored` 反向写回：

```csharp
private sealed class PluginState { public int Version { get; set; } = 1; public bool Enabled { get; set; } public string Value { get; set; } = "32"; }

private static Control CreateLegacyQualityOptions(IExtPluginUiContext context)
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

在管线阶段安全修改完整 `PresetJson`（保留未知字段及其他插件扩展数据）：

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

> **何时阅读**：需要让插件参数真正进入 FFmpeg 命令行（且预览、命令模板、实际执行三处一致），或在编码前后运行独立 EXE 并交由编码队列统一管理日志、取消与退出码。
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

| `ExtPluginCommandArgumentPosition` | 插入位置 | 「完全自己写」模板标记 (`ExtFFmpegFreeUICommandPlaceholders`) |
|---|---|---|
| `Global` | `-hide_banner` 之前（仅限全局选项） | `<ext:global>` |
| `BeforeInput` | 原生输入选项之后、主输入 `-i` 之前 | `<ext:before-input>` |
| `AfterInput` | 全部输入之后、原生输出选项之前 | `<ext:after-input>` |
| `BeforeOutput` | 原生输出选项之后、输出目标之前 | `<ext:before-output>` |
| `AfterOutput` | 输出目标之后 | `<ext:after-output>` |

- 参数总览、命令模板、队列快照与实际执行共享同一回调；回调须同步、快速、幂等、无副作用；`<输入文件>` / `<输出文件>` 会自动替换但**不自动加引号**。
- 宿主自动申请 `ext.command.arguments` 的 `OrderedTransform` 租约，按「插件管理全局顺序 → 提供器 `Order`」合并；旧版 `ext.command.before-build` / `after-build` 包围声明式构建继续兼容。

<a id="declarative-steps"></a>

#### C.2 队列托管外部命令步骤 (`RegisterStepProvider`)

6.6.20 宿主启用分段编码时，`BeforeNative` 在探测前执行一次，`AfterNative` 在合并视频与处理音频成功后执行一次；短片回退普通编码时，两者仍只在普通编码前后各执行一次。内部探测、分段及校验进程的 `isFinalStep` 均为 `"false"`；需要等待整个任务成功时请订阅 `ext.task.after-complete`。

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

- 步骤身份由 `PluginId + ProviderId + StepId` 唯一确定。若宿主需先用 ffprobe 探测掐头去尾总时长，会先单独探测再重建计划，避免前置步骤重复执行。
- 队列以 `UseShellExecute = false` 直接启动（不经 `cmd`/PowerShell，不套用“替代 FFmpeg 程序”或“覆盖参数传递”），自动进命令预览、捕获 stdout/stderr 到步骤日志、统一支持暂停/恢复/停止/取消，并继续触发 `ext.process.before-start` / `after-exit`（带 `isPluginStep`、`pluginId`、`pluginProviderId`、`pluginStepId`），非零退出码判为步骤失败；仅当 `ParseFFmpegProgress = true` 时交给 FFmpeg 进度解析器。宿主自动申请 `ext.command.plan` 的 `OrderedTransform` 租约。

---

<a id="module-d-pipeline"></a>

### 模块 D：任务处理链、生命周期、进度结果与并发控制

> **何时阅读**：需要在 14 个生命周期阶段执行代码（如 `before-prepare` 探测媒体、`after-complete` 代码级后处理、`after-finish` 清理缓存），或精准掌控进度、结构化结果、取消与并发。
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
- **VB.NET**：用 `New ValueTask(PrepareQualityCoreAsync(ctx, ct))` 适配 `Async Function ... As Task`。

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

> **同步阶段（7 个）**：`preset.*`、`queue.*`、`command.*` 必须立即返回已完成 `ValueTask`，禁止异步等待或 `.Result`/`.Wait()` 阻塞 I/O。**异步阶段（7 个）**：`task.*`、`process.*` 可正常 `await`。

| 阶段常量 / ID | 同步性 | 宿主消费的主要修改 | 典型用途与注意事项 |
|---|---|---|---|
| `PresetBeforeApply` / `ext.preset.before-apply` | 同步 | `PresetJson` | 迁移旧状态、补默认值（影响随后的原生控件映射）。 |
| `PresetAfterApply` / `ext.preset.after-apply` | 同步 | 仅通知 | 改 `PresetJson` 不重新映射界面；恢复插件控件用 `StateRestored`。 |
| `PresetBeforeCapture` / `ext.preset.before-capture` | 同步 | 辅助内容 | 原生字段随后会被控件覆盖；最终覆盖用 `after-capture`。 |
| `PresetAfterCapture` / `ext.preset.after-capture` | 同步 | `PresetJson` | 规范化、校验和最终覆盖预设的可靠位置；禁耗时操作。 |
| `QueueBeforeAdd` / `ext.queue.before-add` | 同步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine`、`Properties["taskName"]` | 修改新任务快照或显示名；纯命令行任务 `PresetJson` 可能为空。 |
| `TaskBeforePrepare` / `ext.task.before-prepare` | 异步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 媒体探测、网络查询、自动选参首选阶段；务必响应取消。 |
| `CommandBeforeBuild` / `ext.command.before-build` | 同步 | 本次构建的 `PresetJson`、`InputPath`、`OutputPath` | 按 `PhaseName` 结构化调参；加参数优先用 `RegisterParameterProvider`。 |
| `CommandAfterBuild` / `ext.command.after-build` | 同步 | `CommandLine` | 最后修补命令行字符串（慎防破坏引号与路径）。 |
| `TaskAfterPrepare` / `ext.task.after-prepare` | 异步 | `PresetJson`、`InputPath`、`OutputPath`、`CommandLine` | 全步骤生成后终审；数据变更会重建全部步骤并重跑 `command.*`。 |
| `ProcessBeforeStart` / `ext.process.before-start` | 异步 | `ProcessFileName`、`CommandLine` | 替换可执行文件或包装命令；改 `PresetJson` 不触发重建。 |
| `ProcessAfterExit` / `ext.process.after-exit` | 异步 | `ExitCode` | 读取或按工具协议校正单步退出码、清理单步临时文件。 |
| `TaskAfterComplete` / `ext.task.after-complete` | 异步 | `ReportProgress` / `ReportResult` | 代码级可取消成功后处理；抛错令任务转错误；外部 EXE 优先用 `AfterNative` 步骤。 |
| `TaskAfterFailed` / `ext.task.after-failed` | 异步 | 只读，可 `ReportResult` | 失败诊断与清理；用户取消不触发；不可取消令牌，须快速返回。 |
| `TaskAfterFinish` / `ext.task.after-finish` | 异步 | 只读，可 `ReportResult` | 任何终态均执行的最终清理（如释放按 `TaskId` 索引的缓存）；不可取消令牌，须快速有界。 |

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

> 宿主不跨阶段持久化插件自定义 `Properties` 键；跨阶段状态请保存在 `StateJson` 或按 `TaskId` 索引的内存字典中，并在 `after-finish` 清理。

<a id="post-processing"></a>

#### D.5 进度、结构化结果与成功后处理示例

- `context.ReportProgress(message, fraction?)`：更新任务进度与日志（`fraction` 为 `0`～`1`，越界自动截断；预览上下文忽略）。
- `context.ReportResult(key, value, displayName?, unit?)`：按 `PluginId + key` 隔离发布结构化结果到任务日志与摘要，同 `key` 重复上报覆盖原值，任务重跑时清空；暂不支持读取其他插件的结果。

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

> VB.NET 调用 `ffmpeg`/`libvmaf` 完整示例见 [`VbVmafPlugin.Pipeline.vb`](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/VbVmafPlugin.Pipeline.vb)。后处理务必传递取消令牌、取消时终止子进程树、用唯一临时文件并在 `finally` 清理；抛错令任务转错但不会自动删除已生成的输出文件。

<a id="concurrency"></a>

#### D.6 同阶段顺序、失败即停、取消与并发

- **同阶段顺序**：同一任务同一阶段按**插件管理全局顺序 → `Order` → `PluginId` → `HandlerId`** 串行 `await`，前一个的修改传给下一个；必须真实 `await`，禁止 `_ = Task.Run(...)` 后提前返回。
- **失败即停**：抛异常中止本阶段剩余处理器；普通阶段异常导致任务失败；终态阶段异常记日志但不改变终态（仍会中断后续处理器）。
- **取消与并发**：任务/进程异步阶段接收任务取消令牌；`after-failed` / `after-finish` 接收不可取消令牌（用户取消不触发 `after-failed`，但触发 `after-finish` 且 `TaskStatus = Canceled`）。**多任务可并行**，使用 `ConcurrentDictionary<string, TaskState>` 按 `TaskId` 隔离并在 `after-finish` 清理；切回 UI 线程须用 `InvokeRequired` / `BeginInvoke`。

---

<a id="module-e-behaviors"></a>

### 模块 E：原生行为点、UI 替换与资源冲突协调

> **何时阅读**：需要调整或独占接管原生质量联动、替换原生参数控件，或通过 `AnchorControl` 直接修改原生控件。
> **核心接口**：`host.Behaviors`、`host.Resources`、`ExtPluginUiExtensionMode.ReplaceAnchor`。

<a id="native-behaviors"></a>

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

`ReplaceNative` 自动申请行为资源 `Exclusive` 租约，独占接管时须完整处理空值、原生项和全部安全插件选项。

<a id="replace-anchor"></a>

#### E.2 替换原生 UI (`ReplaceAnchor`)

仅用于装饰型控件锚点；须同时设置 `Mode = ReplaceAnchor`、`ResourceId`（取自控件描述符或传统资源常量）和 `ResourceAccess = Exclusive`。宿主隐藏原控件并置入插件控件，注销时恢复。注意 `ParametersVideoQualityModeControl` 是 `mode.items` 与 `mode.behavior` 的父资源，替换整控件会与其他插件的下拉项及行为变换冲突。

<a id="resource-coordination"></a>

#### E.3 共享资源租约 (`host.Resources`)

| 模式 | 与 `Observe` 共存 | 与 `OrderedTransform` 共存 | 与 `Exclusive` 共存 |
|---|---:|---:|---:|
| `Observe` | 是 | 是 | 是（不可写入） |
| `OrderedTransform` | 是 | 是（按序组合） | 否 |
| `Exclusive` | 是 | 否 | 否 |

- **自动租约**：`ParameterInsertions.RegisterControl`（目标控件资源 `OrderedTransform`）、`RegisterChoice`、`Behaviors`、`RegisterParameterProvider`（`ext.command.arguments`）、`RegisterStepProvider`（`ext.command.plan`）以及预设/命令/后处理管线均自动申请对应租约。
- **手动 `Claim`**：通过 `AnchorControl` 直接写原生控件时，使用描述符 `ResourceId`（或 9 个 `ExtFFmpegFreeUIPluginResources` 常量之一）显式 `Claim`。冲突仅比较不同插件，后加载插件初始化时报错并明确列出冲突资源 ID 与双方插件/声明 ID。

---

<a id="build-deploy"></a>

## 4. 构建、一键部署与调试

### 4.1 构建与一键部署 (`ExtDeployFFmpegFreeUIPlugin`)

NuGet 包会自动导入部署目标；源码或离线 DLL 引用请按 [2.2 节](#sdk-reference) 手动 `Import` 部署 `.targets`。

可以为当前 PowerShell 会话指定测试宿主目录：

```powershell
# 仅当前会话有效
$env:EXT_FFMPEGFREEUI_INSTALL_DIR = "D:\Apps\FFmpegFreeUI-API-Extended-Edition"
```

或者写入用户级环境变量（写入后重启 IDE 与终端；切勿将本机绝对路径提交进仓库）：

```powershell
[Environment]::SetEnvironmentVariable(
  "EXT_FFMPEGFREEUI_INSTALL_DIR",
  "D:\Apps\FFmpegFreeUI-API-Extended-Edition",
  "User")
```

**完全退出 FFmpegFreeUI 后**，执行增量构建部署：

```powershell
dotnet build .\MyCompany.MyPlugin.csproj -c Debug -t:ExtDeployFFmpegFreeUIPlugin

# 或不设环境变量，按次显式指定安装目录：
dotnet build .\MyCompany.MyPlugin.csproj -c Release -t:ExtDeployFFmpegFreeUIPlugin `
  -p:ExtFFmpegFreeUIInstallDir="D:\Apps\FFmpegFreeUI-API-Extended-Edition"
```

- 可选本机自动部署：在本地配置加入 `<ExtFFmpegFreeUIAutoDeploy>true</ExtFFmpegFreeUIAutoDeploy>`；PDB 符号文件 Debug 默认部署、Release 默认不部署（可用 `-p:ExtFFmpegFreeUIDeploySymbols=true/false` 覆盖）。
- 部署目标自动校验根目录三件套完整性和 `.3fui` 输出命名，自动跳过宿主提供的 SDK/PluginHost/LakeUI 私有副本且不清空其他插件（改名或删除的旧第三方依赖需手动清理）。

### 4.2 手动安装、断点调试与发布前检查

1. **手动安装**：退出 FFmpegFreeUI 后将 `*.3fui.dll` 及插件独有依赖复制到 `Plugin\`，或在运行中的插件管理页拖放安装；按 [2.1 节](#installation) 启用并重启。
2. **Visual Studio 断点调试**：将调试启动程序指向测试副本的 `FFmpegFreeUI.exe`（或附加到正在运行的 .NET 进程），即可在 `Initialize`、页面工厂与各回调里命中断点。
3. **日志查看**：`host.Log` 输出至调试器输出窗口；编码任务进度与结构化结果看编码队列任务日志。
4. **发布前检查清单**：
   - 使用唯一稳定的 `Id` 与 `*.3fui.dll` 输出名，嵌入 [`plugin-metadata.json`](#plugin-metadata)；
   - 写明最低宿主/API 版本、安装卸载方式、依赖许可、网络/外部进程行为与隐私说明；
   - **不得**随插件打包分发 `FFmpegFreeUI.exe`、`PluginHost.dll`、`PluginSdk.dll`、`LakeUI.dll` 或支持者组件；
   - 在真实宿主中分别测试深浅主题、开启/关闭个性化背景、缩放换行、键盘导航与重开设置页（详见 [插件 UI 发布前验收清单](Plugin-UI-Guidelines.zh-CN.md#review)）。

---

<a id="reference"></a>

## 5. 常见问题与公共类型索引

<a id="faq"></a>
<a id="check"></a>

### 5.1 按现象快速排查

#### 主题控件与背景映射 (v2.7)

| 现象 | 原因与排查方向 |
|---|---|
| 挂载时报错「主题控件不能包在透明的原生容器内」 | 你把 `CreateTextBox` / `CreateButton` 等放进了 `BackColor = Transparent` 的 WinForms `Panel` / `FlowLayoutPanel` / `TableLayoutPanel`。去掉原生中间层，改用 `CreatePage` / `CreateSection` / `AddFieldGroup` 或 `Backdrop.CreatePanel`。 |
| 页面空白，或第二次点齿轮打开设置页直接报错 | ① 忘记把分区 `page.AddSection(section)`；② 没有返回 `.Control`；③ 缓存并复用了上次已释放或已挂载的控件实例；④ 在 `Initialize` 里对注册返回值用了 `using`，导致刚注册就被注销。 |
| 「跟随宿主」开关开着，但背景依然是纯色 | 依次检查：① `page.Mode` 与 `page.EffectiveMode`；② 宿主本身是否已激活支持者、使用 LakeUI 窗口样式并开启毛玻璃；③ 你的原生子控件是否 `Dock = Fill` 且不透明把底板完全盖住了。详见 [A.6 状态表](#background-state)。 |
| `page.Color = Color.FromArgb(120, ...)` 抛异常 | `IExtBackdropPanel.Color` 只能是 `Color.Empty` 或完全不透明色（`Alpha == 255`）。想要半透明着色卡片请用 `ExtSectionOptions.SurfaceColor`。 |
| 可编辑下拉框手输后 `SelectedItem` 是 `null` | 正常现象！手输列表外文字时 `SelectedIndex == -1`、`SelectedItem == null`，请读 `Text` 并订阅 `TextChanged`。 |
| `CreateChoiceBox` 赋值 `SelectedValue` 抛异常 | 写入了不存在、分组标题（`IsHeader`）或已禁用（`Enabled == false`）的值。恢复旧配置前先检查 `Choices`（见[安全恢复写法](#choice-box)），清空请赋 `null`。 |
| 点击按钮后弹出菜单没反应或抛 `ObjectDisposedException` | 检查是否在工厂方法里写了 `using var menu = ui.CreatePopupMenu(...)` 导致菜单提前销毁！应在 `page.Control.Disposed` 时才 `menu.Dispose()`。 |
| `CreateTextViewer` 调 `AppendLine` 报错 | `AppendLine` 仅接受单行（禁止含 `\r` / `\n`）；含多行文本请改用 `AppendText`。 |
| 给 `Overview`/`CommandLine`/`Log` 文本视图设 `ForeColor` 报错 | 这三种视图由宿主专用语法高亮器着色，仅 `ExtTextViewerStyle.Plain` 允许自定义 `ForeColor`。 |
| `page.SetLayout(...)` 报错或不能再调 `AddSection` | `SetLayout` 只能用于**空白页面**且独占整页，不可与 `AddSection` / `AddLayout` 混用；如需和分区混排，请改用 `page.AddLayout(...)` 或 `section.AddLayout(...)`。 |
| `CreateVerticalLayout(new() { Wrap = true })` 或 `grid.Add` 报错 | `Wrap = true` 仅横向布局支持；网格 `Add` 不可与已有项的行列跨度重叠；布局内仅放编辑器/按钮/标签/子布局，不能把 `IExtSection` 放进布局。 |
| `table.HitTest(e.Location)` 返回 `null`，或 `UpdateRow` 报错 | 点击表头、空白区或控件外侧时 `HitTest` 返回 `null`（传入 `MouseEventArgs.Location` 原像素即可，勿再乘 DPI）；`UpdateRow` 仅更新已有 `Key`，新增行请用 `SetRows`。 |
| 调用 `panel.CapturePresetJson()` 抛 `InvalidOperationException` | 必须在参数面板 UI 线程调用，且不可在 `ext.preset.before-capture` / `after-capture` 处理器内部递归调用。 |
| `host.ParameterInsertions.RegisterControl` 抛 `NotSupportedException` / `ArgumentOutOfRangeException` | 先用 `GetPositions(anchorId)` 检查方向；注册时一次只能传**单个**方向（不可传 `Left \| Right` 组合或 `None`），且 `preferredWidth` 须在 `0..65535` 逻辑像素内。 |
| 参数行相对插入工厂报错，或与现有 UI 扩展冲突 | `RegisterControl` 的工厂不得返回 `null`，`Id` 与 `host.Ui.Register` 共用插件内唯一空间，且自动声明 `OrderedTransform`（若另一插件对该原生控件声明了 `Exclusive` 替换会冲突）。 |
| 恢复预设或点击「恢复默认」时重复触发保存/刷新 | 用 `using (page.SuppressValueNotifications())`、`layout.SuppressValueNotifications()` 或 `section.SuppressValueNotifications()` 包裹批量赋值，退出后手动刷新一次界面。 |
| 页面出现黑块或文字拖影 | 排查是否夹入了原生透明容器，或自写 LakeUI 时 `ModernPanel1` / `BackgroundSource` 链断裂（见 [A.6 场景 5](#third-party) 与 [A.7](#lakeui5-rendering)）。 |

#### 加载、兼容、参数与队列

| 现象 | 原因与排查方向 |
|---|---|
| 插件管理列表里找不到我的插件 | 核对路径为实际运行目录下的 `Plugin\*.3fui.dll`，确认 `<AssemblyName>` 以 `.3fui` 结尾。 |
| 列表里有插件，但左侧没有入口 / 齿轮灰色 | 检查是否已点击「启用插件」并重启；检查加载错误、`host.ApiVersion` 与 `AvailableTargets`；设置页每插件 ID 最多注册 1 个。 |
| 编译通过但运行时提示 `MissingMethodException` | 核对宿主根目录的 `EXE`、`PluginHost`、`PluginSdk` 是否同属 v2.7；确保 `Plugin\` 中没有旧版宿主 DLL；兼容旧宿主时把新接口访问放进独立 `NoInlining` 方法。 |
| 找不到 `ExtDeployFFmpegFreeUIPlugin` 目标 | 源码/离线 DLL 引用检查是否 `Import` 了 `.Deploy.targets`；NuGet 引用检查是否已还原；`ExtFFmpegFreeUIInstallDir` 须指向含 `FFmpegFreeUI.exe` 的根目录。 |
| 调整启用开关后必须重启，不能热插拔 | 官方插件无统一释放协议，默认加载上下文无法安全卸载程序集；但插件管理页的**全局执行顺序**调整后立即生效。 |
| 预设管理单击另一份预设，总览仍显示旧值 | `RegisterRowProvider` 必须只读取本次 `context.PluginStateJson`，切勿读取当前界面文本框或缓存上一份预设。 |
| 给原生质量下拉框加选项后预设变成未选择 | 使用 [`host.Ui.RegisterChoice`](#safe-choice-extension) 并指定 `choiceId` 与 `nativeFallbackChoiceId`，勿直接增删原生 `Items`。 |
| 原生队列右键菜单替换未生效 | 检查 `menus.AvailableTargets`（如 `LocateInput` 仅 v2.7+ 开放）、`When` 条件以及插件管理页优先级顺序。 |

#### 声明式命令、处理链与执行顺序
- **插件参数未出现在预览或命令模板**：将状态写入 `StateJson` → 调用 `RequestParameterRefresh()` → 通过 `RegisterParameterProvider` 输出；「完全自己写」模板须保留 `<ext:...>` 占位符。
- **外部 EXE 用 `RegisterStepProvider` 还是 `ext.task.after-complete`**：能作为编码前/后独立进程步骤的外部工具优先用 `RegisterStepProvider`（统一日志、取消与预览）；复杂代码级后处理再用 `ext.task.after-complete`。
- **官方 `task.completed` 与 Ext `after-complete` 能否混排顺序**：不能。宿主先执行完所有 Ext 终态阶段再触发官方事件，插件管理页顺序仅在各自链内生效。
- **同步阶段报错 / `command.*` 多次调用 / `before-capture` 被覆盖 / `after-apply` 改 JSON 无效**：同步阶段必须立即返回且幂等无副作用；耗时探测移到 `ext.task.before-prepare`；最终覆写捕获预设用 `ext.preset.after-capture`；加载前改原生控件值用 `ext.preset.before-apply`，恢复插件控件监听 `StateRestored`。
- **修改 `TaskStatus` 或读取其他插件 `ReportResult`**：均不支持。后处理失败请抛异常；单步退出码校正请修改 `ext.process.after-exit` 的 `ExitCode`。

---

<a id="type-index"></a>

### 5.2 v2.7 公共类型索引

| 分类 | 类型（命名空间 `FFmpegFreeUI.Ext.PluginSdk`） | 核心用途 | 参考章节 |
|---|---|---|---|
| **入口与宿主** | `IExtFFmpegFreeUIPlugin`、`IExtFFmpegFreeUIHost`、`ExtPluginLogLevel`、`ExtFFmpegFreeUIPluginApi`（`2.7.0`） | 插件入口、宿主总入口、调试日志级别与 API 版本常量。 | [第 2 节](#minimal-skeleton) |
| **主题基础控件 (v2.7)** | `IExtPluginControlFactory`、`IExtControl`、`IExtValueNotificationScope`、`IExtEditor`、`IExtButton`、`IExtLabel`、`IExtTextBox`、`IExtComboBox`、`IExtCheckBox`、`ExtButtonOptions`、`ExtLabelOptions`、`ExtTextBoxOptions`、`ExtComboBoxOptions`、`ExtCheckBoxOptions`、`ExtButtonStyle`、`ExtControlTone`、`ExtCheckBoxStyle` | 创建主题按钮、标签、文本框、下拉框、复选框及静默更新范围。 | [模块 A · A.5](#themed-controls) |
| **自由组合布局与文字外观 (v2.7)** | `IExtLayout`、`IExtBoxLayout`、`IExtGridLayout`、`ExtLayoutOptions`、`ExtLayoutItemOptions`、`ExtLayoutAlignment`、`ExtTextAppearanceOptions`、`IExtTextAppearance`、`IExtInputAppearance` | 横排/竖排/网格布局与对齐约束，自定义正文色、前缀色与字号。 | [组合布局](#box-layout) · [文字配色](#text-appearance) |
| **参数行相对插入 (v2.7)** | `IExtParameterInsertionRegistry`、`ExtParameterPosition` | 查询和注册原生参数行内、组上方或组下方的控件。 | [相对插入](#parameter-insertions) |
| **参数面板快照与临时子页 (v2.7)** | `ExtParameterPanelExtensions`、`IExtParameterPanelProvider`、`IExtParameterPanel`、`IExtParameterSubPage` | 即时捕获未保存完整预设 JSON，以及可栈式往返的临时子页。 | [临时子页](#parameter-subpage) |
| **选择、列表与表格 (v2.7)** | `ExtChoice`、`IExtChoiceBox`、`IExtListBox`、`ExtTableColumn`、`ExtTableRow`、`ExtTableDetail`、`ExtTableOptions`、`ExtTableStyle`、`IExtTable`、`ExtTableRowEventArgs` | 带业务值/分组/禁用的下拉框、单列列表，以及含行内说明、原位更新与点击命中的多列表格。 | [选择框](#choice-box) · [列表](#listbox) · [表格与命中](#tables) |
| **文本视图与数值 (v2.7)** | `ExtTextViewerStyle`、`ExtTextViewerOptions`、`IExtTextViewer`、`ExtOverviewLine`、`ExtOverviewCategory`、`IExtSwitch`、`IExtSlider`、`IExtProgressBar`、`IExtProgressRing` | 纯文本/总览/命令/日志只读视图，以及开关、滑块、进度条与不确定进度环。 | [文本视图](#text-viewer) · [数值与进度环](#value-controls) |
| **二级导航与菜单 (v2.7)** | `IExtTabList`、`IExtPopupMenu`、`ExtPopupMenuItem` | 插件内二级侧栏容器与多级弹出菜单。 | [二级导航](#secondary-tabs) · [弹出菜单](#menus) |
| **页面、分区与字段 (v2.7)** | `ExtSurfaceStyle`、`IExtPage`、`IExtSection`、`IExtField`、`IExtFieldGroup`、`ExtPageOptions`、`ExtSectionOptions`、`ExtFieldOptions`、`ExtFieldWidth` | 整页滚动容器、四种圆角卡片底板、自适应换行字段组与同行按钮。 | [布局](#layout) · [分区](#surfaces) · [字段](#width) |
| **背景映射 (v2.7)** | `IExtPluginBackdropService`、`IExtBackdropPanel`、`ExtBackdropMode` | 独立背景底板、`Mode` / `EffectiveMode` / `Color` 与 `BackgroundChanged`。 | [模块 A · A.6](#backdrop) |
| **队列右键菜单** | `IExtPluginContextMenuRegistry`、`ExtPluginContextMenuItem`、`ExtPluginContextMenuReplacement`、`ExtPluginEncodingQueueMenuContext`、`ExtPluginEncodingQueueMenuTask`、`ExtFFmpegFreeUIEncodingQueueMenuTargets` | 编码队列右键菜单增项、改名与替换、选区快照（v2.7 新增 `LocateInput` 共 5 项）。 | [模块 A · A.3](#encoding-queue-context-menu) |
| **页面入口与顶栏** | `IExtPluginPageEntryRegistry`、`ExtPluginPageExtension`、`IExtPluginPageContext`、`ExtPluginPageTargetDescriptor`、`ExtFFmpegFreeUIPageTargets`、`ExtPluginPageEntryArea`、`ExtPluginRelativePosition`、`IExtPluginEncodingQueueToolbarRegistry`、`ExtPluginToolbarControlExtension`、`IExtPluginToolbarContext`、`ExtPluginToolbarTargetDescriptor`、`ExtFFmpegFreeUIToolbarTargets` | 主导航/参数导航页面入口与编码队列顶部工具栏控件。 | [A.1](#page-entries) · [A.2](#encoding-queue-toolbar) |
| **插件设置页** | `IExtPluginSettingsRegistry`、`ExtPluginSettingsPageExtension`、`IExtPluginSettingsPageContext` | 插件管理详情卡片右上角的可选设置页。 | [模块 A · A.4](#plugin-settings-page) |
| **预设总览** | `IExtPluginPresetOverviewRegistry`、`ExtPluginPresetOverviewRowProvider`、`ExtPluginPresetOverviewRowCallback`、`ExtPluginPresetOverviewContext`、`ExtPluginPresetOverviewRow`、`ExtPluginPresetOverviewRowLevel` | 基于完整预设快照输出统一的插件参数总览行。 | [模块 B · B.1](#preset-overview) |
| **参数目录与 UI** | `IExtPluginParameterPanelCatalog`、`ExtPluginParameterPageDescriptor`、`ExtPluginParameterControlDescriptor`、`ExtFFmpegFreeUIParameterPanelIds`、`ExtPluginControlAccess`、`IExtPluginUiRegistry`、`ExtPluginUiExtension`、`ExtPluginUiExtensionMode`、`IExtPluginUiContext`、`ExtPluginUiChoiceExtension`、`IExtPluginUiChoiceContext`、`ExtFFmpegFreeUIUiAnchors`、`ExtFFmpegFreeUIUiChoiceAnchors`、`ExtFFmpegFreeUIUiChoices` | 全部参数页/控件发现、插槽、装饰清理与安全下拉选项。 | [模块 B](#module-b-parameters) |
| **声明式命令** | `IExtPluginCommandRegistry`、`ExtPluginCommandParameterProvider`、`ExtPluginCommandParameterCallback`、`ExtPluginCommandStepProvider`、`ExtPluginCommandStepCallback`、`ExtPluginCommandContext`、`ExtPluginCommandArgument`、`ExtPluginCommandArgumentPosition`、`ExtPluginCommandStep`、`ExtPluginCommandStepPlacement`、`ExtFFmpegFreeUICommandPlaceholders` | 声明式 FFmpeg 参数（5 位置 + 模板占位符）与队列托管外部命令步骤。 | [模块 C](#module-c-commands) |
| **任务处理链** | `IExtPluginPipelineRegistry`、`ExtPluginPipelineHandler`、`ExtPluginPipelineCallback`、`ExtPluginPipelineContext`、`ExtPluginPipelineProgress`、`ExtPluginTaskResult`、`ExtPluginTaskStatus`、`ExtFFmpegFreeUIPipelineStages` | 14 阶段处理链、进度、结构化结果与状态枚举。 | [模块 D](#module-d-pipeline) |
| **行为与资源** | `IExtPluginBehaviorRegistry`、`ExtPluginBehaviorHandler`、`ExtPluginBehaviorPhase`、`ExtPluginBehaviorCallback`、`ExtPluginBehaviorContext`、`ExtFFmpegFreeUIBehaviors`、`IExtPluginResourceRegistry`、`ExtPluginResourceClaim`、`ExtPluginResourceAccess`、`ExtFFmpegFreeUIPluginResources` | 原生行为点前后插桩/替换与共享资源冲突协调。 | [模块 E](#module-e-behaviors) |

---

[返回顶部视觉导航](#ui-cookbook) · [插件 UI 设计规范](Plugin-UI-Guidelines.zh-CN.md) · [文件名预览工程](../Samples/FFmpegFreeUI.Ext.NamePreview/README.md) · [全套主题控件示例](../Samples/FFmpegFreeUI.Ext.ThemedControls/README.md) · [参数行插入示例](../Samples/FFmpegFreeUI.Ext.ParameterInsertions/README.md) · [C# 综合示例](../Samples/FFmpegFreeUI.Ext.PluginApi.Sample/README.md) · [VB.NET 兼容示例](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/README.md)
