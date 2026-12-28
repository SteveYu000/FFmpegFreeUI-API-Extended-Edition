using FFmpegFreeUI.Ext.PluginSdk;

namespace NamePreview;

internal static class SettingsPage
{
    public static Control Create(IExtPluginBackdropService backdrop)
    {
        var panel = backdrop.CreatePanel();
        // 这条工具栏使用 WinForms 自己的实色，其余地方露出宿主底板。
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, WrapContents = true,
            Padding = new Padding(12),
            BackColor = SystemColors.Control, ForeColor = SystemColors.ControlText
        };
        var follow = new CheckBox
        {
            Text = "设置页跟随宿主背景", AutoSize = true,
            Checked = panel.Mode == ExtBackdropMode.Inherit
        };
        var state = new Label { AutoSize = true, Margin = new Padding(12, 4, 0, 4) };
        bar.Controls.Add(follow);
        bar.Controls.Add(state);
        panel.Control.Controls.Add(bar);

        void RefreshStatus() => state.Text = panel.EffectiveMode == ExtBackdropMode.Inherit
            ? "下方使用宿主背景" : "下方使用主题底色";
        panel.BackgroundChanged += (_, _) => RefreshStatus();
        follow.CheckedChanged += (_, _) =>
        {
            panel.Mode = follow.Checked ? ExtBackdropMode.Inherit : ExtBackdropMode.Solid;
            RefreshStatus();
        };
        RefreshStatus();
        return panel.Control;
    }
}
