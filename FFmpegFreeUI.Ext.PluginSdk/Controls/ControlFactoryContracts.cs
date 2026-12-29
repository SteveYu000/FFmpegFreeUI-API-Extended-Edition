using System.Drawing;
using System.Windows.Forms;

namespace FFmpegFreeUI.Ext.PluginSdk;

/// <summary>v2.7 主题控件。所有创建和更改均在 UI 线程进行，每个挂载点使用新实例。</summary>
public partial interface IExtPluginControlFactory
{
    /// <summary>创建带背景映射和垂直滚动的页面，供页面入口和设置页使用。</summary>
    IExtPage CreatePage(ExtPageOptions? options = null);
    /// <summary>创建分区，可加入页面或直接返回到参数面板的插入位置。</summary>
    IExtSection CreateSection(string title, ExtSectionOptions? options = null);
    /// <summary>创建普通按钮或编码队列顶栏按钮。</summary>
    IExtButton CreateButton(string text, ExtButtonOptions? options = null);
    /// <summary>创建可换行的纯文本说明。</summary>
    IExtLabel CreateLabel(string text, ExtLabelOptions? options = null);
    /// <summary>创建单行或多行文本框。</summary>
    IExtTextBox CreateTextBox(ExtTextBoxOptions? options = null);
    /// <summary>复制选项并创建下拉框，初始不选中任何项。</summary>
    IExtComboBox CreateComboBox(IReadOnlyList<string> items, ExtComboBoxOptions? options = null);
    /// <summary>创建带可选说明的复选框。</summary>
    IExtCheckBox CreateCheckBox(string text, ExtCheckBoxOptions? options = null);
}

/// <summary>主题控件的公共操作。挂载后，父容器负责释放子控件。</summary>
public interface IExtControl
{
    /// <summary>用于交给现有注册接口。不要强转内部类型，或绕过包装器修改样式、值和布局。</summary>
    Control Control { get; }
    /// <summary>该项自身的启用意愿。父容器或字段组禁用仍会阻止交互。</summary>
    bool Enabled { get; set; }
    /// <summary>该项自身的可见意愿。切换选项卡不会重写此值。</summary>
    bool Visible { get; set; }
}

/// <summary>在恢复预设等场合临时抑制值变更通知。</summary>
public interface IExtValueNotificationScope
{
    /// <summary>抑制本项及后代的 SDK 值事件。支持嵌套，释放时不补发。请使用 using，不跨越异步等待。</summary>
    IDisposable SuppressValueNotifications();
}

/// <summary>可放入字段的编辑器。</summary>
public interface IExtEditor : IExtControl, IExtValueNotificationScope { }

/// <summary>按钮使用位置。</summary>
public enum ExtButtonStyle
{
    /// <summary>常规操作。</summary>
    Default,
    /// <summary>编码队列顶栏。</summary>
    Toolbar,
    /// <summary>紧凑操作行。</summary>
    Compact
}

/// <summary>语义前景色，由宿主适配主题。</summary>
public enum ExtControlTone
{
    /// <summary>普通文本。</summary>
    Default,
    /// <summary>主要操作。</summary>
    Primary,
    /// <summary>成功或开始。</summary>
    Success,
    /// <summary>提醒或暂停。</summary>
    Warning,
    /// <summary>危险操作或错误。</summary>
    Danger,
    /// <summary>辅助信息或次要说明。</summary>
    Secondary
}

/// <summary>编辑器首选宽度。空间不足时按完整字段换行。</summary>
public enum ExtFieldWidth
{
    /// <summary>独立字段占满剩余宽度，字段组内使用常规宽度。</summary>
    Default,
    /// <summary>短数值或简短选项。</summary>
    Compact,
    /// <summary>较长选项或路径。</summary>
    Wide,
    /// <summary>占用本行剩余宽度。</summary>
    Fill
}

/// <summary>按钮创建选项。</summary>
public sealed class ExtButtonOptions : ExtTextAppearanceOptions
{
    /// <summary>按钮所在位置。</summary>
    public ExtButtonStyle Style { get; set; }
    /// <summary>用途对应的颜色。</summary>
    public ExtControlTone Tone { get; set; }
    /// <summary>鼠标悬停提示。</summary>
    public string? ToolTip { get; set; }
}

