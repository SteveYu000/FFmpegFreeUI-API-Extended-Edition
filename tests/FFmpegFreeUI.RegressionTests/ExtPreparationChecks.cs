using System.Reflection;
using FFmpegFreeUI;

internal static partial class Program
{
    private static async Task TestExtPreparation(string directory, string? ffmpegPath)
    {
        var flags = BindingFlags.Static | BindingFlags.NonPublic;
        var bridge = typeof(编码任务_v6).Assembly.GetType("FFmpegFreeUI.Ext插件扩展桥接_v2")!;
        var hostField = bridge.GetField("宿主类型", flags)!;
        var initializedField = bridge.GetField("初始化完成", flags)!;
        var methodCache = (Dictionary<string, MethodInfo>)bridge.GetField("方法缓存", flags)!.GetValue(null)!;
        var previousHost = hostField.GetValue(null);
        var previousInitialized = initializedField.GetValue(null);
        var previousMethods = methodCache.ToArray();
        var tasks = new List<编码任务_v6>();
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSecond = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            // Exercise the neutral bridge transport, without installing an SDK or
            // claiming this fixture is an old third-party DLL loading test.
            hostField.SetValue(null, typeof(PreparationHostFixture));
            initializedField.SetValue(null, true);
            methodCache.Clear();
            var preset = new 预设数据_v6
            {
                输出容器 = "mkv",
                输出_自动命名选项 = 预设数据_v6.自动命名选项.附加_递增时间戳,
                自定义参数_完全自己写 = "--output-fixture"
            };
            var input = Path.Combine(directory, "reservation.mp4");
            tasks.AddRange(编码队列_v6.批量添加预设任务(new[] { input, input }, preset));
            var entered = new HashSet<string>();
            PreparationHostFixture.BeforePrepare = async (context, token) =>
            {
                lock (entered) entered.Add(context.TaskId);
                await (context.TaskId == tasks[0].ID ? releaseFirst.Task : releaseSecond.Task).WaitAsync(token);
            };
            编码队列_v6.开始任务(tasks.Select(task => task.ID));
            var firstOutput = tasks[0].输出文件;
            var secondOutput = tasks[1].输出文件;
            Check(!string.IsNullOrWhiteSpace(firstOutput) && !string.IsNullOrWhiteSpace(secondOutput),
                "Outputs are reserved synchronously before async preparation");
            Check(firstOutput != secondOutput, "Same-input tasks have distinct reserved outputs");
            await WaitUntil(() => { lock (entered) return entered.Count == 2; }, "Preparation gates did not start");
            releaseSecond.SetResult();
            await WaitUntil(() => !tasks[1].正在执行, "Second gated task did not finish");
            releaseFirst.SetResult();
            await WaitUntil(() => !tasks[0].正在执行, "First gated task did not finish");
            Check(tasks.All(task => task.状态 == 编码任务状态_v6.已完成), "Gated preparation tasks complete successfully");
            Check(tasks[0].输出文件 == firstOutput && tasks[1].输出文件 == secondOutput,
                "Async preparation completion order must not renumber reserved outputs");
            编码队列_v6.移除任务(tasks.Select(task => task.ID));
            tasks.Clear();

            var repairedInput = Path.Combine(directory, "repaired.mp4");
            var inputRoot = Path.Combine(directory, "preparation-input");
            var outputRoot = Path.Combine(directory, "preparation-output");
            Directory.CreateDirectory(Path.Combine(inputRoot, "blocked"));
            Directory.CreateDirectory(outputRoot);
            File.WriteAllText(Path.Combine(outputRoot, "blocked"), "disposable fixture");
            var repairing = 编码队列_v6.添加预设任务(Path.Combine(inputRoot, "blocked", "sample.mp4"), new 预设数据_v6
            {
                输出容器 = "mkv", 输出位置 = outputRoot,
                计算机名称 = Environment.MachineName, 额外保存输出位置 = true,
                输出位置_保留子文件夹结构起始点 = inputRoot
            }, "repair fixture");
            tasks.Add(repairing);
            var sawInitialFailure = false;
            PreparationHostFixture.BeforePrepare = (context, _) =>
            {
                sawInitialFailure = typeof(编码任务_v6).GetField("启动准备异常", PrivateInstance)!.GetValue(repairing) is Exception;
                context.InputPath = repairedInput;
                context.PresetJson = System.Text.Json.JsonSerializer.Serialize(preset);
                return Task.CompletedTask;
            };
            编码队列_v6.开始任务(new[] { repairing.ID });
            await WaitUntil(() => !repairing.正在执行, "Repaired output preparation did not finish");
            Check(sawInitialFailure, "Fixture reproduces a pre-hook output reservation failure");
            Check(repairing.状态 == 编码任务状态_v6.已完成, "Before-prepare may repair an initial output reservation error: " + repairing.获取日志文本());
            Check(repairing.输入文件 == repairedInput && repairing.输出文件.Contains("repaired", StringComparison.Ordinal),
                "Repaired inputs are reflected in automatic output naming");

            if (ffmpegPath != null)
            {
                PreparationHostFixture.BeforePrepare = null;
                await TestSegmentSteps(directory, ffmpegPath, tasks);
            }
        }
        finally
        {
            releaseFirst.TrySetResult();
            releaseSecond.TrySetResult();
            foreach (var task in tasks.Where(task => task.正在执行)) task.停止();
            await WaitUntil(() => tasks.All(task => !task.正在执行), "Preparation fixture cleanup did not finish");
            编码队列_v6.移除任务(tasks.Select(task => task.ID));
            PreparationHostFixture.BeforePrepare = null;
            PreparationHostFixture.SegmentTool = null;
            PreparationHostFixture.Starts.Clear();
            hostField.SetValue(null, previousHost);
            initializedField.SetValue(null, previousInitialized);
            methodCache.Clear();
            foreach (var entry in previousMethods) methodCache.Add(entry.Key, entry.Value);
        }
    }

    private static async Task TestSegmentSteps(string directory, string ffmpegPath, List<编码任务_v6> tasks)
    {
        设置_v6.实例对象.替代进程文件名 = ffmpegPath;
        var source = Path.Combine(directory, "two-parts.mp4");
        var generate = 编码队列_v6.添加命令行任务(
            $"-hide_banner -y -f lavfi -i testsrc2=size=64x64:rate=4 -t 61 -c:v mpeg4 \"{source}\"", "generate", source);
        tasks.Add(generate);
        编码队列_v6.开始任务([generate.ID]);
        await WaitUntil(() => !generate.正在执行, "Segment source generation did not finish");
        Check(generate.状态 == 编码任务状态_v6.已完成, generate.获取日志文本());
        PreparationHostFixture.SegmentTool = ffmpegPath;
        foreach (var minimum in new[] { 0, 10 })
        {
            var output = Path.Combine(directory, $"segment-steps-{minimum}.mp4");
            var job = 编码队列_v6.添加预设任务(source, new 预设数据_v6
            {
                输出容器 = "mp4",
                视频参数_编码器_类型 = 预设数据_v6.视频编码器类型.视频,
                视频参数_编码器_具体编码 = "libx264",
                视频参数_分段分钟 = 1,
                视频参数_分段最低分钟 = minimum
            }, "segment steps", output);
            tasks.Add(job);
            var preview = 编码队列_v6.获取任务执行命令行文本(job).Trim();
            Check(preview.Split("-version").Length == 3 && preview.EndsWith("-version", StringComparison.Ordinal),
                "Segment preview retains both Ext commands");
            var starts = PreparationHostFixture.Starts;
            starts.Clear();
            编码队列_v6.开始任务([job.ID]);
            await WaitUntil(() => !job.正在执行, "Segment steps did not finish");
            Check(job.状态 == 编码任务状态_v6.已完成 && File.Exists(output), job.获取日志文本());
            Check(starts.Count(x => x.plugin) == 2 && starts[0].name == "before" && starts[^1].name == "after",
                "Ext commands run once around the entire native plan");
            Check(starts.Count(x => x.final) == 1 && starts[^1].final, "Only the trailing Ext command is final");
            Check(starts.Count(x => x.name.StartsWith("视频分段 ", StringComparison.Ordinal)) == (minimum == 0 ? 2 : 0),
                "Two segments or short-input fallback");
        }
    }

    private static class PreparationHostFixture
    {
        public static Func<Ext插件管线上下文_v2, CancellationToken, Task>? BeforePrepare;
        public static void 执行同步阶段(string stageId, Ext插件管线上下文_v2 context) { }
        public static string? SegmentTool;
        public static readonly List<(string name, bool plugin, bool final)> Starts = [];
        public static List<Ext插件命令步骤_v2> 解析插件命令步骤(Ext插件命令解析上下文_v2 context) =>
            SegmentTool == null ? [] :
            [
                new() { DisplayName = "before", ProcessFileName = SegmentTool, Arguments = "-version", Placement = Ext插件命令步骤位置_v2.原生步骤之前 },
                new() { DisplayName = "after", ProcessFileName = SegmentTool, Arguments = "-version", Placement = Ext插件命令步骤位置_v2.原生步骤之后 }
            ];
        public static Task 执行异步阶段Async(string stageId, Ext插件管线上下文_v2 context, CancellationToken token)
        {
            if (stageId == "ext.process.before-start" && SegmentTool != null)
                Starts.Add((context.PhaseName, context.Properties["isPluginStep"] == "true", context.Properties["isFinalStep"] == "true"));
            return stageId == "ext.task.before-prepare" && BeforePrepare is not null ? BeforePrepare(context, token) : Task.CompletedTask;
        }
        public static void 执行行为点(string behaviorId, Ext插件行为上下文_v2 context, Action<Ext插件行为上下文_v2> nativeAction) =>
            nativeAction(context);
    }
}
