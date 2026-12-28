using FFmpegFreeUI.Ext.PluginSdk;

namespace NamePreview;

internal static class PreviewPage
{
    public static Control Create(IExtPluginControlFactory ui)
    {
        var page = ui.CreatePage(new() { AccessibleName = "文件名预览" });
        var names = ui.CreateSection("输出文件名", new()
        {
            Description = "仅预览，不会修改文件",
            ToolTip = "用途使用固定的英文标记，切换显示语言不会改变文件名。"
        });
        var title = ui.CreateTextBox(new() { PrefixText = "片名", Placeholder = "请输入片名" });
        names.AddEditor(title);

        var include = ui.CreateCheckBox("自定义用途和格式", new()
        {
            Style = ExtCheckBoxStyle.Master,
            Description = "关闭后只保留片名和原后缀 .mp4"
        });
        names.AddEditor(include);
        var group = names.AddFieldGroup();
        var purpose = ui.CreateChoiceBox([
            new("常用用途") { IsHeader = true },
            new("审片", "review"),
            new("归档", "archive"),
            new("交付", "delivery") { Enabled = false, ToolTip = "尚未配置交付规则" }
        ], new() { PrefixText = "用途" });
        var format = ui.CreateComboBox(["mp4", "mkv", "webm"],
            new() { Placeholder = "保留原后缀" });
        group.AddField(purpose, new() { Caption = "命名标记", ToolTip = "审片为 review，归档为 archive。" });
        group.AddField(format, new() { Caption = "封装格式" });
        var result = ui.CreateLabel("");
        names.AddLabel(result);
        var reset = ui.CreateButton("恢复默认");
        names.AddAction(reset);
        page.AddSection(names);

        void RefreshName()
        {
            group.Enabled = include.Checked;
            string stem = title.Text.Trim();
            if (stem.Length == 0)
            {
                result.Tone = ExtControlTone.Warning;
                result.Text = "请填写片名";
                return;
            }
            string tag = include.Checked && purpose.SelectedValue is { } value ? "-" + value : "";
            string ext = include.Checked ? format.SelectedItem ?? "mp4" : "mp4";
            result.Tone = ExtControlTone.Success;
            result.Text = $"预览  {stem}{tag}.{ext}";
        }

        void Reset()
        {
            using (page.SuppressValueNotifications())
            {
                title.Text = "夏日片段";
                include.Checked = true;
                purpose.SelectedValue = "review";
                format.SelectedIndex = -1;
            }
            RefreshName();
        }

        title.TextChanged += (_, _) => RefreshName();
        include.CheckedChanged += (_, _) => RefreshName();
        purpose.SelectedValueChanged += (_, _) => RefreshName();
        format.SelectedIndexChanged += (_, _) => RefreshName();
        reset.Click += (_, _) => Reset();
        Reset();
        AddBackground(ui, page);
        return page.Control;
    }

    private static void AddBackground(IExtPluginControlFactory ui, IExtPage page)
    {
        var card = ui.CreateSection("本页背景", new()
        {
            Surface = ExtSurfaceStyle.Card,
            ToolTip = "此开关只影响文件名预览页。"
        });
        var follow = ui.CreateSwitch(page.Mode == ExtBackdropMode.Inherit);
        var status = ui.CreateLabel("");
        card.AddEditor(follow, new() { Caption = "跟随宿主" });
        card.AddLabel(status);
        page.AddSection(card);

        void RefreshStatus() => status.Text =
            page.Mode == ExtBackdropMode.Solid ? "已选择纯色，仅本页生效" :
            page.EffectiveMode == ExtBackdropMode.Inherit ? "正在使用宿主背景" :
            "已选择跟随，当前使用主题底色";

        page.BackgroundChanged += (_, _) => RefreshStatus();
        follow.CheckedChanged += (_, _) =>
        {
            page.Mode = follow.Checked ? ExtBackdropMode.Inherit : ExtBackdropMode.Solid;
            RefreshStatus();
        };
        RefreshStatus();
    }
}
