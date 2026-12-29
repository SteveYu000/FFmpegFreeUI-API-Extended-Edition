namespace FFmpegFreeUI.Ext.PluginSdk;

public partial interface IExtPluginControlFactory
{
    /// <summary>创建只读文本视图。预设只决定显示方式，不会读写宿主的参数、命令或日志。</summary>
    IExtTextViewer CreateTextViewer(ExtTextViewerOptions? options = null)
        => throw new NotSupportedException();

    /// <summary>创建滑块。minimum 和 maximum 必须有限且递增，step 为鼠标和键盘步长，最小 0.001。</summary>
    IExtSlider CreateSlider(double minimum = 0, double maximum = 100, double step = 1)
        => throw new NotSupportedException();

    /// <summary>创建双态开关。建议搭配字段标题使用。</summary>
    IExtSwitch CreateSwitch(bool isChecked = false)
        => throw new NotSupportedException();

    /// <summary>创建进度条，数值从 0 到 maximum。</summary>
    IExtProgressBar CreateProgressBar(int maximum = 100)
        => throw new NotSupportedException();

    /// <summary>创建无确定进度的忙碌指示器。默认静止。请在工作开始和结束时设置 IsRunning。</summary>
    IExtProgressRing CreateProgressRing(int diameter = 24) => throw new NotSupportedException();
}

/// <summary>文本视图的用途。</summary>
public enum ExtTextViewerStyle
{
    /// <summary>纯文本。</summary>
    Plain,
    /// <summary>参数总览。显示行号，按行高亮名称和警告。</summary>
    Overview,
    /// <summary>FFmpeg 命令行。整段替换后从头显示。</summary>
    CommandLine,
    /// <summary>FFmpeg 输出。追加内容后默认滚动到底部。</summary>
    Log
}

/// <summary>只读文本视图设置。</summary>
public sealed class ExtTextViewerOptions : ExtTextAppearanceOptions
{
    /// <summary>默认显示纯文本。</summary>
    public ExtTextViewerStyle Style { get; set; }
    /// <summary>首选可见行数，范围 1 至 100。</summary>
    public int PreferredLineCount { get; set; } = 6;
    /// <summary>允许长行折行。</summary>
    public bool WordWrap { get; set; } = true;
    /// <summary>是否显示行号。默认跟随预设。</summary>
    public bool? ShowLineNumbers { get; set; }
}

/// <summary>总览行的颜色类别。</summary>
public enum ExtOverviewCategory
{
    /// <summary>通用项目。</summary>
    General,
    /// <summary>视频项目。</summary>
    Video,
    /// <summary>音频项目。</summary>
    Audio
}

/// <summary>总览行。以中文冒号分隔名称和值，多行内容仅标记首行名称。</summary>
public sealed record ExtOverviewLine(string Text, ExtOverviewCategory Category = ExtOverviewCategory.General);

/// <summary>可选取和复制的只读视图。通过属性更新数据，用户不能直接编辑。</summary>
public interface IExtTextViewer : IExtEditor, IExtTextAppearance
{
    /// <summary>创建时指定的用途。</summary>
    ExtTextViewerStyle Style { get; }
    /// <summary>替换全文。总览预设将普通文本按行作为通用项目处理。</summary>
    string Text { get; set; }
    /// <summary>追加原始文字，不自动补换行。scrollToEnd 默认仅对日志启用。</summary>
    void AppendText(string text, bool? scrollToEnd = null);
    /// <summary>在末尾添加一行，适合连续日志。text 不可含换行符。</summary>
    void AppendLine(string text, bool? scrollToEnd = null);
    /// <summary>显示总览行。仅用于 Overview，与注册宿主预设总览行提供器无关。</summary>
    void SetOverview(IReadOnlyList<ExtOverviewLine> lines);
    /// <summary>回到首行。</summary>
    void ScrollToTop();
    /// <summary>滚动到最后一行。</summary>
    void ScrollToBottom();
}

/// <summary>数值滑块。初值为最小值。</summary>
public interface IExtSlider : IExtEditor
{
    /// <summary>范围下限。</summary>
    double Minimum { get; }
    /// <summary>范围上限。</summary>
    double Maximum { get; }
    /// <summary>当前数值。</summary>
    double Value { get; set; }
    /// <summary>值变化。</summary>
    event EventHandler? ValueChanged;
}

/// <summary>开关控件。</summary>
public interface IExtSwitch : IExtEditor
{
    /// <summary>是否开启。</summary>
    bool Checked { get; set; }
    /// <summary>开关状态变化。</summary>
    event EventHandler? CheckedChanged;
}

/// <summary>确定进度的指示条。</summary>
public interface IExtProgressBar : IExtEditor
{
    /// <summary>最大进度。</summary>
    int Maximum { get; }
    /// <summary>当前进度。</summary>
    int Value { get; set; }
}

/// <summary>不确定时长的进度环。隐藏或禁用时暂停动画，重新显示后按请求状态恢复。</summary>
public interface IExtProgressRing : IExtEditor
{
    /// <summary>是否需要播放动画。与 Visible 分开控制。</summary>
    bool IsRunning { get; set; }
    /// <summary>创建时设置的逻辑直径。</summary>
    int Diameter { get; }
}