/// <summary>可点击的主题按钮。</summary>
public interface IExtButton : IExtControl, IExtTextAppearance
{
    /// <summary>按钮文字。</summary>
    string Text { get; set; }
    /// <summary>创建时选择的样式。</summary>
    ExtButtonStyle Style { get; }
    /// <summary>语义颜色。</summary>
    ExtControlTone Tone { get; set; }
    /// <summary>用户点击。</summary>
    event EventHandler? Click;
}

/// <summary>说明标签的创建选项。</summary>
public sealed class ExtLabelOptions : ExtTextAppearanceOptions
{
    /// <summary>水平方向的文字对齐。默认靠左。</summary>
    public HorizontalAlignment TextAlign { get; set; }
    /// <summary>非空时显示宿主的信息图标和悬浮提示。</summary>
    public string? ToolTip { get; set; }
    /// <summary>语义颜色。</summary>
    public ExtControlTone Tone { get; set; }
}

/// <summary>纯文本说明标签。</summary>
public interface IExtLabel : IExtControl, IExtTextAppearance
{
    /// <summary>文字在可用宽度中靠左、居中或靠右。</summary>
    HorizontalAlignment TextAlign { get => HorizontalAlignment.Left; set => throw new NotSupportedException(); }
    /// <summary>信息图标的提示。设为空可移除图标。</summary>
    string? ToolTip { get => null; set { } }
    /// <summary>显示文本，尖括号按字面显示。</summary>
    string Text { get; set; }
    /// <summary>语义颜色。</summary>
    ExtControlTone Tone { get; set; }
}

/// <summary>文本框创建选项。</summary>
public sealed class ExtTextBoxOptions : ExtTextAppearanceOptions
{
    /// <summary>前缀文字的深色设计值，null 或 Color.Empty 恢复宿主预设。</summary>
    public Color? PrefixForeColor { get; set; }
    /// <summary>单行文本框内常驻的前缀，与输入值和空文本提示独立。使用 PrefixForeColor 改色，间距由宿主管理。</summary>
    public string? PrefixText { get; set; }
    /// <summary>空文本提示。</summary>
    public string? Placeholder { get; set; }
    /// <summary>是否允许多行。</summary>
    public bool Multiline { get; set; }
    /// <summary>是否禁止用户修改。</summary>
    public bool ReadOnly { get; set; }
    /// <summary>多行时首选可见行数，默认 4，范围 1 至 100。</summary>
    public int? PreferredLineCount { get; set; }
}

/// <summary>单行或多行文本框。</summary>
public interface IExtTextBox : IExtEditor, IExtInputAppearance, IExtTextAppearance
{
    /// <summary>文本内容。</summary>
    string Text { get; set; }
    /// <summary>单行模式下显示的前缀。空字符串清除前缀。更改前缀不会改变 Text 或触发 TextChanged。</summary>
    string PrefixText { get => string.Empty; set { } }
    /// <summary>空文本提示。</summary>
    string Placeholder { get; set; }
    /// <summary>是否启用了多行。</summary>
    bool Multiline { get; }
    /// <summary>只读时仍能从代码更新内容。</summary>
    bool ReadOnly { get; set; }
    /// <summary>文本发生变化。</summary>
    event EventHandler? TextChanged;
}

/// <summary>下拉框创建选项。</summary>
public sealed class ExtComboBoxOptions
{
    /// <summary>前缀文字的深色设计值，null 或 Color.Empty 恢复宿主预设。</summary>
    public Color? PrefixForeColor { get; set; }
    /// <summary>允许输入选项外的文本。</summary>
    public bool Editable { get; set; }
    /// <summary>下拉框内常驻的前缀，选中后仍显示。前缀不属于选项，使用 PrefixForeColor 改色，间距由宿主管理。</summary>
    public string? PrefixText { get; set; }
    /// <summary>空文本提示。</summary>
    public string? Placeholder { get; set; }
}

