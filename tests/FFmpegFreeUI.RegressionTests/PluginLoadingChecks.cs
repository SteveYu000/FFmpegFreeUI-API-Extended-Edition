using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using FFmpegFreeUI;

internal static partial class Program
{
    private static void TestOfficialQueueEventOutput()
    {
        var task = new 编码任务_v6();
        var register = typeof(插件管理).GetMethod("注册编码队列事件", BindingFlags.Static | BindingFlags.NonPublic)!;
        var events = new List<(string Handler, string Name, string Json)>();
        Action<string, string> first = (name, json) => events.Add(("first", name, json));
        Action<string, string> second = (name, json) => events.Add(("second", name, json));
        register.Invoke(null, ["official-fixture", "*", first]);
        register.Invoke(null, ["official-fixture", "task.completed", second]);

        task.追加日志("ordinary output");
        task.追加日志("current progress", 编码任务日志类别_v6.进度);
        var dispatch = typeof(编码队列_v6).GetMethod("触发插件事件", BindingFlags.Static | BindingFlags.NonPublic)!;
        dispatch.Invoke(null, ["task.completed", task, null]);

        Check(events.Select(item => (item.Handler, item.Name)).SequenceEqual([
            ("first", "task.log"), ("first", "task.progress"), ("first", "task.completed"), ("second", "task.completed")
        ]), "Official queue callbacks retain subscription filtering and registration order");

        string[] expectedOutput = ["ordinary output", "current progress", "", ""];
        for (var i = 0; i < events.Count; i++)
        {
            var queueEvent = events[i];
            using var document = JsonDocument.Parse(queueEvent.Json);
            var payload = document.RootElement.GetProperty("task");
            Check(payload.GetProperty("nonProgressOutput").GetArrayLength() == 0,
                $"Official {queueEvent.Name} must carry an empty nonProgressOutput array");
            Check(payload.GetProperty("realtimeOutput").GetString() == expectedOutput[i],
                $"Official {queueEvent.Name} must carry only its own realtimeOutput");
        }
    }

