using System.Drawing;
using System.Windows.Forms;

namespace FFmpegFreeUI.Ext.PluginSdk;

/// <summary>v2.7 背景映射。可独立使用，无需引用 LakeUI 或使用主题控件布局。</summary>
public interface IExtPluginBackdropService
{
    /// <summary>在 UI 线程创建新底板。将其 Control 交给一个页面入口或设置页，子控件由插件排列。</summary>
    IExtBackdropPanel CreatePanel();
}

/// <summary>插件当前页面的背景选择，不影响其他页面和全局设置。</summary>
public enum ExtBackdropMode
{
    /// <summary>跟随当前挂载点。没有可用的个性化背景时使用实色。</summary>
    Inherit,
    /// <summary>使用本页的实色背景。</summary>
    Solid
}

/// <summary>宿主为本页提供的底板。第三方控件绘制自身区域时仍遵循各自 UI 框架的合成规则。</summary>
public interface IExtBackdropPanel : IExtControl
{
    /// <summary>请求的模式。默认 Inherit，可在挂载前指定，也可运行时更改。</summary>
    ExtBackdropMode Mode { get; set; }
    /// <summary>当前实际模式。尚未挂载、个性化关闭或无法映射时为 Solid。</summary>
    ExtBackdropMode EffectiveMode { get; }
    /// <summary>实色或回退底色。Color.Empty 表示宿主主题底色，指定颜色必须完全不透明。</summary>
    Color Color { get; set; }
    /// <summary>实际模式、背景来源或生效的底色变化时在 UI 线程触发，不逐帧触发。</summary>
    event EventHandler? BackgroundChanged;
}
