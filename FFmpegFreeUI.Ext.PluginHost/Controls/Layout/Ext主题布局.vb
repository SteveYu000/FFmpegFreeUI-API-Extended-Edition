Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

' 一条轴上先保留固定项，再按权重分余量；发生限幅时仅在未饱和的轨道间重分。
' 所有数值到这里都已是设备像素。按累计份额取整，避免相邻列累积误差。
Friend NotInheritable Class Ext布局轨道
    Public 首选 As Integer
    Public 下限 As Integer
    Public 上限 As Integer = Integer.MaxValue
    Public 权重 As Integer
    Public 尺寸 As Integer
    Public 位置 As Integer

    Public Shared Sub 分配(axis As Ext布局轨道(), available As Integer)
        Dim free = Math.Max(0, available)
        For Each track In axis
            track.尺寸 = If(track.权重 = 0, Math.Clamp(track.首选, track.下限, track.上限), track.下限)
        Next
        Dim sum = axis.Sum(Function(t) CLng(t.尺寸))
        If sum > free Then
            ' 先压缩超过下限的部分。极窄窗口下连下限都放不下时按比例收缩，避免互相覆盖。
            Dim minima = axis.Sum(Function(t) CLng(t.下限))
            Dim reserve = If(minima <= free, minima, 0L)
            Dim total = If(minima <= free, sum - minima, minima)
            Dim used As Long = 0
            Dim assigned = 0
            For Each track In axis
                Dim keep = If(minima <= free, track.下限, 0)
                used += If(minima <= free, track.尺寸 - keep, track.下限)
                Dim target = CInt(Math.Round(used / total * (free - reserve)))
                track.尺寸 = keep + target - assigned
                assigned = target
            Next
            Return
        End If
        Dim active = axis.Where(Function(t) t.权重 > 0).ToList()
        free -= CInt(sum) - active.Sum(Function(t) t.尺寸)
        While active.Count > 0
            Dim weight = active.Sum(Function(t) CLng(t.权重))
            Dim scale = free / weight
            ' 限幅后总量过大时应减小比例，已达下限的项可先固定；反之先固定上限项。
            ' 同一行同时触及上下限时，不能按加入顺序随意固定其中一项。
            Dim clamped = active.Sum(Function(t) Math.Clamp(t.权重 * scale, CDbl(t.下限), CDbl(t.上限)))
            Dim limited = If(clamped > free,
                active.FirstOrDefault(Function(t) t.权重 * scale < t.下限),
                active.FirstOrDefault(Function(t) t.权重 * scale > t.上限))
            If limited Is Nothing Then
                Dim count As Long = 0
                Dim assigned = 0
                For Each track In active
                    count += track.权重
                    Dim target = CInt(Math.Round(count / weight * free))
                    track.尺寸 = target - assigned
                    assigned = target
                Next
                Exit While
            End If
            limited.尺寸 = If(limited.权重 * scale > limited.上限, limited.上限, limited.下限)
            active.Remove(limited)
            free -= limited.尺寸
        End While
    End Sub
End Class

