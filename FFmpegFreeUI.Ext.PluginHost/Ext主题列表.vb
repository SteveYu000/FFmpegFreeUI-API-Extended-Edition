Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

Friend NotInheritable Class Ext主题列表
    Inherits Ext主题编辑器
    Implements IExtListBox

    Private ReadOnly 列表 As ModernListBox
    Private ReadOnly 高度 As Integer
    Private 数据 As IReadOnlyList(Of String)
    Private 更新中 As Boolean

    Public Sub New(items As IReadOnlyList(Of String), height As Integer)
        MyBase.New(New ModernListBox With {
            .BackColor1 = 表面(40), .BorderRadius = 10, .BorderSize = 0, .MultiSelect = False,
            .ItemHoverColor = 表面(20), .ItemSelectedColor = 表面(40), .ItemPaddingLeft = 10,
            .ScrollBarColor = 表面(40), .ScrollBarHoverColor = 表面(120), .ScrollBarTrackColor = 表面(20),
            .SelectionRectFillColor = 表面(40), .SelectionRectBorderColor = 表面(80)
        })
        列表 = DirectCast(Control, ModernListBox)
        高度 = height
        SetItems(items)
        AddHandler 列表.SelectedIndexChanged, Sub()
                                              If Not 更新中 AndAlso Not 静默 Then RaiseEvent SelectedIndexChanged(Me, EventArgs.Empty)
                                          End Sub
        尺寸更新()
    End Sub

    Friend Overrides Function 首选高度() As Integer
        Return Math.Max(MyBase.首选高度(), 像素(Control, 高度))
    End Function

    Public ReadOnly Property Items As IReadOnlyList(Of String) Implements IExtListBox.Items
        Get
            Return 数据
        End Get
    End Property

    Public Property SelectedIndex As Integer Implements IExtListBox.SelectedIndex
        Get
            Return 列表.SelectedIndex
        End Get
        Set(value As Integer)
            If value < -1 OrElse value >= 数据.Count Then Throw New ArgumentOutOfRangeException(NameOf(value))
            列表.SelectedIndex = value
        End Set
    End Property

    Public ReadOnly Property SelectedItem As String Implements IExtListBox.SelectedItem
        Get
            Return 列表.SelectedItem
        End Get
    End Property

    Public Sub SetItems(items As IReadOnlyList(Of String)) Implements IExtListBox.SetItems
        ArgumentNullException.ThrowIfNull(items)
        Dim copy = items.ToArray()
        If Array.Exists(copy, Function(s) s Is Nothing) Then Throw New ArgumentException("列表项不能为 null。", NameOf(items))
        Dim oldIndex = SelectedIndex
        Dim oldItem = SelectedItem
        更新中 = True
        Try
            数据 = Array.AsReadOnly(copy)
            列表.Items.Clear()
            列表.Items.AddRange(copy)
            列表.SelectedIndex = If(oldIndex < 0, -1, Array.IndexOf(copy, oldItem))
        Finally
            更新中 = False
        End Try
        If oldIndex <> SelectedIndex AndAlso Not 静默 Then RaiseEvent SelectedIndexChanged(Me, EventArgs.Empty)
    End Sub

    Public Event SelectedIndexChanged As EventHandler Implements IExtListBox.SelectedIndexChanged
End Class

