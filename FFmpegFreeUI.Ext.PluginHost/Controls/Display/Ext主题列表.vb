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
    Private 数据 As ExtTableRow() = Array.Empty(Of ExtTableRow)()
    Private 快照 As IReadOnlyList(Of ExtTableRow) = Array.Empty(Of ExtTableRow)()
    Private 索引 As New Dictionary(Of String, Integer)(StringComparer.Ordinal)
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
            If 快照 Is Nothing Then 快照 = Array.AsReadOnly(数据.ToArray())
            Return 快照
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
                For i = 0 To 数据.Length - 1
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

    Private Function 行快照(row As ExtTableRow) As ExtTableRow
        If row Is Nothing OrElse String.IsNullOrWhiteSpace(row.Key) OrElse row.Cells Is Nothing Then
            Throw New ArgumentException("行必须有非空键和单元格集合。", NameOf(row))
        End If
        Dim cells = row.Cells.ToArray()
        If cells.Length <> Columns.Count OrElse Array.Exists(cells, Function(cell) cell Is Nothing) Then
            Throw New ArgumentException("每行的单元格数量必须与列数相符，文字不能为 null。", NameOf(row))
        End If
        Dim tones As IReadOnlyDictionary(Of Integer, ExtControlTone) = Nothing
        If row.CellTones IsNot Nothing Then
            Dim copy As New Dictionary(Of Integer, ExtControlTone)(row.CellTones)
            If copy.Any(Function(p) p.Key < 0 OrElse p.Key >= cells.Length OrElse Not [Enum].IsDefined(p.Value)) Then
                Throw New ArgumentException("单元格列号或语义色无效。", NameOf(row))
            End If
            tones = New System.Collections.ObjectModel.ReadOnlyDictionary(Of Integer, ExtControlTone)(copy)
        End If
        Dim details = row.Details?.ToArray()
        If details IsNot Nothing AndAlso details.Any(Function(d) d Is Nothing OrElse d.Text Is Nothing OrElse
            (d.Tone.HasValue AndAlso Not [Enum].IsDefined(d.Tone.Value))) Then
            Throw New ArgumentException("行说明不能为空引用，且必须使用有效的语义色。", NameOf(row))
        End If
        Return New ExtTableRow(row.Key, Array.AsReadOnly(cells)) With {
            .CellTones = tones, .Details = If(details Is Nothing, Nothing, Array.AsReadOnly(details))
        }
    End Function

    Private Shared Sub 应用行色(item As UltraDetailListView.ListItem, row As ExtTableRow)
        For i = 0 To item.SubItems.Count - 1
            Dim tone As ExtControlTone
            item.SubItems(i).ForeColor = If(row.CellTones IsNot Nothing AndAlso row.CellTones.TryGetValue(i, tone),
                界面主题_v6.获取当前主题前景色(语义色(tone)), Color.Empty)
        Next
        For i = 0 To item.BottomLines.Count - 1
            Dim tone = row.Details(i).Tone
            item.BottomLines(i).ForeColor = If(tone.HasValue, 界面主题_v6.获取当前主题前景色(语义色(tone.Value)), Color.Empty)
        Next
    End Sub

    Private Shared Function 创建行(row As ExtTableRow) As UltraDetailListView.ListItem
        Dim item As New UltraDetailListView.ListItem(row.Cells.Select(Function(t) New UltraDetailListView.ListSubItem(t)).ToArray()) With {.Tag = row}
        If row.Details IsNot Nothing Then
            For Each detail In row.Details
                item.BottomLines.Add(New UltraDetailListView.TextLine(detail.Text))
            Next
        End If
        应用行色(item, row)
        Return item
    End Function

    Friend Sub 刷新文字颜色()
        If 更新中 OrElse 表格 Is Nothing OrElse 表格.IsDisposed Then Return
        Dim changed = False
        For i = 0 To 数据.Length - 1
            If 数据(i).CellTones Is Nothing AndAlso 数据(i).Details Is Nothing Then Continue For
            应用行色(表格.Items(i), 数据(i))
            changed = True
        Next
        If changed Then 表格.RefreshItems()
    End Sub

    Public Function HitTest(location As Point) As ExtTableRow Implements IExtTable.HitTest
        Return TryCast(表格.GetItemAt(location.X, location.Y)?.Tag, ExtTableRow)
    End Function

    Public Sub UpdateRow(row As ExtTableRow) Implements IExtTable.UpdateRow
        Dim copy = 行快照(row)
        Dim index As Integer
        If Not 索引.TryGetValue(copy.Key, index) Then Throw New KeyNotFoundException($"表格中没有键 {copy.Key}。")
        Dim item = 表格.Items(index)
        ' 一次提交文本和附加行。相同结构下保留原有行对象、焦点及选择锚点。
        表格.BeginUpdate()
        Try
            If item.BottomLines.Count <> If(copy.Details?.Count, 0) Then
                Dim replacement = 创建行(copy)
                replacement.Selected = item.Selected
                表格.Items(index) = replacement
            Else
                item.Tag = copy
                For i = 0 To copy.Cells.Count - 1
                    item.SubItems(i).Text = copy.Cells(i)
                Next
                For i = 0 To item.BottomLines.Count - 1
                    item.BottomLines(i).Text = copy.Details(i).Text
                Next
                应用行色(item, copy)
            End If
            数据(index) = copy
            快照 = Nothing
        Finally
            表格.EndUpdate()
        End Try
    End Sub

    Public Sub SetRows(rows As IReadOnlyList(Of ExtTableRow)) Implements IExtTable.SetRows
        ArgumentNullException.ThrowIfNull(rows)
        Dim keys As New Dictionary(Of String, Integer)(StringComparer.Ordinal)
        Dim copy = rows.Select(AddressOf 行快照).ToArray()
        For i = 0 To copy.Length - 1
            If Not keys.TryAdd(copy(i).Key, i) Then Throw New ArgumentException("每行必须有唯一的键。", NameOf(rows))
        Next

        Dim keep = 选择.ToHashSet(StringComparer.Ordinal)
        更新中 = True
        表格.BeginUpdate()
        Try
            数据 = copy
            快照 = Nothing
            索引 = keys
            表格.Items.Clear()
            For Each row In 数据
                Dim item = 创建行(row)
                item.Selected = keep.Contains(row.Key)
                表格.Items.Add(item)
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
