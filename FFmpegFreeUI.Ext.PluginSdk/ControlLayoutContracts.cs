using System.Windows.Forms;

namespace FFmpegFreeUI.Ext.PluginSdk;

public partial interface IExtPluginControlFactory
{
    /// <summary>从左到右排列，支持按比例分配宽度和可选换行。</summary>
    IExtBoxLayout CreateHorizontalLayout(ExtLayoutOptions? options = null)
        => throw new NotSupportedException();

    /// <summary>从上到下排列。需要按比例分配剩余高度时，用页面的 SetLayout 填充可用区域。</summary>
    IExtBoxLayout CreateVerticalLayout(ExtLayoutOptions? options = null)
        => throw new NotSupportedException();

    /// <summary>创建网格。行列从 0 开始，支持跨行、跨列、单独设置行列拉伸权重。</summary>
    IExtGridLayout CreateGridLayout(ExtLayoutOptions? options = null)
        => throw new NotSupportedException();
}

/// <summary>全部尺寸按 100% 逻辑像素给出，由宿主一次换算 DPI 和界面倍率。</summary>
public sealed class ExtLayoutOptions
{
    /// <summary>相邻可见项或网格行列的间隔，默认 10。</summary>
    public int Spacing { get; set; } = 10;
    /// <summary>内容四边留白。默认无留白。</summary>
    public Padding Padding { get; set; }
    /// <summary>仅横向布局可用。可用宽度不足时按完整项目换行，拉伸权重按行计算。</summary>
    public bool Wrap { get; set; }
}

/// <summary>项目在所分配区域内的对齐方式。</summary>
public enum ExtLayoutAlignment
{
    /// <summary>占满分配区域，仍受固定和最大尺寸限制。</summary>
    Fill,
    /// <summary>按首选尺寸靠左或靠上。</summary>
    Start,
    /// <summary>按首选尺寸居中。</summary>
    Center,
    /// <summary>按首选尺寸靠右或靠下。</summary>
    End
}

/// <summary>布局项约束，均为逻辑像素。加入时复制，不改变控件本身的可见和可用状态。</summary>
public sealed class ExtLayoutItemOptions
{
    /// <summary>首选固定宽度。未指定时按内容和伸缩权重分配。</summary>
    public int? Width { get; set; }
    /// <summary>首选固定高度。未指定时按内容测量。</summary>
    public int? Height { get; set; }
    /// <summary>布局有空间时保证的最小宽度。默认 0。</summary>
    public int MinimumWidth { get; set; }
    /// <summary>布局有空间时保证的最小高度。默认 0。</summary>
    public int MinimumHeight { get; set; }
    /// <summary>最大宽度，默认不限制。</summary>
    public int? MaximumWidth { get; set; }
    /// <summary>最大高度，默认不限制。</summary>
    public int? MaximumHeight { get; set; }
    /// <summary>横向对齐。</summary>
    public ExtLayoutAlignment HorizontalAlignment { get; set; }
    /// <summary>纵向对齐。</summary>
    public ExtLayoutAlignment VerticalAlignment { get; set; }
}

/// <summary>组合布局也是主题控件，可嵌套、隐藏、禁用或静默。每个控件只能交给一个父容器。</summary>
public interface IExtLayout : IExtControl, IExtValueNotificationScope
{
    /// <summary>相邻项的逻辑间距。隐藏元素不占空间。</summary>
    int Spacing { get; set; }
    /// <summary>逻辑内边距。</summary>
    Padding Padding { get; set; }
}

/// <summary>横排或竖排。stretch 为 0 时使用首选尺寸，正数按比例分配主轴剩余空间。</summary>
public interface IExtBoxLayout : IExtLayout
{
    /// <summary>追加主题控件或子布局。横排的权重分配宽度，竖排分配高度。</summary>
    void Add(IExtControl item, int stretch = 0, ExtLayoutItemOptions? options = null);
    /// <summary>加入可伸缩空位。常用于把后面的操作推至最右或最下方。</summary>
    void AddStretch(int stretch = 1);
    /// <summary>额外固定空白，不产生新控件或额外相邻间距。</summary>
    void AddSpacing(int size);
}

/// <summary>二维网格。同行或同列的项目共享尺寸，隐藏后没有可见项的行列收起。</summary>
public interface IExtGridLayout : IExtLayout
{
    /// <summary>将项目放入指定单元格。跨度至少为 1，不得与已有项目重叠。</summary>
    void Add(IExtControl item, int row, int column, int rowSpan = 1, int columnSpan = 1, ExtLayoutItemOptions? options = null);
    /// <summary>设置列权重。默认各列等分宽度。设置后未指定权重的列按内容计算，剩余宽度按权重分配。</summary>
    void SetColumnStretch(int column, int stretch);
    /// <summary>设置行权重。默认按内容计算高度，正数按比例分配剩余高度。</summary>
    void SetRowStretch(int row, int stretch);
}