Friend MustInherit Class Ext主题布局
    Inherits Ext可静默控件
    Implements IExtLayout

    Protected NotInheritable Class 布局项
        Public 项 As Ext主题控件
        Public 约束 As ExtLayoutItemOptions
        Public 权重 As Integer
        Public 留白 As Integer
        Public 测量宽度 As Integer?
        Public 高度约束 As Integer = -1
        Public 测量高度 As Integer
        Public 行 As Integer
        Public 列 As Integer
        Public 行数 As Integer
        Public 列数 As Integer
        Public ReadOnly Property 可见 As Boolean
            Get
                Return 项 Is Nothing OrElse (项.Visible AndAlso Not 项.Control.IsDisposed)
            End Get
        End Property
    End Class

    Protected ReadOnly 子项 As New List(Of 布局项)
    Private 间距 As Integer
    Private 边距 As Padding
    Private 正在排版 As Boolean
    Private 由外层排版 As Boolean
    Friend Property 填满页面 As Boolean
    <ThreadStatic> Private Shared 测量代 As Long
    Private 上次测量 As Long = -1

    Protected Sub New(options As ExtLayoutOptions, horizontal As Boolean)
        MyBase.New(创建容器(options, horizontal))
        间距 = options.Spacing
        边距 = options.Padding
        AddHandler Control.SizeChanged, Sub()
                                            If Not 由外层排版 Then 排版()
                                        End Sub
        AddHandler Control.DockChanged, Sub() 排版()
        AddHandler Control.VisibleChanged, Sub()
                                               If Control.Visible AndAlso Not 由外层排版 Then 排版()
                                           End Sub
    End Sub

    Private Shared Function 创建容器(options As ExtLayoutOptions, horizontal As Boolean) As ModernPanel
        If options.Wrap AndAlso Not horizontal Then Throw New ArgumentException("仅横向布局可自动换行。", NameOf(options))
        检查尺寸(options.Spacing)
        检查边距(options.Padding)
        ' 透明层不创建额外的实体表面。由这一套布局独立控制子项，禁用流式定位和原生停靠。
        Return New ModernPanel With {
            .Width = 480, .Height = 0, .BackColor = Color.Transparent, .BackColor1 = Color.Transparent,
            .BorderRadius = 0, .BorderSize = 0, .ScrollBarMode = ModernPanel.ScrollMode.None,
            .TransparentRenderMode = ModernPanel.TransparentRenderModeEnum.SkipWhenFullyTransparent
        }
    End Function

    Protected Shared Sub 检查尺寸(value As Integer)
        If value < 0 OrElse value > 65535 Then Throw New ArgumentOutOfRangeException(NameOf(value), "逻辑尺寸必须在 0 到 65535 之间。")
    End Sub

    Private Shared Sub 检查边距(value As Padding)
        For Each n In {value.Left, value.Right, value.Top, value.Bottom}
            检查尺寸(n)
        Next
    End Sub

    Public Property Spacing As Integer Implements IExtLayout.Spacing
        Get
            Return 间距
        End Get
        Set(value As Integer)
            检查尺寸(value)
            If 间距 = value Then Return
            间距 = value
            尺寸更新()
        End Set
    End Property

    Public Property Padding As Padding Implements IExtLayout.Padding
        Get
            Return 边距
        End Get
        Set(value As Padding)
            检查边距(value)
            If 边距 = value Then Return
            边距 = value
            尺寸更新()
        End Set
    End Property

    Protected Function 单位(n As Integer) As Integer
        Return 像素(Control, n)
    End Function

    Protected Function 新项目(item As IExtControl, options As ExtLayoutItemOptions) As 布局项
        Dim child = 取新控件(Of Ext主题控件)(item)
        If child Is Me OrElse child.Control.Contains(Control) Then Throw New ArgumentException("布局不能包含自己或祖先。", NameOf(item))
        If Not (TypeOf child Is Ext主题按钮 OrElse TypeOf child Is Ext主题标签 OrElse TypeOf child Is Ext主题编辑器 OrElse TypeOf child Is Ext主题布局) Then
            Throw New ArgumentException("布局中请使用编辑器、按钮、标签或子布局。可用 AddLayout 将布局放入页面或分区。", NameOf(item))
        End If
        Dim o = If(options, New ExtLayoutItemOptions())
        For Each n In {o.Width, o.Height, o.MaximumWidth, o.MaximumHeight}
            If n.HasValue AndAlso (n.Value <= 0 OrElse n.Value > 65535) Then Throw New ArgumentOutOfRangeException(NameOf(options))
        Next
        检查尺寸(o.MinimumWidth)
        检查尺寸(o.MinimumHeight)
        If o.Width.GetValueOrDefault(o.MinimumWidth) < o.MinimumWidth OrElse
           o.Height.GetValueOrDefault(o.MinimumHeight) < o.MinimumHeight OrElse
           o.Width.GetValueOrDefault(o.MinimumWidth) > o.MaximumWidth.GetValueOrDefault(Integer.MaxValue) OrElse
           o.Height.GetValueOrDefault(o.MinimumHeight) > o.MaximumHeight.GetValueOrDefault(Integer.MaxValue) OrElse
           Not [Enum].IsDefined(o.HorizontalAlignment) OrElse Not [Enum].IsDefined(o.VerticalAlignment) Then
            Throw New ArgumentException("最小值、最大值或对齐方式无效。", NameOf(options))
        End If
        Return New 布局项 With {.项 = child, .约束 = New ExtLayoutItemOptions With {
            .Width = o.Width, .Height = o.Height, .MinimumWidth = o.MinimumWidth, .MinimumHeight = o.MinimumHeight,
            .MaximumWidth = o.MaximumWidth, .MaximumHeight = o.MaximumHeight,
            .HorizontalAlignment = o.HorizontalAlignment, .VerticalAlignment = o.VerticalAlignment}}
    End Function

    Protected Sub 添加(entry As 布局项)
        If entry.项 IsNot Nothing Then
            Dim child = entry.项
            Dim nested = TryCast(child, Ext主题布局)
            If nested IsNot Nothing Then nested.由外层排版 = True
            child.Control.Dock = DockStyle.None
            child.Control.Anchor = AnchorStyles.Top Or AnchorStyles.Left
            child.Control.TabIndex = Control.Controls.Count
            Control.Controls.Add(child.Control)
            AddHandler child.需排版, AddressOf 尺寸更新
        End If
        子项.Add(entry)
        尺寸更新()
    End Sub

    ' 内层节点的失效只向上通知，根容器统一测量，再向下提交最终坐标。
    Friend Overrides Sub 尺寸更新()
        If 正在排版 OrElse Control.IsDisposed OrElse Control.Disposing Then Return
        If Not 由外层排版 Then 排版()
        请求排版()
    End Sub

    ' 缓存只在一次根布局内重用。同一个树节点在跨列测量、限幅和放置时只需测量一次。
    Private Sub 开始测量()
        If 上次测量 = 测量代 Then Return
        上次测量 = 测量代
        For Each e In 子项
            e.测量宽度 = Nothing
            e.高度约束 = -1
        Next
    End Sub

    Friend Function 测量高度(width As Integer) As Integer
        If Not 由外层排版 Then 测量代 += 1
        Return 计算(width, 0, False)
    End Function

    Private Sub 排版()
        If 正在排版 OrElse Control.IsDisposed OrElse Control.Disposing Then Return
        正在排版 = True
        If Not 由外层排版 Then 测量代 += 1
        Control.SuspendLayout()
        Try
            Dim auto = Control.Dock = DockStyle.Top OrElse Control.Dock = DockStyle.Bottom OrElse Control.Parent Is Nothing
            Dim height As Integer
            If 填满页面 AndAlso Control.Parent IsNot Nothing Then
                ' 滚动条由页面控制。只有伸缩项可以让出高度，其余项目保留可读的首选高度。
                height = Math.Max(Control.Parent.ClientSize.Height, 计算(Control.ClientSize.Width, -1, False))
                计算(Control.ClientSize.Width, height, True)
            Else
                height = 计算(Control.ClientSize.Width, If(auto, 0, Control.ClientSize.Height), True)
            End If
            If auto AndAlso Control.Height <> height Then Control.Height = height
        Finally
            Control.ResumeLayout(True)
            正在排版 = False
        End Try
    End Sub

    Private Function 计算(width As Integer, height As Integer, apply As Boolean) As Integer
        开始测量()
        Dim x = 单位(边距.Left), y = 单位(边距.Top)
        Dim inset = y + 单位(边距.Bottom)
        Dim w = Math.Max(0, width - x - 单位(边距.Right))
        Return inset + 计算内容(New Rectangle(x, y, w, If(height < 0, -1, Math.Max(0, height - inset))), 单位(间距), apply)
    End Function

    Protected MustOverride Function 计算内容(area As Rectangle, gap As Integer, apply As Boolean) As Integer

    Protected Function 自然宽度(e As 布局项) As Integer
        Dim child = e.项
        If child Is Nothing Then Return 单位(e.留白)
        If e.约束.Width.HasValue Then Return 单位(e.约束.Width.Value)
        If TypeOf child Is Ext主题按钮 Then Return DirectCast(child, Ext主题按钮).首选尺寸().Width
        If TypeOf child Is Ext主题标签 Then
            Dim label = DirectCast(child.Control, HtmlColorLabel)
            Return label.GetPreferredSizeForText(label.Text, New Size(单位(4096), 0)).Width + 单位(2)
        End If
        If TypeOf child Is Ext主题复选框 Then
            Dim box = DirectCast(child, Ext主题复选框)
            Return Math.Max(文字尺寸(child.Control, box.Text).Width, 文字尺寸(child.Control, box.Description).Width) + 单位(40)
        End If
        If TypeOf child Is Ext主题编辑器 Then
            Dim editor = DirectCast(child, Ext主题编辑器)
            If TypeOf child Is Ext主题开关 OrElse TypeOf child Is Ext主题进度环 Then Return editor.最小输入宽度()
            Return Math.Max(单位(200), editor.最小输入宽度())
        End If
        Return DirectCast(child, Ext主题布局).首选宽度()
    End Function

    Protected MustOverride Function 内容宽度(gap As Integer) As Integer

    Friend Function 首选宽度() As Integer
        If Not 由外层排版 Then 测量代 += 1
        开始测量()
        Return 内容宽度(单位(间距)) + 单位(边距.Left) + 单位(边距.Right)
    End Function

    Protected Function 自然高度(e As 布局项, width As Integer) As Integer
        If e.项 Is Nothing Then Return 单位(e.留白)
        If e.约束.Height.HasValue Then Return 单位(e.约束.Height.Value)
        If TypeOf e.项 Is Ext主题布局 Then Return DirectCast(e.项, Ext主题布局).测量高度(width)
        If TypeOf e.项 Is Ext主题标签 Then Return Ext主题分区.标签高度(e.项.Control, width)
        If TypeOf e.项 Is Ext主题按钮 Then Return DirectCast(e.项, Ext主题按钮).首选尺寸().Height
        Return DirectCast(e.项, Ext主题编辑器).首选高度()
    End Function

    Protected Function 项轨道(e As 布局项, horizontal As Boolean, Optional width As Integer = 0) As Ext布局轨道
        Dim track As New Ext布局轨道 With {.权重 = e.权重}
        If horizontal Then
            If Not e.测量宽度.HasValue Then e.测量宽度 = 自然宽度(e)
            track.首选 = e.测量宽度.Value
        Else
            If e.高度约束 <> width Then
                e.测量高度 = 自然高度(e, width)
                e.高度约束 = width
            End If
            track.首选 = e.测量高度
        End If
        If e.项 Is Nothing Then Return track
        Dim o = e.约束
        track.下限 = 单位(If(horizontal, o.MinimumWidth, o.MinimumHeight))
        Dim cap = If(horizontal, o.MaximumWidth, o.MaximumHeight)
        If cap.HasValue Then track.上限 = 单位(cap.Value)
        track.首选 = Math.Clamp(track.首选, track.下限, track.上限)
        If (horizontal AndAlso o.Width.HasValue) OrElse (Not horizontal AndAlso o.Height.HasValue) Then
            track.上限 = track.首选
            track.下限 = track.首选
        End If
        Return track
    End Function

    Private Shared Function 对齐(available As Integer, track As Ext布局轨道, mode As ExtLayoutAlignment, ByRef start As Integer) As Integer
        Dim size = Math.Min(available, If(mode = ExtLayoutAlignment.Fill, track.上限, track.首选))
        If mode = ExtLayoutAlignment.Center Then start += (available - size) \ 2
        If mode = ExtLayoutAlignment.End Then start += available - size
        Return Math.Max(0, size)
    End Function

    Protected Function 分配宽度(e As 布局项, width As Integer) As Integer
        If e.项 Is Nothing Then Return 0
        Dim offset = 0
        Return 对齐(width, 项轨道(e, True), e.约束.HorizontalAlignment, offset)
    End Function

    Protected Sub 放置(e As 布局项, x As Integer, y As Integer, width As Integer, height As Integer)
        If e.项 Is Nothing Then Return
        Dim w = 对齐(width, 项轨道(e, True), e.约束.HorizontalAlignment, x)
        Dim h = 对齐(height, 项轨道(e, False, w), e.约束.VerticalAlignment, y)
        Dim view = e.项.Control
        If TypeOf e.项 Is Ext主题进度环 Then
            Dim diameter = Math.Min(Math.Min(w, h), DirectCast(e.项, Ext主题进度环).首选高度())
            x += (w - diameter) \ 2
            y += (h - diameter) \ 2
            w = diameter
            h = diameter
        End If
        view.SetBounds(x, y, w, h)
        TryCast(e.项, Ext主题布局)?.排版()
    End Sub
