using System.Drawing;

namespace FFmpegFreeUI.Ext.PluginSdk;

public partial interface IExtPluginControlFactory
{
    /// <summary>创建只选下拉框，可以给每项指定稳定值、悬浮提示和可用状态。不接受 Editable。</summary>
    IExtChoiceBox CreateChoiceBox(IReadOnlyList<ExtChoice> items, ExtComboBoxOptions? options = null)
        => throw new NotSupportedException();

    /// <summary>创建可滚动的单列选择列表。高度为 100% 缩放下的逻辑像素。</summary>
    IExtListBox CreateListBox(IReadOnlyList<string> items, int height = 180)
        => throw new NotSupportedException();

    /// <summary>创建表格。所有行都使用同一组列，最多一列可自动填充。</summary>
    IExtTable CreateTable(IReadOnlyList<ExtTableColumn> columns, ExtTableOptions? options = null)
        => throw new NotSupportedException();
}

/// <summary>一个下拉选项。Text 和 Value 各自唯一。省略 Value 时使用 Text。</summary>
public sealed record ExtChoice(string Text, string? Value = null)
{
    /// <summary>可选的逐项悬浮提示。</summary>
    public string? ToolTip { get; init; }
    /// <summary>禁用的选项仍可见，不能成为选中值。</summary>
    public bool Enabled { get; init; } = true;
    /// <summary>分组标题不可选择，不占用业务值。</summary>
    public bool IsHeader { get; init; }
}

/// <summary>具有稳定值的只选下拉框。索引包含标题、禁用项。SetItems 退回普通文本选项。</summary>
public interface IExtChoiceBox : IExtComboBox
{
    /// <summary>只读选项快照。</summary>
    IReadOnlyList<ExtChoice> Choices { get; }
    /// <summary>实际值。null 表示清空，未知或禁用的值会被拒绝。</summary>
    string? SelectedValue { get; set; }
    /// <summary>按值保留选中项，值缺失或被禁用时取消选择。</summary>
    void SetChoices(IReadOnlyList<ExtChoice> items);
    /// <summary>选中值改变时立即通知，无需等待弹层关闭。仅重排或修改显示文本不会触发。</summary>
    event EventHandler? SelectedValueChanged;
}

/// <summary>单列、单选的列表。</summary>
public interface IExtListBox : IExtEditor
{
    /// <summary>只读项快照。</summary>
    IReadOnlyList<string> Items { get; }
    /// <summary>当前索引，-1 表示取消选择。</summary>
    int SelectedIndex { get; set; }
    /// <summary>当前文字。未选中时为 null。</summary>
    string? SelectedItem { get; }
    /// <summary>替换全部数据并按原文字重选首个匹配项。</summary>
    void SetItems(IReadOnlyList<string> items);
    /// <summary>索引变化。</summary>
    event EventHandler? SelectedIndexChanged;
}

/// <summary>列标题与逻辑宽度。Fill 列自动占据剩余空间，Width 为最小宽度。</summary>
public sealed record ExtTableColumn(string Title, int Width = 120, bool Fill = false);

/// <summary>表格行。Key 为唯一非空标识。Cells 按列顺序提供，行数不受限。</summary>
public sealed record ExtTableRow(string Key, IReadOnlyList<string> Cells)
{
    /// <summary>按从 0 开始的列号覆盖文字样式。没有指定的列使用表格默认颜色。</summary>
    public IReadOnlyDictionary<int, ExtControlTone>? CellTones { get; init; }
    /// <summary>跨列显示在此行下方的说明文字，可用于错误或进度。空集合表示不显示。</summary>
    public IReadOnlyList<ExtTableDetail>? Details { get; init; }
}

/// <summary>一条行内说明，按纯文本显示。</summary>
public sealed record ExtTableDetail(string Text, ExtControlTone? Tone = null);

/// <summary>表格底板层级。</summary>
public enum ExtTableStyle
{
    /// <summary>准备文件等页面的圆角列表。</summary>
    Default,
    /// <summary>编码队列的透明列表。</summary>
    Flat
}

/// <summary>表格布局和选择模式。</summary>
public sealed class ExtTableOptions
{
    /// <summary>默认使用圆角列表。</summary>
    public ExtTableStyle Style { get; set; }
    /// <summary>100% 缩放下包含表头的逻辑高度。</summary>
    public int Height { get; set; } = 240;
    /// <summary>允许用户同时选择多行。</summary>
    public bool MultiSelect { get; set; }
}

/// <summary>只读多列表格。所有数据均为快照，更新数据不会按旧索引选择另一行。</summary>
public interface IExtTable : IExtEditor
{
    /// <summary>按 Key 原位更新一行的数据和样式，保留选区。键不存在时抛出 KeyNotFoundException。</summary>
    void UpdateRow(ExtTableRow row) => throw new NotSupportedException();
    /// <summary>查询客户区像素坐标对应的行，包含附加说明。未命中时返回 null。不改变选择。</summary>
    ExtTableRow? HitTest(Point location) => throw new NotSupportedException();
    /// <summary>列定义。</summary>
    IReadOnlyList<ExtTableColumn> Columns { get; }
    /// <summary>按显示顺序排列的行。</summary>
    IReadOnlyList<ExtTableRow> Rows { get; }
    /// <summary>按行顺序读取选择。赋值时传入需要选中的键，空列表清空选择。</summary>
    IReadOnlyList<string> SelectedKeys { get; set; }
    /// <summary>批量替换并按 Key 保留仍存在的选中项。</summary>
    void SetRows(IReadOnlyList<ExtTableRow> rows);
    /// <summary>选中键变化时触发一次。</summary>
    event EventHandler? SelectionChanged;
    /// <summary>用户双击了一行。</summary>
    event EventHandler<ExtTableRowEventArgs>? RowDoubleClick;
}

/// <summary>被双击的行及单元格位置。</summary>
public sealed class ExtTableRowEventArgs(ExtTableRow row, int columnIndex) : EventArgs
{
    /// <summary>行数据。</summary>
    public ExtTableRow Row { get; } = row;
    /// <summary>从 0 开始的列号。双击空白处未命中具体列时为 -1。</summary>
    public int ColumnIndex { get; } = columnIndex;
}
