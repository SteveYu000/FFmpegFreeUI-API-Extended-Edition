using System.Windows.Forms;

namespace FFmpegFreeUI.Ext.PluginSdk;

/// <summary>由支持参数面板能力的宿主上下文实现。插件一般调用 GetParameterPanel() 即可。</summary>
public interface IExtParameterPanelProvider
{
    /// <summary>当前实例或 null。无关联面板的主导航页面不会隐式访问其他窗口。</summary>
    IExtParameterPanel? ParameterPanel { get; }
}

/// <summary>可选的宿主能力。不要求已有插件或 VB 测试替身实现新接口。</summary>
public static class ExtParameterPanelExtensions
{
    /// <summary>获取当前界面锚点对应的面板实例。旧宿主未提供时返回 null。</summary>
    public static IExtParameterPanel? GetParameterPanel(this IExtPluginUiContext context) =>
        (context as IExtParameterPanelProvider)?.ParameterPanel;

    /// <summary>获取页面实际关联的参数面板。没有关联时返回 null。</summary>
    public static IExtParameterPanel? GetParameterPanel(this IExtPluginPageContext context) =>
        (context as IExtParameterPanelProvider)?.ParameterPanel;
}

/// <summary>当前参数面板实例提供的能力。仅在 UI 线程、当前扩展仍挂载期间使用。</summary>
public interface IExtParameterPanel
{
    /// <summary>即时捕获本面板完整的未保存 v6 预设 JSON，包括各插件状态。不写文件。
    /// 会执行捕获前后处理器，不可在捕获处理器内部递归调用。</summary>
    string CapturePresetJson();

    /// <summary>创建可往返的临时子页句柄，不新增导航入口。首次 Show 时执行工厂，
    /// 返回未挂载的新控件。直到句柄释放或扩展卸载才释放页面。</summary>
    IExtParameterSubPage CreateSubPage(Func<Control> createPage);
}

/// <summary>同一参数面板按打开顺序管理子页；返回保留页面和其中的任务。</summary>
public interface IExtParameterSubPage : IDisposable
{
    /// <summary>是否为当前子页。用户暂时切换主导航不会关闭此页。</summary>
    bool IsCurrent { get; }
    /// <summary>打开或重新显示此页。重复打开当前页无效果，不可重复压入已在下层的同一页。</summary>
    void Show();
    /// <summary>当前页返回上一层。已返回或被另一页覆盖时无效果。</summary>
    void Back();
}
