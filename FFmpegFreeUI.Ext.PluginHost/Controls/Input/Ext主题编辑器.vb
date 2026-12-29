Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

Friend MustInherit Class Ext主题编辑器
    Inherits Ext可静默控件
    Implements IExtEditor

    Protected Const 前缀间距 As Integer = 10

    Protected Sub New(view As Control, Optional points As Single = 10)
        MyBase.New(view, points)
    End Sub

    Friend Overridable Function 首选高度() As Integer
        Return Math.Max(像素(Control, 32), 文字尺寸(Control, "输入").Height + 像素(Control, 10))
    End Function

    ' 前缀由 LakeUI 在框内独立绘制。给实际输入和下拉箭头保留原来的空间。
    Friend Overridable Function 最小输入宽度() As Integer
        Dim width = 像素(Control, 100)
        Dim prefix As String = Nothing
        If TypeOf Control Is ModernComboBox Then
            prefix = DirectCast(Control, ModernComboBox).PrefixText
        ElseIf TypeOf Control Is ModernTextBox Then
            Dim box = DirectCast(Control, ModernTextBox)
            If Not box.MultiLine Then prefix = box.PrefixText
        End If
        If String.IsNullOrEmpty(prefix) Then Return width
        Return width + 文字尺寸(Control, prefix).Width + 像素(Control, 前缀间距)
    End Function

    Friend Overrides Sub 尺寸更新()
        If Control.Parent Is Nothing Then Control.Width = Math.Max(像素(Control, 220), 最小输入宽度())
        If Control.Dock <> DockStyle.Left AndAlso Not TypeOf 查找(Control.Parent) Is Ext主题布局 Then Control.Height = 首选高度()
        请求排版()
    End Sub

    Protected Sub 前缀更新()
        If Control.Parent Is Nothing Then
            尺寸更新()
        Else
            请求排版()
        End If
    End Sub
End Class

' 文本框和下拉框共享前缀配色。前缀不属于输入值。
Friend MustInherit Class Ext主题输入框
    Inherits Ext主题编辑器
    Implements IExtInputAppearance

    Protected Sub New(view As Control, prefix As Color?)
        MyBase.New(view)
        If prefix.HasValue Then PrefixForeColor = prefix
    End Sub

    Public Property PrefixForeColor As Color? Implements IExtInputAppearance.PrefixForeColor
        Get
            Return 界面主题_v6.读取插件自定义色(Control, NameOf(ModernTextBox.PrefixForeColor))
        End Get
        Set(value As Color?)
            界面主题_v6.设置插件自定义色(Control, NameOf(ModernTextBox.PrefixForeColor), value)
        End Set
    End Property
End Class

