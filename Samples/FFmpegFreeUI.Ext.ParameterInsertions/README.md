# 参数行插入示例

这个 C# 插件直接在「参数面板」的两个已有页面中显示。它只引用 Ext SDK 和 .NET，使用宿主的主题控件。安装后无需寻找新的左侧入口。

| 去哪里看 | 原生目标 | 插入方向 | 试一试 |
|---|---|---|---|
| 解码设置 → CPU 解码线程数 | `decoder` / `MTB_CPU解码线程数` | 左侧 `Left`、右侧 `Right` | 在左边选 8，再点右边的「填入」。选择「自动」后点「填入」会清空线程数。 |
| 剪辑区间 → 时间点 | `trim` / `MTB_入点` 和 `MTB_出点` | 整组上方 `Above`、下方 `Below` | 填入 `00:00:10.250` 和 `00:01:15.750`，切换时长单位，结果为 `00:01:05.500`、`65.5 s` 或 `65500 ms`。 |

## 构建与安装

需要配套提供 [`host.ParameterInsertions`](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#parameter-insertions) 的 v2.7 开发版主程序、PluginHost 和 SDK。部分较早的同版本开发包中还没有这个接口。

在仓库根目录运行以下命令。

```powershell
dotnet build "Samples/FFmpegFreeUI.Ext.ParameterInsertions/FFmpegFreeUI.Ext.ParameterInsertions.csproj" -c Release
```

将 工程的 `bin/Release/net10.0-windows10.0.17763.0/` 中的 `ParameterInsertions.3fui.dll` 通过插件管理页安装并重启。若手动复制到程序的 `Plugin` 目录，需在插件管理页启用并重启。无需复制 SDK、宿主或 LakeUI。使用其他目录的 SDK 源码时，构建命令可追加 `-p:ExtSdkDir="D:\SDK\FFmpegFreeUI.Ext.PluginSdk"`。

## 左右插入与显式写入

![原生 CPU 解码线程数左侧的快捷值和右侧的填入按钮](../../doc/images/plugin-ui/decoder-insertions.png)

[Plugin.cs](Plugin.cs) 的 `RegisterThreads` 向同一字段注册两个工厂。下拉框默认显示示例值 4，只有按下「填入」才会覆盖当前面板的原生线程数。这个变动会随用户后续保存预设或创建任务生效。插件不主动写入预设文件，也不启动任务。空间不足时，宿主会把放不下的控件移到下一行。

## 整组上下插入与只读联动

![时长单位在入点、出点标题上方，区间时长在两个输入框下方](../../doc/images/plugin-ui/trim-insertions.png)

`RegisterDuration` 在两个标题的上方放单位选择器，在两个输入框的下方放只读结果。每个面板用自己的 `SurfaceId` 关联控件，`Cleanup` 解除原生字段上的事件订阅。使用者修改任意时间或单位都会触发 [ClipRange.cs](ClipRange.cs) 的计算。

支持 `时:分:秒` 及 1～3 位小数，小时可超过 24。入点留空按零计算，出点留空时提示补填。显示值仅表示两个时间点之差，不读取媒体时长，也不判断剪辑模式及关键帧对实际输出的影响。

## 换成其他位置

在 `Register` 的 `Find` 调用中替换页面 ID、控件名和所需方向。先从 `host.ParameterPanel.AvailableControls` 确认目标唯一，再使用描述符提供的 `AnchorId`。查询 `GetPositions` 可以检查多个方向，调用 `RegisterControl` 时一次只传一个方向。目标不存在或方向不支持时，示例会跳过对应功能并记录日志。

[参数面板控件目录](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#parameter-panel-catalog) · [SDK 接口定义](../../FFmpegFreeUI.Ext.PluginSdk/ParameterPanel/ParameterInsertionContracts.cs) · [插件 UI 规范](../../doc/Plugin-UI-Guidelines.zh-CN.md)
