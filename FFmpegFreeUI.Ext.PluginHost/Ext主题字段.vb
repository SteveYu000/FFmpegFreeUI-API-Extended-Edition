Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk

Friend NotInheritable Class Ext主题字段组
    Implements IExtFieldGroup

    Private ReadOnly 分区 As Ext主题分区
    Private ReadOnly 多列 As Boolean
    Private ReadOnly 字段 As New List(Of Ext主题字段)
    Private 可见 As Boolean = True
    Private 可用 As Boolean = True

    Public Sub New(section As Ext主题分区, grouped As Boolean)
        分区 = section
        多列 = grouped
    End Sub

    Public Property Visible As Boolean Implements IExtFieldGroup.Visible
        Get
            Return 可见
        End Get
        Set(value As Boolean)
            If 可见 = value Then Return
            可见 = value
            更新状态()
        End Set
    End Property

    Public Property Enabled As Boolean Implements IExtFieldGroup.Enabled
        Get
            Return 可用
        End Get
        Set(value As Boolean)
            If 可用 = value Then Return
            可用 = value
            更新状态()
        End Set
    End Property

    Private Sub 更新状态()
        For Each item In 字段
            item.更新状态()
        Next
        分区.排版()
    End Sub

    Public Function AddField(editor As IExtEditor, Optional options As ExtFieldOptions = Nothing) As IExtField Implements IExtFieldGroup.AddField
        Dim item As New Ext主题字段(分区, Me, Ext主题控件.取新控件(Of Ext主题编辑器)(editor), If(options, New ExtFieldOptions()))
        字段.Add(item)
        分区.排版()
        Return item
    End Function

    ' 同行标题共用最高行，换行时整组标题、输入与操作一起移动。
    Friend Function 排列(y As Integer, width As Integer) As Integer
        If Not 可见 Then Return y
        Dim gap = Ext主题控件.像素(分区.Control, 10)
        Dim x = 0
        Dim row As New List(Of (Item As Ext主题字段, Left As Integer, Width As Integer))
        For Each item In 字段
            If Not item.参与布局 Then Continue For
            Dim preferred = item.首选宽度(多列)
            If x > 0 AndAlso x + Math.Min(preferred, width) > width Then
                y = 放置一行(row, 分区.起点(y), gap)
                row.Clear()
                x = 0
            End If
            Dim w = If(item.填充(多列), width - x, Math.Min(width, preferred))
            row.Add((item, x + 分区.内距, Math.Max(1, w)))
            x += w + gap
        Next
        If row.Count > 0 Then y = 放置一行(row, 分区.起点(y), gap)
        Return y
    End Function

    Private Shared Function 放置一行(row As List(Of (Item As Ext主题字段, Left As Integer, Width As Integer)), top As Integer, gap As Integer) As Integer
        Dim header = 0
        For i = 0 To row.Count - 1
            Dim cell = row(i)
            header = Math.Max(header, cell.Item.测量标题(cell.Width + If(i < row.Count - 1, gap, 0)))
        Next
        Dim bottom = top
        For i = 0 To row.Count - 1
            Dim cell = row(i)
            bottom = Math.Max(bottom, cell.Item.排列(cell.Left, top, cell.Width, header, If(i < row.Count - 1, gap, 0), gap))
        Next
        Return bottom
    End Function
End Class