/// <summary>下拉选择或可编辑下拉框。</summary>
public interface IExtComboBox : IExtEditor, IExtInputAppearance
{
    /// <summary>是否允许用户编辑文本。</summary>
    bool Editable { get; }
    /// <summary>精确匹配首项。可编辑时允许自定义值，只读下拉框仅接受列表内的值或空文本。</summary>
    string Text { get; set; }
    /// <summary>选中值和空文本提示前的固定文字。空字符串清除前缀。修改时保留选项、索引和文本，不触发值事件。</summary>
    string PrefixText { get => string.Empty; set { } }
    /// <summary>空文本提示。</summary>
    string Placeholder { get; set; }
    /// <summary>当前选项的只读快照。</summary>
    IReadOnlyList<string> Items { get; }
    /// <summary>选中索引。-1 表示未选中，写入 -1 清空文本。</summary>
    int SelectedIndex { get; set; }
    /// <summary>选中的项，自定义输入或未选中时为 null。</summary>
    string? SelectedItem { get; }
    /// <summary>一次替换全部选项。按原文字重选，保留可编辑文本，仅通知最终变化。</summary>
    void SetItems(IReadOnlyList<string> items);
    /// <summary>显示文本变化。</summary>
    event EventHandler? TextChanged;
    /// <summary>选中索引变化。用户选择的通知可能在下拉列表关闭时到达。</summary>
    event EventHandler? SelectedIndexChanged;
}

/// <summary>复选框的层级。</summary>
public enum ExtCheckBoxStyle
{
    /// <summary>普通参数。</summary>
    Default,
    /// <summary>一组参数的总开关，方框略大。不会自动禁用其他控件。</summary>
    Master
}

/// <summary>复选框创建选项。</summary>
public sealed class ExtCheckBoxOptions : ExtTextAppearanceOptions
{
    /// <summary>第二行说明的文字颜色。</summary>
    public Color? DescriptionForeColor { get; set; }
    /// <summary>普通参数或整组开关。</summary>
    public ExtCheckBoxStyle Style { get; set; }
    /// <summary>初始勾选状态。</summary>
    public bool Checked { get; set; }
    /// <summary>第二行说明。</summary>
    public string? Description { get; set; }
}

/// <summary>主题复选框。</summary>
public interface IExtCheckBox : IExtEditor, IExtTextAppearance
{
    /// <summary>第二行说明的颜色，null 恢复默认。</summary>
    Color? DescriptionForeColor { get => null; set => throw new NotSupportedException(); }
    /// <summary>主文字。</summary>
    string Text { get; set; }
    /// <summary>第二行说明。</summary>
    string? Description { get; set; }
    /// <summary>勾选状态。</summary>
    bool Checked { get; set; }
    /// <summary>勾选状态变化。</summary>
    event EventHandler? CheckedChanged;
}

/// <summary>页面创建选项。</summary>
public sealed class ExtPageOptions
{
    /// <summary>供辅助功能使用的名称。</summary>
    public string? AccessibleName { get; set; }
}

/// <summary>自动映射背景、纵向排列分区的页面。</summary>
public interface IExtPage : IExtBackdropPanel, IExtValueNotificationScope
{
    /// <summary>按页面内容宽度自动排列一组控件，高度按内容计算。使用 CreatePage 的外边距和滚动。</summary>
    void AddLayout(IExtLayout layout) => throw new NotSupportedException();
    /// <summary>在空白页面上用一个布局填满整个客户区，由布局负责留白。不能与 AddSection 或 AddLayout 混用。</summary>
    void SetLayout(IExtLayout layout) => throw new NotSupportedException();
    /// <summary>按添加顺序接管新分区。</summary>
    void AddSection(IExtSection section);
}

/// <summary>分区的底板层级。各档按宿主主题和个性化背景转换。</summary>
public enum ExtSurfaceStyle
{
    /// <summary>透明分区，直接显示页面底板。</summary>
    Transparent,
    /// <summary>标准圆角卡片。</summary>
    Card,
    /// <summary>较淡的圆角底板。</summary>
    Subtle,
    /// <summary>对比更强的圆角底板。</summary>
    Contrast
}

