using System.Text.Json;
using System.Text.Json.Nodes;
using FFmpegFreeUI.Ext.PluginSdk;

namespace NamePreview;

internal static class PresetNote
{
    public static void Register(IExtFFmpegFreeUIHost host, IExtPluginControlFactory ui)
    {
        host.Ui.Register(new ExtPluginUiExtension("note",
            ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityAfterGlobal,
            context => CreateEditor(ui, context)));

        host.PresetOverview.RegisterRowProvider(new ExtPluginPresetOverviewRowProvider(
            "note-row", context =>
            {
                var value = ReadNote(context.PluginStateJson);
                if (value.Length > 0)
                    context.Rows.Add(new ExtPluginPresetOverviewRow($"用途备注：{value}"));
            }));
    }

    private static JsonObject? ReadObject(string json)
    {
        try { return JsonNode.Parse(json) as JsonObject; }
        catch (JsonException) { return null; }
    }

    private static string ReadNote(string json) =>
        ReadObject(json)?["note"] is JsonValue v && v.TryGetValue<string>(out var s)
            ? s.Trim() : "";

    private static Control CreateEditor(IExtPluginControlFactory ui, IExtPluginUiContext context)
    {
        var section = ui.CreateSection("用途备注", new() { Surface = ExtSurfaceStyle.Subtle });
        var note = ui.CreateTextBox(new() { Placeholder = "例如，客户审片" });
        var apply = ui.CreateButton("应用备注", new() { Tone = ExtControlTone.Primary });
        section.AddEditor(note).AddTrailingAction(apply);
        var message = ui.CreateLabel("");
        section.AddLabel(message);

        void Restore()
        {
            using (section.SuppressValueNotifications())
                note.Text = ReadNote(context.StateJson);
            apply.Enabled = false;
            message.Text = "应用后再保存预设，备注会出现在参数总览中。";
        }

        note.TextChanged += (_, _) =>
        {
            apply.Enabled = true;
            message.Text = "有未应用的修改，切换预设会丢失。";
        };
        apply.Click += (_, _) =>
        {
            var data = ReadObject(context.StateJson);
            if (data is null)
            {
                message.Text = "状态不是 JSON 对象，已保留原数据。";
                return;
            }
            var text = note.Text.Trim();
            if (text.Length == 0) data.Remove("note");
            else data["note"] = text;
            context.StateJson = data.ToJsonString();
            context.RequestParameterRefresh();
            Restore();
        };
        EventHandler onRestore = (_, _) => Restore();
        context.StateRestored += onRestore;
        section.Control.Disposed += (_, _) => context.StateRestored -= onRestore;
        Restore();
        return section.Control;
    }
}
