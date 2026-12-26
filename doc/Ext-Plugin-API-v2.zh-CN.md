# FFmpegFreeUI Ext Plugin API v2 插件开发指南导航

FFmpegFreeUI Ext Plugin API `v2.2` 至 `v2.6` 分别提供独立的插件开发指南。每份文档严格对应对应版本的 SDK 公共契约与宿主行为。开发者可根据目标支持的最低宿主版本选择对应文档，并按功能需求查阅相关模块。

---

## 1. 版本与指南对应表

- 面向最新版 FFmpegFreeUI 开发新插件时，建议使用 **[v2.6 开发指南](Ext-Plugin-API-v2.6.zh-CN.md)**。
- 需要兼容旧版宿主时，应按目标支持的**最低宿主 API 版本**查阅对应文档，避免误用高版本新增接口。

| API 版本 | 指南入口 | 对应宿主版本范围 | SDK 包 / 引用方式 | 本版本核心能力与变更 |
|---|---|---|---|---|
| **v2.6**（最新） | [Ext Plugin API v2.6 开发指南](Ext-Plugin-API-v2.6.zh-CN.md) | `v6.6.3-ext.1+v2.6` ～ `v6.6.15-ext.1+v2.6` | NuGet `2.6.0` / 项目 / DLL | 新增编码队列右键菜单（`host.ContextMenus`）、插件详情元数据（`plugin-metadata.json`）；手动放入的新插件默认禁用，首次启用显示安全提示。 |
| **v2.5** | [Ext Plugin API v2.5 开发指南](Ext-Plugin-API-v2.5.zh-CN.md) | `v6.1.40-ext.1+v2.5` ～ `v6.6.3-ext.1+v2.5` | NuGet `2.5.0` / 项目 / DLL | 新增统一预设总览行提供器（`host.PresetOverview`）；涵盖 6.5+ 宿主迁移至 .NET 11、LakeUI 5.x GPU 合成规则、6.5.1 导航区域调整与双入口降级逻辑。 |
| **v2.4** | [Ext Plugin API v2.4 开发指南](Ext-Plugin-API-v2.4.zh-CN.md) | `v6.1.39-ext.3+v2.4` | NuGet `2.4.0` / 项目 / DLL | 新增主导航/参数导航页面入口（`host.PageEntries`）、编码队列顶栏控件（`host.EncodingQueueToolbar`）与插件管理内设置页（`host.PluginSettings`）。 |
| **v2.3** | [Ext Plugin API v2.3 开发指南](Ext-Plugin-API-v2.3.zh-CN.md) | `v6.1.39-ext.1+v2.3` ～ `v6.1.39-ext.2+v2.3` | NuGet `2.3.0` / 项目 / DLL | 新增参数面板页面与控件目录（`host.ParameterPanel`）、任意页插槽与 `Cleanup`、声明式 FFmpeg 参数与队列托管外部命令步骤（`host.Commands`）、插件管理页与全局执行顺序、NuGet 分发及一键部署目标。 |
| **v2.2** | [Ext Plugin API v2.2 开发指南](Ext-Plugin-API-v2.2.zh-CN.md) | `v6.1.30-ext.1+v2.2` | 项目 / DLL（无 NuGet 包） | Ext v2 基础契约：视频质量页 6 个锚点与安全下拉选项（`host.Ui`）、14 阶段处理链（`host.Pipeline`）、原生行为点（`host.Behaviors`）、资源租约（`host.Resources`）、任务进度与结构化结果。 |

---

## 2. 按功能需求确定最低 API 版本

