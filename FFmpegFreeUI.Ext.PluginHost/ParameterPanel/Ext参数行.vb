Option Strict On
Imports System.Drawing
Imports System.Runtime.CompilerServices
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

' 以原生行作为布局边界。原控件不换父级、不改 Dock 或宽度，只在同一个容器内插入停靠项。
Friend NotInheritable Class Ext参数行
    Private Const 上下 As ExtParameterPosition = ExtParameterPosition.Above Or ExtParameterPosition.Below
    Private Const 左右 As ExtParameterPosition = ExtParameterPosition.Left Or ExtParameterPosition.Right
    Private Shared ReadOnly 目标表 As New ConditionalWeakTable(Of Control, Ext参数行)

    Private ReadOnly 行首 As Control
    Private ReadOnly 行尾 As Control
    Private ReadOnly 页面 As Control
    Private ReadOnly 原生项 As Control()
    Private ReadOnly 插件项 As New List(Of 挂载项)
    Private 上栏 As Control
    Private 下栏 As Control
    Private 排版中 As Boolean

    Private Sub New(first As Control, last As Control)
        行首 = first
        行尾 = last
        页面 = first.Parent
        原生项 = first.Controls.Cast(Of Control).Reverse().ToArray()
    End Sub

    Friend Shared Sub 登记页面(pageId As String, root As Control)
        ' 显式限定一级页面与内嵌标签。排除独立窗口、列表内部、预设三栏和自行等分高度的编辑器。
        Select Case pageId
            Case "presets", "prepare-files", "output", "decoder", "video-encoder", "video-frame",
                 "video-quality", "color", "frame-server", "audio", "trim", "filter-order",
                 "stream-control", "custom-full", "metadata", "chapters", "attachments"
            Case Else
                Return
        End Select
        For Each row As Control In root.Controls
            If Not TypeOf row Is ModernPanel OrElse (row.Dock <> DockStyle.Top AndAlso row.Dock <> DockStyle.Bottom) OrElse
                row.Name.StartsWith("PluginSlot_", StringComparison.Ordinal) OrElse 目标表.TryGetValue(row, Nothing) Then Continue For

            ' 标题、输入或下方说明分别放在两行时，保留整组的相对位置。缺少配对行时不开放。
            Dim first = row, last = row
            Select Case pageId
                Case "video-quality"
                    If row.Name = "Panel4" OrElse row.Name = "Panel1" Then
                        first = root.Controls("Panel4")
                        last = root.Controls("Panel1")
                    End If
                Case "trim"
                    If row.Name = "Panel5" OrElse row.Name = "Panel3" Then
                        first = root.Controls("Panel5")
                        last = root.Controls("Panel3")
                    End If
                Case "stream-control"
                    If row.Name = "Panel2" OrElse row.Name = "Panel3" Then
                        first = root.Controls("Panel2")
                        last = root.Controls("Panel3")
                    End If
            End Select
            If first Is Nothing OrElse last Is Nothing OrElse first.Dock <> last.Dock Then Continue For
            If first Is last AndAlso Not row.Controls.Cast(Of Control).Any(Function(child) TypeOf child IsNot JustEmptyControl) Then Continue For
            Dim group As New Ext参数行(first, last)
            group.登记目标(first)
            If first IsNot last Then group.登记目标(last)
        Next
    End Sub

    Private Sub 登记目标(row As Control)
        For Each child As Control In row.Controls
            If TypeOf child Is ModernPanel Then
                ' 色彩、响度等滑块和复选框是一个单元，不能在单元内部插入。
                登记目标(child)
            ElseIf TypeOf child Is ModernButton OrElse TypeOf child Is ModernComboBox OrElse
                   TypeOf child Is ModernTextBox OrElse TypeOf child Is ModernCheckBox OrElse
                   TypeOf child Is BooleanSwitch OrElse TypeOf child Is ExcellentTrackBar Then
                目标表.Add(child, Me)
            End If
        Next
        目标表.Add(row, Me)
    End Sub

    Friend Shared Function 可用位置(target As Control) As ExtParameterPosition
        Dim group As Ext参数行 = Nothing
        If Not 目标表.TryGetValue(target, group) Then Return ExtParameterPosition.None
        If group.行首 Is group.行尾 AndAlso target.Parent Is group.行首 AndAlso
           Not TypeOf target Is ModernPanel AndAlso
           (target.Dock = DockStyle.Left OrElse target.Dock = DockStyle.Right OrElse target.Dock = DockStyle.Fill) Then
            Return 上下 Or 左右
        End If
        Return 上下
    End Function

    Friend Shared Function 挂载(target As Control, view As Control, position As ExtParameterPosition,
                               width As Integer, order As Integer, pluginId As String, id As String) As IDisposable
        Dim group As Ext参数行 = Nothing
        If Not 目标表.TryGetValue(target, group) OrElse (可用位置(target) And position) = 0 Then
            Throw New NotSupportedException("当前参数面板不支持此插入位置。")
        End If
        Dim entry As New 挂载项(group, target, view, position, width, order, pluginId, id)
        Try
            group.加入(entry)
            Return entry
        Catch
            entry.Dispose()
            Throw
        End Try
    End Function

    ' 每个插入项仅用透明容器留出间隔。移动到扩展行时不拆散插件的控件和事件。
    Private Shared Function 新容器(name As String, parent As Control) As Control
        Return New ModernPanel With {
            .Name = "PluginSlot_" & name, .BackgroundSource = Ext主题控件.最近背景(parent),
            .BackColor = Color.Transparent, .BackColor1 = Color.Transparent, .BorderSize = 0, .BorderRadius = 0,
            .TransparentRenderMode = ModernPanel.TransparentRenderModeEnum.SkipWhenFullyTransparent,
            .ScrollBarMode = ModernPanel.ScrollMode.None, .Margin = Padding.Empty, .Padding = Padding.Empty
        }
    End Function

    Private NotInheritable Class 挂载项
        Implements IDisposable
        Public ReadOnly Owner As Ext参数行
        Public ReadOnly Target As Control
        Public ReadOnly View As Control
        Public ReadOnly Host As Control
        Public ReadOnly Theme As Ext主题控件
        Public ReadOnly Position As ExtParameterPosition
        Public ReadOnly Order As Integer
        Public ReadOnly PluginId As String
        Public ReadOnly Id As String
        Private ReadOnly 逻辑宽度 As Integer
        Private ReadOnly 初始尺寸 As Size
        Private 已释放 As Boolean

        Public Sub New(group As Ext参数行, target As Control, view As Control, position As ExtParameterPosition,
                       width As Integer, order As Integer, pluginId As String, id As String)
            Owner = group
            Me.Target = target
            Me.View = view
            Me.Position = position
            Me.Order = order
            Me.PluginId = pluginId
            Me.Id = id
            逻辑宽度 = width
            初始尺寸 = view.Size
            Theme = Ext主题控件.查找(view)
            Host = 新容器(pluginId & "_" & id, group.行首)
            If Theme Is Nothing Then DirectCast(Host, ModernPanel).TransparentRenderMode = ModernPanel.TransparentRenderModeEnum.Normal
        End Sub

        Public Sub 监听()
            View.Dock = DockStyle.Fill
            Host.Controls.Add(View)
            AddHandler Target.VisibleChanged, AddressOf Owner.布局变化
            AddHandler View.VisibleChanged, AddressOf Owner.布局变化
            AddHandler View.FontChanged, AddressOf Owner.布局变化
            AddHandler View.TextChanged, AddressOf Owner.布局变化
            If Theme IsNot Nothing Then AddHandler Theme.需排版, AddressOf Owner.排版
        End Sub

        Public Function 首选尺寸() As Size
            Dim size As Size = 初始尺寸
            If TypeOf Theme Is Ext主题按钮 Then
                size = DirectCast(Theme, Ext主题按钮).首选尺寸()
            ElseIf TypeOf Theme Is Ext主题编辑器 Then
                Dim editor = DirectCast(Theme, Ext主题编辑器)
                size = New Size(Math.Max(Owner.像素(If(逻辑宽度 = 0, 220, 逻辑宽度)), editor.最小输入宽度()), editor.首选高度())
            ElseIf Theme Is Nothing Then
                Dim best = View.GetPreferredSize(Drawing.Size.Empty)
                size = New Size(Math.Max(size.Width, best.Width), Math.Max(size.Height, best.Height))
            End If
            If 逻辑宽度 > 0 AndAlso Not TypeOf Theme Is Ext主题编辑器 Then
                size.Width = Math.Max(Owner.像素(逻辑宽度), If(TypeOf Theme Is Ext主题按钮, size.Width, 0))
            End If
            If TypeOf Theme Is Ext主题布局 Then
                size.Height = DirectCast(Theme, Ext主题布局).测量高度(Math.Min(size.Width, Owner.行首.ClientSize.Width))
            End If
            Return New Size(Math.Max(1, size.Width), Math.Max(Owner.像素(32), size.Height))
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
            If 已释放 Then Return
            已释放 = True
            RemoveHandler Target.VisibleChanged, AddressOf Owner.布局变化
            RemoveHandler View.VisibleChanged, AddressOf Owner.布局变化
            RemoveHandler View.FontChanged, AddressOf Owner.布局变化
            RemoveHandler View.TextChanged, AddressOf Owner.布局变化
            If Theme IsNot Nothing Then RemoveHandler Theme.需排版, AddressOf Owner.排版
            Owner.移除(Me)
        End Sub
    End Class

    Private Sub 加入(item As 挂载项)
        插件项.Add(item)
        If 插件项.Count = 1 Then
            AddHandler 行首.Layout, AddressOf 布局变化
            AddHandler 行首.SizeChanged, AddressOf 布局变化
            AddHandler 行首.VisibleChanged, AddressOf 布局变化
            AddHandler 行首.DpiChangedAfterParent, AddressOf 布局变化
            If 行尾 IsNot 行首 Then AddHandler 行尾.VisibleChanged, AddressOf 布局变化
            AddHandler GlobalOptions.UIScaleChanged, AddressOf 布局变化
        End If
        item.监听()
        排版()
    End Sub

    Private Sub 移除(item As 挂载项)
        插件项.Remove(item)
        If 插件项.Count = 0 Then
            RemoveHandler 行首.Layout, AddressOf 布局变化
            RemoveHandler 行首.SizeChanged, AddressOf 布局变化
            RemoveHandler 行首.VisibleChanged, AddressOf 布局变化
            RemoveHandler 行首.DpiChangedAfterParent, AddressOf 布局变化
            If 行尾 IsNot 行首 Then RemoveHandler 行尾.VisibleChanged, AddressOf 布局变化
            RemoveHandler GlobalOptions.UIScaleChanged, AddressOf 布局变化
            上栏?.Dispose()
            下栏?.Dispose()
            上栏 = Nothing
            下栏 = Nothing
        End If
        item.Host.Dispose()
        排版()
    End Sub

    Private Sub 布局变化(sender As Object, e As EventArgs)
        排版()
    End Sub

    Private Function 像素(n As Integer) As Integer
        Return Ext主题控件.像素(行首, n)
    End Function

    ' 每次只按原生子项计算占用，不能把上一次插入的宽度算进去，否则临界宽度会反复换行。
    Private Function 原生占用() As Integer
        Dim used = 行首.Padding.Horizontal
        For Each child As Control In 行首.Controls
            If Not child.Visible OrElse 插件项.Any(Function(e) e.Host Is child) Then Continue For
            Select Case child.Dock
                Case DockStyle.Left, DockStyle.Right
                    used += child.Width
                Case DockStyle.None
                    ' 旧插件可能已按坐标覆盖原生行。不要让停靠项压住它。
                    Return 行首.ClientSize.Width
                Case DockStyle.Fill
                    Dim reserve = 像素(160)
                    If TypeOf child Is HtmlColorLabel Then
                        reserve = 像素(32) + child.Padding.Horizontal
                        If Not String.IsNullOrEmpty(child.Text) Then
                            reserve += DirectCast(child, HtmlColorLabel).GetPreferredSizeForText(child.Text, New Size(像素(4096), 0)).Width
                        End If
                    End If
                    used += Math.Max(child.MinimumSize.Width, reserve)
            End Select
        Next
        Return used
    End Function

    Private Sub 排版()
        If 排版中 OrElse 插件项.Count = 0 OrElse 页面.Disposing OrElse 页面.IsDisposed OrElse
           行首.Disposing OrElse 行尾.Disposing OrElse Not 页面.Visible Then Return
        排版中 = True
        页面.SuspendLayout()
        行首.SuspendLayout()
        Try
            Dim gap = 像素(10)
            Dim available = 行首.ClientSize.Width - 原生占用()
            Dim inline As New List(Of 挂载项)
            Dim above As New List(Of 挂载项)
            Dim below As New List(Of 挂载项)
            Dim wrapped As New HashSet(Of (Control, ExtParameterPosition))
            Dim items = 插件项.OrderBy(Function(e) Array.IndexOf(原生项, e.Target)).
                ThenBy(Function(e) e.Position).ThenBy(Function(e) e.Order).
                ThenBy(Function(e) e.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(e) e.Id, StringComparer.OrdinalIgnoreCase).ToArray()
            For Each item In items
                If item.Host.IsDisposed OrElse item.View.IsDisposed Then Continue For
                item.Host.Visible = item.Target.Visible
                If Not item.Target.Visible Then Continue For
                If Not item.View.Visible AndAlso item.Host.Visible Then
                    item.Host.Width = 0
                    Continue For
                End If
                If item.Position = ExtParameterPosition.Above Then
                    above.Add(item)
                ElseIf item.Position = ExtParameterPosition.Below Then
                    below.Add(item)
                Else
                    Dim size = item.首选尺寸()
                    Dim width = size.Width + gap
                    Dim key = (item.Target, item.Position)
                    If wrapped.Contains(key) OrElse width > available OrElse size.Height > 行首.ClientSize.Height - 行首.Padding.Vertical Then
                        ' 同一方向的后续小按钮也随前项换行，避免缩放时改变插件的阅读顺序。
                        wrapped.Add(key)
                        below.Add(item)
                        Continue For
                    End If
                    available -= width
                    inline.Add(item)
                    同行放置(item, width, gap)
                End If
            Next
            If inline.Count > 0 Then 同行排序(inline)
            排扩展行(上栏, above, True, gap)
            排扩展行(下栏, below, False, gap)
        Finally
            行首.ResumeLayout(True)
            页面.ResumeLayout(True)
            排版中 = False
        End Try
    End Sub

    Private Shared Sub 放入(item As 挂载项, container As Control)
        If item.Host.Parent Is container Then Return
        DirectCast(item.Host, ModernPanel).BackgroundSource = Ext主题控件.最近背景(container)
        container.Controls.Add(item.Host)
    End Sub

    Private Sub 同行放置(item As 挂载项, width As Integer, gap As Integer)
        Dim leftSide = item.Position = ExtParameterPosition.Left
        Dim dock = item.Target.Dock
        If dock = DockStyle.Fill Then dock = If(leftSide, DockStyle.Left, DockStyle.Right)
        ' LakeUI 首次加入已显示的父容器时会缩放初始尺寸，挂载后才写设备像素，避免再乘一次 DPI。
        放入(item, 行首)
        item.Host.Dock = dock
        item.Host.Padding = If(leftSide, New Padding(0, 0, gap, 0), New Padding(gap, 0, 0, 0))
        item.Host.Width = width
    End Sub

    Private Sub 同行排序(inline As List(Of 挂载项))
        ' WinForms 反向处理停靠；右停靠从右至左，Fill 必须最后分配剩余宽度。
        Dim desired As New List(Of Control)
        For Each child In 行首.Controls.Cast(Of Control).Reverse().Where(Function(c) Not inline.Any(Function(e) e.Host Is c))
            Dim siblings = inline.Where(Function(e) e.Target Is child)
            Dim left = siblings.Where(Function(e) e.Position = ExtParameterPosition.Left).Select(Function(e) e.Host)
            Dim right = siblings.Where(Function(e) e.Position = ExtParameterPosition.Right).Select(Function(e) e.Host)
            Select Case child.Dock
                Case DockStyle.Right
                    desired.AddRange(right.Reverse())
                    desired.Add(child)
                    desired.AddRange(left.Reverse())
                Case DockStyle.Fill
                    desired.AddRange(left)
                    desired.AddRange(right.Reverse())
                    desired.Add(child)
                Case Else
                    desired.AddRange(left)
                    desired.Add(child)
                    desired.AddRange(right)
            End Select
        Next
        For i = 0 To desired.Count - 1
            Dim index = desired.Count - 1 - i
            If 行首.Controls(index) IsNot desired(i) Then 行首.Controls.SetChildIndex(desired(i), index)
        Next
    End Sub

    Private Sub 排扩展行(ByRef bar As Control, items As List(Of 挂载项), before As Boolean, gap As Integer)
        If items.Count = 0 Then
            If bar IsNot Nothing Then bar.Height = 0
            Return
        End If
        If bar Is Nothing Then
            Dim edge = If(before, 行首, 行尾)
            bar = 新容器(If(before, "Above_", "Below_") & edge.Name, 页面)
            bar.Dock = edge.Dock
            bar.Height = 0
            页面.Controls.Add(bar)
            Dim index = 页面.Controls.GetChildIndex(edge) + If(before = (edge.Dock = DockStyle.Top), 1, 0)
            页面.Controls.SetChildIndex(bar, index)
        End If
        Dim limit = Math.Max(1, 行首.ClientSize.Width)
        Dim x = 0, y = gap, lineHeight = 0
        bar.SuspendLayout()
        Try
            For Each item In items
                Dim size = item.首选尺寸()
                Dim width = Math.Min(size.Width, limit)
                If x > 0 AndAlso x + width > limit Then
                    x = 0
                    y += lineHeight + gap
                    lineHeight = 0
                End If
                item.Host.Dock = DockStyle.None
                item.Host.Padding = Padding.Empty
                放入(item, bar)
                item.Host.SetBounds(x, y, width, size.Height)
                x += width + gap
                lineHeight = Math.Max(lineHeight, size.Height)
            Next
            bar.Height = y + lineHeight
        Finally
            bar.ResumeLayout(True)
        End Try
    End Sub
End Class