Friend NotInheritable Class Ext主题字段
    Implements IExtField

    Private ReadOnly 分区 As Ext主题分区
    Private ReadOnly 组 As Ext主题字段组
    Private ReadOnly 输入 As Ext主题编辑器
    Private ReadOnly 宽度 As ExtFieldWidth
    Private ReadOnly 提示 As String
    Private 标题 As Ext主题标签
    Private 说明 As Ext主题标签
    Private ReadOnly 前置 As New List(Of Ext主题按钮)
    Private ReadOnly 后置 As New List(Of Ext主题按钮)
    Private 可见 As Boolean = True
    Private 可用 As Boolean = True

    Public Sub New(section As Ext主题分区, group As Ext主题字段组, editor As Ext主题编辑器, options As ExtFieldOptions)
        分区 = section
        组 = group
        输入 = editor
        宽度 = options.Width
        提示 = options.ToolTip
        设置文字(标题, options.Caption, 提示)
        设置文字(说明, options.Description)
        分区.接管(输入)
        AddHandler 输入.需排版, AddressOf 更新状态
        更新状态()
    End Sub

    ' 每个 LakeUI 标签都可能持有独立渲染表面，不为空白标题或说明预建窗口。
    Private Sub 设置文字(ByRef label As Ext主题标签, value As String, Optional toolTip As String = Nothing)
        If label Is Nothing Then
            If String.IsNullOrEmpty(value) Then Return
            label = 分区.新说明()
            If Not String.IsNullOrEmpty(toolTip) Then label.ToolTip = toolTip
        End If
        label.Text = value
    End Sub

    Public ReadOnly Property Editor As IExtEditor Implements IExtField.Editor
        Get
            Return 输入
        End Get
    End Property

    Public Property Caption As String Implements IExtField.Caption
        Get
            Return If(标题?.Text, "")
        End Get
        Set(value As String)
            设置文字(标题, value, 提示)
            更新状态()
        End Set
    End Property

    Public Property Description As String Implements IExtField.Description
        Get
            Return If(说明?.Text, "")
        End Get
        Set(value As String)
            设置文字(说明, value)
            更新状态()
        End Set
    End Property

    Public Property Enabled As Boolean Implements IExtField.Enabled
        Get
            Return 可用
        End Get
        Set(value As Boolean)
            可用 = value
            更新状态()
        End Set
    End Property

    Public Property Visible As Boolean Implements IExtField.Visible
        Get
            Return 可见
        End Get
        Set(value As Boolean)
            可见 = value
            更新状态()
            分区.排版()
        End Set
    End Property

    Friend ReadOnly Property 参与布局 As Boolean
        Get
            Return 可见 AndAlso 组.Visible AndAlso 输入.Visible
        End Get
    End Property

    Friend Sub 更新状态()
        Dim active = 可用 AndAlso 组.Enabled
        Dim shown = 参与布局
        标题?.应用字段状态(active, shown AndAlso Caption.Length > 0)
        说明?.应用字段状态(active, shown AndAlso Description.Length > 0)
        输入.应用字段状态(active, 可见 AndAlso 组.Visible)
        For Each button In 前置.Concat(后置)
            button.应用字段状态(active, shown)
        Next
    End Sub

    Public Sub AddLeadingAction(button As IExtButton) Implements IExtField.AddLeadingAction
        添加按钮(button, 前置)
    End Sub

    Public Sub AddTrailingAction(button As IExtButton) Implements IExtField.AddTrailingAction
        添加按钮(button, 后置)
    End Sub

    Private Sub 添加按钮(button As IExtButton, items As List(Of Ext主题按钮))
        Dim item = Ext主题控件.取新控件(Of Ext主题按钮)(button)
        items.Add(item)
        分区.接管(item)
        更新状态()
        分区.排版()
    End Sub

    Friend Function 填充(grouped As Boolean) As Boolean
        Return 宽度 = ExtFieldWidth.Fill OrElse (Not grouped AndAlso 宽度 = ExtFieldWidth.Default)
    End Function

    Friend Function 首选宽度(grouped As Boolean) As Integer
        Dim units = If(宽度 = ExtFieldWidth.Wide, 350, If(宽度 = ExtFieldWidth.Compact OrElse 填充(grouped), 120, 200))
        Dim desired = Math.Max(Ext主题控件.像素(输入.Control, units), 输入.最小输入宽度())
        Dim check = TryCast(输入, Ext主题复选框)
        If check IsNot Nothing Then
            Dim textWidth = Math.Max(Ext主题控件.文字尺寸(输入.Control, check.Text).Width, Ext主题控件.文字尺寸(输入.Control, check.Description).Width)
            desired = Math.Max(desired, textWidth + Ext主题控件.像素(输入.Control, 40))
        End If
        If Not 填充(grouped) Then desired += 操作宽度(Ext主题控件.像素(输入.Control, 10))
        Return desired
    End Function

    Private Function 操作宽度(gap As Integer) As Integer
        Return 前置.Concat(后置).Where(Function(b) b.Visible).Sum(Function(b) b.首选尺寸().Width + gap)
    End Function

    Friend Function 测量标题(width As Integer) As Integer
        Return If(Caption.Length = 0, 0, Ext主题分区.标签高度(标题.Control, width))
    End Function

    Friend Function 排列(x As Integer, top As Integer, width As Integer, header As Integer, extra As Integer, gap As Integer) As Integer
        If header > 0 Then
            If Caption.Length > 0 Then 标题.Control.SetBounds(x, top, width + extra, header)
            top += header + Ext主题控件.像素(输入.Control, 6)
        End If
        Dim actions = 操作宽度(gap)
        Dim wrapped = actions > 0 AndAlso width - actions < 输入.最小输入宽度()
        Dim left = x
        Dim height = 输入.首选高度()
        If Not wrapped Then
            For Each b In 前置.Concat(后置)
                If b.Visible Then height = Math.Max(height, b.首选尺寸().Height)
            Next
            left = 放置同行按钮(前置, x, top, height, gap)
        End If
        Dim editorWidth = If(wrapped, width, width - actions)
        If TypeOf 输入 Is Ext主题开关 OrElse TypeOf 输入 Is Ext主题进度环 Then editorWidth = Math.Min(editorWidth, 输入.最小输入宽度())
        输入.Control.SetBounds(left, top, editorWidth, height)
        If Not wrapped Then 放置同行按钮(后置, left + editorWidth + gap, top, height, gap)
        Dim bottom = top + height
        If wrapped Then bottom = Ext主题分区.排列按钮(前置.Concat(后置), x, bottom + gap, width, gap)
        If Description.Length > 0 Then
            Dim h = Ext主题分区.标签高度(说明.Control, width)
            bottom += Ext主题控件.像素(输入.Control, 5)
            说明.Control.SetBounds(x, bottom, width, h)
            bottom += h
        End If
        Return bottom
    End Function

    Private Shared Function 放置同行按钮(buttons As List(Of Ext主题按钮), x As Integer, top As Integer, height As Integer, gap As Integer) As Integer
        For Each button In buttons
            If Not button.Visible Then Continue For
            Dim w = button.首选尺寸().Width
            button.Control.SetBounds(x, top, w, height)
            x += w + gap
        Next
        Return x
    End Function
End Class
