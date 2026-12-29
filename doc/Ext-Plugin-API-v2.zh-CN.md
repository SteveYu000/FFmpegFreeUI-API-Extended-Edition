# FFmpegFreeUI Ext Plugin API v2 插件开发指南导航

FFmpegFreeUI Ext Plugin API `v2.2` 至 `v2.7` 各有一份独立指南。先用下表选择目标宿主，再按功能跳转到对应章节。

| 你现在要做什么 | 阅读入口 |
|---|---|
| 按界面效果查图文代码（全套主题控件、自由组合布局、文字配色、进度环与背景映射） | [按界面效果查图与代码](Ext-Plugin-API-v2.7.zh-CN.md#ui-cookbook) · [主题控件完全图鉴](Ext-Plugin-API-v2.7.zh-CN.md#themed-controls) · [背景映射完全指南](Ext-Plugin-API-v2.7.zh-CN.md#backdrop) |
| 搭工作台自由布局、自定义前缀/正文配色、加进度环或表格行内说明 | [自由组合布局](Ext-Plugin-API-v2.7.zh-CN.md#box-layout) · [自定义文字颜色与字号](Ext-Plugin-API-v2.7.zh-CN.md#text-appearance) · [进度环](Ext-Plugin-API-v2.7.zh-CN.md#progress-ring) · [表格增强与右键命中](Ext-Plugin-API-v2.7.zh-CN.md#row-details) |
| 5 分钟跑通第一个主题界面插件 | [C# 最小设置页](Ext-Plugin-API-v2.7.zh-CN.md#first) · [VB.NET 背景开关页](Ext-Plugin-API-v2.7.zh-CN.md#vb) · [文件名预览工程](../Samples/FFmpegFreeUI.Ext.NamePreview/README.md) |
| 保留现有 WinForms 或第三方界面，只接入宿主背景 | [给已有界面换底板](Ext-Plugin-API-v2.7.zh-CN.md#custom-background) · [混排第三方控件与防黑块](Ext-Plugin-API-v2.7.zh-CN.md#third-party) |
| 让预设管理展示插件参数，或在参数面板读未保存快照、打开临时子页 | [用途备注的写入、恢复和总览](Ext-Plugin-API-v2.7.zh-CN.md#preset) · [未保存快照与临时子页](Ext-Plugin-API-v2.7.zh-CN.md#parameter-subpage) |
| 在原生参数控件左/右侧或配对组上/下方直接插快捷按钮或下拉框 | [原生参数行四向相对插入](Ext-Plugin-API-v2.7.zh-CN.md#parameter-insertions) · [四向插入示例](../Samples/FFmpegFreeUI.Ext.ParameterInsertions/README.md) |
| 对照宿主样式做 UI | [插件 UI 设计规范](Plugin-UI-Guidelines.zh-CN.md) · [发布前验收清单](Plugin-UI-Guidelines.zh-CN.md#review) |

---

## 1. 版本与指南对应表

- 面向当前源码开发时请读 **[v2.7 开发指南](Ext-Plugin-API-v2.7.zh-CN.md)**。本地联调可使用项目引用或本地 NuGet 包。
- 需要兼容旧版宿主时，应按目标支持的**最低宿主 API 版本**查阅对应文档，避免误用高版本新增接口。

| API 版本 | 指南入口 | 对应宿主版本范围 | SDK 包 / 引用方式 | 本版本核心能力与变更 |
|---|---|---|---|---|
| **v2.7**（开发版） | [Ext Plugin API v2.7 开发指南](Ext-Plugin-API-v2.7.zh-CN.md) | `v6.6.20-ext.1+v2.7` | 项目 / DLL / 本地包 `2.7.0` | [主题控件](Ext-Plugin-API-v2.7.zh-CN.md#themed-controls)、[自由组合布局](Ext-Plugin-API-v2.7.zh-CN.md#box-layout)、[自定义文字配色](Ext-Plugin-API-v2.7.zh-CN.md#text-appearance)、[进度环](Ext-Plugin-API-v2.7.zh-CN.md#progress-ring)、[表格增强与命中](Ext-Plugin-API-v2.7.zh-CN.md#row-details)、[原生参数行四向插入](Ext-Plugin-API-v2.7.zh-CN.md#parameter-insertions)、[未保存参数快照与临时子页](Ext-Plugin-API-v2.7.zh-CN.md#parameter-subpage)、[背景映射](Ext-Plugin-API-v2.7.zh-CN.md#backdrop)、[静默更新](Ext-Plugin-API-v2.7.zh-CN.md#silent-restore)与 `LocateInput`。 |
| **v2.6** | [Ext Plugin API v2.6 开发指南](Ext-Plugin-API-v2.6.zh-CN.md) | `v6.6.3-ext.1+v2.6` ～ `v6.6.16-ext.1+v2.6` | NuGet `2.6.0` / 项目 / DLL | 新增编码队列右键菜单（`host.ContextMenus`）、插件详情元数据（`plugin-metadata.json`）；手动放入的新插件默认禁用，首次启用显示安全提示。 |
| **v2.5** | [Ext Plugin API v2.5 开发指南](Ext-Plugin-API-v2.5.zh-CN.md) | `v6.1.40-ext.1+v2.5` ～ `v6.6.3-ext.1+v2.5` | NuGet `2.5.0` / 项目 / DLL | 新增统一预设总览行提供器（`host.PresetOverview`）；涵盖 6.5+ 宿主迁移至 .NET 11、LakeUI 5.x GPU 合成规则、6.5.1 导航区域调整与双入口降级逻辑。 |
| **v2.4** | [Ext Plugin API v2.4 开发指南](Ext-Plugin-API-v2.4.zh-CN.md) | `v6.1.39-ext.3+v2.4` | NuGet `2.4.0` / 项目 / DLL | 新增主导航/参数导航页面入口（`host.PageEntries`）、编码队列顶栏控件（`host.EncodingQueueToolbar`）与插件管理内设置页（`host.PluginSettings`）。 |
| **v2.3** | [Ext Plugin API v2.3 开发指南](Ext-Plugin-API-v2.3.zh-CN.md) | `v6.1.39-ext.1+v2.3` ～ `v6.1.39-ext.2+v2.3` | NuGet `2.3.0` / 项目 / DLL | 新增参数面板页面与控件目录（`host.ParameterPanel`）、任意页插槽与 `Cleanup`、声明式 FFmpeg 参数与队列托管外部命令步骤（`host.Commands`）、插件管理页与全局执行顺序、NuGet 分发及一键部署目标。 |
| **v2.2** | [Ext Plugin API v2.2 开发指南](Ext-Plugin-API-v2.2.zh-CN.md) | `v6.1.30-ext.1+v2.2` | 项目 / DLL（无 NuGet 包） | Ext v2 基础契约：视频质量页 6 个锚点与安全下拉选项（`host.Ui`）、14 阶段处理链（`host.Pipeline`）、原生行为点（`host.Behaviors`）、资源租约（`host.Resources`）、任务进度与结构化结果。 |

---

## 2. 按功能需求确定最低 API 版本

| 功能需求 | 最低 API 版本 | 首选接口 / 机制 | 参考章节（最新版 / 最低版） |
|---|---|---|---|
| 创建跟随宿主样式的控件或页面，排列字段和同行按钮 | **v2.7** | `host.ControlFactory` | [控件对照表](Ext-Plugin-API-v2.7.zh-CN.md#control-map) · [创建和布局](Ext-Plugin-API-v2.7.zh-CN.md#themed-controls) |
| 带禁用项的下拉框、圆角卡片和信息图标 | **v2.7** | `CreateChoiceBox`、`Surface`、`ToolTip` | [下拉选项](Ext-Plugin-API-v2.7.zh-CN.md#choice-box) · [卡片和提示](Ext-Plugin-API-v2.7.zh-CN.md#surfaces) |
| 显示多列表格、预设列表或只读总览、命令和日志 | **v2.7** | `CreateTable`、`CreateListBox`、`CreateTextViewer` | [表格](Ext-Plugin-API-v2.7.zh-CN.md#tables) · [文本视图](Ext-Plugin-API-v2.7.zh-CN.md#text-viewer) |
| 添加开关、滑块、进度条和未知耗时进度环 | **v2.7** | `CreateSwitch`、`CreateSlider`、`CreateProgressBar`、`CreateProgressRing` | [数值与进度环](Ext-Plugin-API-v2.7.zh-CN.md#value-controls) · [进度环](Ext-Plugin-API-v2.7.zh-CN.md#progress-ring) |
| 自由组合横排、竖排、二维网格布局，或自定义文字/前缀配色与字号 | **v2.7** | `CreateHorizontalLayout`/`Vertical`/`Grid`、`ForeColor`/`PrefixForeColor` | [自由组合布局](Ext-Plugin-API-v2.7.zh-CN.md#box-layout) · [文字配色](Ext-Plugin-API-v2.7.zh-CN.md#text-appearance) |
| 在原生参数控件左/右侧或配对组上/下方插入插件控件，或读取未保存预设、打开临时子页 | **v2.7** | `host.ParameterInsertions`、`GetParameterPanel()` | [参数行相对插入](Ext-Plugin-API-v2.7.zh-CN.md#parameter-insertions) · [未保存快照与临时子页](Ext-Plugin-API-v2.7.zh-CN.md#parameter-subpage) |
| 在一个插件入口添加二级导航，或者点击按钮弹出多级菜单 | **v2.7** | `CreateTabList`、`CreatePopupMenu` | [导航与菜单](Ext-Plugin-API-v2.7.zh-CN.md#secondary-tabs) |
| 以「定位输入」为锚点插入新项或替换原生操作 | **v2.7** | `host.ContextMenus`、`LocateInput` | [检查可用目标](Ext-Plugin-API-v2.7.zh-CN.md#encoding-queue-context-menu) |
| 下拉框选中后保留「媒体类型」，或只在空白时显示「元数据选项」 | **v2.7** | `PrefixText`、`Placeholder` | [两种下拉框写法](Ext-Plugin-API-v2.7.zh-CN.md#control-prefix) |
| 自行排版，只想让底板跟随宿主背景，或单独关闭本页映射 | **v2.7** | `host.Backdrop.CreatePanel()` 或 `IExtPage.Mode` | [背景映射](Ext-Plugin-API-v2.7.zh-CN.md#backdrop) |
| 恢复预设时避免控件事件回写旧值 | **v2.7** | `SuppressValueNotifications()` | [恢复预设](Ext-Plugin-API-v2.7.zh-CN.md#silent-restore) |
| 在主窗口最左侧末尾追加独立页面、调用官方入队或订阅官方队列事件 | 官方 API（无需 Ext） | `Entry` / `SetHost_*` | [v2.7 官方 API 与双入口](Ext-Plugin-API-v2.7.zh-CN.md#official-api-first) |
| 在视频质量页嵌入控件、给质量下拉框添加安全选项、接入 14 个任务阶段或后处理（如 VMAF） | **v2.2** | `host.Ui`、`host.Pipeline`、`host.Behaviors`、`host.Resources` | [v2.7](Ext-Plugin-API-v2.7.zh-CN.md#quick-selection) · [v2.2](Ext-Plugin-API-v2.2.zh-CN.md#quick-selection) |
| 在任意参数页（音频、编码器、滤镜等）添加控件或读写原生控件 | **v2.3** | `host.ParameterPanel` + `host.Ui.Register` + `ExtPluginControlAccess` | [v2.7 模块 B](Ext-Plugin-API-v2.7.zh-CN.md#module-b-parameters) · [v2.3 模块 A](Ext-Plugin-API-v2.3.zh-CN.md#module-b-parameters) |
| 追加 FFmpeg 参数且预览、模板与执行一致，或将外部 EXE 交由队列统一执行 | **v2.3** | `host.Commands.RegisterParameterProvider` / `RegisterStepProvider` | [v2.7 模块 C](Ext-Plugin-API-v2.7.zh-CN.md#module-c-commands) · [v2.3 模块 B](Ext-Plugin-API-v2.3.zh-CN.md#module-c-commands) |
| 在主导航或参数面板一级导航的指定位置插入一个或多个页面 | **v2.4** | `host.PageEntries.RegisterPage` | [v2.7 模块 A](Ext-Plugin-API-v2.7.zh-CN.md#module-a-navigation-menus) · [v2.4 模块 A](Ext-Plugin-API-v2.4.zh-CN.md#module-a-navigation) |
| 在编码队列顶部按钮旁插入自定义控件 | **v2.4** | `host.EncodingQueueToolbar.RegisterControl` | [v2.7 模块 A](Ext-Plugin-API-v2.7.zh-CN.md#encoding-queue-toolbar) · [v2.4 模块 A](Ext-Plugin-API-v2.4.zh-CN.md#encoding-queue-toolbar) |
| 仅提供一个插件设置页，不占用主窗口最左侧导航 | **v2.4** | `host.PluginSettings.RegisterPage` | [v2.7 模块 A](Ext-Plugin-API-v2.7.zh-CN.md#plugin-settings-page) · [v2.4 模块 A](Ext-Plugin-API-v2.4.zh-CN.md#plugin-settings-page) |
| 在参数面板、预设管理等全部总览视图统一展示插件私有参数 | **v2.5** | `host.PresetOverview.RegisterRowProvider` | [v2.7 模块 B](Ext-Plugin-API-v2.7.zh-CN.md#preset-overview) · [v2.5 模块 B](Ext-Plugin-API-v2.5.zh-CN.md#preset-overview) |
| 在编码队列列表右键菜单增加操作、修改文字或替换原生点击行为 | **v2.6** | `host.ContextMenus.RegisterItem` / `ReplaceItem` | [v2.7 模块 A](Ext-Plugin-API-v2.7.zh-CN.md#encoding-queue-context-menu) · [v2.6 模块 A](Ext-Plugin-API-v2.6.zh-CN.md#encoding-queue-context-menu) |
| 在插件管理详情卡片展示描述、作者、贡献者、许可证及联系链接 | **v2.6**（官方/Ext 通用） | 嵌入 `plugin-metadata.json` | [v2.7 插件详情元数据](Ext-Plugin-API-v2.7.zh-CN.md#plugin-metadata) · [v2.6 插件详情元数据](Ext-Plugin-API-v2.6.zh-CN.md#plugin-metadata) |

---

## 3. 指南结构说明

各版本均按五部分组织。v2.7 把图文步骤、示例代码和接口说明放在对应功能下。想直接运行示例，可从[第 2.5 节](Ext-Plugin-API-v2.7.zh-CN.md#run)开始。

1. **第 1 部分：接口选型与架构概览**
   列出官方 API 与 Ext API 的分工、按功能需求索引接口、数据流关系及常见插件结构组合，用于确定插件所需接口与阅读范围。
2. **第 2 部分：项目配置与入口**
   说明运行时目录组成、开发环境、项目配置、入口实现、双入口加载顺序及宿主总入口 `IExtFFmpegFreeUIHost` 的全部成员。
3. **第 3 部分：能力模块（按需阅读）**
   按功能查阅导航、队列、参数、预设、命令、任务处理链和资源协调。v2.7 另收录主题控件和背景映射。
4. **第 4 部分：构建、部署与调试**
   说明编译、一键部署或手动安装、断点调试与发布包检查项。
5. **第 5 部分：常见问题与公共类型索引**
   按问题域归类常见排查项，并列出该版本 SDK 的全部公共类型。

---

## 4. 跨版本兼容性

- `FFmpegFreeUI.Ext.PluginSdk` 的 `AssemblyVersion` 固定为 `2.0.0.0`。v2.7 保留已发布的 v2.x 契约，旧插件无需为新接口重新编译。直接使用 LakeUI 或其他库的插件仍需核对这些依赖的兼容性。
- **能力检查**：程序集引用版本 `2.0.0.0` 不代表最低功能版本。插件应在 `Initialize(host)` 中检查 `host.ApiVersion`，并结合 `AvailableTargets`、`AvailableAnchors`、`AvailableStages` 确认具体能力。
- 同一 DLL 要兼容旧宿主时，先检查 `host.ApiVersion`，再在独立的非内联方法中访问新成员和类型。参见 [v2.7 兼容写法](Ext-Plugin-API-v2.7.zh-CN.md#themed-controls)。
- **仓库示例**：
  - [C# v2.7 文件名预览教程工程](../Samples/FFmpegFreeUI.Ext.NamePreview/README.md)：精简入门，演示主页面、背景开关设置页与原生质量页用途备注 + 预设总览闭环。
  - [C# v2.7 主题控件与背景映射](../Samples/FFmpegFreeUI.Ext.ThemedControls/README.md)：只引用 SDK，完整演示 4 个子页（含组合布局、进度环、自定义配色与表格命中）、质量页临时子页、设置页底板和队列顶栏。
  - [C# v2.7 原生参数行四向插入](../Samples/FFmpegFreeUI.Ext.ParameterInsertions/README.md)：只引用 SDK，演示在解码设置左右同行插入与在剪辑区间整组上下插入。
  - [C# v2.6 综合示例](../Samples/FFmpegFreeUI.Ext.PluginApi.Sample/README.md)：覆盖右键菜单、插件元数据、预设总览、导航页面、队列工具栏、设置页、参数目录、声明式命令与 SHA-256 后处理。
  - [VB.NET v2.2 兼容基线示例](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/README.md)：仅使用 v2.2 契约，演示传统锚点、14 阶段处理链与 VMAF 后处理。
  - [LakeUI 背景测试插件](../Samples/FFmpegFreeUI.Ext.BackgroundTest/README.md)：演示 v2.4+ 导航页与设置页接入 LakeUI 5 `ModernPanel1` 背景映射。