/// <summary>分区标题、提示和可选圆角底板。</summary>
public sealed class ExtSectionOptions
{
    /// <summary>分区标题的信息图标提示。标题和说明都为空时不显示。</summary>
    public string? ToolTip { get; set; }
    /// <summary>默认透明。使用圆角底板时自动增加内边距。</summary>
    public ExtSurfaceStyle Surface { get; set; }
    /// <summary>可选自定义 ARGB 底色，优先于 Surface。以深色主题为基准，参与宿主浅色映射。</summary>
    public Color? SurfaceColor { get; set; }
    /// <summary>分区标题后的补充说明。</summary>
    public string? Description { get; set; }
    /// <summary>分区末尾的帮助文本。</summary>
    public string? Help { get; set; }
}

/// <summary>单个字段的布局和说明。</summary>
public sealed class ExtFieldOptions
{
    /// <summary>非空时在 Caption 旁显示信息图标。没有标题时不显示。</summary>
    public string? ToolTip { get; set; }
    /// <summary>输入框上方的标题。</summary>
    public string? Caption { get; set; }
    /// <summary>字段补充说明。</summary>
    public string? Description { get; set; }
    /// <summary>首选宽度。</summary>
    public ExtFieldWidth Width { get; set; }
}

/// <summary>编辑器与其标题、说明、同行按钮组成一个字段。</summary>
public interface IExtField
{
    /// <summary>关联的编辑器。</summary>
    IExtEditor Editor { get; }
    /// <summary>标题。</summary>
    string? Caption { get; set; }
    /// <summary>说明。</summary>
    string? Description { get; set; }
    /// <summary>本字段的启用状态，不覆盖编辑器自己的选择。</summary>
    bool Enabled { get; set; }
    /// <summary>同时切换标题、编辑器和关联按钮。</summary>
    bool Visible { get; set; }
    /// <summary>添加编辑器左侧按钮，窄窗时移至编辑器下方。</summary>
    void AddLeadingAction(IExtButton button);
    /// <summary>添加编辑器右侧按钮，窄窗时移至编辑器下方。</summary>
    void AddTrailingAction(IExtButton button);
}

/// <summary>自动对齐并按完整字段换行的一组编辑器。</summary>
public interface IExtFieldGroup
{
    /// <summary>禁用整组并保留各字段自身的启用意愿。</summary>
    bool Enabled { get; set; }
    /// <summary>显示或隐藏整组。</summary>
    bool Visible { get; set; }
    /// <summary>用 options.Caption 指定框上方的标题。框内前缀在创建下拉框或单行文本框时用 PrefixText 指定。</summary>
    IExtField AddField(IExtEditor editor, ExtFieldOptions? options = null);
}

/// <summary>包含字段、说明和操作的自适应分区。</summary>
public interface IExtSection : IExtControl, IExtValueNotificationScope
{
    /// <summary>在当前位置嵌入一个横向、纵向或网格布局，高度根据内容自动计算。</summary>
    void AddLayout(IExtLayout layout) => throw new NotSupportedException();
    /// <summary>分区标题。</summary>
    string Title { get; set; }
    /// <summary>分区标题后的补充说明。</summary>
    string? Description { get; set; }
    /// <summary>底部帮助文本。</summary>
    string? Help { get; set; }
    /// <summary>新增独立字段。</summary>
    IExtField AddEditor(IExtEditor editor, ExtFieldOptions? options = null);
    /// <summary>在当前位置新增紧凑字段组。</summary>
    IExtFieldGroup AddFieldGroup();
    /// <summary>在当前位置加入说明。</summary>
    void AddLabel(IExtLabel label);
    /// <summary>加入分区底部的操作行。</summary>
    void AddAction(IExtButton button);
    /// <summary>接管未挂载的自定义控件，横向填充，指定逻辑高度或按首选高度测量。原生控件建议使用实色。</summary>
    void AddCustomControl(Control control, int? preferredHeight = null);
}
