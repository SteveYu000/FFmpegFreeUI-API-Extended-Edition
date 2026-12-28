using FFmpegFreeUI;
using FFmpegFreeUI.Ext.PluginSdk;
using LakeUI;

public static partial class ThemedControlsTests
{
    static void AdditionalControls(IExtPluginControlFactory ui)
    {
        Choices(ui);
        Tables(ui);
        Viewers(ui);
        SecondaryPages(ui);
        Popups(ui);
    }

    static void Choices(IExtPluginControlFactory ui)
    {
        ExtChoice[] items = [new("视频") { IsHeader = true }, new("软件", "cpu"),
            new("硬件", "gpu") { Enabled = false, ToolTip = "硬件不可用" }, new("自动", "auto")];
        var box = ui.CreateChoiceBox(items, new() { PrefixText = "设备", Placeholder = "选择" });
        using var view = (ModernComboBox)box.Control;
        int value = 0, selection = 0, text = 0;
        box.SelectedValueChanged += (_, _) => value++;
        box.SelectedIndexChanged += (_, _) => selection++;
        box.TextChanged += (_, _) => text++;
        Check(box.SelectedValue is null && box.SelectedIndex == -1 && box.Choices.Count == 4 &&
              view.ItemToolTips.Single().ToolTipText == "硬件不可用", "Choice initial state and item tips");
        Throws<ArgumentException>(() => box.SelectedIndex = 0);
        Throws<ArgumentException>(() => box.SelectedValue = "gpu");
        Throws<ArgumentException>(() => box.Text = "硬件");
        Throws<ArgumentException>(() => box.SetChoices([new("甲", "a"), new("乙", "a")]));
        Throws<ArgumentException>(() => box.SetChoices([new("甲", "a"), new("甲", "b")]));
        Throws<ArgumentException>(() => ui.CreateChoiceBox(items, new() { Editable = true }));
        box.SelectedValue = "cpu";
        Check(box.SelectedIndex == 1 && box.SelectedItem == "软件" && text == 1 && value == 1 && selection == 1, "Choice stable value to label");
        // LakeUI sends TextChanged before the deferred index event when the popup closes.
        void Choose(int i) => typeof(ModernComboBox).GetMethod("SetSelectedIndexCore", Instance)!.Invoke(view, [i, true]);
        void Close() => typeof(ModernComboBox).GetMethod("OnDropDownClosed", Instance)!.Invoke(view, null);
        Choose(2);
        Close();
        Choose(0);
        Close();
        Check(box.SelectedIndex == 1 && box.Text == "软件" && text == 1 && selection == 1 && value == 1,
            "Header and unavailable entries never leak to the plugin");
        Choose(3);
        Check(box.SelectedValue == "auto" && value == 2 && selection == 1, "Value is available before popup closes");
        Close();
        Check(selection == 2 && value == 2, "Close raises index without repeating value change");
        using (box.SuppressValueNotifications())
        {
            view.GetType().GetMethod("OnMouseWheel", Instance)!.Invoke(view, [new MouseEventArgs(MouseButtons.None, 0, 1, 1, 120)]);
            Check(box.SelectedIndex == 1 && box.SelectedValue == "cpu", "Skip disabled option on wheel");
            box.SelectedIndex = 3;
        }
        box.SetChoices([new("自动选择", "auto"), new("软件", "cpu")]);
        Check(box.Text == "自动选择" && box.SelectedIndex == 0 && value == 2 && view.ItemToolTips.Count == 0,
            "Renaming and reordering preserve business value");
        box.SetChoices([new("自动选择", "different")]);
        Check(box.SelectedValue == null && box.SelectedIndex == -1 && value == 3, "No silent substitution when value removed");
        box.SetItems(["A", "B"]);
        box.SelectedValue = "A";
        using (box.SuppressValueNotifications()) Choose(1);
        Close();
        Check(box.SelectedValue == "B" && value == 4, "Suppress even deferred choice changes");
        box.SetChoices([new("保持", "B") { Enabled = false }]);
        Check(box.SelectedIndex == -1 && value == 5 && box.Text == "", "Unavailable previous key is cleared");
        box.SetChoices([new("空值", "")]);
        box.SelectedValue = "";
        Check(box.SelectedValue == "" && box.Text == "空值", "Empty key is different from no selection");
        box.SelectedValue = null;
        Check(box.SelectedIndex == -1 && value == 7, "Reset to null");
    }

