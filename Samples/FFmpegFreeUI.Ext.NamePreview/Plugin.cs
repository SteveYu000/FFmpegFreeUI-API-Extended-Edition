using System.Runtime.CompilerServices;
using FFmpegFreeUI.Ext.PluginSdk;

namespace NamePreview;

public sealed class Plugin : IExtFFmpegFreeUIPlugin
{
    public string Id => "tutorial.name-preview";
    public string DisplayName => "文件名预览";

    public void Initialize(IExtFFmpegFreeUIHost host)
    {
        if (host.ApiVersion < new Version(2, 7, 0))
        {
            host.Log(ExtPluginLogLevel.Information, "文件名预览需要 Ext API v2.7。");
            return;
        }
        Register(host);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Register(IExtFFmpegFreeUIHost host)
    {
        if (host.ControlFactory is { } ui)
        {
            const string target = ExtFFmpegFreeUIPageTargets.MainPluginManager;
            if (host.PageEntries.AvailableTargets.Any(t => t.TargetId == target))
                host.PageEntries.RegisterPage(new ExtPluginPageExtension(
                    "preview", target, ExtPluginRelativePosition.After,
                    "文件名预览", _ => PreviewPage.Create(ui)));

            PresetNote.Register(host, ui);
        }

        if (host.Backdrop is { } backdrop)
            host.PluginSettings.RegisterPage(new ExtPluginSettingsPageExtension(
                _ => SettingsPage.Create(backdrop)));
    }
}
