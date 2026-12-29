using System.Runtime.CompilerServices;
using System.Text.Json;
using FFmpegFreeUI.Ext.PluginSdk;

namespace FFmpegFreeUI.Ext.ThemedControls;

/// <summary>仅引用 Ext SDK。主页面使用主题控件，设置页单独使用背景底板。</summary>
public sealed class ThemedControlsPlugin : IExtFFmpegFreeUIPlugin
{
    public string Id => "sample.themed-controls";
    public string DisplayName => "主题控件与背景映射示例";

    public void Initialize(IExtFFmpegFreeUIHost host)
    {
        if (host.ApiVersion >= new Version(2, 7, 0))
            Register(host);
        else
            host.Log(ExtPluginLogLevel.Information, "本示例需要 Ext API v2.7，已跳过界面注册。");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Register(IExtFFmpegFreeUIHost host)
    {
        if (host.ControlFactory is not { } ui || host.Backdrop is not { } backdrop) return;

        host.PageEntries.RegisterPage(new ExtPluginPageExtension("controls",
            ExtFFmpegFreeUIPageTargets.MainPluginManager, ExtPluginRelativePosition.After,
            "主题控件示例", _ => CreatePage(ui)));
        host.PluginSettings.RegisterPage(new ExtPluginSettingsPageExtension(_ => CreateSettings(backdrop)));
        host.EncodingQueueToolbar.RegisterControl(new ExtPluginToolbarControlExtension("toggle",
            ExtFFmpegFreeUIToolbarTargets.EncodingQueueLocate, ExtPluginRelativePosition.After, _ =>
            {
                var button = ui.CreateButton("标记", new() { Style = ExtButtonStyle.Toolbar, Tone = ExtControlTone.Primary });
                button.Click += (_, _) =>
                {
                    var marked = button.Tone == ExtControlTone.Primary;
                    button.Text = marked ? "已标记" : "标记";
                    button.Tone = marked ? ExtControlTone.Success : ExtControlTone.Primary;
                };
                return button.Control;
            }));

        const string valueId = ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityValue;
        var positions = host.ParameterInsertions;
        bool besideValue = positions is not null && positions.GetPositions(valueId).HasFlag(ExtParameterPosition.Right);
        if (besideValue)
        {
            positions!.RegisterControl(new ExtPluginUiExtension("preview", valueId, context =>
                CreatePresetPreview(ui, context.GetParameterPanel()!).Control), ExtParameterPosition.Right);
        }

        host.Ui.Register(new ExtPluginUiExtension("policy",
            ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityAfterGlobal, context =>
            {
                var section = ui.CreateSection("质量备注", new() { Description = "随预设保存，不改变编码命令" });
                var note = ui.CreateTextBox(new() { Placeholder = "输入本次测试的说明" });
                var field = section.AddEditor(note);
                if (!besideValue && context.GetParameterPanel() is { } panel)
                    field.AddTrailingAction(CreatePresetPreview(ui, panel));
                void Restore()
                {
                    using (section.SuppressValueNotifications())
                    {
                        using var json = JsonDocument.Parse(context.StateJson);
                        note.Text = json.RootElement.ValueKind == JsonValueKind.Object
                            && json.RootElement.TryGetProperty("note", out var value)
                            && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
                    }
                }
                note.TextChanged += (_, _) => context.StateJson = JsonSerializer.Serialize(new { note = note.Text });
                context.StateRestored += (_, _) => Restore();
                Restore();
                return section.Control;
            }));
    }

    private static IExtButton CreatePresetPreview(IExtPluginControlFactory ui, IExtParameterPanel panel)
    {
        var inspect = ui.CreateButton("预览当前参数");
        IExtParameterSubPage? detail = null;
        IExtTextViewer? preview = null;
        detail = panel.CreateSubPage(() =>
        {
            var page = ui.CreatePage();
            var layout = ui.CreateVerticalLayout(new() { Padding = new Padding(20) });
            var back = ui.CreateButton("← 返回");
            back.Click += (_, _) => detail!.Back();
            var header = ui.CreateHorizontalLayout();
            header.Add(back);
            header.Add(ui.CreateLabel("当前参数快照", new() { FontSizeInPoints = 13 }), 1);
            layout.Add(header);
            preview = ui.CreateTextViewer();
            layout.Add(preview, 1, new() { MinimumHeight = 120 });
            page.SetLayout(layout);
            return page.Control;
        });
        inspect.Click += (_, _) =>
        {
            var snapshot = panel.CapturePresetJson();
            detail.Show();
            preview!.Text = snapshot;
        };
        return inspect;
    }

    private static Control CreatePage(IExtPluginControlFactory ui)
    {
        var tabs = ui.CreateTabList();
        tabs.AddPage("参数设置", CreateParameters(ui));
        tabs.AddPage("文件与列表", CreateFiles(ui));
        tabs.AddPage("输出与日志", CreateOutput(ui));
        tabs.AddPage("组合布局", CreateLayout(ui));
        return tabs.Control;
    }

    private static IExtPage CreateLayout(IExtPluginControlFactory ui)
    {
        var page = ui.CreatePage();
        var root = ui.CreateVerticalLayout(new() { Padding = new Padding(20) });
        var title = ui.CreateLabel("样本对比", new() { FontSizeInPoints = 13, TextAlign = HorizontalAlignment.Center });
        var progress = ui.CreateProgressRing();
        var toggle = ui.CreateButton("演示进度环", new() { ForeColor = Color.CornflowerBlue });
        var reset = ui.CreateButton("恢复配色");
        var header = ui.CreateGridLayout();
        header.Add(toggle, 0, 0, options: new() { HorizontalAlignment = ExtLayoutAlignment.Start });
        header.Add(title, 0, 1);
        header.Add(reset, 0, 2, options: new() { HorizontalAlignment = ExtLayoutAlignment.End });
        root.Add(header);

        var options = ui.CreateHorizontalLayout(new() { Wrap = true });
        var mode = ui.CreateComboBox(["VMAF", "XPSNR"], new() { PrefixText = "评分指标", PrefixForeColor = Color.DeepSkyBlue });
        mode.SelectedIndex = 0;
        var score = ui.CreateTextBox(new() { PrefixText = "目标分数", PrefixForeColor = Color.Orange, ForeColor = Color.PaleGreen });
        score.Text = "95";
        options.Add(mode, 44, new() { MinimumWidth = 190 });
        options.Add(score, 56, new() { MinimumWidth = 170 });
        root.Add(options);

        var more = ui.CreateCheckBox("显示行内说明", new()
        {
            Checked = true, Description = "示例数据，不会执行编码",
            ForeColor = Color.LightSkyBlue, DescriptionForeColor = Color.Silver
        });
        root.Add(more);
        var table = ui.CreateTable([new("文件", Fill: true), new("状态"), new("分数")], new() { MultiSelect = true });
        var result = new ExtTableRow("demo", ["片头.mkv", "已完成", "95.3"])
        {
            CellTones = new Dictionary<int, ExtControlTone> { [1] = ExtControlTone.Success },
            Details = [new("预计 16 秒，输出 12 MB", ExtControlTone.Secondary)]
        };
        table.SetRows([result, new("waiting", ["正片.mkv", "等待", "—"])]);
        more.CheckedChanged += (_, _) => table.UpdateRow(more.Checked ? result : result with { Details = null });
        root.Add(table, 1, new() { MinimumHeight = 140 });

        var footer = ui.CreateHorizontalLayout();
        var status = ui.CreateLabel("右键点击任务行查看文件名", new() { ForeColor = Color.LightSteelBlue });
        progress.Visible = false;
        footer.Add(progress);
        footer.Add(status, 1);
        root.Add(footer, options: new() { MinimumHeight = 28 });
        table.Control.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Right && table.HitTest(e.Location) is { } row)
                status.Text = $"点击了 {row.Cells[0]}";
        };
        toggle.Click += (_, _) =>
        {
            progress.IsRunning = progress.Visible = !progress.IsRunning;
            toggle.Text = progress.IsRunning ? "停止演示" : "演示进度环";
        };
        reset.Click += (_, _) =>
        {
            mode.PrefixForeColor = score.PrefixForeColor = null;
            score.ForeColor = more.ForeColor = more.DescriptionForeColor = toggle.ForeColor = status.ForeColor = null;
        };
        page.SetLayout(root);
        return page;
    }

    private static IExtPage CreateParameters(IExtPluginControlFactory ui)
    {
        var page = ui.CreatePage(new() { AccessibleName = "主题控件示例" });
        var section = ui.CreateSection("视频参数", new() { Description = "仅作界面演示，不修改编码任务" });
        var enabled = ui.CreateCheckBox("启用自定义参数", new() { Style = ExtCheckBoxStyle.Master, Checked = true, Description = "取消勾选可禁用下方字段组" });
        section.AddEditor(enabled);

        var group = section.AddFieldGroup();
        var encoder = ui.CreateComboBox(["H.264", "H.265", "AV1"], new() { PrefixText = "编码标准" });
        var rate = ui.CreateComboBox(["23.976", "25", "30", "60"], new() { Editable = true, PrefixText = "帧率" });
        var bitrate = ui.CreateTextBox(new() { PrefixText = "比特率", Placeholder = "自动" });
        var metadata = ui.CreateComboBox(["", "保留元数据", "清除元数据", "保留更多元数据"], new() { Placeholder = "元数据选项" });
        group.AddField(encoder, new() { Caption = "视频格式", ToolTip = "前缀在选择后仍保留，灰色提示会随选中消失。" });
        group.AddField(rate, new() { Width = ExtFieldWidth.Compact });
        group.AddField(bitrate, new() { Width = ExtFieldWidth.Compact });
        group.AddField(metadata);
        enabled.CheckedChanged += (_, _) => group.Enabled = enabled.Checked;

        var preview = ui.CreateTextBox(new() { Multiline = true, ReadOnly = true, PreferredLineCount = 2 });
        var field = section.AddEditor(preview, new() { Caption = "当前选择" });
        var reset = ui.CreateButton("恢复默认");
        field.AddTrailingAction(reset);
        void ShowSelection() => preview.Text = $"编码标准  {encoder.Text}\r\n帧率  {rate.Text}";
        void Reset()
        {
            using (page.SuppressValueNotifications())
            {
                encoder.SelectedIndex = 0;
                rate.Text = "29.97";
                bitrate.Text = "";
                metadata.SelectedIndex = -1;
            }
            ShowSelection();
        }
        encoder.SelectedIndexChanged += (_, _) => ShowSelection();
        rate.TextChanged += (_, _) => ShowSelection();
        reset.Click += (_, _) => Reset();
        page.AddSection(section);
        Reset();

        var background = ui.CreateSection("页面背景", new() { Surface = ExtSurfaceStyle.Card, ToolTip = "只切换当前子页，不影响其他页面。" });
        var status = ui.CreateLabel("");
        var toggle = ui.CreateButton("切换本页背景", new() { Tone = ExtControlTone.Primary });
        void RefreshStatus() => status.Text = page.Mode == ExtBackdropMode.Solid ? "本页使用主题纯色"
            : page.EffectiveMode == ExtBackdropMode.Inherit ? "正在使用宿主个性化背景" : "宿主未启用个性化，使用普通底色";
        page.BackgroundChanged += (_, _) => RefreshStatus();
        toggle.Click += (_, _) =>
        {
            var solid = page.Mode == ExtBackdropMode.Inherit;
            page.Mode = solid ? ExtBackdropMode.Solid : ExtBackdropMode.Inherit;
            RefreshStatus();
        };
        background.AddLabel(status);
        background.AddAction(toggle);
        page.AddSection(background);
        RefreshStatus();
        return page;
    }

    private static IExtPage CreateFiles(IExtPluginControlFactory ui)
    {
        var page = ui.CreatePage();
        var files = ui.CreateSection("待处理文件", new() { Description = "演示数据，不会操作文件" });
        var table = ui.CreateTable([new("文件名", 120, Fill: true), new("格式", 90), new("大小", 100)],
            new() { MultiSelect = true, Height = 165 });
        table.SetRows([new("intro", ["片头.mp4", "H.264", "28 MB"]), new("main", ["正片.mkv", "AV1", "1.2 GB"])]);
        var status = ui.CreateLabel("选择文件或双击一行", new() { Tone = ExtControlTone.Secondary });
        table.SelectionChanged += (_, _) => status.Text = $"已选 {table.SelectedKeys.Count} 项";
        table.RowDoubleClick += (_, e) => status.Text = $"查看 {e.Row.Cells[0]}";
        files.AddEditor(table);
        files.AddLabel(status);
        page.AddSection(files);

        var presets = ui.CreateSection("输出选项", new() { Surface = ExtSurfaceStyle.Subtle });
        var group = presets.AddFieldGroup();
        var list = ui.CreateListBox(["保持原始尺寸", "1920 × 1080", "1280 × 720"], 115);
        list.SelectedIndex = 0;
        group.AddField(list, new() { Caption = "尺寸" });
        var choice = ui.CreateChoiceBox([
            new("视频编码") { IsHeader = true },
            new("软件编码", "cpu") { ToolTip = "使用处理器进行编码" },
            new("硬件编码", "gpu") { Enabled = false, ToolTip = "本示例没有检测硬件" },
            new("自动选择", "auto")], new() { Placeholder = "选择设备" });
        var suffix = ui.CreateButton("后缀", new() { Style = ExtButtonStyle.Compact });
        var value = ui.CreateLabel("请选择设备和输出后缀", new() { ToolTip = "下拉框显示中文，插件保存稳定值。" });
        string extension = "mp4";
        void Update() => value.Text = $"设备  {choice.SelectedValue ?? "未选"}      后缀  .{extension}";
        void Choose(string format) { extension = format; Update(); }
        choice.SelectedValueChanged += (_, _) => Update();
        var menu = ui.CreatePopupMenu([
            new("选择输出容器") { IsHeader = true },
            new("MP4", () => Choose("mp4")),
            new("MKV", () => Choose("mkv")),
            new("") { IsSeparator = true },
            new("更多格式") { Children = [new("WebM", () => Choose("webm")), new("MOV", () => Choose("mov"))] }
        ]);
        suffix.Click += (_, _) => menu.ShowBelow(suffix);
        page.Control.Disposed += (_, _) => menu.Dispose();
        group.AddField(choice, new() { Caption = "编码设备", Width = ExtFieldWidth.Wide }).AddTrailingAction(suffix);
        presets.AddLabel(value);
        page.AddSection(presets);
        return page;
    }

    private static IExtPage CreateOutput(IExtPluginControlFactory ui)
    {
        var page = ui.CreatePage();
        var output = ui.CreateSection("参数总览", new() { ToolTip = "使用宿主的总览颜色和命令行语法高亮。" });
        var viewer = ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.Overview, PreferredLineCount = 3 });
        viewer.SetOverview([new("视频编码：AV1", ExtOverviewCategory.Video), new("音频编码：AAC", ExtOverviewCategory.Audio),
            new("封装：Matroska")]);
        output.AddEditor(viewer);
        var command = ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.CommandLine, PreferredLineCount = 2 });
        command.Text = "ffmpeg -i input.mp4 -c:v libsvtav1 -crf 28 -c:a aac output.mkv";
        output.AddEditor(command, new() { Caption = "命令行预览" });
        page.AddSection(output);

        var monitor = ui.CreateSection("进度模拟", new() { Surface = ExtSurfaceStyle.Card });
        var group = monitor.AddFieldGroup();
        var record = ui.CreateSwitch(true);
        var slider = ui.CreateSlider();
        var progress = ui.CreateProgressBar();
        var log = ui.CreateTextViewer(new() { Style = ExtTextViewerStyle.Log, PreferredLineCount = 3 });
        group.AddField(record, new() { Caption = "记录进度", Width = ExtFieldWidth.Compact });
        group.AddField(slider, new() { Caption = "调整进度" });
        group.AddField(progress, new() { Caption = "当前进度" });
        monitor.AddEditor(log);
        slider.ValueChanged += (_, _) =>
        {
            progress.Value = (int)slider.Value;
            if (record.Checked) log.AppendLine($"进度 {progress.Value}%");
        };
        slider.Value = 42;
        page.AddSection(monitor);
        return page;
    }

    private static Control CreateSettings(IExtPluginBackdropService backdrop)
    {
        var panel = backdrop.CreatePanel();
        var toggle = new Button { Text = "切换设置页背景", Dock = DockStyle.Top, AutoSize = true,
            UseVisualStyleBackColor = false, BackColor = Color.FromArgb(48, 48, 48), ForeColor = Color.White };
        toggle.Click += (_, _) =>
        {
            var solid = panel.Mode == ExtBackdropMode.Inherit;
            panel.Mode = solid ? ExtBackdropMode.Solid : ExtBackdropMode.Inherit;
            panel.Color = solid ? Color.FromArgb(52, 79, 110) : Color.Empty;
        };
        panel.Control.Controls.Add(toggle);
        return panel.Control;
    }
}
