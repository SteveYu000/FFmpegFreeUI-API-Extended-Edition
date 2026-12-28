using System.Collections.ObjectModel;

namespace FFmpegFreeUI.Ext.PluginSdk;

/// <summary>编码队列列表的右键菜单注册表。</summary>
public interface IExtPluginContextMenuRegistry
{
    /// <summary>支持相对插入和替换的原生菜单项 ID。</summary>
    IReadOnlyCollection<string> AvailableTargets { get; }

    /// <summary>添加一个菜单项。释放返回值后，下次打开菜单时移除该项。</summary>
    IDisposable RegisterItem(ExtPluginContextMenuItem item);

    /// <summary>替换指定原生菜单项。多个插件命中时，采用插件管理页中顺序最靠前的一项。</summary>
    IDisposable ReplaceItem(string targetId, ExtPluginContextMenuReplacement replacement);
}

/// <summary>右键菜单打开时捕获的任务信息。</summary>
/// <param name="TaskId">队列任务 ID。</param>
/// <param name="DisplayName">队列中显示的任务名称。</param>
/// <param name="InputPath">输入文件路径。</param>
/// <param name="OutputPath">输出文件路径。</param>
/// <param name="Status">任务状态，如 pending、running 或 succeeded。</param>
public sealed record ExtPluginEncodingQueueMenuTask(
    string TaskId, string DisplayName, string InputPath, string OutputPath, string Status);

/// <summary>菜单打开时的选区快照，供筛选条件和点击回调使用。</summary>
/// <param name="ClickedTask">鼠标所在的任务。点击列表空白处时为 null。</param>
/// <param name="SelectedTasks">宿主处理右键选中行为后得到的只读选区。</param>
public sealed record ExtPluginEncodingQueueMenuContext(
    ExtPluginEncodingQueueMenuTask? ClickedTask,
    IReadOnlyList<ExtPluginEncodingQueueMenuTask> SelectedTasks);

/// <summary>插件添加到编码队列右键菜单的操作。</summary>
/// <param name="Id">当前插件内唯一的菜单项 ID。</param>
/// <param name="Text">用户看到的菜单文字。</param>
/// <param name="Execute">用户点击后在 UI 线程执行的操作。</param>
public sealed record ExtPluginContextMenuItem(string Id, string Text, Action<ExtPluginEncodingQueueMenuContext> Execute)
{
    /// <summary>相对插入的原生项 ID。为空时追加到末尾。</summary>
    public string? TargetId { get; init; }

    /// <summary>指定目标后，选择插在目标上方或下方。</summary>
    public ExtPluginRelativePosition Position { get; init; } = ExtPluginRelativePosition.After;

    /// <summary>打开菜单时在 UI 线程判断是否显示。省略时总是显示。</summary>
    public Func<ExtPluginEncodingQueueMenuContext, bool>? IsVisible { get; init; }
}

/// <summary>对编码队列原生右键菜单项的替换。</summary>
public sealed record ExtPluginContextMenuReplacement
{
    /// <summary>覆盖后的菜单文字。省略时保留原文字。</summary>
    public string? Text { get; init; }

    /// <summary>用户点击后在 UI 线程执行的操作。省略时保留原操作。</summary>
    public Action<ExtPluginEncodingQueueMenuContext>? Execute { get; init; }

    /// <summary>打开菜单时在 UI 线程判断是否应用此替换。省略时总是匹配。</summary>
    public Func<ExtPluginEncodingQueueMenuContext, bool>? When { get; init; }
}

/// <summary>编码队列列表中原生右键菜单项的稳定 ID。</summary>
public static class ExtFFmpegFreeUIEncodingQueueMenuTargets
{
    public const string OpenTaskLog = "ext.context-menu.encoding-queue.open-task-log";
    /// <summary>定位输入文件。v2.7 新增，用 AvailableTargets 判断宿主是否开放此项。</summary>
    public const string LocateInput = "ext.context-menu.encoding-queue.locate-input";
    public const string LocateOutput = "ext.context-menu.encoding-queue.locate-output";
    public const string CopyCommandLine = "ext.context-menu.encoding-queue.copy-command-line";
    public const string ViewTaskParameters = "ext.context-menu.encoding-queue.view-task-parameters";

    public static IReadOnlyCollection<string> All { get; } = new ReadOnlyCollection<string>(
        new[] { OpenTaskLog, LocateInput, LocateOutput, CopyCommandLine, ViewTaskParameters });
}