Friend NotInheritable Class Ext主题文本框
    Inherits Ext主题输入框
    Implements IExtTextBox

    Public Property ForeColor As Color? Implements IExtTextAppearance.ForeColor
        Get
            Return 文字颜色
        End Get
        Set(value As Color?)
            文字颜色 = value
        End Set
    End Property

    Public Property FontSizeInPoints As Single? Implements IExtTextAppearance.FontSizeInPoints
        Get
            Return 设定字号
        End Get
        Set(value As Single?)
            设定字号 = value
        End Set
    End Property

    Private ReadOnly 输入 As ModernTextBox
    Private ReadOnly 行数 As Integer
    Private 已确认文本 As String

    Public Sub New(options As ExtTextBoxOptions)
        MyBase.New(New ModernTextBox With {
            .MultiLine = options.Multiline, .ReadOnly = options.ReadOnly, .WordWrap = options.Multiline,
            .PrefixText = If(options.PrefixText, ""), .PrefixForeColor = Color.MediumPurple, .PrefixGap = 前缀间距,
            .BackColor = Color.Transparent, .BackColor1 = 表面(40), .BorderRadius = 10,
            .BorderColor = Color.Transparent, .BorderColorFocus = 表面(80), .CaretColor = Color.Gainsboro,
            .Padding = New Padding(10, If(options.Multiline, 8, 0), 10, If(options.Multiline, 8, 0)),
            .ScrollBarColor = 表面(40), .ScrollBarHoverColor = 表面(120), .ScrollBarTrackColor = 表面(20),
            .SelectionColor = 表面(40), .WaterText = If(options.Placeholder, ""), .WaterTextForeColor = 提示色
        }, options.PrefixForeColor)
        输入 = DirectCast(Control, ModernTextBox)
        行数 = options.PreferredLineCount.GetValueOrDefault(4)
        确认当前值()
        AddHandler 输入.TextChanged, Sub() 文本变化()
        尺寸更新()
    End Sub

    Friend Overrides Function 首选高度() As Integer
        If Not Multiline Then Return MyBase.首选高度()
        ' ModernTextBox 分别取整每行的行高和两侧内边距。文本的字形高度不等于行高。
        Dim padding = 输入.DeviceLayout.Padding
        Dim border = 像素(Control, 输入.BorderSize)
        Return Math.Max(MyBase.首选高度(), 像素(Control, 输入.LineHeight) * 行数 +
                        Math.Max(padding.Top, border) + Math.Max(padding.Bottom, border))
    End Function

    Protected Friend Overrides Sub 确认当前值()
        已确认文本 = 输入.Text
    End Sub

    Private Sub 文本变化()
        If 已确认文本 = 输入.Text Then Return
        确认当前值()
        If Not 静默 Then RaiseEvent TextChanged(Me, EventArgs.Empty)
    End Sub

    Public Property Text As String Implements IExtTextBox.Text
        Get
            Return 输入.Text
        End Get
        Set(value As String)
            输入.Text = If(value, "")
            If 静默 Then 确认当前值()
        End Set
    End Property

    Public Property PrefixText As String Implements IExtTextBox.PrefixText
        Get
            Return 输入.PrefixText
        End Get
        Set(value As String)
            value = If(value, "")
            If 输入.PrefixText = value Then Return
            输入.PrefixText = value
            If Not Multiline Then 前缀更新()
        End Set
    End Property

    Public Property Placeholder As String Implements IExtTextBox.Placeholder
        Get
            Return 输入.WaterText
        End Get
        Set(value As String)
            输入.WaterText = If(value, "")
        End Set
    End Property

    Public ReadOnly Property Multiline As Boolean Implements IExtTextBox.Multiline
        Get
            Return 输入.MultiLine
        End Get
    End Property

    Public Property [ReadOnly] As Boolean Implements IExtTextBox.ReadOnly
        Get
            Return 输入.ReadOnly
        End Get
        Set(value As Boolean)
            输入.ReadOnly = value
        End Set
    End Property
    Public Event TextChanged As EventHandler Implements IExtTextBox.TextChanged
End Class

