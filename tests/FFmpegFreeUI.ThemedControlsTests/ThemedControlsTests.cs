using System.Reflection;
using FFmpegFreeUI;
using FFmpegFreeUI.Ext.PluginSdk;
using LakeUI;

public static partial class ThemedControlsTests
{
    const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
    const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Instance;
    static int checks;
    static readonly Assembly Host = Assembly.LoadFrom(Path.Combine(AppContext.BaseDirectory, "FFmpegFreeUI.Ext.PluginHost.dll"));
    static readonly Type Bridge = Host.GetType("FFmpegFreeUI.Ext插件扩展宿主", true)!;
    static readonly Type Navigation = Host.GetType("FFmpegFreeUI.Ext插件页面与工具栏宿主", true)!;
    const string PluginId = "test.themed-controls";

    static object? Call(Type type, string name, params object?[] args) =>
        type.GetMethod(name, Static)!.Invoke(null, args);

    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
        checks++;
    }

    static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { checks++; return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}");
    }

    public static int Run()
    {
        Check(Thread.CurrentThread.GetApartmentState() == ApartmentState.STA, "STA fixture required");
        设置_v6.实例对象 = new 设置_v6 { 字体 = "Microsoft YaHei UI", 界面主题 = 2 };
        GlobalOptions.UIScale = 1;
        var host = (IExtFFmpegFreeUIHost)Call(Bridge, "创建插件作用域", PluginId, "Theme tests")!;
        var factory = host.ControlFactory!;
        Check(host.ApiVersion >= new Version(2, 7, 0) && host.Backdrop != null && host.ControlFactory != null, "Host capabilities");
        var sdk = typeof(IExtFFmpegFreeUIHost).Assembly;
        Check(sdk.GetName().Version == new Version(2, 0, 0, 0), "SDK assembly identity");
        Check(!sdk.GetReferencedAssemblies().Any(a => a.Name is "LakeUI" or "FFmpegFreeUI.Ext.PluginHost" or "FFmpegFreeUI"), "SDK independence");
        Check(!typeof(设置_v6).Assembly.GetReferencedAssemblies().Any(a => a.Name!.StartsWith("FFmpegFreeUI.Ext.")), "Optional DLLs");
        foreach (var name in new[] { "ControlFactory", "Backdrop", "ParameterInsertions" })
            Check(!typeof(IExtFFmpegFreeUIHost).GetProperty(name)!.GetMethod!.IsAbstract, $"Default implementation for {name}");
        var info = (插件信息_v6)Call(typeof(插件管理), "读取插件元数据", typeof(ThemedControlsTests).Assembly.Location)!;
        Check(info.ExtAPI最低版本.StartsWith("v2.7"), "Manage plugins should detect the v2.7 contract");
        Styles(factory);
        AdditionalControls(factory);
        Appearance(factory);
        AutoLayout(factory);
        RichTable(factory);
        ParameterSubPages(host, factory);
        Prefixes(factory);
        ValueEvents(factory);
        Layout(factory);
        Slots(host, factory);
        ParameterInsertions(host, factory);
        Toolbar(host, factory);
        MinimizedLayout();
        Theme(host, factory);
        return checks;
    }

    static void MinimizedLayout()
    {
        using var window = new FormMain_v6 { MinimumSize = Size.Empty, ClientSize = new Size(1440, 880) };
        var tabs = window.Controls["ModernTabListControl1"]!;
        window.PerformLayout();
        var normal = tabs.Bounds;
        window.WindowState = FormWindowState.Minimized;
        window.ClientSize = new Size(237, 39);
        window.PerformLayout();
        Check(normal.Width > 1000 && tabs.Bounds == normal, "Icon dimensions must not resize the GPU page tree");
        window.WindowState = FormWindowState.Normal;
        window.ClientSize = new Size(1660, 950);
        window.PerformLayout();
        Check(tabs.Width > normal.Width && tabs.Height > normal.Height, "The restored client area drives page layout again");
    }

    static void Styles(IExtPluginControlFactory ui)
    {
        // Compare reviewed dark values with both the actual upstream designer and the factory.
        using var quality = new Form_v6_参数面板_质量();
        using var video = new Form_v6_参数面板_视频编码器();
        using var stream = new Form_v6_参数面板_流控制();
        using var blur = new Form_v6_参数面板_动态模糊();
        using var queue = new Form_v6_编码队列();
        static Color Surface(int alpha) => Color.FromArgb(alpha, 220, 220, 220);
        static void Compare(Form form, string name, IExtControl item, params (string Property, object Baseline)[] values)
        {
            var reference = form.Controls.Find(name, true).Single();
            using var created = item.Control;
            Check(reference.GetType() == created.GetType(), $"{name} control type");
            foreach (var (key, expected) in values)
            {
                object? Get(Control c) => c.GetType().GetProperty(key)!.GetValue(c);
                foreach (var c in new[] { reference, created })
                {
                    var actual = Get(c);
                    var match = expected is Color a && actual is Color b
                        ? a.IsEmpty == b.IsEmpty && a.ToArgb() == b.ToArgb() : Equals(expected, actual);
                    Check(match, $"{name} {key} ({(c == reference ? "upstream" : "factory")}) expected {expected}, got {actual}");
                }
            }
        }
        Compare(quality, "MB_插入预制条目", ui.CreateButton("插入预制条目"),
            ("BackColor1", Surface(40)), ("HoverBackColor1", Surface(60)), ("PressedBackColor1", Surface(80)),
            ("BorderSize", 0), ("BorderRadius", 10));
        Compare(quality, "MTB_缓冲区", ui.CreateTextBox(),
            ("BackColor1", Surface(40)), ("BorderRadius", 10), ("BorderColor", Color.Transparent),
            ("CaretColor", Color.Gainsboro), ("WaterTextForeColor", Color.FromArgb(120, 255, 255, 255)),
            ("ScrollBarHoverColor", Surface(120)), ("ScrollBarColor", Surface(40)), ("Padding", new Padding(10, 0, 10, 0)));
        Compare(quality, "MCB_全局质量控制方式", ui.CreateComboBox(["A"]),
            ("BackColor1", Surface(40)), ("BorderSize", 0), ("BorderRadius", 10), ("HoverBackColor1", Surface(60)),
            ("DropDownMode", ModernComboBox.DropDownDisplayMode.Overlay), ("DropDownPadding", new Padding(10)),
            ("DropDownBackdropMode", PopupBackdropMode.Auto), ("DropDownSelectedColor", Surface(40)));
        Compare(video, "MCB_视频编码器类型", ui.CreateComboBox(["", "视频", "图片"], new() { PrefixText = "媒体类型" }),
            ("PrefixText", "媒体类型"), ("PrefixForeColor", Color.Orange), ("PrefixGap", 10),
            ("DropDownMode", ModernComboBox.DropDownDisplayMode.Overlay));
        Compare(stream, "MCB_元数据选项", ui.CreateComboBox(["", "保留元数据"], new() { Placeholder = "元数据选项" }),
            ("PrefixText", ""), ("WaterText", "元数据选项"), ("WaterTextForeColor", Color.FromArgb(120, 255, 255, 255)));
        Compare(video, "MTB_编码线程数", ui.CreateTextBox(new() { PrefixText = "-threads" }),
            ("PrefixText", "-threads"), ("PrefixForeColor", Color.MediumPurple), ("PrefixGap", 10));
        using var output = new Form_v6_参数面板_输出文件设置();
        Compare(output, "MCK_保留创建时间", ui.CreateCheckBox("保留创建时间"),
            ("BoxSize", 22), ("BoxInnerPadding", 6), ("BoxCheckedBackColor", Color.OliveDrab),
            ("BoxBorderRadius", 5), ("BoxBorderSize", 0), ("BoxUncheckedBackColor", Surface(40)));
        Compare(blur, "MCK_动态模糊总开关", ui.CreateCheckBox("启用", new() { Style = ExtCheckBoxStyle.Master }),
            ("BoxSize", 24), ("BoxInnerPadding", 6), ("BoxCheckedBackColor", Color.OliveDrab),
            ("BoxBorderRadius", 5), ("BoxBorderSize", 0), ("BoxUncheckedBackColor", Surface(60)));
        using var files = new Form_v6_准备文件();
        using var presets = new Form_v6_参数面板_预设管理();
        using var overview = new Form_v6_参数面板_参数总览();
        using var server = new Form_v6_参数面板_视频帧服务器();
        using var smooth = new Form_v6_参数面板_平滑断层();
        using var player = new Form_v6_调试播放器();
        Compare(files, "MB_添加文件", ui.CreateButton("添加文件", new() { Style = ExtButtonStyle.Compact }),
            ("BorderRadius", 8), ("BackColor1", Surface(40)), ("HoverBackColor1", Surface(60)), ("PressedBackColor1", Surface(80)));
        Compare(files, "UltraDetailListView1", ui.CreateTable([new("文件")]),
            ("BackgroundColor", Surface(40)), ("BorderRadius", 10), ("BorderSize", 0),
            ("HeaderBackColor", Color.Transparent), ("HeaderBorderColor", Surface(40)), ("HeaderHeight", 40),
            ("ItemCornerRadius", 10), ("ItemSelectedBackColor", Surface(40)), ("ItemPadding", new Padding(10,5,5,5)));
        Compare(queue, "UltraDetailListView1", ui.CreateTable([new("任务")], new() { Style = ExtTableStyle.Flat }),
            ("BackgroundColor", Color.Transparent), ("BorderSize", 0), ("HeaderHeight", 40), ("ItemSelectedBackColor", Surface(40)));
        Compare(presets, "MLB_预设列表", ui.CreateListBox(["默认"]),
            ("BackColor1", Surface(40)), ("BorderRadius", 10), ("ItemHoverColor", Surface(20)), ("ItemSelectedColor", Surface(40)),
            ("ScrollBarColor", Surface(40)), ("ScrollBarHoverColor", Surface(120)), ("ScrollBarTrackColor", Surface(20)));
        Compare(overview, "MTB_参数总览", ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.Overview }),
            ("ShowLineNumbers", true), ("LineNumberBackColor", Surface(40)), ("LineNumberForeColor", Color.Silver),
            ("MultiLine", true), ("ReadOnly", true), ("BorderRadius", 10), ("BorderSize", 0), ("LineHeight", 20));
        Compare(overview, "MTB_命令行模板", ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.CommandLine }),
            ("ShowLineNumbers", false), ("ReadOnly", true), ("LineHeight", 20), ("Padding", new Padding(10,8,10,8)));
        Compare(server, "BS_使用VapourSynth", ui.CreateSwitch(), ("KnobColor", Color.Gainsboro), ("KnobPadding", 4),
            ("TrackColorOff", Surface(40)), ("TrackColorOn", Color.MediumSlateBlue), ("BorderSize", 2));
        Compare(smooth, "ETB_平滑断层参数4", ui.CreateSlider(), ("TrackColor", Color.FromArgb(120, Color.White)),
            ("ThumbBorderWidth", 0), ("TrackFillColor", Color.Transparent), ("LabelColor", Color.FromArgb(120, Color.White)),
            ("ThumbTextMode", ExcellentTrackBar.ThumbTextModeEnum.Value));
        Compare(player, "ExcellentProgressBar1", ui.CreateProgressBar(), ("BorderRadius", 10),
            ("TrackColor", Surface(40)), ("FillColor", Color.FromArgb(180, Color.OliveDrab)));
        Compare(queue, "ModernButton1", ui.CreateButton("开始", new() { Style = ExtButtonStyle.Toolbar, Tone = ExtControlTone.Success }),
            ("BackColor1", Color.Transparent), ("BorderSize", 0), ("BorderRadius", 10), ("ForeColor", Color.YellowGreen),
            ("PressedBorderColor", Color.YellowGreen), ("HoverBackColor1", Surface(40)), ("PressedBackColor1", Surface(60)));
    }

    static void Prefixes(IExtPluginControlFactory ui)
    {
        var section = ui.CreateSection("前缀");
        using var root = section.Control;
        root.Width = 2200;
        var group = section.AddFieldGroup();
        var combo = ui.CreateComboBox(["", "视频", "图片"], new() { PrefixText = "媒体类型", Placeholder = "请选择" });
        var rate = ui.CreateComboBox(["24", "30"], new() { Editable = true });
        var text = ui.CreateTextBox(new() { PrefixText = "-threads", Placeholder = "自动" });
        var multi = ui.CreateTextBox(new() { Multiline = true });
        foreach (var editor in new IExtEditor[] { combo, rate, text, multi })
            group.AddField(editor, new() { Width = ExtFieldWidth.Compact });

        Check(combo.PrefixText == "媒体类型" && combo.Placeholder == "请选择" && combo.SelectedIndex == -1
              && combo.SelectedItem == null && combo.Text == "" && rate.PrefixText == "", "Prefix and placeholder are independent");
        Check(text.PrefixText == "-threads" && text.Text == "" && text.Placeholder == "自动", "Empty text with a prefix");
        combo.SelectedIndex = 1;
        rate.Text = "29.97";
        text.Text = "8";
        var compact = rate.Control.Width;
        var events = 0;
        combo.TextChanged += (_, _) => events++;
        combo.SelectedIndexChanged += (_, _) => events++;
        rate.TextChanged += (_, _) => events++;
        rate.SelectedIndexChanged += (_, _) => events++;
        text.TextChanged += (_, _) => events++;
        var handle = combo.Control.Handle;
        combo.PrefixText = "自定义媒体类型";
        rate.PrefixText = "自定义帧率";
        text.PrefixText = "编码线程数";
        multi.PrefixText = "多行不占位";
        Check(events == 0 && combo.Items.SequenceEqual(["", "视频", "图片"]) && combo.SelectedIndex == 1
              && combo.SelectedItem == "视频" && combo.Text == "视频", "A prefix is never an item or value");
        Check(rate.Text == "29.97" && rate.SelectedIndex == -1 && text.Text == "8" && text.Placeholder == "自动",
            "Custom values survive prefix changes");
        Check(rate.Control.Width > compact && text.Control.Width > compact && multi.Control.Width == compact,
            "Only single-line editors reserve prefix space");
        Check(((ModernComboBox)rate.Control).PrefixText == "自定义帧率" && ((ModernTextBox)text.Control).PrefixText == "编码线程数",
            "Dynamic native prefixes");
        combo.PrefixText = rate.PrefixText = text.PrefixText = "";
        Check(events == 0 && combo.Control.Handle == handle && combo.Control.Width == compact && rate.Control.Width == compact
              && text.Control.Width == compact, "Clearing a prefix restores the layout without recreating controls");
        combo.PrefixText = "类型";
        combo.SetItems(["图片", "视频"]);
        combo.SelectedIndex = -1;
        Check(combo.Text == "" && combo.Placeholder == "请选择" && combo.PrefixText == "类型" && events == 2,
            "Clearing a selection keeps both labels and only raises real value changes");
        var action = ui.CreateButton("重置");
        var field = ui.CreateTextBox();
        section.AddEditor(field).AddTrailingAction(action);
        root.Width = action.Control.Width + compact + field.Control.Left * 2;
        Check(action.Control.Top == field.Control.Top, "There is room for the action without a prefix");
        field.PrefixText = "编码线程数";
        Check(action.Control.Top >= field.Control.Bottom, "A prefix can move actions to the next row");
    }

    static void ValueEvents(IExtPluginControlFactory ui)
    {
        var page = ui.CreatePage();
        using var root = page.Control;
        var section = ui.CreateSection("测试");
        page.AddSection(section);
        Check(root is ModernPanel { IsTransparentNoRenderActive: false }
              && section.Control is ModernPanel { IsTransparentNoRenderActive: true } panel && panel.BackgroundSource == root,
              "Only the page renders a backdrop, transparent sections forward it");
        var combo = ui.CreateComboBox(["A", "B", "C"], new() { Editable = true });
        section.AddEditor(combo);
        var text = ui.CreateTextBox();
        section.AddEditor(text);
        var enabled = ui.CreateCheckBox("启用");
        section.AddEditor(enabled);
        int index = 0, changes = 0, input = 0, toggles = 0;
        combo.TextChanged += (_, _) => changes++;
        combo.SelectedIndexChanged += (_, _) => index++;
        text.TextChanged += (_, _) => input++;
        enabled.CheckedChanged += (_, _) => toggles++;
        // Exercise LakeUI's deferred notification path without depending on the animation duration.
        void Choose(int i) => typeof(ModernComboBox).GetMethod("SetSelectedIndexCore", Instance)!.Invoke(combo.Control, [i, true]);
        void Close() => typeof(ModernComboBox).GetMethod("OnDropDownClosed", Instance)!.Invoke(combo.Control, null);
        Choose(0);
        Check(changes == 1 && index == 0, "Text arrives before selection");
        Close();
        Check(index == 1, "Normal deferred selection");
        Choose(1);
        using (page.SuppressValueNotifications())
        {
            using (section.SuppressValueNotifications())
            using (combo.SuppressValueNotifications()) combo.SelectedIndex = 1;
            text.Text = "restore";
            enabled.Checked = true;
        }
        Close();
        Check(index == 1 && changes == 2 && input == 0 && toggles == 0, "Same-value restore discards the pending selection");
        Choose(2);
        Throws<ApplicationException>(() =>
        {
            using (section.SuppressValueNotifications())
            {
                combo.Text = "A";
                throw new ApplicationException();
            }
        });
        Close();
        Check(index == 1 && changes == 3 && combo.SelectedIndex == 0, "Changed restore, no replay after exceptions");
        Choose(2);
        Close();
        text.Text = "edit";
        enabled.Checked = false;
        Check(index == 2 && changes == 4 && input == 1 && toggles == 1, "Next edits still notify");
        combo.Text = "119.88";
        combo.SetItems(["25", "30"]);
        Check(combo.SelectedIndex == -1 && combo.SelectedItem == null && combo.Text == "119.88" && index == 3 && changes == 5,
            "Editable text survives list replacement");
        combo.SetItems(["119.88", "119.88"]);
        Check(combo.SelectedIndex == 0 && combo.SelectedItem == "119.88" && index == 4 && changes == 5, "First exact match, no intermediate notifications");
        var source = new[] { "a", "A" };
        var fixedList = ui.CreateComboBox(source);
        using var fixedView = fixedList.Control;
        source[0] = "edited";
        fixedList.Text = "A";
        Check(fixedList.Items[0] == "a" && fixedList.SelectedIndex == 1, "Ordinal, independent snapshot");
        fixedList.SetItems(["a"]);
        Check(fixedList.Text == "" && fixedList.SelectedIndex == -1, "Missing fixed choice is cleared");
        Throws<ArgumentException>(() => fixedList.Text = "unknown");
        Throws<ArgumentOutOfRangeException>(() => fixedList.SelectedIndex = 1);
        Throws<ArgumentException>(() => fixedList.SetItems([null!]));
        Throws<ArgumentOutOfRangeException>(() => ui.CreateTextBox(new() { PreferredLineCount = 0 }));
    }

    static void Layout(IExtPluginControlFactory ui)
    {
        var section = ui.CreateSection("参数");
        using var root = section.Control;
        var group = section.AddFieldGroup();
        var editors = Enumerable.Range(0, 7).Select(_ => ui.CreateTextBox()).ToArray();
        var fields = editors.Select((e, i) => group.AddField(e, new() { Caption = "字段" + i, Width = ExtFieldWidth.Compact })).ToArray();
        var button = ui.CreateButton("恢复默认");
        fields[1].AddTrailingAction(button);
        var lead = ui.CreateButton("清空");
        fields[1].AddLeadingAction(lead);
        var extra = ui.CreateLabel("普通说明");
        section.AddLabel(extra);
        var multi = ui.CreateTextBox(new() { Multiline = true, PreferredLineCount = 2 });
        section.AddEditor(multi);
        var custom = new Panel { BackColor = Color.Gray };
        section.AddCustomControl(custom, 30);
        Check(section.Control is ModernPanel { IsTransparentNoRenderActive: false }, "Custom control retains a real parent surface");
        var action = ui.CreateButton("保存");
        section.AddAction(action);
        Throws<InvalidOperationException>(() => section.AddLabel(extra));
        Throws<ArgumentException>(() => section.AddCustomControl(button.Control));
        Check(editors.All(e => e.Control.Parent == root), "Direct GPU children");
        var handles = editors.Select(e => e.Control.Handle).ToArray();
        foreach (var scale in new[] { 1f, 1.25f, 1.5f, 2f, 1f })
        {
            GlobalOptions.UIScale = scale;
            root.Width = 3600;
            Check(editors.All(e => e.Control.Top == editors[0].Control.Top), "Seven headers share a row");
            Check(lead.Control.Right < editors[1].Control.Left && editors[1].Control.Right < button.Control.Left, "Inline actions");
            Check(root.Controls.OfType<HtmlColorLabel>().Single(l => l.Text == "字段0").DeviceLayout.Width ==
                lead.Control.Left - editors[0].Control.Left,
                "Header spans the first editor plus the gutter");
            root.Width = 320;
            Check(editors.Last().Control.Top > editors.First().Control.Bottom, "Narrow layout wraps complete fields");
            Check(root.Controls.Cast<Control>().Where(c => c.Visible).All(c => c.Left >= 0 && c.Right <= root.ClientSize.Width),
                "Fields stay within the section");
            Check(editors.Select(e => e.Control.Handle).SequenceEqual(handles), "No HWND replacement during reflow");
            Check(multi.Control.Top >= extra.Control.Bottom && custom.Top >= multi.Control.Bottom && action.Control.Top >= custom.Bottom, "Mixed block order");
            var viewport = (int)typeof(ModernTextBox).GetMethod("TextViewportHeight", Instance)!.Invoke(multi.Control, null)!;
            var line = (int)typeof(ModernTextBox).GetField("_scaledLineHeight", Instance)!.GetValue(multi.Control)!;
            Check(viewport >= 2 * line, $"Two actual lines fit at scale {scale} ({viewport}/{line})");
        }
        editors[2].Enabled = false;
        fields[3].Enabled = false;
        group.Enabled = false;
        Check(editors.All(e => !e.Control.Enabled) && !button.Control.Enabled, "Group disables its own controls");
        group.Enabled = true;
        Check(!editors[2].Control.Enabled && !editors[3].Control.Enabled && editors[1].Control.Enabled && button.Control.Enabled, "Group preserves field and editor choices");
        var oldTop = extra.Control.Top;
        group.Visible = false;
        Check(!button.Control.Visible && extra.Control.Top < oldTop && editors[1].Visible, "Hidden group collapses");
        editors[0].Visible = false;
        group.Visible = true;
        Check(!editors[0].Control.Visible && button.Control.Visible, "Own visibility preserved");
        root.Visible = false;
        Check(section.Visible && editors[1].Visible, "Ancestor visibility is independent");
        root.Visible = true;
        root.Width = 140;
        Check(lead.Control.Top >= editors[1].Control.Bottom && button.Control.Top >= lead.Control.Bottom, "Narrow actions wrap under editor");
        var controls = root.Controls.Count;
        var optional = section.AddEditor(ui.CreateTextBox());
        Check(root.Controls.Count == controls + 1, "Blank captions and descriptions do not allocate GPU windows");
        optional.Visible = false;
        optional.Caption = "按需创建";
        optional.Description = "临时提示";
        var caption = root.Controls.OfType<HtmlColorLabel>().Single(l => l.Text == optional.Caption);
        var hint = root.Controls.OfType<HtmlColorLabel>().Single(l => l.Text == optional.Description);
        Check(!caption.Visible && !hint.Visible, "Late captions respect field visibility");
        optional.Visible = true;
        Check(caption.Visible && hint.Visible && caption.Bottom <= optional.Editor.Control.Top && hint.Top >= optional.Editor.Control.Bottom, "Captions measured when shown");
        optional.Caption = null;
        optional.Description = null;
        Check(!caption.Visible && !hint.Visible, "Clearing caption and description collapses both");
    }

    static void Slots(IExtFFmpegFreeUIHost host, IExtPluginControlFactory ui)
    {
        using var surface = new Form_v6_参数面板();
        using Control parent = new ModernPanel { BorderSize = 0, BorderRadius = 0 };
        var target = new Panel { Height = 40, Dock = DockStyle.Top };
        parent.Width = 600;
        parent.Controls.Add(target);
        const string anchor = ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityAfterGlobal;
        Call(Bridge, "注册界面锚点", anchor, target, surface, Ext插件界面锚点位置_v2.在目标之后);
        var first = ui.CreateSection("First");
        first.AddEditor(ui.CreateTextBox());
        var last = ui.CreateButton("Last");
        var native = new Panel { Height = 29 };
        var contexts = new List<IExtPluginUiContext>();
        var containers = new List<Control>();
        IDisposable Insert(string id, int order, Control c) => host.Ui.Register(new ExtPluginUiExtension(id, anchor, ctx =>
        {
            contexts.Add(ctx);
            containers.Add(ctx.ContainerControl!);
            return c;
        }) { Order = order });
        using var c = Insert("c", 3, last.Control);
        Check(containers[0] is ModernPanel { IsTransparentNoRenderActive: true }, "Theme-only slot forwards background without another render target");
        using var b = Insert("b", 2, native);
        using var a = Insert("a", 2, first.Control);
        var slot = containers[0];
        Check(slot is ModernPanel gpu && gpu.BackgroundSource == parent, "GPU anchor surface");
        Check(slot is ModernPanel { IsTransparentNoRenderActive: false }
              && first.Control is ModernPanel { IsTransparentNoRenderActive: true }, "Mixed native slot keeps a surface, themed section forwards it");
        Check(contexts.All(x => x.ContainerControl == slot) && containers.All(x => ReferenceEquals(slot, x)), "Stable container before and after factory");
        Check(first.Control.Parent == slot && ((ModernPanel)first.Control).BackgroundSource == slot && last.Control.Parent == slot, "No native intermediate wrapper");
        Check(native.Parent is TableLayoutPanel { Parent: var p } && p == slot, "Native row within the shared slot");
        slot.PerformLayout();
        Check(slot.Top == target.Bottom && first.Control.Top < native.Parent!.Top && native.Parent.Bottom <= last.Control.Top, "Mixed order, then ID");
        var height = slot.Height;
        parent.Visible = false;
        Check(slot.Height == height && first.Visible, "Switching away preserves size");
        first.Visible = false;
        parent.Visible = true;
        Check(slot.Height == height - first.Control.Height && last.Control.Bottom <= slot.Height, "Own visibility collapses the item");
        first.Visible = true;
        Check(slot.Height == height, "Showing field restores slot height");
        int writes = 0;
        var editor = ui.CreateTextBox();
        first.AddEditor(editor);
        editor.TextChanged += (_, _) => writes++;
        contexts[2].StateRestored += (_, _) =>
        {
            using (first.SuppressValueNotifications()) editor.Text = contexts[2].StateJson;
        };
        Call(Bridge, "还原参数面板插件状态", surface, new Dictionary<string, string> { [PluginId] = "{\"value\":42}" });
        Check(writes == 0 && editor.Text.Contains("42"), "StateJson restore does not write back");
        b.Dispose();
        Check(native.IsDisposed && !first.Control.IsDisposed && first.Control.Bottom == last.Control.Top, "Isolated native cleanup and reflow");
        using var invalid = new TableLayoutPanel { BackColor = Color.Transparent };
        invalid.Controls.Add(ui.CreateButton("Invalid").Control);
        Throws<InvalidOperationException>(() => Insert("invalid", 0, invalid));
        Check(invalid.IsDisposed && slot.Controls.Count == 2, "Transparent nesting rejected without leftover controls");
        Throws<InvalidOperationException>(() => Insert("used", 0, first.Control));
        Check(!first.Control.IsDisposed && first.Control.Parent == slot, "Reject reuse without disposing an existing extension");
        using var wrapped = host.Backdrop!.CreatePanel().Control;
        var transparent = new Panel { BackColor = Color.Transparent };
        transparent.Controls.Add(ui.CreateLabel("Nested").Control);
        wrapped.Controls.Add(transparent);
        Throws<InvalidOperationException>(() => Insert("nested", 0, wrapped));
        Check(wrapped.IsDisposed, "Detect transparent intermediate containers even inside a managed root");
        var tip = ui.CreateLabel("说明");
        using (Insert("tip", 1, tip.Control))
        {
            var shortHeight = tip.Control.Height;
            tip.Text = string.Concat(Enumerable.Repeat("测试一段长提示文字，自动换行。", 10));
            var wide = tip.Control.Height;
            parent.Width = 230;
            Check(wide > shortHeight && tip.Control.Height > wide, "Standalone label reflows in a parameter slot");
            Check(tip.Control.Bottom <= first.Control.Top && last.Control.Bottom <= slot.Height, "No overlap after label reflow");
        }
        a.Dispose();
        c.Dispose();
        Check(slot.Height == 0 && last.Control.IsDisposed && first.Control.IsDisposed && !target.IsDisposed, "Cleanup leaves no row");
    }

    static void Toolbar(IExtFFmpegFreeUIHost host, IExtPluginControlFactory ui)
    {
        using var queue = new Form_v6_编码队列();
        using Control bar = queue.Controls.Find("Panel1", true).Single();
        bar.Parent = null;
        bar.Width = 2400;
        const string target = ExtFFmpegFreeUIToolbarTargets.EncodingQueueLocate;
        var locate = bar.Controls["ModernButton7"]!;
        var start = bar.Controls["ModernButton1"]!;
        Call(Navigation, "注册工具栏目标", target, "定位", bar, locate, (Action)bar.PerformLayout);
        var native = new Button { Width = 92 };
        var themed = ui.CreateButton("插件", new() { Style = ExtButtonStyle.Toolbar });
        using var b = host.EncodingQueueToolbar.RegisterControl(new("native", target, ExtPluginRelativePosition.After, _ => native) { Order = 10 });
        using var a = host.EncodingQueueToolbar.RegisterControl(new("themed", target, ExtPluginRelativePosition.After, _ => themed.Control));
        Check(themed.Control.Parent == bar && native.Parent is FlowLayoutPanel && native.Parent.Parent == bar, "Toolbar direct and native paths");
        foreach (var scale in new[] { 1f, 1.25f, 1.5f, 2f, 1f })
        {
            GlobalOptions.UIScale = scale;
            themed.Text = $"标签 {scale}";
            bar.PerformLayout();
            Check(locate.Right == themed.Control.Left && themed.Control.Right == native.Parent!.Left, "Toolbar mixed order");
            Check(Math.Abs(start.Left + native.Parent!.Right - bar.ClientSize.Width) <= 1, "Toolbar centered within 1px");
            bar.Width = bar.Padding.Horizontal + locate.Right - start.Left + bar.Controls["ModernButton8"]!.Width + 1;
            bar.PerformLayout();
            Check(themed.Control.Top >= locate.Bottom && native.Parent!.Left == themed.Control.Right, "Overflow wraps in original order");
            var status = bar.Controls["HtmlColorLabel1"]!;
            Check(native.Parent!.Right <= bar.Width && status.Top >= locate.Bottom && status.Left >= native.Parent.Right, "Overflow and status do not compete");
            themed.Text = "更长的文字";
            Check(native.Parent.Left == themed.Control.Right, "Text change while wrapped");
            using (var next = host.EncodingQueueToolbar.RegisterControl(new("extra", target, ExtPluginRelativePosition.After, _ => ui.CreateButton("新增").Control) { Order = 5 }))
                Check(native.Parent.Left > themed.Control.Right, "Insert in the middle of a wrapped group");
            bar.Width = 2400;
            bar.PerformLayout();
            Check(themed.Control.Dock == DockStyle.Left && themed.Control.Top == locate.Top && native.Parent.Left == themed.Control.Right, "Restore docking on wide toolbar");
        }
        a.Dispose();
        Check(themed.Control.IsDisposed && native.Parent!.Left == locate.Right, "Remove themed toolbar item");
    }

    static void Theme(IExtFFmpegFreeUIHost host, IExtPluginControlFactory ui)
    {
        var panel = host.Backdrop!.CreatePanel();
        using var backdrop = panel.Control;
        int changes = 0;
        panel.BackgroundChanged += (_, _) => changes++;
        using var source = new ModernPanel();
        Check(panel.Mode == ExtBackdropMode.Inherit && panel.EffectiveMode == ExtBackdropMode.Solid, "Unmounted fallback");
        Check((bool)Call(typeof(界面主题_v6), "尝试绑定插件底板", backdrop, source)!, "Root binding");
        Check(((ModernPanel)backdrop).BackgroundSource == null && changes == 0, "Personalization off");
        panel.Mode = ExtBackdropMode.Solid;
        panel.Color = Color.Navy;
        panel.Color = Color.Navy;
        Check(backdrop.BackColor == Color.Navy && changes == 1, "Local solid override, no duplicate events");
        Throws<ArgumentException>(() => panel.Color = Color.Transparent);
        Throws<ArgumentOutOfRangeException>(() => panel.Mode = (ExtBackdropMode)42);
        panel.BackgroundChanged += (_, _) => throw new InvalidOperationException("plugin handler");
        panel.Color = Color.Black;
        Check(changes == 2 && backdrop.BackColor == Color.Black, "A faulty plugin callback does not interrupt background changes");
        panel.Color = Color.Navy;
        void ThemeMode(int id)
        {
            设置_v6.实例对象.界面主题 = id;
            界面主题_v6.刷新主题(true);
        }
        ThemeMode(1);
        var page = ui.CreatePage();
        using var root = page.Control;
        Check(root.BackColor.ToArgb() == Color.White.ToArgb() && backdrop.BackColor == Color.Navy, "Light fallback vs explicit color");
        var section = ui.CreateSection("A<B> color:Red &lt;", new() { Description = "<b>hello</b>" });
        page.AddSection(section);
        var action = ui.CreateButton("Go", new() { Tone = ExtControlTone.Primary });
        var label = ui.CreateLabel("<b>test</b> &lt;");
        section.AddLabel(label);
        section.AddAction(action);
        var mode = ui.CreateComboBox(["A"], new() { PrefixText = "类型" });
        section.AddEditor(mode);
        var nativeMode = (ModernComboBox)mode.Control;
        var lightPrefix = nativeMode.PrefixForeColor;
        Check(lightPrefix.ToArgb() != Color.Orange.ToArgb(), "Light theme adapts the native prefix");
        Check(!label.Control.Text.Contains("<b>") && label.Text.EndsWith("&lt;"), "Plain text, no direct markup");
        var title = section.Control.Controls.OfType<HtmlColorLabel>().Single(l => l.Text.Contains("hello"));
        Check(!title.Text.Contains("<b>") && title.Text.Contains(":Red"), "Literals in a light heading");
        var primaryLight = action.Control.ForeColor;
        action.Tone = ExtControlTone.Danger;
        label.Tone = ExtControlTone.Warning;
        var lightColor = action.Control.ForeColor;
        Check(lightColor != primaryLight, "Tone updates on light theme");
        ThemeMode(2);
        Check(action.Control.ForeColor.ToArgb() == Color.IndianRed.ToArgb() && label.Control.ForeColor.ToArgb() == Color.Orange.ToArgb(), "New dark baselines");
        Check(root.BackColor == Color.FromArgb(24, 24, 24) && backdrop.BackColor == Color.Navy, "Dark backdrop refresh");
        Check(nativeMode.PrefixForeColor.ToArgb() == Color.Orange.ToArgb(), "Dark prefix baseline");
        ThemeMode(1);
        Check(nativeMode.PrefixForeColor == lightPrefix, "Light prefix roundtrip");
        Check(action.Control.ForeColor == lightColor, "Roundtrip without recoloring twice");
        var font = action.Control.Font;
        设置_v6.实例对象.字体 = "Segoe UI";
        设置_v6.实例对象.图形动画帧率 = 30;
        Call(typeof(界面主题_v6), "通知插件字体或动画更改");
        Check(action.Control.Font.Name == "Segoe UI" && !ReferenceEquals(font, action.Control.Font), "Font change");
        Check(((ModernComboBox)mode.Control).AnimationFPS == 30, "Animation update");
        ThemeMode(2);
        root.Dispose();
        Check(mode.Control.IsDisposed && label.Control.IsDisposed && action.Control.IsDisposed, "Page releases all managed children");
        Call(typeof(界面主题_v6), "通知插件字体或动画更改");
    }
}
