using System.ComponentModel;
using System.ComponentModel.Design;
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
            var detail = (MarkDownViewer)page.Controls.Find("MDV_文件位置", true).Single();
            // Count link requests at the view boundary so a regression cannot open the user's browser.
            var linkEvent = page.GetType().GetEvent("链接点击", PrivateInstance)!;
            var openLink = page.GetType().GetMethod("打开资料链接", PrivateInstance)!;
            linkEvent.GetRemoveMethod(true)!.Invoke(page, [openLink.CreateDelegate(linkEvent.EventHandlerType!, page)]);
            var linkRequests = 0;
            Action<Uri> observeLink = _ => linkRequests++;
            linkEvent.GetAddMethod(true)!.Invoke(page, [observeLink.Method.CreateDelegate(linkEvent.EventHandlerType!, observeLink.Target)]);
            Invoke(page, "刷新列表", true);
            var refreshed = 插件管理.获取插件列表().Single();
            Check(refreshed.程序集名称 == fixtureName && refreshed.接口类型 == 插件接口类型_v6.官方与Ext &&
                refreshed.加载状态 == startup.加载状态 && refreshed.已加载 == enabled &&
                refreshed.元数据错误 == startup.元数据错误, "Refreshing the manager preserves the startup state and metadata result");
            TestEmbeddedPluginMetadata(refreshed);
            var managerList = (UltraDetailListView)page.Controls.Find("UDLV_插件列表", true).Single();
            Check(managerList.SelectedIndex == 0 && Equals(managerList.SelectedItem.Tag, refreshed.插件键),
                "Initial selection and the detail actions refer to the same plugin after EndUpdate");
            Check(detail.TabStop, "The file location can be reached with the keyboard even when metadata is unavailable");
            if (enabled && refreshed.元数据错误.Length == 0)
            {
                TestPluginManagerDesigner();
                TestPluginDetailFileLocation(page, detail, refreshed);
            }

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

    private static void TestPluginManagerDesigner()
    {
        var type = typeof(Form_v6_插件管理);
        Check(type.GetCustomAttribute<DesignerCategoryAttribute>(inherit: false)?.Category == "Form",
            "The plugin manager advertises its own WinForms designer category");
        using var page = (Form_v6_插件管理)LicenseManager.CreateWithContext(type, new DesigntimeLicenseContext())!;
        Control Find(string name) => page.Controls.Find(name, true).Single();
        // VS shows even controls whose runtime Visible property is false. The first sibling is on top.
        static bool InFront(Control content, Control cover) =>
            content.Parent is { } parent && parent == cover.Parent &&
            parent.Controls.GetChildIndex(content) < parent.Controls.GetChildIndex(cover);
        Check(InFront(Find("管理内容布局"), Find("插件设置布局")) &&
            InFront(Find("UDLV_插件列表"), Find("P_空状态")),
            "The designer opens on the plugin list and details, with both placeholders behind them");
        Check(!page.AllowDrop && Find("MB_资料链接2").Parent == Find("P_详情正文") &&
            Find("MB_插件设置").Parent == Find("P_详情标题栏"),
            "Details are editable without starting the runtime drag-and-drop setup");

        // Simulate a designer edit before the runtime records its logical coordinates.
        var container = Find("管理内容布局");
        var list = Find("P_插件列表区域");
        var card = Find("MP_插件详情");
        var body = Find("P_详情正文");
        var gear = Find("MB_插件设置");
        var link = Find("MB_资料链接2");
        var next = Find("MB_资料链接3");
        var version = Find("HCL_插件版本");
        var title = Find("HCL_插件版本标题");
        var divider = Find("P_详情分隔线");
        var filename = Find("HCL_插件文件名");
        var linkEnd = Find("MB_资料链接6");
        var gap = divider.Top - linkEnd.Bottom;
        var fraction = (double)card.Width / container.ClientSize.Width;
        gear.Left += 3;
        link.Left += 2;
        link.Width += 3;
        link.Height += 2;
        var editedGear = gear.Bounds;
        var editedLink = link.Bounds;
        var scale = D3D_D2DInterop.GetCurrentDpiScale(body);
        int Pixels(int value) => (int)Math.Round(value * (double)scale, MidpointRounding.AwayFromZero);
        var wide = Pixels(next.Right + 30);
        var links = Enumerable.Range(1, 6).Select(i =>
            new KeyValuePair<string, Uri>("URL " + i, new Uri($"https://example.org/{i}"))).ToArray();
        Invoke(page, "记录设计布局");
        Invoke(page, "配置详情控件");
        container.Dock = DockStyle.None;
        container.Width = Pixels(1400);
        Invoke(page, "更新管理双栏布局");
        Check(Math.Abs(card.Width - container.ClientSize.Width * fraction) <= 1 && list.Right < card.Left &&
              list.Top == card.Top && card.Right <= container.ClientSize.Width,
            "The list and details keep the designed split without overflowing at normal width");
        container.Width = Pixels(550);
        Invoke(page, "更新管理双栏布局");
        Check(list.Top == card.Top && list.Right < card.Left && card.Right > container.ClientSize.Width &&
              card.Width > 0 && list.Width > 0,
            "A work area narrower than both columns preserves a horizontal layout");
        body.Dock = DockStyle.None;
        body.Width = wide;
        version.Text = new string('长', 110);
        Invoke(page, "绑定资料链接", links);
        Invoke(page, "更新详情布局");
        Check(gear.Left == Pixels(editedGear.Left) && link.Left == Pixels(editedLink.Left) &&
              link.Width == Pixels(editedLink.Width) && link.Height == Pixels(editedLink.Height),
            "The settings gear and metadata links retain designer edits");
        Check(title.Top == version.Top && title.Height == version.Height && version.Bottom <= Find("HCL_加载状态").Top,
            "Multiline values expand the matching label and the following row remains visible");
        var original = link.Bounds;
        body.Width = Pixels(editedLink.Right + 1);
        Invoke(page, "更新详情布局");
        Check(next.Top >= link.Bottom && next.Right <= body.Width && next.Bottom <= Find("MB_资料链接4").Top,
            "An overflowing button wraps without covering the following row");
        Invoke(page, "绑定资料链接", Array.Empty<KeyValuePair<string, Uri>>());
        foreach (var field in new[] { "HCL_插件描述", "HCL_插件作者", "HCL_插件贡献者", "HCL_插件许可" })
            Find(field).Text = "";
        Invoke(page, "更新详情布局");
        Check(Math.Abs(divider.Top - filename.Bottom - Pixels(gap)) <= 1,
            "Collapsing adjacent optional rows also removes the gaps between them");
        body.Width = wide;
        Invoke(page, "绑定资料链接", links);
        Invoke(page, "更新详情布局");
        Check(link.Left == original.Left && link.Size == original.Size && link.Right <= next.Left,
            "Rebinding after a resize uses the original designer geometry without accumulating offsets");
    }

    private static void TestPluginDetailFileLocation(Form_v6_插件管理 page, MarkDownViewer pathView, 插件信息_v6 plugin)
    {
        var fileEvent = page.GetType().GetEvent("文件位置点击", PrivateInstance)!;
        var openFile = page.GetType().GetMethod("打开插件位置", PrivateInstance)!;
        fileEvent.GetRemoveMethod(true)!.Invoke(page, [openFile.CreateDelegate(fileEvent.EventHandlerType!, page)]);
        var opened = new List<string>();
        Action<string> capturePath = opened.Add;
        fileEvent.GetAddMethod(true)!.Invoke(page, [capturePath.Method.CreateDelegate(fileEvent.EventHandlerType!, capturePath.Target)]);

        var originalPath = plugin.文件路径;
        var longPath = Path.Combine(Path.GetDirectoryName(originalPath)!, new string('长', 180),
            "[example](https-example.org) & 测试", Path.GetFileName(originalPath));
        var originalName = plugin.显示名称;
        var body = page.Controls.Find("P_详情正文", true).Single();
        var children = body.Controls.Cast<Control>().ToArray();
        var viewport = (ModernPanel)page.Controls.Find("P_详情滚动区", true).Single();
        var label = (HtmlColorLabel)page.Controls.Find("HCL_插件名称", true).Single();
        var version = (HtmlColorLabel)page.Controls.Find("HCL_插件版本", true).Single();
        var link = (ModernButton)page.Controls.Find("MB_资料链接2", true).Single();
        var root = (ModernPanel)page.Controls.Find("MP_插件详情", true).Single();
        Check(viewport.BackgroundSource == root && ((ModernPanel)body).BackgroundSource == viewport &&
            pathView.BackgroundSource == body && label.BackgroundSource == body && link.BackgroundSource == body,
            "The designer detail controls share the actual background chain");

        // Exercise the layout before a form is shown, then with a real handle for DirectWrite measurement.
        plugin.文件路径 = longPath;
        plugin.显示名称 = "<b>literal</b> &lt; color:red";
        Invoke(page, "显示选中插件详情", plugin);
        Check(!label.Text.Contains("<b>") && !label.Text.Contains("color:red") && label.Text.Contains("&lt;b&gt;"),
            "Metadata cannot inject HTML or theme attributes");
        var document = pathView.Parser.Parse(longPath);
        var item = document.Blocks.Single().Inlines.Single();
        Check(item.Kind == MarkdownViewerCore.InlineKind.Link && item.Text == longPath && item.Url == longPath,
            "Path containing markup is a single literal link");
        Check(link.Text == "下载地址" && ((Uri)link.Tag!).AbsoluteUri == "https://example.org/fixture/releases",
            "The designer links keep their validated destinations");
        Check(children.SequenceEqual(body.Controls.Cast<Control>()), "Changing selections reuses designer controls");

        var previousTheme = 设置_v6.实例对象.界面主题;
        void Switch(int theme)
        {
            设置_v6.实例对象.界面主题 = theme;
            界面主题_v6.刷新主题(true);
            界面主题_v6.应用当前主题到窗体(page);
            Invoke(page, "应用详情配色");
        }
        try
        {
            Switch(1);
            var light = label.ForeColor;
            Check(light.ToArgb() == version.ForeColor.ToArgb() && light.GetBrightness() < 0.5f &&
                pathView.LinkColor.ToArgb() == link.ForeColor.ToArgb(), "Light theme maps the title, fields and file link");
            Switch(2);
            Check(label.ForeColor.GetBrightness() > 0.5f && label.ForeColor != light,
                "Text returns to the original dark-theme color");
            Switch(1);
            Check(label.ForeColor == light, "Repeated theme changes do not invert an already mapped color");
        }
        finally { Switch(previousTheme); }

        body.Dock = DockStyle.None;
        _ = pathView.Handle;
        body.Width = 460;
        Invoke(page, "更新详情布局");
        var wide = ((Control)pathView).Height;
        body.Width = 250;
        Invoke(page, "更新详情布局");
        Check(((Control)pathView).Height > 100 && ((Control)pathView).Height > wide &&
            ((Control)pathView).Height >= pathView.ContentHeight, "The full file path wraps without a height cap");
        Check(page.Controls.Find("HCL_运行提示标题", true).Single().Top >= ((Control)pathView).Bottom,
            "The runtime message stays below the multiline path");
        Invoke(page, "点击文件位置", pathView, new LakeUI.LinkClickedEventArgs(longPath));
        Invoke(page, "详情操作按键", pathView, new KeyEventArgs(Keys.Enter));
        Check(opened.SequenceEqual([longPath, longPath]), "Both click and Enter send the original full path");
        var extraLinks = Enumerable.Range(0, 8).Select(i =>
            new KeyValuePair<string, Uri>(i == 1 ? "Team & " + new string('长', 110) + " 联系邮箱" : "链接 " + i,
                new Uri($"https://example.org/test/{i}"))).ToArray();
        Invoke(page, "绑定资料链接", extraLinks);
        Invoke(page, "更新详情布局");
        var more = page.Controls.Find("MB_更多链接", true).Single();
        var popup = (ModernContextMenu)page.GetType().GetProperty("插件资料菜单", PrivateInstance)!.GetValue(page)!;
        Check(popup.Items.Select(entry => entry.Text).SequenceEqual(["链接 6", "链接 7"]) &&
              children.SequenceEqual(body.Controls.Cast<Control>()), "Extra contacts use the existing menu without adding controls");
        Check(link.AccessibleName == extraLinks[1].Key && link.Text.EndsWith('…') &&
              link.ToolTipText.Contains(extraLinks[1].Key) && link.ToolTipText.Contains(extraLinks[1].Value.AbsoluteUri),
            "Long contact labels retain their accessible name and complete destination");
        Check(link.TabStop && more.TabStop && link.Text.Contains("&&") && ((Control)link).Right <= body.Width,
            "Focusable contact buttons respect literal ampersands and fit the viewport");
        plugin.显示名称 = originalName;
        plugin.文件路径 = originalPath;
        body.Dock = DockStyle.Top;
        Invoke(page, "显示选中插件详情", plugin);
        Invoke(page, "点击文件位置", pathView, new LakeUI.LinkClickedEventArgs(longPath));
        Check(popup.Items.Count == 0 && link.Text == "下载地址" && !link.ToolTipText.Contains("Team &"),
            "Selection change clears previous overflow items and notes");
        Check(opened.Count == 2 && pathView.Text == originalPath, "A previous plugin's location cannot be activated");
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
            "打开任务日志", "Before input", "Input replacement", "After input", "定位输出",
            "Fixture before", "Primary copy", "Fixture after", "查看任务参数", "Fixture append"]),
            "Compose before, replacement, after and append with native entries");
        var click = typeof(ModernContextMenu.ModernMenuItem).GetMethod("PerformClick", PrivateInstance)!;
        Check(ReferenceEquals(menu.Items[4], originals[2]), "LocateInput leaves the original LocateOutput action intact");
        click.Invoke(menu.Items.Single(x => x.Text == "Input replacement"), null);
        Check(events!.Last() == "menu:input:second", "The input replacement receives the clicked task");
        apply.Invoke(queue, [Resolve([], null)]);
        Check(menu.Items.Contains(originals[1]) && menu.Items.Contains(originals[2]),
            "Conditional input replacement restores both native locations on an empty selection");
        apply.Invoke(queue, [entries]);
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