Friend Class Ext主题下拉框
    Inherits Ext主题输入框
    Implements IExtComboBox

    Protected ReadOnly 下拉 As ModernComboBox
    Private 列表 As IReadOnlyList(Of String)
    Private 批量更新 As Boolean
    Private 已确认文本 As String = ""
    Private 已确认索引 As Integer = -1

    Public Sub New(items As IReadOnlyList(Of String), options As ExtComboBoxOptions)
        Me.New(New ModernComboBox(), options)
        SetItems(items)
    End Sub

    Private Shared Function 应用下拉样式(view As ModernComboBox, options As ExtComboBoxOptions) As ModernComboBox
        With view
            .Editable = options.Editable
            .BackColor = Color.Transparent
            .BackColor1 = 表面(40)
            .PrefixText = If(options.PrefixText, "")
            .PrefixForeColor = Color.Orange
            .PrefixGap = 前缀间距
            .BorderRadius = 10
            .BorderSize = 0
            .Padding = New Padding(10, 0, 10, 0)
            .DropDownBackdropBlurPasses = 2
            .DropDownBackdropBlurRadius = 30
            .DropDownBackdropMode = PopupBackdropMode.Auto
            .DropDownHoverColor = 表面(20)
            .DropDownMode = ModernComboBox.DropDownDisplayMode.Overlay
            .DropDownPadding = New Padding(10)
            .DropDownSelectedColor = 表面(40)
            .DropDownSelectedForeColor = Color.White
            .HoverBackColor1 = 表面(60)
            .SelectionColor = 表面(40)
            .WaterText = If(options.Placeholder, "")
            .WaterTextForeColor = 提示色
        End With
        Return view
    End Function

    Protected Sub New(view As ModernComboBox, options As ExtComboBoxOptions)
        MyBase.New(应用下拉样式(view, options), options.PrefixForeColor)
        下拉 = DirectCast(Control, ModernComboBox)
        AddHandler 下拉.TextChanged, Sub() 文本变化()
        AddHandler 下拉.SelectedIndexChanged, Sub() 选择变化()
        尺寸更新()
    End Sub

    Protected Overridable Function 可接受(index As Integer) As Boolean
        Return True
    End Function

    Private 上次有效索引 As Integer = -1

    Private Function 应忽略选项() As Boolean
        If 批量更新 Then Return True
        If 可接受(下拉.SelectedIndex) Then
            上次有效索引 = 下拉.SelectedIndex
            Return False
        End If
        ' LakeUI 在关闭弹层之前先发送文本事件。拦下不可选项并在这次调用内恢复，避免把临时值交给插件。
        批量更新 = True
        Try
            下拉.SelectedIndex = 上次有效索引
        Finally
            批量更新 = False
        End Try
        Return True
    End Function

    ' TextChanged 先到，SelectedIndexChanged 可能在动画结束后才到。单独记录两条通道。
    Private Sub 文本变化()
        If 应忽略选项() OrElse 已确认文本 = 下拉.Text Then Return
        已确认文本 = 下拉.Text
        If Not 静默 Then RaiseEvent TextChanged(Me, EventArgs.Empty)
        ' 用户选择后显示值已确定。业务值无需等候弹层关闭，索引仍按 LakeUI 原时机通知。
        选项已确认()
    End Sub

    Private Sub 选择变化()
        If 应忽略选项() Then Return
        If 已确认索引 <> 下拉.SelectedIndex Then
            已确认索引 = 下拉.SelectedIndex
            If Not 静默 Then RaiseEvent SelectedIndexChanged(Me, EventArgs.Empty)
        End If
        选项已确认()
    End Sub

    Protected Overridable Sub 选项已确认()
    End Sub

    Protected Friend Overrides Sub 确认当前值()
        已确认文本 = 下拉.Text
        已确认索引 = 下拉.SelectedIndex
    End Sub

    Public Overridable Sub SetItems(items As IReadOnlyList(Of String)) Implements IExtComboBox.SetItems
        ArgumentNullException.ThrowIfNull(items)
        Dim copy = items.ToArray()
        If copy.Any(Function(item) item Is Nothing) Then Throw New ArgumentException("选项不能为 null。", NameOf(items))
        Dim previous = 下拉.Text
        Dim selected = 下拉.SelectedIndex >= 0
        替换列表(copy, Sub()
                         If selected OrElse previous.Length > 0 Then
                             If Editable OrElse Array.IndexOf(copy, previous) >= 0 Then 下拉.Text = previous
                         End If
                     End Sub)
    End Sub

    Protected Sub 替换列表(copy As String(), restore As Action)
        批量更新 = True
        Try
            列表 = Array.AsReadOnly(copy)
            下拉.Items.Clear()
            下拉.Items.AddRange(copy)
            restore()
            上次有效索引 = 下拉.SelectedIndex
        Finally
            批量更新 = False
        End Try
        If 静默 Then
            确认当前值()
        Else
            文本变化()
            选择变化()
        End If
    End Sub

    Public ReadOnly Property Items As IReadOnlyList(Of String) Implements IExtComboBox.Items
        Get
            Return 列表
        End Get
    End Property

    Public ReadOnly Property Editable As Boolean Implements IExtComboBox.Editable
        Get
            Return 下拉.Editable
        End Get
    End Property

    Public Property Text As String Implements IExtComboBox.Text
        Get
            Return 下拉.Text
        End Get
        Set(value As String)
            value = If(value, "")
            If Not Editable AndAlso value.Length > 0 Then
                Dim index = 下拉.Items.IndexOf(value)
                If index < 0 Then Throw New ArgumentException("不可编辑的下拉框只接受已有选项。", NameOf(value))
                If Not 可接受(index) Then Throw New ArgumentException("无法选择分组标题或已禁用的选项。", NameOf(value))
            End If
            下拉.Text = value
            If 静默 Then 确认当前值()
        End Set
    End Property

    Public Property PrefixText As String Implements IExtComboBox.PrefixText
        Get
            Return 下拉.PrefixText
        End Get
        Set(value As String)
            value = If(value, "")
            If 下拉.PrefixText = value Then Return
            下拉.PrefixText = value
            前缀更新()
        End Set
    End Property

    Public Property Placeholder As String Implements IExtComboBox.Placeholder
        Get
            Return 下拉.WaterText
        End Get
        Set(value As String)
            下拉.WaterText = If(value, "")
        End Set
    End Property

    Public Property SelectedIndex As Integer Implements IExtComboBox.SelectedIndex
        Get
            Return 下拉.SelectedIndex
        End Get
        Set(value As Integer)
            If value < -1 OrElse value >= 列表.Count Then Throw New ArgumentOutOfRangeException(NameOf(value))
            If Not 可接受(value) Then Throw New ArgumentException("无法选择分组标题或已禁用的选项。", NameOf(value))
            下拉.SelectedIndex = value
            If 静默 Then 确认当前值()
        End Set
    End Property

    Public ReadOnly Property SelectedItem As String Implements IExtComboBox.SelectedItem
        Get
            Return 下拉.SelectedItem
        End Get
    End Property
    Public Event TextChanged As EventHandler Implements IExtComboBox.TextChanged
    Public Event SelectedIndexChanged As EventHandler Implements IExtComboBox.SelectedIndexChanged
