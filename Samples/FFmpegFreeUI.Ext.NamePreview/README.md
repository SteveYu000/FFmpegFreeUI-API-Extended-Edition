# 文件名预览 · Ext v2.7 教程配套工程

[图文开发指南](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#run) · [页面布局](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#layout) · [背景开关](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#page-background) · [用途备注](../../doc/Ext-Plugin-API-v2.7.zh-CN.md#preset) · [UI 设计规范](../../doc/Plugin-UI-Guidelines.zh-CN.md)

本工程是开发指南的配套练习。打开解决方案中的 `Samples → FFmpegFreeUI.Ext.NamePreview` 即可浏览和调试。宿主不依赖此工程，默认配置下编译解决方案不会自动安装示例。

同一个插件注册了主页面、齿轮设置页和原生质量页中的备注字段。它只使用 Ext SDK。文件名是界面预览，不会读写媒体或更改编码命令。只有按下「应用备注」并另存预设，备注才会随这份预设写到磁盘。

![文件名预览页与本页背景开关](../../doc/images/plugin-ui/preview-page.png)

## 运行

1. 在 Windows 安装 .NET 10 或 11 SDK。准备带同版 Ext Host 和 SDK 的 v2.7 测试程序，运行宿主需要 .NET 11 桌面运行时。
2. 关闭测试程序，打开 PowerShell，在**本项目所在目录**执行下面的命令。把安装路径换成包含 `FFmpegFreeUI.exe` 的目录。
3. 打开「插件管理」，选中「文件名预览」，确认信任后启用并重启。

```powershell
$install = 'D:\Apps\3FUI-Test'
dotnet build .\FFmpegFreeUI.Ext.NamePreview.csproj -c Release -t:ExtDeployFFmpegFreeUIPlugin "-p:ExtFFmpegFreeUIInstallDir=$install"
```

只编译时执行 `dotnet build .\FFmpegFreeUI.Ext.NamePreview.csproj -c Release`，插件输出为 `bin\Release\net10.0-windows10.0.17763.0\NamePreview.3fui.dll`。不要把主程序、Host、SDK 或 LakeUI 复制进 `Plugin`。

## 按文件阅读

| 源码 | 改哪里试一试 | 应看到什么 |
|---|---|---|
| [FFmpegFreeUI.Ext.NamePreview.csproj](FFmpegFreeUI.Ext.NamePreview.csproj) | 查看 SDK 引用和部署目标 | 在仓库内可直接构建。在其他目录使用时，可加 `-p:ExtSdkDir="D:\src\FFmpegFreeUI-API-Extended-Edition\FFmpegFreeUI.Ext.PluginSdk"` 指向 SDK 源码目录 |
| [Plugin.cs](Plugin.cs) | 看 `Register` 中两个独立的服务判断 | 主题控件可用时注册预览和备注，背景服务可用时注册设置页 |
| [PreviewPage.cs](PreviewPage.cs) | 更换用途、关闭总开关、恢复默认、本页切换背景 | 预览和状态提示同步变化，其他页面保持原样 |
| [SettingsPage.cs](SettingsPage.cs) | 打开齿轮，关闭跟随，再返回详情重开 | 原生工具条按系统颜色绘制，下方底板单独切换。重开会构造新实例 |
| [PresetNote.cs](PresetNote.cs) | 给两份预设应用不同用途备注，在预设管理中分别单击 | 总览显示当前选中的预设备注，双击才把该预设加载到参数面板 |
| [plugin-metadata.json](plugin-metadata.json) | 改描述后重新编译和部署 | 插件详情显示新的说明 |

从本工程开始开发自己的插件时，请同时修改 `AssemblyName`、`Id` 和 `DisplayName`，让程序集名仍以 `.3fui` 结尾。需要更多控件时，参看[完整控件示例](../FFmpegFreeUI.Ext.ThemedControls/README.md)。
