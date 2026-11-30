using System.Runtime.CompilerServices;
using FFmpegFreeUI.Ext.PluginSdk;

namespace FFmpegFreeUI.Ext.PluginApi.Sample;

public sealed partial class SamplePlugin
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void RegisterContextMenus(IExtFFmpegFreeUIHost host)
    {
        if (host.ContextMenus is not { } menus) return;

        _registrations.Add(menus.RegisterItem(new ExtPluginContextMenuItem(
            "copy-input-paths", "复制输入文件路径",
            context => Clipboard.SetText(string.Join(Environment.NewLine, context.SelectedTasks.Select(task => task.InputPath))))
        {
            TargetId = ExtFFmpegFreeUIEncodingQueueMenuTargets.CopyCommandLine,
            Position = ExtPluginRelativePosition.Before,
            IsVisible = context => context.SelectedTasks.Any(task => !string.IsNullOrWhiteSpace(task.InputPath))
        }));

        _registrations.Add(menus.ReplaceItem(
            ExtFFmpegFreeUIEncodingQueueMenuTargets.CopyCommandLine,
            new ExtPluginContextMenuReplacement { Text = "复制任务命令行" }));
    }
}