End Class

Friend MustInherit Class Ext主题文字编辑器
    Inherits Ext主题编辑器
    Implements IExtTextAppearance

    Protected Sub New(view As Control, Optional points As Single = 10)
        MyBase.New(view, points)
    End Sub

    Public Property ForeColor As Color? Implements IExtTextAppearance.ForeColor
        Get
            Return 文字颜色
        End Get
        Set(value As Color?)
            文字颜色 = value
        End Set
    End Property

    Public Property FontSizeInPoints As Single? Implements IExtTextAppearance.FontSizeInPoints
        Get
            Return 设定字号
        End Get
        Set(value As Single?)
            设定字号 = value
        End Set
    End Property
End Class

Friend NotInheritable Class Ext主题复选框
    Inherits Ext主题文字编辑器
    Implements IExtCheckBox

    Public Property DescriptionForeColor As Color? Implements IExtCheckBox.DescriptionForeColor
        Get
            Return 界面主题_v6.读取插件自定义色(Control, NameOf(ModernCheckBox.SubTextForeColor))
        End Get
        Set(value As Color?)
            界面主题_v6.设置插件自定义色(Control, NameOf(ModernCheckBox.SubTextForeColor), value)
        End Set
    End Property

    Private ReadOnly 勾选 As ModernCheckBox
    Private 已确认状态 As Boolean
    Public Sub New(text As String, options As ExtCheckBoxOptions)
        MyBase.New(New ModernCheckBox With {
            .BackColor = Color.Transparent, .BoxBorderRadius = 5, .BoxBorderSize = 0,
            .BoxCheckedBackColor = Color.OliveDrab, .BoxUncheckedBackColor = 表面(If(options.Style = ExtCheckBoxStyle.Master, 60, 40)),
            .BoxInnerPadding = 6, .BoxSize = If(options.Style = ExtCheckBoxStyle.Master, 24, 22), .BoxTextSpacing = 10, .CheckMarkWidth = 3.0F,
            .Text = If(text, ""), .Checked = options.Checked, .SubText = If(options.Description, "")
        })
        勾选 = DirectCast(Control, ModernCheckBox)
        If options.DescriptionForeColor.HasValue Then DescriptionForeColor = options.DescriptionForeColor
        确认当前值()
        AddHandler 勾选.CheckedChanged, Sub() 值变化()
        尺寸更新()
    End Sub

    Protected Friend Overrides Sub 确认当前值()
        已确认状态 = 勾选.Checked
    End Sub

    Private Sub 值变化()
        If 已确认状态 = 勾选.Checked Then Return
        确认当前值()
        If Not 静默 Then RaiseEvent CheckedChanged(Me, EventArgs.Empty)
    End Sub

    Friend Overrides Function 首选高度() As Integer
        If String.IsNullOrEmpty(Description) Then Return MyBase.首选高度()
        Return Math.Max(像素(Control, 46), 2 * 文字尺寸(Control, "输入").Height + 像素(Control, 8))
    End Function

    Public Property Text As String Implements IExtCheckBox.Text
        Get
            Return 勾选.Text
        End Get
        Set(value As String)
            勾选.Text = If(value, "")
            请求排版()
        End Set
    End Property

    Public Property Description As String Implements IExtCheckBox.Description
        Get
            Return 勾选.SubText
        End Get
        Set(value As String)
            勾选.SubText = If(value, "")
            尺寸更新()
        End Set
    End Property

    Public Property Checked As Boolean Implements IExtCheckBox.Checked
        Get
            Return 勾选.Checked
        End Get
        Set(value As Boolean)
            勾选.Checked = value
            If 静默 Then 确认当前值()
        End Set
    End Property
    Public Event CheckedChanged As EventHandler Implements IExtCheckBox.CheckedChanged
End Class
