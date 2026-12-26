using System.Reflection;
using System.Text.Json;
using FFmpegFreeUI;
using LakeUI;

internal static partial class Program
{
    private static int RunPluginManagerFixture(bool enabled)
    {
        const string fixtureName = "FFmpegFreeUI.PluginLoadFixture";
        var domain = AppDomain.CurrentDomain;
        var assemblyLoads = 0;
        void ObserveLoad(object? sender, AssemblyLoadEventArgs args)
        {
            if (args.LoadedAssembly.GetName().Name == fixtureName) Interlocked.Increment(ref assemblyLoads);
        }

        domain.AssemblyLoad += ObserveLoad;
        try
        {
            var pluginPath = Path.Combine(插件管理.插件文件夹路径, "LoaderFixture.3fui.dll");
            Check(Directory.EnumerateFiles(插件管理.插件文件夹路径, "*.3fui.dll").SequenceEqual([pluginPath], StringComparer.OrdinalIgnoreCase),
                "Run manager startup with only the isolated test plugin");
            Check(!domain.GetAssemblies().Any(x => x.GetName().Name == fixtureName), "Start with a fresh plugin load context");
            插件管理.启动时加载插件();
            var startup = 插件管理.获取插件列表().Single();
            Check(startup.启动时已启用 == enabled && startup.已启用 == enabled && startup.已加载 == enabled &&
                startup.加载错误.Length == 0 && startup.加载状态 == (enabled ? "已加载" : "已禁用"),
                "Public startup honors the persisted plugin setting: " + startup.加载错误);
            Check((Volatile.Read(ref assemblyLoads) > 0) == enabled, "Observe the fixture load only on enabled startup");
            var loadedFixture = domain.GetAssemblies().SingleOrDefault(x => x.GetName().Name == fixtureName);
            Check(string.Equals(loadedFixture?.Location, enabled ? pluginPath : null, StringComparison.OrdinalIgnoreCase),
                "Only the enabled process loads the fixture from its isolated plugin directory");

            using var page = new Form_v6_插件管理();
            var detail = page.Controls.Find("详情视图", true).Single();
            // Count link requests at the view boundary so a regression cannot open the user's browser.
            var linkEvent = detail.GetType().GetEvent("链接点击")!;
            var openLink = page.GetType().GetMethod("详情视图_链接点击", PrivateInstance)!;
            linkEvent.RemoveEventHandler(detail, openLink.CreateDelegate(linkEvent.EventHandlerType!, page));
            var linkRequests = 0;
            Action<Uri> observeLink = _ => linkRequests++;
            linkEvent.AddEventHandler(detail, observeLink.Method.CreateDelegate(linkEvent.EventHandlerType!, observeLink.Target));
            Invoke(page, "刷新列表", true);
            var refreshed = 插件管理.获取插件列表().Single();
            Check(refreshed.程序集名称 == fixtureName && refreshed.接口类型 == 插件接口类型_v6.官方与Ext &&
                refreshed.加载状态 == startup.加载状态 && refreshed.已加载 == enabled &&
                refreshed.元数据错误 == startup.元数据错误, "Refreshing the manager preserves the startup state and metadata result");
            TestEmbeddedPluginMetadata(refreshed);
            Check(detail.TabStop, "The file location can be reached with the keyboard even when metadata is unavailable");
            if (enabled && refreshed.元数据错误.Length == 0)
                TestPluginDetailFileLocation(page, detail, refreshed);

            插件管理.设置插件启用状态(refreshed.插件键, !enabled);
            var pending = 插件管理.获取插件列表().Single();
            Check(pending.等待重启 && pending.已启用 != enabled && pending.已加载 == enabled,
                "A settings change takes effect on restart and preserves the current load state");
            Check((Volatile.Read(ref assemblyLoads) > 0) == enabled && linkRequests == 0,
                "Refreshing details and changing the pending setting do not load a disabled assembly or activate its links");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                FeatureChecks = checks, Status = startup.加载状态, AssemblyLoads = assemblyLoads,
                LinkRequests = linkRequests, MetadataError = refreshed.元数据错误,
                HostPath = typeof(插件管理).Assembly.Location, PluginPath = refreshed.文件路径
            }));
            return 0;
        }
        finally { domain.AssemblyLoad -= ObserveLoad; }
    }

    private static void TestPluginDetailFileLocation(Form_v6_插件管理 page, Control detail, 插件信息_v6 plugin)
    {
        var detailType = detail.GetType();
        var fileEvent = detailType.GetEvent("文件位置点击")!;
        var openFile = page.GetType().GetMethod("详情视图_文件位置点击", PrivateInstance)!;
        fileEvent.RemoveEventHandler(detail, openFile.CreateDelegate(fileEvent.EventHandlerType!, page));
        var opened = new List<string>();
        Action<string> capturePath = opened.Add;
        fileEvent.AddEventHandler(detail, capturePath.Method.CreateDelegate(fileEvent.EventHandlerType!, capturePath.Target));

        var originalPath = plugin.文件路径;
        var longPath = Path.Combine(Path.GetDirectoryName(originalPath)!, new string('长', 180), Path.GetFileName(originalPath));
        plugin.文件路径 = longPath;
        detail.Dock = DockStyle.None;
        detail.Size = new Size(460, 360);
        Invoke(page, "显示选中插件详情", plugin);
        var boundsField = detailType.GetField("路径区域", PrivateInstance)!;
        var wide = (Rectangle)boundsField.GetValue(detail)!;

        detail.Size = new Size(250, 360);
        var narrow = (Rectangle)boundsField.GetValue(detail)!;
        var oldHeightLimit = (int)Invoke(detail, "缩放", 100)!;
        Check(narrow.Height > oldHeightLimit && narrow.Height > wide.Height,
            "Long path height adapts to width and can exceed the old cap");

        var scroll = (int)Invoke(detail, "最大滚动偏移")!;
        var header = (int)Invoke(detail, "缩放", 40)!;
        Invoke(detail, "设置滚动偏移", scroll);
        var lastLine = new Point(narrow.Left + 8, narrow.Bottom + header - scroll - 4);
        Check(lastLine.Y >= header && lastLine.Y < detail.ClientSize.Height,
            "Scrolling brings the end of a long path into the viewport");
        var click = new MouseEventArgs(MouseButtons.Left, 1, lastLine.X, lastLine.Y, 0);
        Invoke(detail, "OnMouseDown", click);
        Invoke(detail, "OnMouseUp", click);
        Check(opened.SequenceEqual([longPath]), "Clicking the scrolled path sends the original full file location");

        Check((bool)Invoke(detail, "ProcessDialogKey", Keys.Enter)! && opened.SequenceEqual([longPath, longPath]),
            "The path action also works from keyboard focus");

        plugin.文件路径 = originalPath;
        detail.Dock = DockStyle.Fill;
        Invoke(page, "显示选中插件详情", plugin);
    }

    private static int RunPluginInstallFixture(string source)
    {
        插件管理.启动时加载插件();
        var pluginDirectory = 插件管理.插件文件夹路径;
        var target = Path.Combine(pluginDirectory, Path.GetFileName(source));
        var configuration = Path.Combine(pluginDirectory, "ExtPluginManager.json");

        var installWithConfirmation = typeof(插件管理).GetMethod("安装插件文件", BindingFlags.NonPublic | BindingFlags.Static)!;
        var confirmations = 0;
        Func<bool> cancel = () => { confirmations++; return false; };
        var cancelled = (插件安装结果_v6)installWithConfirmation.Invoke(null, [new[] { source }, false, cancel])!;
        Check(confirmations == 1 && !cancelled.有变更 && !File.Exists(target) && !File.Exists(configuration),
            "Declining the first enable prompt leaves the plugin and its settings untouched");

        Directory.CreateDirectory(configuration);
        var failed = 插件管理.安装插件文件([source], replaceExisting: false);
        Check(!failed.有变更 && failed.错误.Count == 1 && !File.Exists(target),
            "An installation with a failed configuration write removes the new copy");
        Directory.Delete(configuration);

        var installed = 插件管理.安装插件文件([source], replaceExisting: false);
        Check(installed.已安装文件.SequenceEqual([Path.GetFileName(target)]) && installed.错误.Count == 0,
            "Installing through the plugin manager copies the plugin");
        插件管理.刷新插件目录();
        var pending = 插件管理.获取插件列表().Single();
        Check(pending.已启用 && !pending.已加载 && pending.等待重启,
            "A managed installation is enabled and takes effect on restart");
        using var saved = JsonDocument.Parse(File.ReadAllText(configuration));
        Check(saved.RootElement.GetProperty("Plugins").GetProperty(pending.插件键).GetProperty("Enabled").GetBoolean(),
            "A managed installation persists the enabled setting before restarting");

        Console.WriteLine(JsonSerializer.Serialize(new { FeatureChecks = checks, pending.加载状态 }));
        return 0;
    }

    private static void TestEmbeddedPluginMetadata(插件信息_v6 info)
    {
        var metadata = typeof(插件信息_v6).GetProperty("扩展元数据", PrivateInstance)!.GetValue(info);
        if (info.元数据错误.Length != 0)
        {
            Check(metadata is null && info.元数据错误.Contains("plugin-metadata.json"), "Corrupt manifest is isolated");
            return;
        }

        string Field(string name) => (string)metadata!.GetType().GetProperty(name)!.GetValue(metadata)!;
        Check(Field("描述") == "Fixture description", "Show the embedded description even when the project has a different description");
        Check(Field("作者") == "Fixture Team、Maintainer" && Field("贡献者") == "Contributor", "Show both JSON person forms independently of the package Authors property");
        Check(Field("许可证") == "MIT、Apache-2.0", "Read multiple licenses");
        var links = (IReadOnlyList<KeyValuePair<string, Uri>>)metadata!.GetType().GetProperty("链接")!.GetValue(metadata)!;
        Check(links.Select(x => x.Key).SequenceEqual(["项目主页", "下载地址", "问题反馈", "源码", "Forum", "Maintainer · 联系邮箱"]),
            "Read project and author links while omitting the legacy update field and file URLs");
        Check(links.Single(x => x.Key == "下载地址").Value.AbsoluteUri == "https://example.org/fixture/releases",
            "Use the download address for both installation and updates");
        Check(links[^1].Value.AbsoluteUri == "mailto:maintainer@example.org", "Normalize the author email");
    }

    private static void TestQueueContextMenu(string pluginPath, Assembly? assembly, List<string>? events, bool extLoaded)
    {
        const BindingFlags staticInternal = BindingFlags.Static | BindingFlags.NonPublic;
        var core = typeof(插件管理).Assembly;
        var bridge = core.GetType("FFmpegFreeUI.Ext插件扩展桥接_v2")!;
        var resolve = bridge.GetMethod("获取插件编码队列右键菜单项", staticInternal)!;
        var first = new 编码任务_v6 { ID = "first", 输入文件 = "first.mp4" };
        var second = new 编码任务_v6 { ID = "second", 状态 = 编码任务状态_v6.已完成 };
        List<Ext插件编码队列菜单项_v2> Resolve(List<编码任务_v6> selection, 编码任务_v6? clicked) =>
            (List<Ext插件编码队列菜单项_v2>?)resolve.Invoke(null, [selection, clicked]) ?? [];

        if (!extLoaded)
        {
            Check(Resolve([first], first).Count == 0, "Plain and failed Ext startup keep native menu");
            return;
        }

        var alternatePath = Path.Combine(Path.GetDirectoryName(pluginPath)!, "Alternate.3fui.dll");
        File.Copy(pluginPath, alternatePath);
        插件管理.刷新插件目录();
        const string alternateId = "tests.context-menu.alternate";
        插件管理.注册Ext插件信息(alternateId, "", alternatePath);
        var optionalHost = AppDomain.CurrentDomain.GetAssemblies().Single(x => x.GetName().Name == "FFmpegFreeUI.Ext.PluginHost");
        var hostType = optionalHost.GetType("FFmpegFreeUI.Ext插件扩展宿主")!;
        using var scope = (IDisposable)hostType.GetMethod("创建插件作用域", staticInternal)!.Invoke(null, [alternateId, "Alternate"])!;
        var fixture = assembly!.GetType("FFmpegFreeUI.PluginLoadFixture.MenuFixture")!;
        using var alternate = (IDisposable)fixture.GetMethod("RegisterAlternate")!.Invoke(null, [scope])!;

        var mainKey = Path.GetFileName(pluginPath);
        var alternateKey = Path.GetFileName(alternatePath);
        Check(Resolve([first], first).Any(x => x.Text == "Alternate copy"),
            "Equal default priorities follow the same filename order as the manager");
        插件管理.保存插件处理顺序([mainKey, alternateKey]);
        var entries = Resolve([first, second], second);
        Check(entries.Any(x => x.Text == "Primary copy" && x.Execute is null) &&
            entries.All(x => x.Text != "Alternate copy" && x.Text != "Hidden on error"),
            "First matching replacement wins and a bad visibility predicate is isolated");
        Check(Resolve([], null).Any(x => x.Text == "Alternate copy") && Resolve([], null).All(x => x.Text != "Fixture before"),
            "Blank area and empty selection skip the conditional registrations");

        using var queue = new Form_v6_编码队列();
        typeof(Form_v6_编码队列).GetMethod("绑定菜单事件", PrivateInstance)!.Invoke(queue, null);
        var menu = (ModernContextMenu)typeof(Form_v6_编码队列).GetProperty("右键菜单", PrivateInstance)!.GetValue(queue)!;
        var apply = typeof(Form_v6_编码队列).GetMethod("应用右键菜单扩展", PrivateInstance)!;
        var originals = menu.Items.ToArray();
        apply.Invoke(queue, [entries]);
        Check(menu.Items.Select(x => x.Text).SequenceEqual([
            "打开任务日志", "定位输入", "定位输出", "Fixture before", "Primary copy", "Fixture after", "查看任务参数", "Fixture append"]),
            "Compose before, replacement, after and append with native entries");
        var click = typeof(ModernContextMenu.ModernMenuItem).GetMethod("PerformClick", PrivateInstance)!;
        second.状态 = 编码任务状态_v6.错误;
        click.Invoke(menu.Items.Single(x => x.Text == "Fixture before"), null);
        click.Invoke(menu.Items.Single(x => x.Text == "查看任务参数"), null);
        Check(events!.TakeLast(2).SequenceEqual(["menu:second/first,second/succeeded", "menu:replacement"]),
            "Click callbacks receive the original snapshot and execute the replacement");

        插件管理.保存插件处理顺序([alternateKey, mainKey]);
        Check(Resolve([first], first).Any(x => x.Text == "Alternate copy"), "Menu priority follows manager reordering");
        fixture.GetMethod("Unregister")!.Invoke(null, null);
        click.Invoke(menu.Items.Single(x => x.Text == "Fixture before"), null);
        Check(events!.Last() == "menu:replacement", "A disposed action in the previous popup cannot execute again");
        alternate.Dispose();
        apply.Invoke(queue, [Resolve([first], first)]);
        Check(menu.Items.SequenceEqual(originals), "Removing all contributions restores the original menu instances");
    }
}
