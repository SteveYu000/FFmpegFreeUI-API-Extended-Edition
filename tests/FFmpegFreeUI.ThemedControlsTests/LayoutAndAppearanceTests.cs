using FFmpegFreeUI;
using FFmpegFreeUI.Ext.PluginSdk;
using LakeUI;

public static partial class ThemedControlsTests
{
    static void Appearance(IExtPluginControlFactory ui)
    {
        void ThemeMode(int id)
        {
            设置_v6.实例对象.界面主题 = id;
            界面主题_v6.刷新主题(true);
        }

        var page = ui.CreatePage();
        using var root = page.Control;
        var layout = ui.CreateVerticalLayout();
        page.SetLayout(layout);
        var text = ui.CreateTextBox(new() { PrefixText = "采样", PrefixForeColor = Color.Orange, ForeColor = Color.SpringGreen });
        var combo = ui.CreateComboBox(["A", "B"], new() { PrefixText = "模式", Editable = true, PrefixForeColor = Color.LightBlue });
        var choice = ui.CreateChoiceBox([new("一", "1"), new("二", "2")], new() { PrefixText = "数量", PrefixForeColor = Color.LightPink });
        var button = ui.CreateButton("操作", new() { Style = ExtButtonStyle.Toolbar, ForeColor = Color.Pink });
        var label = ui.CreateLabel("预览", new() { ForeColor = Color.PeachPuff, FontSizeInPoints = 13, TextAlign = HorizontalAlignment.Center });
        var check = ui.CreateCheckBox("说明", new() { Description = "可选", ForeColor = Color.Cyan, DescriptionForeColor = Color.Gold });
        var viewer = ui.CreateTextViewer(new() { ForeColor = Color.Aquamarine });
        foreach (var child in new IExtControl[] { text, combo, choice, button, label, check, viewer }) layout.Add(child);
        var native = (ModernTextBox)text.Control;
        var drop = (ModernComboBox)combo.Control;
        var pick = (ModernComboBox)choice.Control;
        var nativeCheck = (ModernCheckBox)check.Control;
        var action = (ModernButton)button.Control;
        var caption = (HtmlColorLabel)label.Control;
        Check(native.PrefixForeColor == Color.Orange && native.ForeColor == Color.SpringGreen && drop.PrefixForeColor == Color.LightBlue
              && pick.PrefixForeColor == Color.LightPink, "Independent raw prefix and text colors");
        Check(caption.TextAlign == HtmlColorLabel.TextAlignEnum.Center && label.Control.Font.SizeInPoints == 13
              && caption.ForeColor == Color.PeachPuff && action.ForeColor == Color.Pink && action.PressedBorderColor == Color.Pink, "Label and button overrides");
        Check(nativeCheck.ForeColor == Color.Cyan && nativeCheck.SubTextForeColor == Color.Gold && viewer.Control.ForeColor == Color.Aquamarine, "Plain viewer and secondary text color");
        text.Text = "5";
        combo.Text = "custom";
        choice.SelectedValue = "2";
        int events = 0;
        text.TextChanged += (_, _) => events++;
        combo.TextChanged += (_, _) => events++;
        choice.SelectedValueChanged += (_, _) => events++;
        ThemeMode(1);
        var light = native.PrefixForeColor;
        Check(light != Color.Orange && text.PrefixForeColor == Color.Orange && text.ForeColor == Color.SpringGreen, "Readback is always the original design color");
        label.Enabled = false;
        var faded = caption.ForeColor;
        label.ForeColor = Color.Turquoise;
        Check(caption.ForeColor.A < 255 && caption.ForeColor != faded, "Disabled label recolors without losing disabled state");
        label.Enabled = true;
        button.Tone = ExtControlTone.Danger;
        Check(button.ForeColor == Color.Pink && button.Tone == ExtControlTone.Danger, "Explicit color takes precedence over semantic tone");
        ThemeMode(2);
        Check(button.Control.ForeColor == Color.Pink && label.Control.ForeColor == Color.Turquoise && nativeCheck.SubTextForeColor == Color.Gold, "Dark colors restored");
        ThemeMode(1);
        Check(native.PrefixForeColor == light, "No double theme mapping");
        text.PrefixForeColor = null;
        choice.PrefixForeColor = combo.PrefixForeColor = Color.Empty;
        button.ForeColor = null;
        text.ForeColor = null;
        check.DescriptionForeColor = null;
        ThemeMode(2);
        Check(native.PrefixForeColor == Color.MediumPurple && pick.PrefixForeColor == Color.Orange && drop.PrefixForeColor == Color.Orange,
            "Prefix baselines after reset");
        Check(button.Control.ForeColor.ToArgb() == Color.IndianRed.ToArgb() && action.PressedBorderColor.ToArgb() == Color.IndianRed.ToArgb(), "Restore latest toolbar tone");
        Check(events == 0 && text.Text == "5" && combo.Text == "custom" && choice.SelectedValue == "2", "Style changes preserve contents and don't fire value events");
        label.FontSizeInPoints = null;
        Check(label.Control.Font.SizeInPoints == 10, "Reset title font size");
        Throws<ArgumentOutOfRangeException>(() => label.FontSizeInPoints = float.NaN);
        Throws<ArgumentOutOfRangeException>(() => ui.CreateLabel("bad", new() { FontSizeInPoints = -1 }));
        Throws<InvalidOperationException>(() => ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.Log, ForeColor = Color.Green }));
        Check(typeof(IExtSlider).GetProperty("ThumbColor") == null && typeof(ExtComboBoxOptions).GetProperty("ForeColor") == null,
            "Slider and dropdown body remain themed");
    }

    static void AutoLayout(IExtPluginControlFactory ui)
    {
        var page = ui.CreatePage();
        using var root = page.Control;
        root.Size = new Size(1040, 700);
        var layout = ui.CreateVerticalLayout(new() { Padding = new Padding(20), Spacing = 10 });
        var columns = ui.CreateHorizontalLayout(new() { Spacing = 0 });
        var left = ui.CreateTextBox(new() { PrefixText = "CRF" });
        var right = ui.CreateTextBox(new() { PrefixText = "时长" });
        columns.Add(left, 44);
        columns.Add(right, 56);
        layout.Add(columns);
        var bar = ui.CreateHorizontalLayout();
        var back = ui.CreateButton("返回");
        var run = ui.CreateButton("开始");
        bar.Add(back);
        bar.AddStretch();
        bar.Add(run);
        layout.Add(bar);
        var grid = ui.CreateGridLayout();
        var a = ui.CreateTextBox();
        var b = ui.CreateComboBox(["A", "B"]);
        var wide = ui.CreateTextBox();
        grid.Add(a, 0, 0);
        grid.Add(b, 0, 1);
        grid.Add(wide, 1, 0, columnSpan: 2);
        grid.SetColumnStretch(0, 3);
        grid.SetColumnStretch(1, 2);
        layout.Add(grid);
        var rows = ui.CreateTable([new("项目", Fill: true)]);
        layout.Add(rows, 1, new() { MinimumHeight = 100 });
        var ring = ui.CreateProgressRing();
        layout.Add(ring, options: new() { HorizontalAlignment = ExtLayoutAlignment.Start });
        page.SetLayout(layout);
        root.PerformLayout();
        Check(layout.Control.Width == 1040 && left.Control.Width == 440 && right.Control.Width == 560, $"44:56 columns {layout.Control.Size} {left.Control.Size} {right.Control.Size}");
        Check(back.Control.Left == 0 && run.Control.Right == bar.Control.Width && back.Control.Right < run.Control.Left, "Stretch spacer");
        Check(a.Control.Width == 594 && b.Control.Width == 396 && wide.Control.Width == 1000 && wide.Control.Top >= b.Control.Bottom, "Grid spans and column weights");
        Check(ring.Control.Width == 24 && ring.Control.Height == 24 && ring.Control.Bottom == layout.Control.Height - 20, "Bottom indicator size");
        Check(((ModernPanel)columns.Control).BackgroundSource == layout.Control && ((ModernTextBox)left.Control).BackgroundSource == columns.Control,
            "Nested panel samples its direct GPU parent");
        var before = rows.Control.Height;
        wide.Visible = false;
        Check(rows.Control.Height > before && rows.Control.Bottom < ring.Control.Top, "Hidden grid row returns space to table");
        wide.Visible = true;
        Check(rows.Control.Height == before, "Restored row returns original height");
        var changed = 0;
        left.TextChanged += (_, _) => changed++;
        using (layout.SuppressValueNotifications()) left.Text = "23";
        Check(changed == 0 && left.Text == "23", "Nested notifications suppressed");
        ring.IsRunning = true;
        var progress = (ProgressRing)ring.Control;
        Check(progress.IsAnimating && progress.BackgroundSource == layout.Control, "Running ring maps to parent");
        layout.Enabled = false;
        Check(!progress.IsAnimating && ring.IsRunning, "Disabled ancestor suspends progress animation");
        layout.Enabled = true;
        Check(progress.IsAnimating, "Animation resumes when enabled");
        ring.Visible = false;
        Check(!progress.IsAnimating && rows.Control.Height > before, "Hidden ring stops and collapses");
        ring.Visible = true;
        ring.IsRunning = false;
        Check(!progress.IsAnimating && rows.Control.Height == before, "Stopped after work");
        root.Height = 120;
        Check(layout.Control.Height > root.Height && rows.Control.Height >= 100 && left.Control.Height >= 32, "Overflow scrolls instead of crushing fixed rows");
        root.Height = 700;
        Check(rows.Control.Height == before, "Height restored after overflow");
        GlobalOptions.UIScale = 1.5f;
        Check(ring.Control.Width == 36 && a.Control.Height >= 48, "DPI measured once");
        GlobalOptions.UIScale = 1;
        var extra = ui.CreateSection("extra");
        using var disposeExtra = extra.Control;
        Throws<InvalidOperationException>(() => page.AddSection(extra));
        Throws<InvalidOperationException>(() => bar.Add(run));
        Throws<InvalidOperationException>(() => layout.Add(layout));
        Throws<ArgumentOutOfRangeException>(() => grid.SetColumnStretch(0, -1));
        Throws<ArgumentException>(() => ui.CreateVerticalLayout(new() { Wrap = true }));
        Throws<ArgumentOutOfRangeException>(() => ui.CreateProgressRing(0));
        var overlap = ui.CreateLabel("overlap");
        using var label = overlap.Control;
        Throws<ArgumentException>(() => grid.Add(overlap, 1, 1));
        Check(label.Parent == null, "Invalid grid location doesn't take ownership");
        var limits = ui.CreateHorizontalLayout(new() { Spacing = 0 });
        using var rowRoot = limits.Control;
        rowRoot.Width = 400;
        var capped = ui.CreateTextBox();
        var floor = ui.CreateTextBox();
        var flexible = ui.CreateTextBox();
        limits.Add(capped, 1, new() { MaximumWidth = 100 });
        limits.Add(floor, 1, new() { MinimumWidth = 250 });
        limits.Add(flexible, 1);
        Check(capped.Control.Width == 75 && flexible.Control.Width == 75 && floor.Control.Width == 250, "Minimum and maximum constraints together");
        rowRoot.Width = 980;
        Check(capped.Control.Width == 100 && flexible.Control.Width == 440 && floor.Control.Width == 440, "Distribute remainder after capping");
        Throws<ArgumentException>(() => limits.Add(limits));
        Throws<ArgumentException>(() => limits.Add(overlap, options: new() { Width = 50, MinimumWidth = 70 }));
        var section = ui.CreateSection("");
        using var block = section.Control;
        var wrapping = ui.CreateHorizontalLayout(new() { Wrap = true });
        var item1 = ui.CreateButton("第一个");
        var item2 = ui.CreateButton("第二个");
        var options = new ExtLayoutItemOptions { Width = 120 };
        wrapping.Add(item1, options: options);
        options.Width = 140;
        wrapping.Add(item2, options: options);
        section.AddLayout(wrapping);
        block.Width = 400;
        Check(item1.Control.Top == item2.Control.Top && item1.Control.Width == 120, "Item options are snapshots");
        block.Width = 220;
        Check(item2.Control.Top >= item1.Control.Bottom, "Wrap whole controls");
        var oldHeight = block.Height;
        item1.Visible = false;
        Check(block.Height < oldHeight && item2.Control.Top == 0, "Section shrinks on item visibility");
    }

    static void RichTable(IExtPluginControlFactory ui)
    {
        var table = ui.CreateTable([new("文件", Fill: true), new("状态")], new() { MultiSelect = true });
        using var view = (UltraDetailListView)table.Control;
        ((Control)view).Size = new Size(500, 300);
        var colors = new Dictionary<int, ExtControlTone> { [1] = ExtControlTone.Success };
        var details = new[] { new ExtTableDetail("预计 5 秒", ExtControlTone.Secondary) };
        var row = new ExtTableRow("one", ["a.mkv", "完成"]) { CellTones = colors, Details = details };
        table.SetRows([row, new("two", ["b.mkv", "等待"])]);
        var snapshot = table.Rows;
        colors[1] = ExtControlTone.Warning;
        details[0] = new("different");
        Check(snapshot[0].CellTones![1] == ExtControlTone.Success && snapshot[0].Details![0].Text == "预计 5 秒", "Row style snapshot");
        Check(view.Items[0].BottomLines.Single().Text == "预计 5 秒" && !view.Items[0].SubItems[1].ForeColor.IsEmpty, "Native semantic styles");
        Check(table.HitTest(new Point(10, 2)) == null && table.HitTest(new Point(-2, 60)) == null, "Headers and outside are not data");
        var points = Enumerable.Range(0, ((Control)view).Height).Where(y => table.HitTest(new Point(45, y))?.Key == "one").ToList();
        Check(points.Count > 25 && table.HitTest(new Point(45, points[^1]))?.Details?.Count == 1, "Details participate in hit tests");
        table.SelectedKeys = ["one", "two"];
        var events = 0;
        table.SelectionChanged += (_, _) => events++;
        var unchanged = view.Items[1];
        table.UpdateRow(new("one", ["a.mkv", "等待"]));
        Check(snapshot[0].Cells[1] == "完成" && table.Rows[0].Cells[1] == "等待" && view.Items[0].BottomLines.Count == 0,
            "Update replaces the row and keeps the previous snapshot");
        Check(table.SelectedKeys.Count == 2 && view.SelectedItems.Count == 2 && events == 0 && ReferenceEquals(unchanged, view.Items[1]), "Selection and other rows survive update");
        table.UpdateRow(row);
        var instance = view.Items[0];
        table.UpdateRow(row with { Cells = ["a.mkv", "正在处理"] });
        Check(ReferenceEquals(instance, view.Items[0]) && instance.SubItems[1].Text == "正在处理", "Same structure updates in place");
        Throws<KeyNotFoundException>(() => table.UpdateRow(new("missing", ["", ""])));
        Throws<ArgumentException>(() => table.UpdateRow(row with { CellTones = new Dictionary<int, ExtControlTone> { [2] = ExtControlTone.Success } }));
        Throws<ArgumentException>(() => table.UpdateRow(row with { Details = [new("Bad", (ExtControlTone)99)] }));
        Check(table.Rows[0].Cells[1] == "正在处理" && events == 0, "Invalid styles fail before mutation");
    }

    static void ParameterSubPages(IExtFFmpegFreeUIHost host, IExtPluginControlFactory ui)
    {
        using var surface = new Form_v6_参数面板();
        var root = surface.Controls["ModernPanel1"]!;
        using var target = new Panel { Dock = DockStyle.Top };
        const string anchor = "test.context.surface";
        Call(Bridge, "注册界面锚点", anchor, target, surface, Ext插件界面锚点位置_v2.装饰目标控件);
        IExtParameterPanel? context = null;
        using var extension = host.Ui.Register(new("overlay", anchor, ctx =>
        {
            context = ctx.GetParameterPanel();
            return null;
        }));
        Check(context != null, "Anchor supplies a scoped parameter panel");
        var captureBlocked = false;
        using (host.Pipeline.Register(new("reject-reentrant", ExtFFmpegFreeUIPipelineStages.PresetAfterCapture, (_, _) =>
        {
            try { context!.CapturePresetJson(); }
            catch (InvalidOperationException) { captureBlocked = true; }
            return ValueTask.CompletedTask;
        })))
        {
            Call(Bridge, "执行同步阶段", ExtFFmpegFreeUIPipelineStages.PresetAfterCapture, new Ext插件管线上下文_v2());
            Check(captureBlocked, "A capture handler cannot reenter the live snapshot path");
        }
        var crossThreadBlocked = Task.Run(() =>
        {
            try { context!.CapturePresetJson(); }
            catch (InvalidOperationException) { return true; }
            return false;
        }).GetAwaiter().GetResult();
        Check(crossThreadBlocked, "Capturing the panel requires its UI thread");
        var created = 0;
        var page = ui.CreatePage();
        var details = ui.CreatePage();
        var first = context!.CreateSubPage(() => { created++; return page.Control; });
        using var inner = context.CreateSubPage(() => details.Control);
        Check(!first.IsCurrent && created == 0, "Page factory is lazy");
        first.Show();
        first.Show();
        Check(first.IsCurrent && created == 1 && page.Control.Parent == root && page.Control.Dock == DockStyle.Fill, "Show once");
        inner.Show();
        first.Back();
        Check(inner.IsCurrent && !first.IsCurrent, "Only the current page may go back");
        Throws<InvalidOperationException>(first.Show);
        inner.Back();
        Check(first.IsCurrent && !details.Control.IsDisposed, "Back reveals previous layer without losing state");
        first.Back();
        first.Show();
        Check(created == 1 && first.IsCurrent, "Reuse existing page");
        using var broken = context.CreateSubPage(() => page.Control);
        Throws<InvalidOperationException>(broken.Show);
        Check(first.IsCurrent && !page.Control.IsDisposed, "A failed factory does not destroy its borrowed control");
        inner.Show();
        first.Dispose();
        Check(inner.IsCurrent && page.Control.IsDisposed, "Disposing covered page leaves top in place");
        extension.Dispose();
        Check(!inner.IsCurrent && details.Control.IsDisposed && root.Controls.Count == 1, "Extension cleanup releases all subpages");
        Throws<ObjectDisposedException>(() => context.CreateSubPage(() => new Panel()));

        // A plugin-owned editor and its button share a field inside any ordinary page slot.
        using Control hostPage = new ModernPanel { Size = new Size(900, 420) };
        var top = ExtFFmpegFreeUIParameterPanelIds.PageTop("audio");
        Call(Bridge, "注册界面锚点", top, hostPage, surface, Ext插件界面锚点位置_v2.容器顶部);
        var group = ui.CreateSection("插件设置");
        var note = ui.CreateTextBox();
        var inspect = ui.CreateButton("预览当前参数");
        group.AddEditor(note).AddTrailingAction(inspect);
        using var preview = host.Ui.Register(new("inspect", top, ctx =>
        {
            Check(ctx.GetParameterPanel() != null, "Parameter panel context on a generic page slot");
            return group.Control;
        }));
        Check(inspect.Control.Left >= note.Control.Right && inspect.Control.Top < note.Control.Bottom, "Action next to plugin-owned field");
        hostPage.Width = 160;
        hostPage.PerformLayout();
        Check(inspect.Control.Top >= note.Control.Bottom, "A narrow field moves the action below its editor");
        preview.Dispose();
        Check(inspect.Control.IsDisposed && note.Control.IsDisposed && !hostPage.IsDisposed, "Plugin-owned field cleanup");
    }
}
