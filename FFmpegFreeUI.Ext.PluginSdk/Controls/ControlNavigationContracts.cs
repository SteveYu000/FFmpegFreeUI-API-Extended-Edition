using System.Drawing;

namespace FFmpegFreeUI.Ext.PluginSdk;

public partial interface IExtPluginControlFactory
{
    /// <summary>创建带有二级侧栏的页面容器。将返回的 Control 交给页面入口或设置页。</summary>
    IExtTabList CreateTabList() => throw new NotSupportedException();

    /// <summary>为插件自己的按钮或控件创建弹出菜单。使用后或页面释放时 Dispose。</summary>
    IExtPopupMenu CreatePopupMenu(IReadOnlyList<ExtPopupMenuItem> items) => throw new NotSupportedException();
}

/// <summary>插件自己的二级导航，不增加宿主一级入口。</summary>
public interface IExtTabList : IExtBackdropPanel, IExtValueNotificationScope
{
    /// <summary>顺序添加一页。容器接管页面，首个页面默认选中。</summary>
    void AddPage(string title, IExtPage page);
    /// <summary>当前页索引。空容器返回 -1，设置时只能指定已有页。</summary>
    int SelectedIndex { get; set; }
    /// <summary>选择变化。</summary>
    event EventHandler? SelectedIndexChanged;
}

/// <summary>弹出菜单项。可点击项指定 Execute，有子菜单时仅指定 Children。</summary>
public sealed record ExtPopupMenuItem(string Text, Action? Execute = null)
{
    /// <summary>是否可用。禁用项以说明文字展示。</summary>
    public bool Enabled { get; init; } = true;
    /// <summary>是否显示勾选标记。选择后不会自动翻转。</summary>
    public bool Checked { get; init; }
    /// <summary>子项。不可与 Execute 同时指定。</summary>
    public IReadOnlyList<ExtPopupMenuItem>? Children { get; init; }
    /// <summary>分割线。</summary>
    public bool IsSeparator { get; init; }
    /// <summary>只读分组说明。</summary>
    public bool IsHeader { get; init; }
}

/// <summary>只作用于插件自身的弹出菜单。编码队列的菜单注册使用 host.ContextMenus。</summary>
public interface IExtPopupMenu : IDisposable
{
    /// <summary>从控件左下方展开。</summary>
    void ShowBelow(IExtControl anchor);
    /// <summary>从控件客户区的指定像素位置展开，例如 MouseEventArgs.Location。</summary>
    void ShowAt(IExtControl anchor, Point location);
    /// <summary>关闭当前弹出层，保留菜单供下次使用。</summary>
    void Close();
}
