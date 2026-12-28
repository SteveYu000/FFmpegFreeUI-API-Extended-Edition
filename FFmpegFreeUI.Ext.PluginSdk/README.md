# FFmpegFreeUI Ext Plugin SDK

这是 FFmpegFreeUI API Extended Edition 的 Ext Plugin API 编译期合同包。插件只需引用本 SDK，不要引用 `FFmpegFreeUI.exe` 或 `FFmpegFreeUI.Ext.PluginHost.dll`。

[v2.7 插件开发指南](https://github.com/SteveYu000/FFmpegFreeUI-API-Extended-Edition/blob/main/doc/Ext-Plugin-API-v2.7.zh-CN.md) · [插件 UI 设计规范](https://github.com/SteveYu000/FFmpegFreeUI-API-Extended-Edition/blob/main/doc/Plugin-UI-Guidelines.zh-CN.md) · [教程配套工程](https://github.com/SteveYu000/FFmpegFreeUI-API-Extended-Edition/tree/main/Samples/FFmpegFreeUI.Ext.NamePreview)

SDK 包通过 [NuGet.org](https://www.nuget.org/packages/FFmpegFreeUI.Ext.PluginSdk) 分发。请选择与目标宿主匹配的已发布版本。以下命令适用于源中已有 `2.7.0` 时。开发期可使用教程配套工程的项目引用或本地包。

```powershell
dotnet add package FFmpegFreeUI.Ext.PluginSdk --version 2.7.0
```

然后确认插件项目至少包含：

```xml
<PropertyGroup>
  <TargetFramework>net10.0-windows10.0.17763.0</TargetFramework>
  <UseWindowsForms>true</UseWindowsForms>
  <AssemblyName>MyCompany.MyPlugin.3fui</AssemblyName>
</PropertyGroup>

<ItemGroup>
  <PackageReference Include="FFmpegFreeUI.Ext.PluginSdk"
                    Version="2.7.0"
                    PrivateAssets="all"
                    ExcludeAssets="runtime" />
</ItemGroup>
```

`PrivateAssets="all"` 避免 SDK 成为传递依赖，`ExcludeAssets="runtime"` 避免把 SDK 私有副本复制进插件输出。包内同时包含 XML API 文档和通过 `buildTransitive` 自动导入的一键部署目标。

v2.7 提供两项可独立使用的界面服务。`host.ControlFactory` 创建主题控件和自适应页面，包括表格、带独立值的选项、总览、二级侧栏及插件自己的弹出菜单。`host.Backdrop.CreatePanel()` 为已有布局提供背景底板。SDK 无需引用 LakeUI。两项服务均为可选能力，兼容旧宿主时应先判断 `host.ApiVersion`，再调用独立的非内联方法访问新成员。

下拉框和单行文本框用 `PrefixText` 显示常驻名称，`Placeholder` 只在空值时显示。可以同时设置这两项。用 `ExtFieldOptions.Caption` 把标题放到输入框上方。

队列菜单通过 `host.ContextMenus` 注册。v2.7 新增「定位输入」目标 `ExtFFmpegFreeUIEncodingQueueMenuTargets.LocateInput`，旧宿主请先检查 `AvailableTargets`。

[主题控件与背景映射示例](https://github.com/SteveYu000/FFmpegFreeUI-API-Extended-Edition/tree/main/Samples/FFmpegFreeUI.Ext.ThemedControls) · [宿主控件对照表](https://github.com/SteveYu000/FFmpegFreeUI-API-Extended-Edition/blob/main/doc/Ext-Plugin-API-v2.7.zh-CN.md#control-map) · [两种下拉框写法](https://github.com/SteveYu000/FFmpegFreeUI-API-Extended-Edition/blob/main/doc/Ext-Plugin-API-v2.7.zh-CN.md#control-prefix) · [背景映射](https://github.com/SteveYu000/FFmpegFreeUI-API-Extended-Edition/blob/main/doc/Ext-Plugin-API-v2.7.zh-CN.md#backdrop)

可以为当前 PowerShell 会话配置 FFmpegFreeUI 根目录：

```powershell
$env:EXT_FFMPEGFREEUI_INSTALL_DIR = "D:\Apps\FFmpegFreeUI-API-Extended-Edition"
```

也可以写入当前用户环境变量，供以后打开的 IDE 和终端使用：

```powershell
[Environment]::SetEnvironmentVariable(
  "EXT_FFMPEGFREEUI_INSTALL_DIR",
  "D:\Apps\FFmpegFreeUI-API-Extended-Edition",
  "User")
```

重新打开 IDE 或终端后，执行：

```powershell
dotnet build -c Debug -t:ExtDeployFFmpegFreeUIPlugin
```

也可以不设置环境变量，按次指定目标目录：

```powershell
dotnet build -c Release -t:ExtDeployFFmpegFreeUIPlugin `
  -p:ExtFFmpegFreeUIInstallDir="D:\Apps\FFmpegFreeUI-API-Extended-Edition"
```

目标会还原并编译插件，把 `*.3fui.dll`、可复制依赖以及 Debug 符号增量复制到 FFmpegFreeUI 的 `Plugin` 目录；不会清空该目录，也不会部署 SDK、PluginHost、主程序或 LakeUI 的私有副本。部署前请完全退出 FFmpegFreeUI，以免 DLL 被占用。

完整开发环境、部署约定与 v2.2～v2.7 分版本 API 开发指南见 [Ext Plugin API v2 开发指南导航](https://github.com/SteveYu000/FFmpegFreeUI-API-Extended-Edition/blob/main/doc/Ext-Plugin-API-v2.zh-CN.md)。
