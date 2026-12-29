using System.Runtime.CompilerServices;
using FFmpegFreeUI.Ext.PluginSdk;

namespace ParameterInsertions;

public sealed class Plugin : IExtFFmpegFreeUIPlugin
{
    public string Id => "sample.parameter-insertions";
    public string DisplayName => "参数行插入示例";

    public void Initialize(IExtFFmpegFreeUIHost host)
    {
        if (host.ApiVersion >= new Version(2, 7, 0))
            Register(host);
        else
            host.Log(ExtPluginLogLevel.Information, "参数行插入示例需要 Ext API v2.7。");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Register(IExtFFmpegFreeUIHost host)
    {
        if (host.ParameterInsertions is not { } slots || host.ControlFactory is not { } ui) return;

        // 使用目录里的标识，不拼接控件层级路径。页面改版后，找不到唯一目标就跳过对应功能。
        var controls = host.ParameterPanel.AvailableControls;
        string? Find(string page, string name, ExtParameterPosition required)
        {
            var matches = controls.Where(c => c.PageId == page && c.ControlName == name).ToArray();
            if (matches.Length == 1 && slots.GetPositions(matches[0].AnchorId).HasFlag(required))
                return matches[0].AnchorId;

            host.Log(ExtPluginLogLevel.Information, $"跳过 {page}/{name}，目标不唯一或不支持 {required}。");
            return null;
        }

        if (Find("decoder", "MTB_CPU解码线程数", ExtParameterPosition.Left | ExtParameterPosition.Right) is { } threads)
            RegisterThreads(slots, ui, threads);

        if (Find("trim", "MTB_入点", ExtParameterPosition.Above) is { } start &&
            Find("trim", "MTB_出点", ExtParameterPosition.Below) is { } end)
            RegisterDuration(slots, ui, start, end);
    }

    private static void RegisterThreads(IExtParameterInsertionRegistry slots, IExtPluginControlFactory ui, string id)
    {
        // 两个挂载点各自创建一个控件。按 SurfaceId 区分同时打开的参数面板。
        var choices = new Dictionary<string, IExtComboBox>();
        slots.RegisterControl(new ExtPluginUiExtension("thread-values", id, ctx =>
        {
            var menu = ui.CreateComboBox(["自动", "1", "2", "4", "8", "16"], new() { PrefixText = "快捷值" });
            menu.Text = "4";
            choices[ctx.SurfaceId] = menu;
            return menu.Control;
        }) { Cleanup = ctx => choices.Remove(ctx.SurfaceId) }, ExtParameterPosition.Left, 150);

        slots.RegisterControl(new ExtPluginUiExtension("apply-threads", id, ctx =>
        {
            var button = ui.CreateButton("填入", new() { ToolTip = "填入所选线程数，自动会清空原生输入框。" });
            button.Click += (_, _) =>
            {
                if (ctx.AnchorControl.Enabled && choices.TryGetValue(ctx.SurfaceId, out var menu))
                    ctx.AnchorControl.Text = menu.Text == "自动" ? "" : menu.Text;
            };
            return button.Control;
        }), ExtParameterPosition.Right, 80);
    }

    private static void RegisterDuration(IExtParameterInsertionRegistry slots, IExtPluginControlFactory ui,
        string startId, string endId)
    {
        // 两个工厂可能以不同顺序执行。各自绑定一个原生字段，两边就绪后再计算。
        var ranges = new Dictionary<string, ClipRange>();
        ClipRange For(IExtPluginUiContext ctx)
        {
            if (!ranges.TryGetValue(ctx.SurfaceId, out var range))
                ranges[ctx.SurfaceId] = range = new ClipRange();
            return range;
        }

        slots.RegisterControl(new ExtPluginUiExtension("duration-unit", startId, ctx =>
        {
            var unit = ui.CreateComboBox(["时分秒", "秒", "毫秒"], new() { PrefixText = "时长单位" });
            unit.SelectedIndex = 0;
            var range = For(ctx);
            range.Start = ctx.AnchorControl;
            range.Unit = unit;
            unit.TextChanged += range.Refresh;
            ctx.AnchorControl.TextChanged += range.Refresh;
            range.Refresh();
            return unit.Control;
        }) { Cleanup = Detach }, ExtParameterPosition.Above, 200);

        slots.RegisterControl(new ExtPluginUiExtension("duration-result", endId, ctx =>
        {
            var result = ui.CreateTextBox(new() { PrefixText = "区间时长", ReadOnly = true });
            var range = For(ctx);
            range.End = ctx.AnchorControl;
            range.Result = result;
            ctx.AnchorControl.TextChanged += range.Refresh;
            range.Refresh();
            return result.Control;
        }) { Cleanup = Detach }, ExtParameterPosition.Below, 310);

        void Detach(IExtPluginUiContext ctx)
        {
            if (!ranges.Remove(ctx.SurfaceId, out var range)) return;
            if (range.Start is not null) range.Start.TextChanged -= range.Refresh;
            if (range.End is not null) range.End.TextChanged -= range.Refresh;
            if (range.Unit is not null) range.Unit.TextChanged -= range.Refresh;
        }
    }
}