| 功能需求 | 最低 API 版本 | 首选接口 / 机制 | 参考章节（最新版 / 最低版） |
|---|---|---|---|
| 在主窗口最左侧末尾追加独立页面、调用官方入队或订阅官方队列事件 | 官方 API（无需 Ext） | `Entry` / `SetHost_*` | [v2.6 官方 API 与双入口](Ext-Plugin-API-v2.6.zh-CN.md#official-api-first) |
| 在视频质量页嵌入控件、给质量下拉框添加安全选项、接入 14 个任务阶段或后处理（如 VMAF） | **v2.2** | `host.Ui`、`host.Pipeline`、`host.Behaviors`、`host.Resources` | [v2.6](Ext-Plugin-API-v2.6.zh-CN.md#quick-selection) · [v2.2](Ext-Plugin-API-v2.2.zh-CN.md#quick-selection) |
| 在任意参数页（音频、编码器、滤镜等）添加控件或读写原生控件 | **v2.3** | `host.ParameterPanel` + `host.Ui.Register` + `ExtPluginControlAccess` | [v2.6 模块 B](Ext-Plugin-API-v2.6.zh-CN.md#module-b-parameters) · [v2.3 模块 A](Ext-Plugin-API-v2.3.zh-CN.md#module-b-parameters) |
| 追加 FFmpeg 参数且预览、模板与执行一致，或将外部 EXE 交由队列统一执行 | **v2.3** | `host.Commands.RegisterParameterProvider` / `RegisterStepProvider` | [v2.6 模块 C](Ext-Plugin-API-v2.6.zh-CN.md#module-c-commands) · [v2.3 模块 B](Ext-Plugin-API-v2.3.zh-CN.md#module-c-commands) |
| 在主导航或参数面板一级导航的指定位置插入一个或多个页面 | **v2.4** | `host.PageEntries.RegisterPage` | [v2.6 模块 A](Ext-Plugin-API-v2.6.zh-CN.md#module-a-navigation-menus) · [v2.4 模块 A](Ext-Plugin-API-v2.4.zh-CN.md#module-a-navigation) |
| 在编码队列顶部按钮旁插入自定义控件 | **v2.4** | `host.EncodingQueueToolbar.RegisterControl` | [v2.6 模块 A](Ext-Plugin-API-v2.6.zh-CN.md#encoding-queue-toolbar) · [v2.4 模块 A](Ext-Plugin-API-v2.4.zh-CN.md#encoding-queue-toolbar) |
| 仅提供一个插件设置页，不占用主窗口最左侧导航 | **v2.4** | `host.PluginSettings.RegisterPage` | [v2.6 模块 A](Ext-Plugin-API-v2.6.zh-CN.md#plugin-settings-page) · [v2.4 模块 A](Ext-Plugin-API-v2.4.zh-CN.md#plugin-settings-page) |
| 在参数面板、预设管理等全部总览视图统一展示插件私有参数 | **v2.5** | `host.PresetOverview.RegisterRowProvider` | [v2.6 模块 B](Ext-Plugin-API-v2.6.zh-CN.md#preset-overview) · [v2.5 模块 B](Ext-Plugin-API-v2.5.zh-CN.md#preset-overview) |
| 在编码队列列表右键菜单增加操作、修改文字或替换原生点击行为 | **v2.6** | `host.ContextMenus.RegisterItem` / `ReplaceItem` | [v2.6 模块 A](Ext-Plugin-API-v2.6.zh-CN.md#encoding-queue-context-menu) |
| 在插件管理详情卡片展示描述、作者、贡献者、许可证及联系链接 | **v2.6**（官方/Ext 通用） | 嵌入 `plugin-metadata.json` | [v2.6 插件详情元数据](Ext-Plugin-API-v2.6.zh-CN.md#plugin-metadata) |

---

## 3. 指南结构说明

`v2.2` 至 `v2.6` 五份开发指南均采用统一的五部分结构，便于按需求查阅：

1. **第 1 部分：接口选型与架构概览**
   列出官方 API 与 Ext API 的分工、按功能需求索引接口、数据流关系及常见插件结构组合，用于确定插件所需接口与阅读范围。
2. **第 2 部分：最小插件项目与入口**
   说明运行时目录组成、开发环境、项目配置、入口实现、双入口加载顺序及宿主总入口 `IExtFFmpegFreeUIHost` 的全部成员。
3. **第 3 部分：能力模块（按需阅读）**
   按功能域拆分为独立章节（导航与队列交互、参数面板与预设状态、声明式命令与外部步骤、任务处理链与并发、行为点与资源协调），每章列出适用场景、接口定义、代码示例与约束。
4. **第 4 部分：构建、部署与调试**
   说明编译、一键部署或手动安装、断点调试与发布包检查项。
5. **第 5 部分：常见问题与公共类型索引**
   按问题域归类常见排查项，并列出该版本 SDK 的全部公共类型。

---

## 4. 跨版本兼容性

- **二进制兼容**：`v2.x` 系列 `FFmpegFreeUI.Ext.PluginSdk` 的 `AssemblyVersion` 固定为 `2.0.0.0`，通过纯追加成员扩展 `IExtFFmpegFreeUIHost`。使用 `v2.2` ～ `v2.5` SDK 编译的 `*.3fui.dll` 可在 `v2.6` 宿主中直接运行。
- **能力检查**：程序集引用版本 `2.0.0.0` 不代表最低功能版本。插件应在 `Initialize(host)` 中检查 `host.ApiVersion`，并结合 `AvailableTargets`、`AvailableAnchors`、`AvailableStages` 确认具体能力。
- **单 DLL 向下兼容**：使用 `v2.6` SDK 编译但需要兼容 `v2.5` 宿主时，应将访问高版本新增接口及类型（如 `host.ContextMenus`）的代码放入独立的非内联方法，在确认 `host.ApiVersion` 满足要求后再调用，避免 JIT 提前解析旧版 SDK 中不存在的类型。
- **仓库示例**：
  - [C# v2.6 综合示例](../Samples/FFmpegFreeUI.Ext.PluginApi.Sample/README.md)：覆盖右键菜单、插件元数据、预设总览、导航页面、队列工具栏、设置页、参数目录、声明式命令与 SHA-256 后处理。
  - [VB.NET v2.2 兼容基线示例](../Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample/README.md)：仅使用 v2.2 契约，演示传统锚点、14 阶段处理链与 VMAF 后处理。
  - [LakeUI 背景测试插件](../Samples/FFmpegFreeUI.Ext.BackgroundTest/README.md)：演示 v2.4+ 导航页与设置页接入 LakeUI 5 `ModernPanel1` 背景映射。