End Class

Friend NotInheritable Class Ext主题线性布局
    Inherits Ext主题布局
    Implements IExtBoxLayout

    Private ReadOnly 横排 As Boolean
    Private ReadOnly 换行 As Boolean

    Public Sub New(horizontal As Boolean, options As ExtLayoutOptions)
        MyBase.New(options, horizontal)
        横排 = horizontal
        换行 = options.Wrap
    End Sub

    Public Sub Add(item As IExtControl, Optional stretch As Integer = 0, Optional options As ExtLayoutItemOptions = Nothing) Implements IExtBoxLayout.Add
        If stretch < 0 Then Throw New ArgumentOutOfRangeException(NameOf(stretch))
        Dim entry = 新项目(item, options)
        entry.权重 = stretch
        添加(entry)
    End Sub

    Public Sub AddStretch(Optional stretch As Integer = 1) Implements IExtBoxLayout.AddStretch
        If stretch < 1 Then Throw New ArgumentOutOfRangeException(NameOf(stretch))
        添加(New 布局项 With {.权重 = stretch})
    End Sub

    Public Sub AddSpacing(size As Integer) Implements IExtBoxLayout.AddSpacing
        检查尺寸(size)
        添加(New 布局项 With {.留白 = size})
    End Sub

    Protected Overrides Function 内容宽度(gap As Integer) As Integer
        Dim items = 子项.Where(Function(e) e.可见)
        If Not 横排 Then Return items.Select(Function(e) 项轨道(e, True).首选).DefaultIfEmpty().Max()
        Return items.Sum(Function(e) 项轨道(e, True).首选) + gap * Math.Max(0, items.Count(Function(e) e.项 IsNot Nothing) - 1)
    End Function

    Protected Overrides Function 计算内容(area As Rectangle, gap As Integer, apply As Boolean) As Integer
        Dim items = 子项.Where(Function(e) e.可见).ToArray()
        If items.Length = 0 Then Return 0
        If Not 换行 Then Return 排一组(items, area, gap, apply)

        Dim top = area.Y, row As New List(Of 布局项)
        Dim used = 0, count = 0
        For Each e In items
            Dim track = 项轨道(e, True)
            Dim blockSize = If(e.权重 > 0 AndAlso track.下限 > 0, track.下限, track.首选)
            If e.项 IsNot Nothing AndAlso count > 0 AndAlso used + gap + blockSize > area.Width Then
                top += 排一组(row.ToArray(), New Rectangle(area.X, top, area.Width, 0), gap, apply) + gap
                row.Clear()
                used = 0
                count = 0
            End If
            If e.项 IsNot Nothing Then
                If count > 0 Then used += gap
                count += 1
            End If
            used += blockSize
            row.Add(e)
        Next
        Return top - area.Y + 排一组(row.ToArray(), New Rectangle(area.X, top, area.Width, 0), gap, apply)
    End Function

    Private Function 排一组(items As 布局项(), area As Rectangle, gap As Integer, apply As Boolean) As Integer
        Dim axis = items.Select(Function(e) 项轨道(e, 横排, If(横排, 0, 分配宽度(e, area.Width)))).ToArray()
        Dim intervals = Math.Max(0, items.Count(Function(e) e.项 IsNot Nothing) - 1)
        Dim limit = If(横排, area.Width, area.Height)
        If intervals > 0 AndAlso (横排 OrElse limit > 0) Then gap = Math.Min(gap, limit \ intervals)
        Dim gaps = gap * intervals
        Dim natural = If(横排, 0, gaps + axis.Sum(Function(t) If(limit < 0 AndAlso t.权重 > 0, t.下限, t.首选)))
        If Not 横排 AndAlso limit <= 0 Then
            For Each t In axis
                t.尺寸 = t.首选
            Next
        Else
            Ext布局轨道.分配(axis, limit - gaps)
        End If
        If 横排 Then
            For i = 0 To items.Length - 1
                Dim e = items(i)
                If e.项 Is Nothing Then Continue For
                natural = Math.Max(natural, 项轨道(e, False, 分配宽度(e, axis(i).尺寸)).首选)
            Next
        End If
        If Not apply Then Return natural
        Dim cross = If(area.Height > 0, area.Height, natural)
        Dim offset = 0, first = True
        For i = 0 To items.Length - 1
            Dim e = items(i)
            If e.项 IsNot Nothing Then
                If Not first Then offset += gap
                first = False
                If 横排 Then
                    放置(e, area.X + offset, area.Y, axis(i).尺寸, cross)
                Else
                    放置(e, area.X, area.Y + offset, area.Width, axis(i).尺寸)
                End If
            End If
            offset += axis(i).尺寸
        Next
        Return natural
    End Function