    static void Tables(IExtPluginControlFactory ui)
    {
        var page = ui.CreatePage();
        using var root = page.Control;
        var section = ui.CreateSection("文件");
        page.AddSection(section);
        var list = ui.CreateListBox(["甲", "乙", "丙"]);
        int changes = 0;
        list.SelectedIndexChanged += (_, _) => changes++;
        section.AddEditor(list);
        list.SelectedIndex = 2;
        list.SetItems(["丙", "甲", "乙"]);
        Check(changes == 2 && list.SelectedIndex == 0 && list.SelectedItem == "丙", "List reselect by caption");
        using (page.SuppressValueNotifications()) list.SetItems([]);
        Check(changes == 2 && list.SelectedItem == null && list.SelectedIndex == -1, "List clear is silent");
        Throws<ArgumentOutOfRangeException>(() => list.SelectedIndex = 0);

        var table = ui.CreateTable([new("文件", 120, true), new("大小", 100)], new() { MultiSelect = true });
        var native = (UltraDetailListView)table.Control;
        section.AddEditor(table);
        var cells = new[] { "文件乙", "2M" };
        ExtTableRow[] data = [new("a", ["文件甲", "1M"]), new("b", cells), new("c", ["文件丙", "3M"])];
        table.SetRows(data);
        cells[0] = "已变动";
        Check(table.Rows[1].Cells[0] == "文件乙" && table.SelectedKeys.Count == 0, "Table snapshot owns cells");
        int selected = 0;
        table.SelectionChanged += (_, _) => selected++;
        table.SelectedKeys = ["c", "a"];
        Check(table.SelectedKeys.SequenceEqual(["a", "c"]) && selected == 1, "Batch selection in table order");
        table.SelectedKeys = ["c", "a"];
        Throws<ArgumentException>(() => table.SelectedKeys = ["unknown"]);
        Throws<ArgumentException>(() => table.SetRows([data[0], data[0]]));
        Throws<ArgumentException>(() => table.SetRows([new("oops", ["only one"])]));
        Check(table.Rows.Count == 3 && selected == 1, "Bad input leaves rows and selection intact");
        table.SetRows([data[1], data[0]]);
        Check(table.SelectedKeys.SequenceEqual(["a"]) && selected == 2 && native.SelectedIndex == 1, "Selected row moves by key");
        using (section.SuppressValueNotifications()) table.SetRows([data[2]]);
        Check(table.SelectedKeys.Count == 0 && selected == 2, "Silent table refresh");
        native.SelectedIndex = 0;
        Check(table.SelectedKeys.Single() == "c" && selected == 3, "LakeUI selection reaches SDK");
        var single = ui.CreateTable([new("列", 100, true)]);
        using var singleRoot = single.Control;
        single.SetRows([new("a", ["1"]), new("b", ["2"])]);
        Throws<ArgumentException>(() => single.SelectedKeys = ["a", "b"]);
        Throws<ArgumentException>(() => ui.CreateTable([new("a", Fill: true), new("b", Fill: true)]));
        Throws<ArgumentException>(() => ui.CreateTable([]));
        root.Width = 800;
        var initial = native.Columns[0].Width;
        root.Width = 960;
        Check(native.Columns[0].Width > initial && native.Columns[1].Width == 100, $"Only one column fills {initial} => {native.Columns[0].Width}, second {native.Columns[1].Width}, section {section.Control.Width}, table {table.Control.Width}");
        GlobalOptions.UIScale = 1.5f;
        Check(native.Columns[1].Width == 150, "Column DPI");
        GlobalOptions.UIScale = 1;
        Check(native.BackgroundSource == section.Control && ((ModernListBox)list.Control).BackgroundSource == section.Control,
            "List and table map through the section");
    }

