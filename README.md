# FFmpegFreeUI API Extended Edition

仓库标识：`FFmpegFreeUI-API-Extended-Edition`

当前开发版为 `v6.6.20-ext.1+v2.7`，官方基线 `v6.6.20`，扩展修订 `ext.1`，Ext API `v2.7`。

版本规则：`v{官方版本号}-ext.{扩展修订号}+v{Ext API 主版本.次版本}`。

本项目是 FFmpegFreeUI 的 API 扩展版。所有扩展程序集、公开合同类型及稳定 ID 均使用 `Ext` / `ext.` 前缀；官方插件接口保持原样，用于兼容官方插件。

## Ext Plugin API v2

**[v2.7 插件开发指南 · 图文教程与接口参考](doc/Ext-Plugin-API-v2.7.zh-CN.md)**　·　[插件 UI 设计规范](doc/Plugin-UI-Guidelines.zh-CN.md)　·　[教程配套工程](Samples/FFmpegFreeUI.Ext.NamePreview/README.md)　·　[按版本查接口](doc/Ext-Plugin-API-v2.zh-CN.md)

Ext Plugin API v2 补充官方插件 API 尚未提供的能力，主要包括：

- 用 `host.ControlFactory` 创建跟随宿主样式的表格、总览、字段、圆角卡片、二级侧栏和弹出菜单，或用 `host.Backdrop` 给自排版页面接入个性化背景。两者都只需引用 Ext SDK。[主题控件](doc/Ext-Plugin-API-v2.7.zh-CN.md#themed-controls) · [背景映射](doc/Ext-Plugin-API-v2.7.zh-CN.md#backdrop) · [可运行示例](Samples/FFmpegFreeUI.Ext.ThemedControls)
- 发现参数面板全部页面和原生控件，读取、修改、装饰或按资源租约替换控件；
- 用 `host.ParameterInsertions` 在开放的原生字段旁或整组上下插入控件。[解码设置与剪辑区间示例](Samples/FFmpegFreeUI.Ext.ParameterInsertions/README.md)
- 在每个参数页顶部或底部插入输入框、下拉框、按钮及任意 WinForms 控件，并把插件状态随 v6 预设保存；
- 在左侧主导航或参数面板一级导航的任意原生选项卡上方/下方插入任意数量的插件页面；
- 在编码队列顶部任意原生按钮的左侧/右侧插入自定义 WinForms 控件；
- 在编码队列列表的右键菜单中新增操作，或替换原生项的文字和操作。v2.7 新增「定位输入」目标 `LocateInput`。
- 在插件管理器中提供可选设置页，不占用主窗口最左侧导航；
- 基于宿主当前正在查看的完整预设生成插件私有参数总览行，使参数面板、预设管理和其他总览保持一致；
- 声明式追加 FFmpeg 参数，使参数预览、命令模板和实际执行使用同一结果；
- 把插件自定义外部命令注册为可预览、可取消、受退出码和日志统一管理的队列步骤；
- 在预设、队列、任务准备、命令构建、外部进程和任务终态阶段注册有序处理器；
- 在异步任务阶段接收停止令牌，并向原生任务日志报告进度和结构化结果。

### 与官方插件 API 的关系

插件应优先使用官方 `Entry` / `SetHost_*` 接口完成官方已经支持的功能，例如普通追加独立页面、调用官方入队和订阅官方事件；只有在需要指定页面入口的相对位置、插入编码队列工具栏、嵌入原生参数页、参与扩展处理链或取得任务取消令牌等官方接口无法提供的能力时，才使用 Ext Plugin API v2。

同一个 `*.3fui.dll` 可以同时提供官方 `Entry` 和 `IExtFFmpegFreeUIPlugin`。宿主会先注入官方回调，再初始化 Ext 入口，最后执行官方 `Entry()`，因此插件可以同时使用两套接口。

### 运行时组件

Ext Plugin API v2 是可选组件。只有程序根目录同时存在 `FFmpegFreeUI.Ext.PluginHost.dll` 和 `FFmpegFreeUI.Ext.PluginSdk.dll` 时才会启用。缺少任一组件或 Ext 不可用时，插件按官方约定尝试加载 `{AssemblyName}.Entry`，不因引用 SDK 提前拒绝。混合插件可自行降级到官方逻辑；没有官方入口或实际执行仍依赖缺失组件的插件会在“插件管理”页显示加载错误，主程序及其他插件继续运行。

### 插件管理与处理顺序

官方和 Ext 插件均可嵌入 `plugin-metadata.json`。插件管理页从 DLL 读取描述、作者、联系人、下载地址、反馈和源码链接，停用的插件也能查看。多个插件替换同一右键菜单项时，按管理页优先级使用第一个适用的替换。 [插件详情元数据](doc/Ext-Plugin-API-v2.7.zh-CN.md#plugin-metadata) · [右键菜单接口](doc/Ext-Plugin-API-v2.7.zh-CN.md#encoding-queue-context-menu)

主页面的“插件管理”可查看 `Plugin` 目录中的全部 `*.3fui.dll`、启用状态、官方/Ext/双接口类型、插件与程序集版本、Ext SDK 程序集引用版本、推断的最低 Ext API 版本及加载错误。Ext 插件还可以选择在详情卡片中注册设置齿轮，在插件管理页面内部显示自己的设置页。拖动列表或使用上移/下移即可设置插件优先级；同一官方队列事件及同一 Ext 处理阶段按列表从上到下串行进入插件，顺序修改对下一次调用立即生效。

由于官方插件没有统一的卸载协议，且程序集加载后不能从默认加载上下文安全移除，启用/禁用及新放入的 DLL 统一在重启后生效。配置保存在 `Plugin/ExtPluginManager.json`。从未设置过全局顺序时，Ext 处理器仍优先使用其原有 `Order`，以兼容旧插件；开发者手动排序后，列表优先级高于插件内部的 `Order`。

注意：这个顺序只能保证“同一事件或同一 Ext 阶段”内部的顺序，不能改变不同生命周期节点之间的固定顺序。所以，一个使用 Ext task.after-complete，另一个使用官方 task.completed，则由程序生命周期决定先后，管理页面不能把两者对调。官方插件自行启动后台任务，只能保证“启动后台任务”的顺序，不能保证后台任务完成的顺序。只有两个插件都监听官方api或者Ext，才能排序。

### 开发文档与示例

完整的接入方法、需求选型、架构模型与各版本能力说明，请阅读 [Ext Plugin API v2 插件开发指南导航](doc/Ext-Plugin-API-v2.zh-CN.md)，或直接打开对应版本的独立指南：[v2.7（开发版）](doc/Ext-Plugin-API-v2.7.zh-CN.md) · [v2.6](doc/Ext-Plugin-API-v2.6.zh-CN.md) · [v2.5](doc/Ext-Plugin-API-v2.5.zh-CN.md) · [v2.4](doc/Ext-Plugin-API-v2.4.zh-CN.md) · [v2.3](doc/Ext-Plugin-API-v2.3.zh-CN.md) · [v2.2](doc/Ext-Plugin-API-v2.2.zh-CN.md)。

仓库同时提供 [C# v2.6 综合示例](Samples/FFmpegFreeUI.Ext.PluginApi.Sample) 和 [VB.NET v2.2 兼容基线示例](Samples/FFmpegFreeUI.Ext.PluginApi.VbVmafSample)。C# 示例覆盖右键菜单、插件详情元数据、预设总览行、导航页面、编码队列工具栏控件、插件管理内设置页、动态参数控件、声明式参数和自定义命令步骤；两者分别以 SHA-256 与 VMAF 展示成功后处理。

SDK 已发布到 [NuGet.org](https://www.nuget.org/packages/FFmpegFreeUI.Ext.PluginSdk)，独立插件可通过 `PackageReference` 引用已发布的版本。联调 v2.7 时可直接引用 SDK 项目或使用本地包；源码引用和 DLL + XML 文档引用继续用于 SDK 联调与离线开发。`ExtDeployFFmpegFreeUIPlugin` MSBuild 目标可用一条命令完成插件还原、编译与依赖部署，具体配置见对应版本开发指南的第 2 节与第 4 节（v2.3 及以上支持 NuGet 与一键部署）。

从源码构建主程序只需正常克隆仓库并执行 `dotnet restore`。

### 程序更新

起始页的版本卡片会检查本项目的 GitHub Release。发现新版本后，点击“立即更新”可在后台下载主程序和配套的 Ext PluginHost、Ext PluginSdk DLL；卡片显示下载进度。程序仅接受同一 Release 中完整的三个文件，核对 GitHub 提供的 SHA-256、主程序版本与架构以及 DLL 的 Ext API 版本。全部准备好后，正常关闭程序会由后台助手等待进程退出，再替换文件；替换失败会尝试恢复原文件，并在下次启动时报告结果。插件、配置、预设及用户自行放置的 FFmpeg 文件不会被替换。

首次通过程序更新或插件变更重启宿主时，程序会说明后台使用 Windows PowerShell 退出助手；两种流程共用同一条已提示记录，确认后不再重复提示。

### 许可证说明

本项目基于采用 MIT 许可证的上游 FFmpegFreeUI 开发。上游提供的付费个性化（SP）功能由原作者提供和销售，本项目不参与其销售、收款或收益分配。

本项目继续使用 LakeUI，并已取得 LakeUI 赞助许可证，许可证编号 `SLA-260316-STWHFX2O`。

除另有说明的第三方组件外，本项目代码按照 MIT 许可证发布；LakeUI 及其他第三方组件分别适用其各自许可证或单独授权条款。

---

# 以下是上游仓库原内容
官网 https://ffmpegfreeui.top 另有短域名将于 2028 年废弃<br>主群 [1050613952](https://qm.qq.com/q/fiauAsddG8) 分群① [1070953324](https://qm.qq.com/q/nKoapm6KyW)，频道 和 KOOK 暂无精力运营

![](https://img.shields.io/github/stars/Lake1059/FFmpegFreeUI?label=星标) ![GitHub License](https://img.shields.io/github/license/Lake1059/FFmpegFreeUI?label=许可证) ![](https://img.shields.io/github/downloads/Lake1059/FFmpegFreeUI/total?label=Github%20最新%20100%20个发行版下载量)

<img src="FFmpegFreeUI\Resources\AppIcon.png" width="100" />

## FFmpegFreeUI

FFmpegFreeUI（简称 3FUI）是 [FFmpeg](https://ffmpeg.org) 在 Windows 上的专业交互外壳。这不是给小白的一键全自动软件，3FUI 服务于 **所有追求明确参数 + 现代 UI 交互的进阶编码压制用户**，是市面上极其独特的产品方向，也是国内市场的空缺部分。这不仅仅是 FFmpeg 的 GUI，而是一整套可扩展平台和生态。

| 3FUI 生态产品                                                | 承载需求                                                     |
| ------------------------------------------------------------ | ------------------------------------------------------------ |
| **FFmpegFreeUI / 3FUI**<br>*编码压制工作站*                  | 可执行所有一次性任务 + Agent 辅助操控<br>附带简易混流 / 合并 / 抽流 / 质量评测 |
| [**FFF.Player / 3FP**](https://github.com/Lake1059/FFF_Project)<br>*自主内核播放器* | 全球顶级色彩精准 + 纯粹本地播放体验<br>特效字幕 / B站弹幕 / 真实HDR / 独占直通 / 广色域 / 全景 |
| [**FFF.Recorder / 3FR**](https://github.com/Lake1059/FFF_Project)<br>*屏幕录制* | 简单易用 + 专业质量参数的屏幕录制<br>可做临时游戏录制平替    |

快速了解 3FUI 的基本信息：

- 发布形式：所有数据存于当前目录的单文件
- 系统要求：Windows 10 1609+ 仅限 x64 / arm64
- 运行环境：.NET 11 (v6.5+)，之前的版本是 .NET 10
  - 不自带，需安装到系统，可由更新器自动下载安装
- 基底框架：WinForms
  - 不要嫌老，戈门是十年老兵，这是艺术，不是堆料
  - 戈门告诉你怎么用传统框架做得比主流框架还现代
- 交互呈现：[LakeUI](https://github.com/Lake1059/LakeUI) 自主维护的基于 DirectX 的渲染引擎
- 硬件要求：渲染器需要支持 DirectX 11 的显卡
  - DirectX 12 模式需要较新的显卡
- 收费情况：所有生产力功能免费 + 个性化功能收费

3FUI 是专为国内环境设计的，语言只有简体中文，不计划任何多语言功能，如有其他语言需求可自行开仓库维护所有字符串，并在 MIT 许可范围内行使所有权利。

开发者知乎宣传：https://zhuanlan.zhihu.com/p/1979540305800892949<br>
知乎终末诗的 3FUI 基础教程：https://zhuanlan.zhihu.com/p/2053530841180009271<br>
v6 开发者官方宣传视频：https://www.bilibili.com/video/BV1rT7E6wEK4<br>
来自 小in 的宣传视频：https://www.bilibili.com/video/BV1vZud6VEsn<br>

ARXChem的3万字视频基础知识介绍：https://www1.arxchem.top/docs/1<br>
3FUI 详细使用教程/每一个页面的介绍：https://www1.arxchem.top/docs/3-3fui<br>
3FUI 常用插件和改编版：https://www1.arxchem.top/docs/5-3fui-ext-api<br>
3FUI 超分插件：https://www1.arxchem.top/docs/6-videoenhancer<br>

| 其他开发者 3F 生态产品                                       | 承载需求                                                     | 作者       |
| ------------------------------------------------------------ | ------------------------------------------------------------ | ---------- |
| [**3FCompare / 3FC**](https://github.com/luoye-cpu/3FCompare)<br>*更好的 ICAT 盯帧对比软件* | [NVIDIA ICAT](https://www.nvidia.cn/geforce/technologies/icat/) 的上位替代<br>全编码支持 + 更好的同步和色彩 | luoye-cpu  |
| [**VS Renderer / VSR**](https://github.com/user-Wing/VS-Renderer-GUI)<br>*VapourSynth 滤镜实时预览* | 面向高性能设备的 VS 实时工作台<br>多路同步对比 + 自定义着色器 | user-Wing  |
| [**VS Player / VSP**](https://github.com/user-Wing/VS-Renderer-GUI)<br>*另一种 3FP 播放器* | “3FP 社区版” & “3FP 主流技术栈版”<br>另一种发展方向的 3FP，小功能更多 | user-Wing  |
| [**FFmpeg Command Forge**](https://github.com/CialloKing/FFmpeg-Command-Forge)<br>*Web 端 FFmpeg 命令行生成器* | 3FUI 跨平台体验装                                            | CialloKing |

### [LakeUI](https://github.com/Lake1059/LakeUI) 交互组件库

买不到好用的怎么办？那就自己造！你 LakeUI 是全球 WinForms UI 最严厉的父亲，全球首个在 WinForms 上使用 DirectX 技术进行全量 GPU 渲染的高刷控件库：并行百帧动画、真实毛玻璃、超容器背景映射、矢量几何文字、超级采样抗锯齿、即时全量热重载，小作坊下料就是猛到爆炸。

3FUI 是 LakeUI 的招牌宣传作品，如果你也想在 WinForms 上制作这样的风格界面，欢迎试用 LakeUI，该产品像 .NET 原生控件一样简单易用，同时价格也非常亲民。也欢迎看看华丽的 [LakeUI 官网](https://lakeui.top/)。

### 3FUI Agent 智能体

什么叫生产队的核动力驴啊（战术后仰.gif）

- 一个微型且基础功能齐全的 AI 客户端，占用极低
- 把不适合人类去干的活交给 AI，不要老是来问什么什么怎么写
- 可接入任何兼容 OpenAI SDK 的端点来使用任何模型
- AI 能看到你所有的任务和参数面板，并从更高的维度替你操作
  - 包括你看不见的任务内部数据
- 3FUI 提供了超绝工具
  - AI 能自己决定使用什么搜索引擎、工具是否走代理、自己填网络参数
  - 连续使用 PowerShell 终端
  - 编程开发级的读写工具
  - 你可以自定义模型的上下文和推理级别列表
  - 你还可以提供 Skill 技能
- 呈现来自你性能炸裂的 LakeUI 纯本地渲染 MarkDown

## 新图标征集活动

为了提高 3FUI 的辨识度，特此举办图标征集活动，即日起至二周年时刻，期限一年，最终结果由群内成员初审 + 开发者本人最终决定，**最终被采纳者** 和 **未采纳但优秀作品者** 可直接获得 SP 支持者包和金钱奖励（不确定有多少，取决于我富裕程度），参与既表示同意此条款：创作者继续拥有作品的版权但无权撤回给 3FUI 的使用授权，图标还将被用于 3FUI 商业宣传用途以及其他所有人的非商业用途。

图标设计有以下两条赛道，虽然原则上只会采纳一个但如遇质量足够高会同时采纳：

- 专业软件方向：像是 Adobe、各大 MC 启动器、WinUI 等风格
- 二次元方向：像是各大二游的助手软件

设计要求如下：

- 必须带透明通道，必须是正方形
- 最终交付分辨率至少 128 像素边长的 PNG 或 SVG 矢量图
- 在 Windows 100% 缩放的桌面图标尺寸下必须细节清晰

投稿方式：

- 直接加主群发到群文件的【新图标征集】文件夹
- 在B站发动态 @湖边的稻草

## 设计定位和特点

3FUI 与 [HandBrake](https://github.com/HandBrake/HandBrake)、[ShanaEncoder](https://shana.pe.kr/shanaencoder_portable)、[ShutterEncoder](https://www.shutterencoder.com/) 同坐一桌，属于常规专业级压制转换软件，尽管被 **终末诗** 评价为更专业，但在我自己看来是同一桌。与市面上其他产品不同是，3FUI 只使用 ffmpeg 来执行任务，没有内置任何编解码器，需要用户手动放置 ffmpeg 或将其添加到环境变量中，这使得 3FUI 的性能始终保持在最新水平，同时也无需在参数上频繁更新。当 ffmpeg 更新的时候，你可以直接换上去使用，而不用等待任何事情。

- 全自由转码，自由组合，任意自写参数
- 专业调校的交互设计，主次分明，简洁高效
- 完全无广告，所有生产力功能全部免费
- 超高缩放支持，带手动微调校准
- 底层逻辑基于预设，方便分享方案
- 多数地方直接标出参数名，更易于上手和尝试新方案
- 实时计算剩余时间、预估最终大小、可暂停任务
- 专为批量处理而设计，无限制任务添加数量
- 不会擅自向输出文件里写入软件信息
- 不碰注册表、不乱扔垃圾、不会收集任何信息
- 完整色彩管理选项
- 为烧字幕提供大量选项
- 为调用 AviSynth 和 VapourSynth 提供便捷
- 附带简易混流和合并
- 附带性能监控，戈门把任务管理器搬过来了？
- 附带 ffprobe 和 ffplay 调用
- 附带质量评测
- 支持外部调用和远程调用
- 支持插件

## 截图

- 玻璃背景功能是 SP 特权，图中展示是内置图片
- 浮动内容的毛玻璃向所有用户开放
- 图中展示用字体是鸿蒙字体 + 矢量几何文字渲染模式

<img src="IMG\1.png"  />

<img src="IMG\2.png"  />

<img src="IMG\3.png"  />

<img src="IMG\4.png"  />

<img src="IMG\5.png"  />


## 反馈渠道

- 3FUI 没有针对酒吧的炒饭进行预防，非正常操作极易引发报错
- 故意卡 bug 造成的任何损失均与我无关
- 要反馈任何问题，请优先到Q群，已经在此文件的开头写了
- **不要在 B站 汇报问题！** 评论很容易被刷掉；私信也基本是让加群

### 不要算卦！

<img src="IMG\rep.png" />

**把错误信息发给技术人员！不要发给你的生活AI！说的就是豆包这样的！<br>ffmpeg 的输出并不是所有情况都有具体原因<br>尤其是说功能未支持、参数不正确的，这些情况没有命令行还是算卦<br>连 GPT 和 Claude 都不一定猜得准，更别提国内那些AI的训练数据了！**

最好带上命令行，如果你不想让别人看到你的文件名，可以手动抹掉！<br>如果有条件，请提供输入文件的详细参数，很多播放器都可以查看！

> 请勿让 **我** 或 **群友** 或 **专业人士** 或 **外行人士** 进行包括但不限于这些行为：算卦、猜谜、托梦、占卜、人脑推理、强行传教、交流物理学、灵能飞升、虚空扰动、尝试进入量子隧道等等，如有以上行为或类似行为的，造成的全部后果由用户全责承担。

重要的事情再说三遍：不要算卦！尽快提供完整信息！<br>重要的事情再说三遍：不要算卦！尽快提供完整信息！<br>重要的事情再说三遍：不要算卦！尽快提供完整信息！

你说这种人是不是生活不能自理啊，他不是来求助的，是来求心理安慰的！

## 许可和引用

- 3FUI 使用 MIT 开源许可，可以自由地使用和分发此软件
- MIT 只覆盖 3FUI 自身的代码，不覆盖下表的第三方组件：LakeUI 另行按 GPL-3.0-only 授权，其余组件按各自条款分发，全文见 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)
- 仅在 GitHub 开源，在其他平台看到的源代码都不是本人！

| 引用程序集                                                   | 许可证         | 作用                       |
| ------------------------------------------------------------ | -------------- | -------------------------- |
| [LakeUI](https://github.com/Lake1059/LakeUI)                 | GPL-3.0-only            | 界面主框架，版权所有         |
| [WindowsAPICodePack](https://github.com/contre/Windows-API-Code-Pack-1.1) | 微软软件许可证 | 提供更舒适的文件夹选择对话框 |
| [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) | MPL-2.0        | LHM 性能监控               |
| [System.Management](https://github.com/dotnet/runtime/tree/main/src/libraries/System.Management) | MIT | 通过 WMI 读取 CPU / 内存 / 显卡信息 |
| [Vortice.Direct2D1 / Direct3D11 / Direct3D12 / DirectComposition](https://github.com/amerkoleci/Vortice.Windows) | MIT | DirectX 互操作绑定，渲染器的底层支撑 |

## 新手入门

如果是纯新手，对视频的技术参数没有任何了解，建议先学习以下内容

- 极客湾 | 视频基础参数科普 | [BV1nt411Q7S6](https://www.bilibili.com/video/BV1nt411Q7S6)
- 极客湾 | 电影和游戏的帧数效果差别 | [BV19x411L7fH](https://www.bilibili.com/video/BV19x411L7fH)
- 影视飓风 | 视频的封装与编码 | [BV1ws41157f8](https://www.bilibili.com/video/BV1ws41157f8)
- 影视飓风 | 色深和色度采样 | [BV1ds411T7F4](https://www.bilibili.com/video/BV1ds411T7F4)
- 影视飓风 | 帧率的旧事 | [BV1hp4y1f7B5](https://www.bilibili.com/video/BV1hp4y1f7B5)
- 终末诗 | 适用于小白的视频压缩教学 | [知乎](https://zhuanlan.zhihu.com/p/1913258114746122747)  此文章包含大量测试结果总结和设置教学<br>
  新手把这篇文章看完能学会很多东西，继续往下看之前先把这个打开看！！
- 终末诗 | 3FUI 入门教程（v5） | [知乎](https://zhuanlan.zhihu.com/p/1943079795341623993)
- 终末诗 | 3FUI 入门教程（v6） | [知乎](https://zhuanlan.zhihu.com/p/2053530841180009271)

### 概念科普：封装格式和编码格式

这是大众的广泛误区。

既然你在用 3FUI，那就必须清楚这个最基本的概念，mp4 是封装格式，不是编码格式，没有 mp4 这种编码，x264 才是编码格式，严格来讲 AVC/H.264 是实现标准，libx264 是CPU编码器，mp4 只是外面的壳子，其内部可以塞 x264\x265\av1 等等主流编码。其余以此类推，而 mkv 所支持的编码最为广泛。

### NVIDIA NVENC 规格

https://developer.nvidia.com/video-encode-and-decode-gpu-support-matrix-new

所以是的，3090 等于 3060，如果只是单任务，那 5090 也等于 5050。编解码核心只有代数和个数的差距，没有所谓的规模差距，老黄不至于抠成这样，所以如果你要买一张N卡只做编解码，那么直接买当代最低型号即可，例如50系买 RTX 5050 即可，而 ffmpeg 也没法在一个任务中正确调用多个编解码核心。另外老黄对游戏卡的同时调用数量做了限制，一般是8个，也就是差不多能同时启动 8 个调用N卡进行编码的 ffmpeg，但专业卡是没有这个限制的，这方面倒是专业卡高人一等。

要不还得是老黄上心呢，你看看另外两家的表格多寒颤。

### INTEL QSV 规格

https://en.wikipedia.org/wiki/Intel_Quick_Sync_Video

### AMD AMF 规格

- https://github.com/GPUOpen-LibrariesAndSDKs/AMF/wiki/GPU%20and%20APU%20HW%20Features%20and%20Support
- https://en.wikipedia.org/wiki/Video_Core_Next

## 启动参数

3FUI 具有和 FFmpeg 一样的参数调用方式，你可以随便找个终端来使用或者在外部程序中启动时传递，也可以用快捷方式做个测试；这些功能在原理上是走的插件功能。(需要5.0及以上版本)

| 参数                | 作用                        | 在情况下使用 |
| ------------------- | --------------------------- | ------------ |
| -i [string]         | 输入媒体文件                | 首次或已启动软件 |
| -3fui_file [string] | 输入预设文件                | 首次或已启动软件 |
| -ffmpeg [string]... | 把后面的参数全部喂给 ffmpeg | 首次或已启动软件 |
| -test               | 测试用，会弹出“哔哔”        | 首次或已启动软件 |
| fullscreen          | 全屏无边框模式              | 未启动软件   |

- -i 和 -3fui_file 必须一起用，表示使用指定预设文件对指定媒体文件进行任务，预设文件可以直接指定在 Preset 文件夹也就是方案管理中的预设名称。
- -ffmpeg 是纯命令模式，后面的所有内容全都会给 ffmpeg。可传入参数列表，也可传入以 ffmpeg、ffmpeg.exe 或其完整路径开头的完整 FFmpeg 命令行；程序会自动忽略其中的可执行文件部分。
- 另外还有用于传递剪辑区间参数的 -3fuiVideoHelperInPointTime 和 -3fuiVideoHelperOutPointTime

## 远程调用

在设置中打开远程调用即可监听指定的端口，收到消息就会开始任务，消息数据内容与启动参数是一样的，这就意味着 3FUI 可以部署在一个巨大的局域网中，只要 3FUI 能够访问文件，那么你可以从这个局域网的任意电脑通过其他程序发任务给编码机上的 3FUI，只要有权限访问，远程访问也是理所当然的。

注意发起程序需要用 UDP 协议发送，默认端口 10591。

(需要5.0及以上版本)

## 插件开发

插件通过反射加载，不需要引用 3FUI，只通过下面列出的委托与宿主通信。你只需要创建一个 .NET 10 Windows 窗体（或 WPF）项目，并在程序集的 `Entry` 类中提供共享/静态的 `Entry` 方法。

```vb
Public Class Entry
    Public Shared Sub Entry()
        '初始化、注册界面和队列事件
    End Sub
End Class
```

```csharp
public class Entry
{
    public static void Entry()
    {
        // 初始化、注册界面和队列事件
    }
}
```

### 添加界面

```vb
Public Shared Property HostCall_AddCustomWinformPanel As Action(Of String, Control)
Public Shared Sub SetHost_AddCustomWinformPanel(action As Object)
    HostCall_AddCustomWinformPanel = CType(action, Action(Of String, Control))
End Sub

Public Shared Property HostCall_AddCustomWpfPanel As Action(Of String, UIElement)
Public Shared Sub SetHost_AddCustomWpfPanel(action As Object)
    HostCall_AddCustomWpfPanel = CType(action, Action(Of String, UIElement))
End Sub

'调用示例
HostCall_AddCustomWinformPanel?.Invoke("我的插件", New MyUserControl())
'WPF 使用：HostCall_AddCustomWpfPanel?.Invoke("我的插件", New MyWpfControl())
```

```csharp
public static Action<string, Control> HostCall_AddCustomWinformPanel { get; set; }
public static void SetHost_AddCustomWinformPanel(object action)
    => HostCall_AddCustomWinformPanel = (Action<string, Control>)action;

public static Action<string, UIElement> HostCall_AddCustomWpfPanel { get; set; }
public static void SetHost_AddCustomWpfPanel(object action)
    => HostCall_AddCustomWpfPanel = (Action<string, UIElement>)action;

//调用示例
HostCall_AddCustomWinformPanel?.Invoke("我的插件", new MyUserControl());
```

### 添加编码任务

```vb
Public Shared Property HostCall_AddMissionToQueueWithArgs As Action(Of String, String, String, String)
Public Shared Sub SetHost_AddMissionToQueueWithArgs(action As Object)
    HostCall_AddMissionToQueueWithArgs = CType(action, Action(Of String, String, String, String))
End Sub

Public Shared Property HostCall_AddMissionToQueueWith3fuiFile As Action(Of String, String, String, String)
Public Shared Sub SetHost_AddMissionToQueueWith3fuiFile(action As Object)
    HostCall_AddMissionToQueueWith3fuiFile = CType(action, Action(Of String, String, String, String))
End Sub

'参数依次为：ffmpeg 参数（不要以 ffmpeg 开头）、显示名称、输出路径、输入路径（可空）
HostCall_AddMissionToQueueWithArgs?.Invoke(args, name, output, input)
HostCall_AddMissionToQueueWith3fuiFile?.Invoke(presetPath, name, output, input)
```

```csharp
public static Action<string, string, string, string> HostCall_AddMissionToQueueWithArgs { get; set; }
public static void SetHost_AddMissionToQueueWithArgs(object action)
    => HostCall_AddMissionToQueueWithArgs = (Action<string, string, string, string>)action;

public static Action<string, string, string, string> HostCall_AddMissionToQueueWith3fuiFile { get; set; }
public static void SetHost_AddMissionToQueueWith3fuiFile(object action)
    => HostCall_AddMissionToQueueWith3fuiFile = (Action<string, string, string, string>)action;

HostCall_AddMissionToQueueWithArgs?.Invoke(args, name, output, input);
HostCall_AddMissionToQueueWith3fuiFile?.Invoke(presetPath, name, output, input);
```

### 编码队列事件

6.1.28 起可以订阅编码队列事件。插件实现 `SetHost_SubscribeQueueEvents`，注册器类型是 `Action(Of String, Object)`（C# 为 `Action<string, object>`）。调用注册器时，第一个参数是事件筛选器，第二个参数必须是 `Action(Of String, String)`（C# 为 `Action<string, string>`）回调；回调收到的第一个参数是事件名，第二个参数是 JSON 字符串。回调可能来自后台线程，插件应自行切回 UI 线程；回调中的异常会被宿主隔离，不会中断编码队列。

```vb
Public Shared Property HostCall_SubscribeQueueEvents As Action(Of String, Object)
Public Shared Sub SetHost_SubscribeQueueEvents(action As Object)
    HostCall_SubscribeQueueEvents = CType(action, Action(Of String, Object))
End Sub

Public Shared Sub Entry()
    HostCall_SubscribeQueueEvents?.Invoke("*", AddressOf OnQueueEvent)
    '也可以只订阅一个事件：HostCall_SubscribeQueueEvents?.Invoke("task.completed", AddressOf OnQueueEvent)
End Sub

Private Shared Sub OnQueueEvent(eventName As String, json As String)
    '按需反序列化 json；不要在这里阻塞编码线程
    Dim data = System.Text.Json.JsonDocument.Parse(json)
    Dim taskId = data.RootElement.GetProperty("task").GetProperty("id").GetString()
End Sub
```

```csharp
public static Action<string, object> HostCall_SubscribeQueueEvents { get; set; }
public static void SetHost_SubscribeQueueEvents(object action)
    => HostCall_SubscribeQueueEvents = (Action<string, object>)action;

public static void Entry()
{
    HostCall_SubscribeQueueEvents?.Invoke("*", OnQueueEvent);
    //只订阅完成事件：HostCall_SubscribeQueueEvents?.Invoke("task.completed", OnQueueEvent);
}

private static void OnQueueEvent(string eventName, string json)
{
    using var data = System.Text.Json.JsonDocument.Parse(json);
    var taskId = data.RootElement.GetProperty("task").GetProperty("id").GetString();
}
```

支持的事件名如下：

| 事件名 | 触发时机 |
| --- | --- |
| `task.added` | 任务加入队列（包括恢复未处理任务） |
| `task.started` | 任务实际开始执行 |
| `task.paused` | 任务暂停成功 |
| `task.resumed` | 任务恢复成功 |
| `task.stopped` | 任务被停止 |
| `task.completed` | 所有编码阶段成功完成 |
| `task.failed` | 编码阶段退出码非零或发生异常 |
| `task.log` | 收到一条实时普通输出、系统消息或错误 |
| `task.progress` | 收到一条实时进度输出（宿主按约 1 秒节流） |
| `task.removed` | 任务从队列移除 |

事件 JSON 的主要字段为 `eventName`、`timestamp`、`task` 和 `log`。`task` 包含 `id`、`name`、`inputPath`、`outputPath`、`status`、`statusCode`、`progress`、`progressText`、`currentStage`、`realtimeOutput` 和 `nonProgressOutput`；`task.log`/`task.progress` 额外提供 `log.sequence`、`log.time`、`log.text`、`log.category`、`log.categoryCode`、`log.isError` 与 `log.stage`。宿主只实时派发输出。`realtimeOutput` 在输出事件中为本次事件的文本，`nonProgressOutput` 始终为空数组。

### 媒体流选择器

参数依次为：文件路径、视频/音频/字幕结果目标对象、输入文件索引，以及三个已选流索引字符串。目标对象需要提供 `Text` 属性；所有参数均可传 `Nothing`/`null`。

```vb
Public Shared Property HostCall_MediaStreamVisualSelector As Action(Of String, Object, Object, Object, String, String, String, String)
Public Shared Sub SetHost_MediaStreamVisualSelector(action As Object)
    HostCall_MediaStreamVisualSelector = CType(action, Action(Of String, Object, Object, Object, String, String, String, String))
End Sub

HostCall_MediaStreamVisualSelector?.Invoke(filePath, videoTarget, audioTarget, subtitleTarget, "0", "0", "0", "")
```

```csharp
public static Action<string, object, object, object, string, string, string, string> HostCall_MediaStreamVisualSelector { get; set; }
public static void SetHost_MediaStreamVisualSelector(object action)
    => HostCall_MediaStreamVisualSelector = (Action<string, object, object, object, string, string, string, string>)action;

HostCall_MediaStreamVisualSelector?.Invoke(filePath, videoTarget, audioTarget, subtitleTarget, "0", "0", "0", "");
```

### 安装与发布

生成项目后，将输出目录中与项目同名的 `.dll` 的后缀改为 `.3fui.dll`，放入 3FUI 程序目录的 `Plugin` 文件夹并重启，该文件夹可能需要手动创建。插件依赖的其他程序集也要一起复制，但不要改它们的扩展名。

## Agent 自定义设置

### 推理中的询问

AI 使用 `ask_user` 时会暂停并结束本轮推理，将问题保存到所属会话；等待没有超时，也不计入正在推理任务。切换会话、关闭页面或重启程序后仍可继续选择。选择选项后恢复推理；“稍后选择”或关闭询问窗口会保留问题，可通过发送区的“选择”按钮重新打开。“取消选择”会结束询问并保持停止，方便补充文字；也可以直接输入补充说明或添加附件并发送，Agent 会结束旧询问并根据新消息继续。

询问工具没有字符长度或选项数量的硬上限；简短按钮与正文的呈现建议仅保留在工具描述和资料库中。按钮仍需使用非空、唯一的单行文字；选项至少两个。

以下路径均相对于 3FUI 程序所在目录，所有对话共用这些配置。

### 自定义系统提示词

首次打开 Agent 页面时会自动创建空白的 `Agent/SystemPrompt.md`。使用 UTF-8 编写并保存系统提示词后，每次向模型发起对话请求都会重新读取该文件，无需重启或重载连接。

文件含有效字符时，其全文会**完整替换**内置系统提示词，不会自动附加默认身份、回复风格或技能使用规则；空文件、仅有空白或不可见格式字符时使用内置提示词。清空文件即可恢复默认提示词；删除后会重新创建空文件。读取失败时会显示错误并停止本次请求，避免意外使用其他提示词。内部上下文压缩器仍使用专用的摘要提示词。

自定义提示词只影响模型收到的指令，不改变界面所选的工具权限或联网设置。若希望 AI 主动使用技能，可在提示词中加入：

```text
任务可能有对应技能时，先调用 list_agent_skills 查看技能名称、说明和入口，
再用 read_agent_skill_reference 读取与当前任务有关的内容，按技能说明执行。
```

### 自定义 Skill 技能

首次打开 Agent 页面时会自动创建 `Agent/Skills` 文件夹。将自己编写的 UTF-8 Markdown 文件放入其中即可，也可以使用包含入口和参考资料的技能目录：

```text
Agent/
├─ SystemPrompt.md
└─ Skills/
   ├─ 视频压制.md
   └─ 批量整理/
      ├─ SKILL.md
      └─ references/
         └─ 命名规则.md
```

技能正文可以直接写操作步骤、约束和示例；建议在开头添加以下可选元数据，便于 AI 在索引中判断用途：

```markdown
---
name: 视频压制
description: 用户要求压制动画视频时使用，按约定选择编码参数并验证命令。
---

# 视频压制

先读取当前参数面板，再按用户要求修改编码器与质量参数，最后检查命令预览。
```

- `list_agent_skills` 同时列出内置 `ffmpegfreeui` 与用户技能，只提供索引，不把所有正文塞进系统提示词。用户技能使用独立名称（例如 `custom/视频压制.md`、`custom/批量整理/SKILL.md`），不会覆盖同名内置技能；`name` 元数据仅作为显示标题。
- AI 使用索引返回的 `skill` 名称，并以 `reference=SKILL.md` 读取入口。目录技能可以继续读取本技能目录内的相对 Markdown 路径，例如 `references/命名规则.md`；在入口正文中写明这些参考路径即可。
- 所有权限级别均可读取技能。用户技能仅限技能目录内的 Markdown 文件，每个文件最大 8 MiB。禁止路径穿越、绝对路径、符号链接和目录联接。技能中的步骤仍受工具权限和联网设置约束。
- 内置技能 `ffmpegfreeui` 可按需读取起始页原文（`home-links`、`home-ecosystem`、`home-news`）、队列自恢复说明（`queue-recovery`）和编码器索引（`encoders`）。用 `encoders/av1_nvenc`、`encoders/png` 或 `encoders/aac.fdk.he` 等短名查询单项参数。查询实际的自恢复开关需要环境访问权限。
- 新增、修改、删除技能后，下次列举或读取立即生效，无需重启。索引通过 `offset`、`limit` 分页；长文通过 `start_line`、`line_count` 分页，超长行还可用 `start_column` 继续，AI 应按返回的未完提示读取后续内容。

### 自定义模型、推理级别、上下文总量

手动创建并编辑 `Agent/CustomModels.json`，3FUI 不会主动创建或覆盖这个文件；修改后在 Agent 页面点击重载连接即可重新读取。

```json
{
  "version": 1,
  "global": {
    "models": [
      {
        "id": "global-custom-model",
        "reasoning_efforts": ["low", "medium", "high"],
        "context_window_tokens": 200000
      }
    ]
  },
  "endpoints": [
    {
      "endpoint": "https://api.example.com/v1",
      "models": [
        {
          "id": "endpoint-custom-model",
          "reasoning_efforts": ["none", "low", "medium", "high", "xhigh"],
          "context_window_tokens": 1000000
        },
        {
          "id": "model-with-default-efforts",
          "reasoning_efforts": []
        }
      ]
    }
  ]
}
```

`global.models` 会应用到所有端点；`endpoints` 中的配置只应用于 `endpoint` 与当前 Agent 端点地址一致的项目，比较时会忽略地址末尾的 `/` 和大小写。`id` 是实际发送给接口的模型名称。新增模型的 `reasoning_efforts` 可以省略或留空，此时使用 3FUI 的默认推理级别。`context_window_tokens` 是该模型的上下文总量，单位为 token；省略或设为 `0` 时继续使用 3FUI 内置值，不能使用负数。

自定义模型会与端点返回的模型合并并按 `id` 去重；同一模型在全局、指定端点或端点响应中重复出现时，推理级别会合并并去重，指定端点中大于 `0` 的上下文总量会覆盖同一模型的全局值。如果端点的 `/models` 接口不可用，但当前配置提供了可用模型，Agent 会直接使用自定义模型列表。配置文件格式无效时不会影响端点原有模型，Agent 页面会显示对应提示。

## 你已获得成就

- 看完了这个 md 文件，击败了全球 99% 的用户
- 或者你直接滑到底，击败了全球 50% 的用户