End Class

Friend NotInheritable Class Ext主题网格布局
    Inherits Ext主题布局
    Implements IExtGridLayout

    Private ReadOnly 列权重 As New Dictionary(Of Integer, Integer)
    Private ReadOnly 行权重 As New Dictionary(Of Integer, Integer)

    Public Sub New(options As ExtLayoutOptions)
        MyBase.New(options, False)
    End Sub

    Public Sub Add(item As IExtControl, row As Integer, column As Integer, Optional rowSpan As Integer = 1,
                   Optional columnSpan As Integer = 1, Optional options As ExtLayoutItemOptions = Nothing) Implements IExtGridLayout.Add
        If row < 0 OrElse column < 0 OrElse rowSpan <= 0 OrElse columnSpan <= 0 OrElse rowSpan > 65535 OrElse columnSpan > 65535 OrElse
           CLng(row) + rowSpan > Integer.MaxValue OrElse CLng(column) + columnSpan > Integer.MaxValue Then
            Throw New ArgumentOutOfRangeException(NameOf(row), "行列必须非负，跨度必须为正且不能超出索引范围。")
        End If
        If 子项.Any(Function(p) row < p.行 + p.行数 AndAlso p.行 < row + rowSpan AndAlso
                             column < p.列 + p.列数 AndAlso p.列 < column + columnSpan) Then
            Throw New ArgumentException("网格区域已被其他项目占用。", NameOf(item))
        End If
        Dim entry = 新项目(item, options)
        entry.行 = row
        entry.列 = column
        entry.行数 = rowSpan
        entry.列数 = columnSpan
        添加(entry)
    End Sub

    Public Sub SetColumnStretch(column As Integer, stretch As Integer) Implements IExtGridLayout.SetColumnStretch
        设置权重(列权重, column, stretch)
    End Sub

    Public Sub SetRowStretch(row As Integer, stretch As Integer) Implements IExtGridLayout.SetRowStretch
        设置权重(行权重, row, stretch)
    End Sub

    Private Sub 设置权重(weights As Dictionary(Of Integer, Integer), index As Integer, stretch As Integer)
        If index < 0 Then Throw New ArgumentOutOfRangeException(NameOf(index))
        If stretch < 0 Then Throw New ArgumentOutOfRangeException(NameOf(stretch))
        weights(index) = stretch
        尺寸更新()
    End Sub

    Private Shared Function 跨度(tracks As Dictionary(Of Integer, Ext布局轨道), first As Integer, span As Integer) As Integer
        Dim last = tracks(first + span - 1)
        Return last.位置 + last.尺寸 - tracks(first).位置
    End Function

    ' 仅为可见项目覆盖的行列建立轨道。单格先测量，跨格只补充不足的宽高。
    Private Function 排轴(items As 布局项(), horizontal As Boolean, limit As Integer, gap As Integer,
                        Optional cols As Dictionary(Of Integer, Ext布局轨道) = Nothing) As Dictionary(Of Integer, Ext布局轨道)
        Dim start As Func(Of 布局项, Integer) = Function(p) If(horizontal, p.列, p.行)
        Dim span As Func(Of 布局项, Integer) = Function(p) If(horizontal, p.列数, p.行数)
        Dim weights = If(horizontal, 列权重, 行权重)
        Dim tracks As New Dictionary(Of Integer, Ext布局轨道)
        For Each e In items.OrderBy(span)
            Dim n = span(e), first = start(e)
            Dim axisSize = 项轨道(e, horizontal, If(horizontal, 0, 分配宽度(e, 跨度(cols, e.列, e.列数))))
            Dim preferred = axisSize.首选 - CLng(gap) * (n - 1), minimum = axisSize.下限 - CLng(gap) * (n - 1)
            For i = first To first + n - 1
                Dim t As Ext布局轨道 = Nothing
                If Not tracks.TryGetValue(i, t) Then
                    t = New Ext布局轨道 With {.权重 = weights.GetValueOrDefault(i, If(horizontal AndAlso weights.Count = 0, 1, 0))}
                    tracks.Add(i, t)
                End If
                preferred -= t.首选
                minimum -= t.下限
            Next
            For i = first To first + n - 1
                Dim t = tracks(i), rest = first + n - i
                Dim extra = CInt(Math.Max(0L, preferred) \ rest), minExtra = CInt(Math.Max(0L, minimum) \ rest)
                t.首选 += extra
                t.下限 += minExtra
                t.首选 = Math.Max(t.下限, t.首选)
                preferred -= extra
                minimum -= minExtra
            Next
        Next
        Dim axis = tracks.OrderBy(Function(kv) kv.Key).Select(Function(kv) kv.Value).ToArray()
        If limit < 0 Then
            For Each t In axis
                t.尺寸 = If(limit = -2 AndAlso t.权重 > 0, t.下限, t.首选)
            Next
        Else
            If axis.Length > 1 Then gap = Math.Min(gap, limit \ (axis.Length - 1))
            Ext布局轨道.分配(axis, limit - Math.Max(0, axis.Length - 1) * gap)
        End If
        Dim offset = 0
        For Each t In axis
            t.位置 = offset
            offset += t.尺寸 + gap
        Next
        Return tracks
    End Function

    Private Shared Function 总长(tracks As Dictionary(Of Integer, Ext布局轨道)) As Integer
        Return tracks.Values.Select(Function(t) t.位置 + t.尺寸).DefaultIfEmpty().Max()
    End Function

    Protected Overrides Function 内容宽度(gap As Integer) As Integer
        Return 总长(排轴(子项.Where(Function(e) e.可见).ToArray(), True, -1, gap))
    End Function

    Protected Overrides Function 计算内容(area As Rectangle, gap As Integer, apply As Boolean) As Integer
        Dim items = 子项.Where(Function(e) e.可见).ToArray()
        Dim cols = 排轴(items, True, area.Width, gap)
        Dim rows = 排轴(items, False, If(area.Height > 0, area.Height, If(area.Height < 0, -2, -1)), gap, cols)
        If apply Then
            For Each e In items
                放置(e, area.X + cols(e.列).位置, area.Y + rows(e.行).位置, 跨度(cols, e.列, e.列数), 跨度(rows, e.行, e.行数))
            Next
        End If
        Return 总长(rows)
    End Function
End Class