    static void Viewers(IExtPluginControlFactory ui)
    {
        var viewer = ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.Overview, PreferredLineCount = 5 });
        using var box = (ModernTextBox)viewer.Control;
        viewer.SetOverview([new("编码：AV1\r\n备注：仍是视频的值", ExtOverviewCategory.Video),
            new("音频：AAC", ExtOverviewCategory.Audio), new("警告：不可用")]);
        var style = box.SyntaxHighlighter;
        var video = style.HighlightLine(0, "编码：AV1", 0).Tokens.Single();
        var audio = style.HighlightLine(2, "音频：AAC", 0).Tokens.Single();
        Check(box.ReadOnly && box.ShowLineNumbers && video.Length == 3 && video.ForeColor != audio.ForeColor,
            "Overview uses host stream colors");
        Check(style.HighlightLine(1, "备注：仍是视频的值", 0).Tokens.Count == 0 &&
            style.HighlightLine(3, "警告：不可用", 0).Tokens.Single().Length == 6, "Overview continuations and warning");
        viewer.AppendLine("输出：MP4");
        Check(viewer.Text.EndsWith("\r\n输出：MP4") && box.SyntaxHighlighter.HighlightLine(2, "音频：AAC", 0).Tokens.Single().ForeColor == audio.ForeColor,
            "Append preserves earlier categories");
        viewer.Text = "第一行\n第二行";
        Check(viewer.Text == "第一行\r\n第二行", "Overview plain text setter");
        viewer.SetOverview([]);
        Check(viewer.Text == "", "Empty overview clears text");
        foreach (var preset in new[] { ExtTextViewerStyle.Plain, ExtTextViewerStyle.Log, ExtTextViewerStyle.CommandLine })
        {
            var display = ui.CreateTextViewer(new() { Style = preset, WordWrap = false, ShowLineNumbers = true });
            using var native = (ModernTextBox)display.Control;
            Check(!native.WordWrap && native.ShowLineNumbers && native.MaxUndoCount == 0 &&
                native.EnableSyntaxHighlight == (preset != ExtTextViewerStyle.Plain), "Viewer modes and overrides");
            if (native.EnableSyntaxHighlight) Check(native.SyntaxHighlighter == FFmpeg输出语法高亮器_v6.默认实例, "Host highlighter");
            display.Text = "ffmpeg";
            display.AppendText(" -i input.mp4");
            display.AppendLine("output", false);
            display.ScrollToTop();
            display.ScrollToBottom();
            Check(display.Text == "ffmpeg -i input.mp4\r\noutput", "Text append and log line");
            Throws<InvalidOperationException>(() => display.SetOverview([]));
            Throws<ArgumentException>(() => display.AppendLine("a\nb"));
        }
        Throws<ArgumentOutOfRangeException>(() => ui.CreateTextViewer(new() { PreferredLineCount = 0 }));
    }

    static void SecondaryPages(IExtPluginControlFactory ui)
    {
        var nav = ui.CreateTabList();
        using var root = nav.Control;
        using var panel = new Form_v6_参数面板();
        var tabs = root.Controls.OfType<ModernTabListControl>().Single();
        var reference = panel.Controls.Find("ModernTabListControl1", true).OfType<ModernTabListControl>().Single();
        Check(root.Name == "ModernPanel1" && tabs.TabStripBackColor == reference.TabStripBackColor &&
            tabs.TabItemHoverBackColor == reference.TabItemHoverBackColor && tabs.TabItemSelectedBackColor == reference.TabItemSelectedBackColor &&
            tabs.TabItemHeight == reference.TabItemHeight && tabs.BackgroundSource == root, "Secondary tab list follows host");
        var page = ui.CreatePage();
        var section = ui.CreateSection("卡片", new() { Surface = ExtSurfaceStyle.Card, ToolTip = "分区说明" });
        var label = ui.CreateLabel("选项", new() { ToolTip = "说明", Tone = ExtControlTone.Secondary });
        section.AddLabel(label);
        var range = ui.CreateSlider(-10, 20, 0.5);
        var toggle = ui.CreateSwitch();
        var progress = ui.CreateProgressBar(20);
        section.AddEditor(toggle, new() { Caption = "切换", ToolTip = "切换说明" });
        section.AddEditor(range);
        section.AddEditor(progress);
        page.AddSection(section);
        nav.AddPage("第一页", page);
        var later = ui.CreatePage();
        var other = ui.CreateSection("自定义", new() { SurfaceColor = Color.FromArgb(60, 80, 90, 180) });
        var editor = ui.CreateTextBox();
        other.AddEditor(editor);
        later.AddSection(other);
        nav.AddPage("第二页", later);
        var unused = ui.CreatePage();
        nav.AddPage("未访问", unused);
        Check(nav.SelectedIndex == 0 && ReferenceEquals(tabs.Items[0].BoundControl, page.Control) &&
              ReferenceEquals(tabs.Items[1].BoundControl, later.Control), "Tab binding and first selection");
        Throws<InvalidOperationException>(() => nav.AddPage("重复", unused));
        Throws<ArgumentException>(() => nav.AddPage(" ", unused));
        Throws<ArgumentOutOfRangeException>(() => nav.SelectedIndex = 3);
        var card = (ModernPanel)section.Control;
        Check(card.BorderRadius == 10 && !card.IsTransparentNoRenderActive && card.BackgroundSource == page.Control &&
             ((ModernPanel)other.Control).BackColor1 == Color.FromArgb(60, 80, 90, 180), "Card surface and custom baseline");
        Check(card.Controls.OfType<HtmlColorLabel>().Count(l => !string.IsNullOrWhiteSpace(l.ToolTipText)) == 3 &&
              label.Control.Left > 0 && range.Control.Left == label.Control.Left, "Section, label, field info icons and insets");
        var info = (HtmlColorLabel)label.Control;
        var normalText = info.ForeColor;
        var normalIcon = info.InfoIconColor;
        label.Enabled = false;
        Check(!info.Enabled && info.DisabledOverlayColor.A == 0 && info.ForeColor.A < normalText.A &&
              info.InfoIconColor.A < normalIcon.A, "Dim only foreground and icon without drawing a background rectangle");
        设置_v6.实例对象.界面主题 = 1;
        界面主题_v6.刷新主题(true);
        var dim = info.ForeColor;
        界面主题_v6.刷新主题(true);
        Check(dim == info.ForeColor && dim.A < normalText.A, "Disabled text retains a stable alpha across a theme switch");
        设置_v6.实例对象.界面主题 = 2;
        界面主题_v6.刷新主题(true);
        label.Enabled = true;
        Check(info.ForeColor == normalText && info.InfoIconColor == normalIcon, "Host colors restored after re-enabling");
        var card2 = ui.CreateSection("另一张卡片", new() { Surface = ExtSurfaceStyle.Contrast });
        page.AddSection(card2);
        var spacer = page.Control.Controls.Cast<Control>().Single(c => c != card && c != card2.Control);
        Check(spacer.Height == 20 && ((ModernPanel)spacer).IsTransparentNoRenderActive, "Separate the two cards without another surface");
        GlobalOptions.UIScale = 1.5f;
        Check(spacer.Height == 30 && label.Control.Left == 22, "Scale the inset and gap just once");
        GlobalOptions.UIScale = 1;
        label.ToolTip = null;
        Check(((HtmlColorLabel)label.Control).ToolTipText == "", "Icon can be removed");
        Check(range.Value == -10 && range.Maximum == 20 && progress.Maximum == 20, "Numeric defaults");
        Throws<ArgumentOutOfRangeException>(() => range.Value = double.NaN);
        Throws<ArgumentOutOfRangeException>(() => progress.Value = 21);
        Throws<ArgumentOutOfRangeException>(() => ui.CreateSlider(5, 5));
        Throws<ArgumentOutOfRangeException>(() => ui.CreateProgressBar(0));
        int events = 0;
        editor.TextChanged += (_, _) => events++;
        toggle.CheckedChanged += (_, _) => events++;
        range.ValueChanged += (_, _) => events++;
        nav.SelectedIndexChanged += (_, _) => events++;
        using (nav.SuppressValueNotifications())
        {
            editor.Text = "未访问";
            range.Value = 3.5;
            toggle.Checked = true;
            progress.Value = 7;
            nav.SelectedIndex = 1;
        }
        Check(events == 0 && editor.Text == "未访问" && range.Value == 3.5 && toggle.Checked && progress.Value == 7,
            "Navigation suppresses child changes even before opening");
        nav.SelectedIndex = 0;
        editor.Text = "已访问";
        range.Value = 4;
        toggle.Checked = false;
        Check(events == 4, "Updates resume after suppression");
        var dark = tabs.TabStripBackColor;
        var original = card.BackColor1;
        // Simulate replaying the host theme on first attachment after the backdrop was already bound.
        Call(typeof(界面主题_v6), "应用插件导航主题", tabs, true);
        Call(typeof(界面主题_v6), "应用控件树", root, true);
        Check(tabs.TabStripBackColor.A == 0 && tabs.ContentBackColor.A == 0, "First dark attachment preserves a mapped sidebar");
        Call(typeof(界面主题_v6), "应用插件导航主题", tabs, false);
        Check(tabs.TabStripBackColor == dark, "Solid sidebar restores the original secondary surface");
        设置_v6.实例对象.界面主题 = 1;
        界面主题_v6.刷新主题(true);
        Check(tabs.TabStripBackColor != dark && card.BackColor1 != original && ((ModernPanel)page.Control).BackColor1 == Color.White,
            "Light theme converts secondary navigation and card");
        设置_v6.实例对象.界面主题 = 2;
        界面主题_v6.刷新主题(true);
        Check(tabs.TabStripBackColor == dark && card.BackColor1 == original, "Secondary navigation and surface roundtrip");
        root.Dispose();
        Check(editor.Control.IsDisposed && toggle.Control.IsDisposed && page.Control.IsDisposed && unused.Control.IsDisposed,
            "Disposing tab list releases visited and unopened pages");
    }

    static void Popups(IExtPluginControlFactory ui)
    {
        var button = ui.CreateButton("菜单", new() { Style = ExtButtonStyle.Compact });
        using var owner = button.Control;
        using var popup = ui.CreatePopupMenu([new("分组") { IsHeader = true }, new("容器") {
            Children = [new("MP4", () => { }) { Checked = true }] }, new("") { IsSeparator = true },
            new("不可用") { Enabled = false }]);
        var menu = (ModernContextMenu)popup.GetType().GetField("根菜单", Instance)!.GetValue(popup)!;
        Check(menu.Items[0].IsDescription && menu.Items[1].SubMenu.Items.Single().Checked && menu.Items[2].IsSeparator &&
              menu.Items[3].IsDescription && menu.BackdropBlurRadius == 30 && menu.BackdropBlurPasses == 2, "Nested menu and item kinds");
        Throws<ArgumentException>(() => ui.CreatePopupMenu([]));
        Throws<ArgumentException>(() => ui.CreatePopupMenu([new("无动作")]));
        var children = new List<ExtPopupMenuItem>();
        children.Add(new("循环") { Children = children });
        Throws<ArgumentException>(() => ui.CreatePopupMenu(children));
        popup.Close();
        popup.Dispose();
        Throws<ObjectDisposedException>(() => popup.ShowBelow(button));
    }
}
