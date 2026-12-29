using FFmpegFreeUI;
using FFmpegFreeUI.Ext.PluginSdk;
using LakeUI;

public static partial class ThemedControlsTests
{
    static void ParameterInsertions(IExtFFmpegFreeUIHost host, IExtPluginControlFactory ui)
    {
        var registry = host.ParameterInsertions!;
        const ExtParameterPosition group = ExtParameterPosition.Above | ExtParameterPosition.Below;
        const ExtParameterPosition all = group | ExtParameterPosition.Left | ExtParameterPosition.Right;
        const string anchor = ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityValue;
        using var surface = new Form_v6_参数面板();
        void Page(string id, Control root) => Call(Bridge, "注册参数面板页面", id, id, root, surface);
        string Target(string page, Control c)
        {
            var path = c.Parent!.Name + "/" + c.Name;
            var id = ExtFFmpegFreeUIParameterPanelIds.Control(page, path);
            Call(Bridge, "注册参数面板控件", id, page, path, c.Name, c.GetType().FullName!, "Text", c, surface);
            return id;
        }

        // Inspect the actual designer hierarchy before the quality page has first been shown.
        static Control Native(Control page, string name) => page.Controls.Find(name, true).Single();
        var quality = surface.私有界面_质量;
        Page("video-quality", Native(quality, "ModernPanel1"));
        Check(registry.GetPositions(Target("video-quality", Native(quality, "MTB_质量值"))) == all, "Native quality value directions");
        Check(registry.GetPositions(anchor) == all, "Legacy alias known before form load");
        var paired = Target("video-quality", Native(quality, "MTB_最低比特率"));
        Check(registry.GetPositions(paired) == group, "Paired captions stay aligned");
        Check(registry.GetPositions(Target("video-quality", Native(quality, "MTB_进阶质量控制参数"))) == 0, "Multiline fill excluded");
        var trim = surface.私有界面_剪辑区间;
        Page("trim", Native(trim, "ModernPanel1"));
        Check(registry.GetPositions(Target("trim", Native(trim, "MTB_入点"))) == group, "Trim captions stay aligned");
        var presets = surface.私有界面_预设管理;
        Page("presets", Native(presets, "ModernPanel1"));
        Check(registry.GetPositions(Target("presets", Native(presets, "MTB_预设参数总览"))) == 0, "Manual preset columns excluded");
        Check(registry.GetPositions(Target("presets", Native(presets, "MB_变更名称"))) == all, "Preset action supported");
        var blur = surface.私有界面_画面帧.私有窗口_动态模糊;
        Page("video-frame-dynamic-blur", Native(blur, "ModernPanel1"));
        Check(registry.GetPositions(Target("video-frame-dynamic-blur", Native(blur, "MTB_连续混合帧数"))) == 0, "Popup excluded");

        using Control root = new ModernPanel { BorderSize = 0 };
        using Control row = new ModernPanel { BorderSize = 0 };
        root.Size = new Size(1100, 520);
        row.Name = "TestRow";
        row.Dock = DockStyle.Top;
        row.Height = 78;
        Control field = new ModernTextBox { Name = "Target" };
        Control fill = new ModernComboBox { Name = "Fill" };
        field.Dock = DockStyle.Left;
        field.Width = 120;
        fill.Dock = DockStyle.Fill;
        row.Controls.Add(fill);
        row.Controls.Add(field);
        root.Controls.Add(row);
        Page("decoder", root);
        var targetId = Target("decoder", field);
        var fillId = Target("decoder", fill);
        var original = row.Controls.Cast<Control>().ToArray();
        var originalBounds = field.Bounds;
        Check(registry.GetPositions(targetId) == all && registry.GetPositions("bad") == 0, "Direction lookup");
        int cleanups = 0;
        ExtPluginUiExtension Item(string id, string target, Control view, int order = 0) =>
            new(id, target, ctx =>
            {
                Check(ctx.ContainerControl == null && ctx.AnchorControl.Parent == row, "Relative UI context");
                return view;
            }) { Order = order, Cleanup = _ => cleanups++ };
        Throws<NotSupportedException>(() => registry.RegisterControl(new("bad", paired, _ => null), ExtParameterPosition.Left));
        Throws<ArgumentOutOfRangeException>(() => registry.RegisterControl(new("bad", targetId, _ => null), group));
        Throws<ArgumentOutOfRangeException>(() => registry.RegisterControl(new("bad", targetId, _ => null), ExtParameterPosition.Right, -1));
        Throws<InvalidOperationException>(() => registry.RegisterControl(new("bad", targetId, _ => null), ExtParameterPosition.Right));
        var last = ui.CreateButton("末项");
        var first = ui.CreateButton("首项");
        var combo = ui.CreateComboBox(["a", "b"]);
        var right = ui.CreateButton("末尾");
        var above = ui.CreateButton("上方");
        var below = ui.CreateButton("下方");
        using var b = registry.RegisterControl(Item("last", targetId, last.Control, 20), ExtParameterPosition.Right, 110);
        using var a = registry.RegisterControl(Item("first", targetId, first.Control, 10), ExtParameterPosition.Right, 100);
        using var l = registry.RegisterControl(Item("combo", targetId, combo.Control), ExtParameterPosition.Left, 140);
        using var r = registry.RegisterControl(Item("right", fillId, right.Control), ExtParameterPosition.Right);
        using var top = registry.RegisterControl(Item("upper", targetId, above.Control), ExtParameterPosition.Above);
        using var bottom = registry.RegisterControl(Item("lower", targetId, below.Control), ExtParameterPosition.Below);
        var peer = (IExtFFmpegFreeUIHost)Call(Bridge, "创建插件作用域", "test.other-row", "Other plugin")!;
        using var peerScope = (IDisposable)peer;
        var resourceId = ExtFFmpegFreeUIParameterPanelIds.ControlResource(targetId);
        Throws<InvalidOperationException>(() => peer.Resources.Claim(new("exclusive", resourceId, ExtPluginResourceAccess.Exclusive)));
        Throws<InvalidOperationException>(() => host.Ui.Register(new("last", targetId, _ => null)));
        static Control Slot(IExtControl view) => view.Control.Parent!;
        Check(Slot(first).Parent == row && Slot(combo).Right <= field.Left && field.Right <= Slot(first).Left &&
              Slot(first).Right <= Slot(last).Left && Slot(last).Right <= fill.Left && fill.Right <= Slot(right).Left, "Inline order around left and fill");
        Check(Slot(above).Parent!.Bottom <= row.Top && Slot(below).Parent!.Top >= row.Bottom, "Top and bottom ordering");
        Check(first.Control is ModernButton btn && btn.BackgroundSource == Slot(first), "SDK child uses slot background");
        combo.Text = "b";
        root.Width = 370;
        Check(Slot(last).Parent != row && Slot(last).Parent!.Top >= row.Bottom, "Overflow goes below the group");
        root.Width = 1100;
        Check(Slot(first).Parent == row && Slot(last).Parent == row && combo.Text == "b", "Widen restores controls with state");
        var wide = ui.CreateButton("首个插件");
        using (peer.ParameterInsertions!.RegisterControl(new("wide", targetId, _ => wide.Control), ExtParameterPosition.Right, 1600))
        {
            Check(Slot(wide).Parent == Slot(first).Parent && Slot(wide).Bottom <= Slot(first).Top, "Retain order when an earlier plugin wraps");
            Check(Slot(first).Parent == Slot(last).Parent && Slot(combo).Parent == row, "Wrap one direction independently");
        }
        Check(wide.Control.IsDisposed && Slot(first).Parent == row, "Removing earlier plugin restores inline controls");
        using (Control manual = new Button { Dock = DockStyle.None, Text = "Legacy" })
        {
            row.Controls.Add(manual);
            Check(Slot(first).Parent != row && manual.Parent == row, "Do not collide with a manually positioned legacy button");
        }
        Check(Slot(first).Parent == row, "Legacy button removed");
        field.Visible = false;
        Check(!first.Control.Visible && !combo.Control.Visible && right.Control.Visible, "Hide only target attachments");
        field.Visible = true;
        first.Visible = false;
        Check(Slot(first).Width == 0 && last.Control.Visible, "Invisible plugin releases width");
        first.Visible = true;
        Check(first.Control.Visible && Slot(first).Width > 0, "Plugin visibility restored");
        row.Visible = false;
        Check(!above.Control.Visible || Slot(above).Parent!.Height == 0, "Hide overflow with row");
        row.Visible = true;
        Check(above.Control.Visible && Slot(above).Parent!.Height > 0, "Show overflow with row");
        a.Dispose(); b.Dispose(); l.Dispose(); r.Dispose(); top.Dispose(); bottom.Dispose();
        Check(cleanups == 6 && first.Control.IsDisposed && combo.Control.IsDisposed, "Single cleanup per registration");
        Check(root.Controls.Count == 1 && row.Controls.Cast<Control>().SequenceEqual(original) &&
              field.Bounds == originalBounds && field.Visible && field.Enabled, "Unregister restores native hierarchy");
        using var exclusive = peer.Resources.Claim(new("exclusive", resourceId, ExtPluginResourceAccess.Exclusive));
        Throws<InvalidOperationException>(() => registry.RegisterControl(new("conflict", targetId, _ => null), ExtParameterPosition.Right));
    }
}
