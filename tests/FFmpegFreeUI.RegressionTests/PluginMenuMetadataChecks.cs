using System.Reflection;
using FFmpegFreeUI;
using LakeUI;

internal static partial class Program
{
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
        Check(links.Select(x => x.Key).SequenceEqual(["项目主页", "下载 / 更新", "问题反馈", "源码", "Forum", "Maintainer · 联系邮箱"]),
            "Read project and author links while omitting the legacy update field and file URLs");
        Check(links.Single(x => x.Key == "下载 / 更新").Value.AbsoluteUri == "https://example.org/fixture/releases",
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
        var hostType = optionalHost.GetType("FFmpegFreeUI.Ext插件扩展宿主_v2")!;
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
            "打开任务日志", "定位输出", "Fixture before", "Primary copy", "Fixture after", "查看任务参数", "Fixture append"]),
            "Compose before, replacement, after and append with native entries");
        var click = typeof(ModernContextMenu.ModernMenuItem).GetMethod("PerformClick", PrivateInstance)!;
        second.状态 = 编码任务状态_v6.错误;
        click.Invoke(menu.Items[2], null);
        click.Invoke(menu.Items[5], null);
        Check(events!.TakeLast(2).SequenceEqual(["menu:second/first,second/succeeded", "menu:replacement"]),
            "Click callbacks receive the original snapshot and execute the replacement");

        插件管理.保存插件处理顺序([alternateKey, mainKey]);
        Check(Resolve([first], first).Any(x => x.Text == "Alternate copy"), "Menu priority follows manager reordering");
        fixture.GetMethod("Unregister")!.Invoke(null, null);
        click.Invoke(menu.Items[2], null);
        Check(events!.Last() == "menu:replacement", "A disposed action in the previous popup cannot execute again");
        alternate.Dispose();
        apply.Invoke(queue, [Resolve([first], first)]);
        Check(menu.Items.SequenceEqual(originals), "Removing all contributions restores the original menu instances");
    }
}
