# Ext API v2.7 主题控件与背景映射示例

[图文开发指南](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#themed-controls) · [文件名预览练习](../FFmpegFreeUI.Ext.NamePreview/README.md) · [插件 UI 设计规范](../../doc/Plugin-UI-Guidelines.zh-CN.md) · [二级导航示例](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#tabs)

![文件与列表页的二级导航、表格、列表和后缀操作](../../doc/images/plugin-ui/secondary-nav.png)

[示例源码](ThemedControlsPlugin.cs)只引用 Ext SDK，目标为 `net10.0-windows10.0.17763.0`。插件不需要引用 LakeUI、主程序或 PluginHost。完整契约见[开发指南](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#themed-controls)。

| 在哪里看 | 如何验证 | 对应接口 |
|---|---|---|
| 左侧「主题控件示例」 → 参数设置 | 切换编码标准、输入自定义帧率，查看两行预览。取消勾选可禁用整组，点击「恢复默认」还原四个字段。 | `host.ControlFactory.CreatePage()`、`AddFieldGroup()` |
| 同一页的「视频参数」 | 选中后「编码标准」「帧率」仍保留，「元数据选项」被选中值取代。输入比特率后，「比特率」仍保留，「自动」消失。 | [`PrefixText` 和 `Placeholder`](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#control-prefix) |
| 同一页的「页面背景」 | 在继承和主题纯色之间切换。普通模式下两者都可能是同一种底色，状态文字说明当前选择。 | `page.Mode`、`page.EffectiveMode` |
| 文件与列表 | 在表格里多选或双击一行。设备列表中分组标题和灰色的「硬件编码」不可选。点击「后缀」选择子菜单中的格式。 | `CreateTable`、`CreateListBox`、`CreateChoiceBox`、`CreatePopupMenu` |
| 输出与日志 | 对比总览的行号、视频和音频的颜色以及命令高亮。拖动滑块，观察进度。关闭记录后再拖动，进度条仍更新。 | `CreateTextViewer`、`CreateSwitch`、`CreateSlider`、`CreateProgressBar` |
| 组合布局 | 缩小窗口看字段换行，取消行内说明，右键点选区外的一行，试用进度环和恢复配色。 | [横排、竖排、网格](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#box-layout)、`HitTest`、`UpdateRow`、`CreateProgressRing` |
| 参数面板 → 视频参数 → 质量 → 预览当前参数 | 编辑「质量备注」，点原生质量值右侧的按钮。窄窗放不下时按钮换到下一行。返回再编辑，重新打开可检查未保存的 JSON。若宿主未开放此位置，按钮跟随备注框。 | [`ParameterInsertions`](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#parameter-insertions)、[`CapturePresetJson()` 和 `CreateSubPage()`](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#parameter-subpage) |
| 四个子页面 | 切换二级侧栏。分区的圆角底板使用 `Surface`，鼠标指向标题旁的 i 查看提示。 | `CreateTabList`、`AddPage`、`ToolTip` |
| 插件管理 → 本插件 → 齿轮 | 用一个普通 WinForms 按钮切换设置页底板。返回再打开会重新创建设置页。 | `host.Backdrop.CreatePanel()` |
| 参数面板 → 视频参数 → 质量 | 输入质量备注，保存并重新载入预设。备注只写入示例插件的预设状态。 | `host.Ui.Register`、`SuppressValueNotifications()` |
| 编码队列 → 定位右侧 | 点击「标记」切换文字和语义色。 | `host.EncodingQueueToolbar.RegisterControl` |

本示例不修改实际编码命令，不保存主页面的演示值，也不会更改宿主和其他插件的背景选择。映射需要宿主本身已启用个性化。第三方子控件仍然负责绘制自己的区域。

![组合布局示例的前缀颜色、行内任务说明及底部进度环](../../doc/images/plugin-ui/row-hit-ring.png)

## 从仓库根目录构建

```powershell
dotnet build .\Samples\FFmpegFreeUI.Ext.ThemedControls\FFmpegFreeUI.Ext.ThemedControls.csproj -c Release
```

先退出测试用的 FFmpegFreeUI。将下方目录换为含 v2.7 主程序、PluginHost 和 PluginSdk 的目录，再执行部署命令。

```powershell
dotnet build .\Samples\FFmpegFreeUI.Ext.ThemedControls\FFmpegFreeUI.Ext.ThemedControls.csproj -c Release -t:ExtDeployFFmpegFreeUIPlugin -p:ExtFFmpegFreeUIInstallDir="D:\Apps\FFmpegFreeUI-API-Extended-Edition"
```

也可以只复制输出中的 `FFmpegFreeUI.Ext.ThemedControls.3fui.dll` 到 `Plugin`。首次放入后，在插件管理页启用可信插件并重启。使用 v2.6 宿主时，入口只记录版本提示并跳过新界面注册。兼容检查见 [Initialize 与 Register](ThemedControlsPlugin.cs)。