    // Each process has its own base directory and assembly resolver state. Loaded SDKs
    // from another case must not make a missing-dependency test pass accidentally.
    private static async Task TestPluginLoading(string directory)
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "PluginLoadFixture");
        foreach (var mode in new[] { "none", "sdk-only", "host-only", "complete", "required-sdk-missing", "ext-initialize-fails", "invalid-metadata" })
        {
            var isolated = Path.Combine(directory, "plugin-loader-" + mode);
            Directory.CreateDirectory(isolated);
            foreach (var file in Directory.EnumerateFiles(AppContext.BaseDirectory))
            {
                var name = Path.GetFileName(file);
                if (name is "FFmpegFreeUI.Ext.PluginSdk.dll" or "FFmpegFreeUI.Ext.PluginHost.dll") continue;
                if (Path.GetExtension(file) is ".dll" or ".exe" ||
                    name.EndsWith(".deps.json", StringComparison.Ordinal) || name.EndsWith(".runtimeconfig.json", StringComparison.Ordinal))
                    File.Copy(file, Path.Combine(isolated, name));
            }
            if (mode is "sdk-only" or "complete" or "ext-initialize-fails")
                File.Copy(Path.Combine(fixtures, "FFmpegFreeUI.Ext.PluginSdk.dll"), Path.Combine(isolated, "FFmpegFreeUI.Ext.PluginSdk.dll"));
            if (mode is "host-only" or "complete" or "ext-initialize-fails")
                File.Copy(Path.Combine(fixtures, "FFmpegFreeUI.Ext.PluginHost.dll"), Path.Combine(isolated, "FFmpegFreeUI.Ext.PluginHost.dll"));
            var plugin = Path.Combine(isolated, "Plugin", "LoaderFixture.3fui.dll");
            Directory.CreateDirectory(Path.GetDirectoryName(plugin)!);
            File.Copy(Path.Combine(fixtures, "FFmpegFreeUI.PluginLoadFixture.dll"), plugin);
            if (mode == "invalid-metadata")
            {
                var bytes = File.ReadAllBytes(plugin);
                var key = "\"description\":"u8;
                var offset = bytes.AsSpan().IndexOf(key);
                Check(offset >= 0, "Fixture contains an embedded description");
                bytes[offset + key.Length - 1] = (byte)'=';
                File.WriteAllBytes(plugin, bytes);
            }
            var start = new ProcessStartInfo(Path.Combine(isolated, "FFmpegFreeUI.RegressionTests.exe"))
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = isolated,
                ArgumentList = { "--plugin-load-fixture", plugin }
            };
            start.Environment["FFUI_LOADER_REQUIRE_SDK"] = mode == "required-sdk-missing" ? "1" : "0";
            start.Environment["FFUI_LOADER_FAIL_EXT"] = mode == "ext-initialize-fails" ? "1" : "0";
            start.Environment["FFUI_LOADER_SHOW_PAGE"] = "0";
            start.Environment["FFUI_LOADER_MENUS"] = mode is "complete" or "ext-initialize-fails" ? "1" : "0";
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30)); }
            catch { if (!process.HasExited) process.Kill(entireProcessTree: true); throw; }
            var result = await output;
            Check(process.ExitCode == 0, "Isolated plugin loader fixture failed: " + await errors + result);
            Console.WriteLine("PASS: plugin loader " + mode + ": " + result.Trim());
            using var json = JsonDocument.Parse(result);
            var data = json.RootElement;
            checks += data.GetProperty("FeatureChecks").GetInt32();
            Check(!data.GetProperty("LoadedDuringScan").GetBoolean(), "Metadata scan must not load the plugin assembly");
            Check((data.GetProperty("MetadataError").GetString()?.Length > 0) == (mode == "invalid-metadata"),
                "Only the corrupt manifest should report an error: " + mode);
            Check(data.GetProperty("MinimumApi").GetString() == "v2.6（推断）", "Infer menu capability from SDK type references");
            Check(data.GetProperty("PluginType").GetString() == "官方与Ext", "Fixture must retain a real SDK reference and official Entry");
            var events = data.GetProperty("Events").EnumerateArray().Select(x => x.GetString()!).ToArray();
            Check(events.Count(x => x.StartsWith("callback:", StringComparison.Ordinal)) == 6, "All official callbacks are injected: " + mode);
            if (mode == "required-sdk-missing")
            {
                Check(!data.GetProperty("Loaded").GetBoolean(), "A genuinely required missing dependency must not be reported as loaded");
                Check(data.GetProperty("ErrorType").GetString() == nameof(FileNotFoundException), "Report the real dependency error: " + result);
                Check(events.Contains("entry:official"), "The official entry must actually run before its dependency failure");
            }
            else if (mode == "ext-initialize-fails")
            {
                Check(!data.GetProperty("Loaded").GetBoolean(), "Ext initialization errors must remain errors");
                Check(!events.Any(x => x.StartsWith("entry:", StringComparison.Ordinal)), "Do not silently fall back after a failed Ext initialization");
            }
            else
            {
                Check(data.GetProperty("Loaded").GetBoolean(), "Plugin must load in " + mode + ": " + result);
                Check(data.GetProperty("Status").GetString() == "已加载", "Manager status must reflect successful loading");
                Check(events.Last() == (mode == "complete" ? "entry:ext" : "entry:official"), "Correct entry mode and initialization order: " + mode);
                Check(events.Any(x => x.StartsWith("ext.initialize:", StringComparison.Ordinal)) == (mode == "complete"), "Ext initialization runs only when available");
                if (mode is "none" or "host-only")
                    Check(!data.GetProperty("SdkLoaded").GetBoolean(), "Official fallback must not resolve unrelated SDK types");
            }
        }
    }

    private static int RunPluginLoadFixture(string pluginPath)
    {
        var flags = BindingFlags.Static | BindingFlags.NonPublic;
        var manager = typeof(插件管理);
        var info = (插件信息_v6)manager.GetMethod("读取插件元数据", flags)!.Invoke(null, [pluginPath])!;
        var loadedDuringScan = AppDomain.CurrentDomain.GetAssemblies().Any(x => x.GetName().Name == "FFmpegFreeUI.PluginLoadFixture");
        TestEmbeddedPluginMetadata(info);
        object? result = null;
        Exception? error = null;
        try { result = manager.GetMethod("加载单个插件", flags)!.Invoke(null, [info]); }
        catch (Exception caught)
        {
            error = caught;
            while (error is TargetInvocationException { InnerException: { } inner }) error = inner;
        }
        var assembly = AppDomain.CurrentDomain.GetAssemblies().SingleOrDefault(x => x.GetName().Name == "FFmpegFreeUI.PluginLoadFixture");
        var events = assembly?.GetType("FFmpegFreeUI.PluginLoadFixture.Entry")?.GetField("Events")?.GetValue(null) as List<string>;
        var entryEvents = events?.ToArray() ?? [];
        TestQueueContextMenu(pluginPath, assembly, events, entryEvents.Contains("entry:ext"));

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            PluginType = info.接口类型.ToString(),
            FeatureChecks = checks,
            MinimumApi = info.ExtAPI最低版本,
            MetadataError = info.元数据错误,
            LoadedDuringScan = loadedDuringScan,
            Loaded = result?.GetType().GetProperty("已加载")?.GetValue(result) as bool? ?? false,
            Status = result?.GetType().GetProperty("状态")?.GetValue(result) as string,
            Events = entryEvents, ErrorType = error?.GetType().Name, Error = error?.Message,
            SdkLoaded = AppDomain.CurrentDomain.GetAssemblies().Any(x => x.GetName().Name == "FFmpegFreeUI.Ext.PluginSdk")
        }));
        return 0;
    }
}