Friend NotInheritable Class Ext主题表格
    Inherits Ext主题编辑器
    Implements IExtTable

    Private ReadOnly 表格 As UltraDetailListView
    Private ReadOnly 高度 As Integer
    Private ReadOnly 填充列 As Integer
    Private 数据 As IReadOnlyList(Of ExtTableRow) = Array.Empty(Of ExtTableRow)()
    Private 选择 As IReadOnlyList(Of String) = Array.Empty(Of String)()
    Private 更新中 As Boolean
    Private 调整中 As Boolean

    Public Sub New(columns As ExtTableColumn(), options As ExtTableOptions)
        MyBase.New(New UltraDetailListView With {
            .BackgroundColor = If(options.Style = ExtTableStyle.Flat, Color.Transparent, 表面(40)),
            .BorderRadius = If(options.Style = ExtTableStyle.Flat, 0, 10), .BorderSize = 0,
            .HeaderBackColor = Color.Transparent, .HeaderHeight = 40, .HeaderForeColor = 界面配色_v6.次要文本色,
            .HeaderBorderColor = 表面(40), .HeaderBorderWidth = 2, .Padding = New Padding(10, 0, 10, 10),
            .ItemSelectedBackColor = 表面(40), .ItemCornerRadius = 10, .ItemPadding = New Padding(10, 5, 5, 5),
            .ScrollBarThumbColor = 表面(40), .ScrollBarThumbHoverColor = 表面(120), .ScrollBarTrackColor = 表面(20),
            .SelectionRectFillColor = 表面(40), .SelectionRectBorderColor = 表面(80), .MultiSelect = options.MultiSelect
        })
        表格 = DirectCast(Control, UltraDetailListView)
        高度 = options.Height
        Me.Columns = Array.AsReadOnly(columns)
        填充列 = Array.FindIndex(columns, Function(c) c.Fill)
        For Each column In columns
            表格.Columns.Add(New UltraDetailListView.ListColumn(column.Title, 像素(Control, column.Width)))
        Next
        AddHandler 表格.SelectedIndexChanged, Sub() 更新选择()
        AddHandler 表格.ItemDoubleClick, Sub(sender, e)
                                         If Not 静默 AndAlso e.Item IsNot Nothing Then RaiseEvent RowDoubleClick(Me, New ExtTableRowEventArgs(DirectCast(e.Item.Tag, ExtTableRow), e.ColumnIndex))
                                     End Sub
        AddHandler 表格.SizeChanged, Sub() 调整列宽(False)
        尺寸更新()
    End Sub

    Friend Overrides Function 首选高度() As Integer
        Return Math.Max(像素(Control, 80), 像素(Control, 高度))
    End Function

    Friend Overrides Sub 尺寸更新()
        MyBase.尺寸更新()
        调整列宽(True)
    End Sub

    ' LakeUI 的列宽是设备像素。只在缩放变化时重算固定列，调整窗口大小时保留用户拖动的宽度。
    Friend Sub 调整列宽(reset As Boolean)
        If 调整中 OrElse 表格 Is Nothing OrElse 表格.IsDisposed Then Return
        调整中 = True
        Try
            Dim space = 表格.DeviceLayout.Width - 表格.DeviceLayout.Padding.Horizontal - 像素(Control, 表格.ScrollBarWidth)
            For i = 0 To Columns.Count - 1
                If i = 填充列 Then Continue For
                If reset Then 表格.Columns(i).Width = 像素(Control, Columns(i).Width)
                space -= 表格.Columns(i).Width
            Next
            If 填充列 >= 0 Then 表格.Columns(填充列).Width = Math.Max(像素(Control, Columns(填充列).Width), space)
        Finally
            调整中 = False
        End Try
    End Sub

    Public ReadOnly Property Columns As IReadOnlyList(Of ExtTableColumn) Implements IExtTable.Columns

    Public ReadOnly Property Rows As IReadOnlyList(Of ExtTableRow) Implements IExtTable.Rows
        Get
            Return 数据
        End Get
    End Property

    Public Property SelectedKeys As IReadOnlyList(Of String) Implements IExtTable.SelectedKeys
        Get
            Return 选择
        End Get
        Set(value As IReadOnlyList(Of String))
            ArgumentNullException.ThrowIfNull(value)
            Dim keys = value.ToHashSet(StringComparer.Ordinal)
            If (Not 表格.MultiSelect AndAlso keys.Count > 1) OrElse Not keys.IsSubsetOf(数据.Select(Function(r) r.Key)) Then
                Throw New ArgumentException("选中键不存在或超出单选限制。", NameOf(value))
            End If
            If keys.SetEquals(选择) Then Return
            表格.BeginUpdate()
            Try
                For i = 0 To 数据.Count - 1
                    表格.Items(i).Selected = keys.Contains(数据(i).Key)
                Next
            Finally
                表格.EndUpdate()
            End Try
        End Set
    End Property

    Private Sub 更新选择()
        If 更新中 Then Return
        Dim result = 表格.SelectedItems.Select(Function(item) DirectCast(item.Tag, ExtTableRow).Key).ToArray()
        Dim changed = Not 选择.SequenceEqual(result, StringComparer.Ordinal)
        选择 = Array.AsReadOnly(result)
        If changed AndAlso Not 静默 Then RaiseEvent SelectionChanged(Me, EventArgs.Empty)
    End Sub

    Public Sub SetRows(rows As IReadOnlyList(Of ExtTableRow)) Implements IExtTable.SetRows
        ArgumentNullException.ThrowIfNull(rows)
        Dim keys As New HashSet(Of String)(StringComparer.Ordinal)
        Dim copy As New List(Of ExtTableRow)(rows.Count)
        For Each row In rows
            If row Is Nothing OrElse String.IsNullOrWhiteSpace(row.Key) OrElse Not keys.Add(row.Key) OrElse row.Cells Is Nothing Then
                Throw New ArgumentException("行必须有唯一且非空的键和单元格集合。", NameOf(rows))
            End If
            Dim cells = row.Cells.ToArray()
            If cells.Length <> Columns.Count OrElse Array.Exists(cells, Function(cell) cell Is Nothing) Then
                Throw New ArgumentException("每行的单元格数量必须与列数相符，文字不能为 null。", NameOf(rows))
            End If
            copy.Add(New ExtTableRow(row.Key, Array.AsReadOnly(cells)))
        Next

        Dim keep = 选择.ToHashSet(StringComparer.Ordinal)
        更新中 = True
        表格.BeginUpdate()
        Try
            数据 = copy.AsReadOnly()
            表格.Items.Clear()
            For Each row In 数据
                Dim cells = row.Cells.Select(Function(s) New UltraDetailListView.ListSubItem(s)).ToArray()
                表格.Items.Add(New UltraDetailListView.ListItem(cells) With {.Tag = row, .Selected = keep.Contains(row.Key)})
            Next
        Finally
            表格.EndUpdate()
            更新中 = False
        End Try
        更新选择()
    End Sub

    Public Event SelectionChanged As EventHandler Implements IExtTable.SelectionChanged
    Public Event RowDoubleClick As EventHandler(Of ExtTableRowEventArgs) Implements IExtTable.RowDoubleClick
End Class
