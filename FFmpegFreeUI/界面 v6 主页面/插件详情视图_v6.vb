Option Strict On
Option Explicit On

Imports System.ComponentModel
Imports System.IO
Imports System.Numerics
Imports LakeUI
Imports Vortice.Direct2D1
Imports DWriteTextAlignment = Vortice.DirectWrite.TextAlignment
Imports DWriteParagraphAlignment = Vortice.DirectWrite.ParagraphAlignment

''' <summary>
''' 插件详情的 LakeUI 5 单 HWND 视图。文字、设置入口与滚动条在同一 GPU surface 中绘制，
''' 滚动时只改变本控件的业务偏移，不移动子 HWND，也不依赖 GDI 透明背景合成。
''' </summary>
Friend NotInheritable Class 插件详情视图_v6
    Inherits Control
    Implements D3D_IGpuRenderable, ID3D12Renderable, D3D_IGpuInvalidationSource, D3D_IBackgroundSourceProvider, V5_IGpuPresentationSource

    Private ReadOnly 标题字体 As New Font("Microsoft YaHei UI", 13.0F, FontStyle.Regular)
    Private ReadOnly 名称字体 As New Font("Microsoft YaHei UI", 12.0F, FontStyle.Regular)
    Private ReadOnly 正文字体 As New Font("Microsoft YaHei UI", 9.0F, FontStyle.Regular)
    Private 数据 As New 插件详情显示数据_v6
    Private 信息行高度 As Integer() = Array.Empty(Of Integer)()
    Private 名称高度 As Integer
    Private Const 路径文字标志 As TextFormatFlags = TextFormatFlags.WordBreak Or TextFormatFlags.NoPrefix
    Private 路径区域 As Rectangle
    Private 路径下划线 As RectangleF() = {}
    Private 描述高度 As Integer
    Private 资料行 As (Caption As String, Value As String, Height As Integer)() = {}
    Private 链接区域 As Rectangle() = {}
    Private 资料高度 As Integer
    Private 悬停链接 As Integer = -1
    Private 按下链接 As Integer = -1
    Private 键盘链接 As Integer = -1
    Private ReadOnly 链接提示 As New ToolTip
    Private 消息框高度 As Integer
    Private 内容总高度 As Integer
    Private 滚动偏移 As Integer
    Private 背景来源 As Control
    Private 设置按钮区域 As RectangleF
    Private 滚动条滑块区域 As RectangleF
    Private 设置按钮悬停 As Boolean
    Private 设置按钮按下 As Boolean
    Private 正在拖动滚动条 As Boolean
    Private 拖动起点Y As Integer
    Private 拖动起点偏移 As Integer

    Public Event 设置入口点击 As EventHandler
    Public Event 链接点击(address As Uri)
    Public Event 文件位置点击(path As String)

    Private ReadOnly Property 可打开文件位置 As Boolean
        Get
            Return Path.IsPathFullyQualified(If(数据.文件路径, ""))
        End Get
    End Property

    Private ReadOnly Property 资料链接 As IReadOnlyList(Of KeyValuePair(Of String, Uri))
        Get
            Return If(数据.扩展元数据?.链接, Array.Empty(Of KeyValuePair(Of String, Uri))())
        End Get
    End Property

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or
                 ControlStyles.AllPaintingInWmPaint Or
                 ControlStyles.OptimizedDoubleBuffer Or
                 ControlStyles.ResizeRedraw Or
                 ControlStyles.SupportsTransparentBackColor Or
                 ControlStyles.Selectable, True)
        DoubleBuffered = True
        BackColor = Color.Transparent
        Dock = DockStyle.Fill
        Margin = Padding.Empty
        TabStop = False
        AccessibleName = "插件详情"
        更新布局测量()
    End Sub

#Region "背景源"
    <Category("LakeUI"),
     Description("GPU 背景采样源。"),
     DefaultValue(GetType(Control), Nothing), Browsable(True)>
    Public Property BackgroundSource As Control
        Get
            Return 背景来源
        End Get
        Set(value As Control)
            If 背景来源 Is value Then Return
            背景来源 = D3D_BackgroundPenetration.SetBackgroundSource(Me, 背景来源, value)
            请求GPU渲染()
        End Set
    End Property

    Public Function TryGetBackgroundSource(ByRef source As Control) As Boolean Implements D3D_IBackgroundSourceProvider.TryGetBackgroundSource
        source = 背景来源
        Return source IsNot Nothing
    End Function

    Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
        If 背景来源 IsNot Nothing Then Return
        MyBase.OnPaintBackground(e)
    End Sub
#End Region

    Public Sub 显示详情(value As 插件详情显示数据_v6)
        If Not String.Equals(数据.文件路径, value?.文件路径, StringComparison.OrdinalIgnoreCase) Then 滚动偏移 = 0
        数据 = If(value, New 插件详情显示数据_v6())
        AccessibleDescription = If(数据.设置入口可用, "当前插件提供设置页", "当前插件未提供设置页")
        TabStop = 数据.设置入口可用 OrElse 资料链接.Count > 0 OrElse 可打开文件位置
        悬停链接 = -1
        按下链接 = -1
        键盘链接 = If(数据.设置入口可用 OrElse Not TabStop, -1, 0)
        链接提示.SetToolTip(Me, Nothing)
        Cursor = Cursors.Default
        If Not 数据.设置入口可用 Then
            设置按钮悬停 = False
            设置按钮按下 = False
        End If
        更新布局测量()
        请求GPU渲染()
    End Sub

    Public Function GetRenderBounds() As Rectangle Implements D3D_IGpuInvalidationSource.GetRenderBounds
        Return New Rectangle(Point.Empty, Size)
    End Function

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        If Not D3D_PaintBridge.PaintRenderable(e, Me, Me) Then
            MyBase.OnPaint(e)
            绘制设计时预览(e.Graphics)
        End If
    End Sub

    Public Sub RenderGpu(context As D3D_PaintContext) Implements D3D_IGpuRenderable.RenderGpu
        If context Is Nothing OrElse ClientSize.Width <= 0 OrElse ClientSize.Height <= 0 Then Return

        Dim fullBounds As New RectangleF(0, 0, ClientSize.Width, ClientSize.Height)
        If Not context.DrawBackgroundSource(Me, 背景来源, fullBounds) Then
            context.FillRectangle(fullBounds, Color.FromArgb(48, 48, 48))
        End If

        绘制详情(New 详情画布(context))
    End Sub

    Public Sub RenderGpu12(context As D3D12_PaintContext) Implements ID3D12Renderable.RenderGpu12
        If context Is Nothing OrElse ClientSize.Width <= 0 OrElse ClientSize.Height <= 0 Then Return

        If 背景来源 Is Nothing OrElse Not context.DrawBackgroundSource(背景来源, ClientRectangle) Then
            context.FillRectangle(ClientRectangle, Color.FromArgb(48, 48, 48))
        End If
        绘制详情(New 详情画布(context, 有效比例))
    End Sub

    Private Sub 绘制详情(context As 详情画布)
        Dim headerHeight = 缩放(40)
        Dim contentWidth = 获取内容宽度()
        绘制固定标题栏(context, contentWidth, headerHeight)

        Dim viewportHeight = Math.Max(0, ClientSize.Height - headerHeight)
        If viewportHeight > 0 Then
            Using context.PushClip(New RectangleF(0, headerHeight, contentWidth, viewportHeight))
                绘制滚动内容(context, contentWidth, headerHeight - 滚动偏移)
            End Using
        End If
        绘制滚动条(context, headerHeight)
    End Sub

    Private Sub 绘制固定标题栏(context As 详情画布, width As Integer, headerHeight As Integer)
        Dim badgeHeight = 缩放(28)
        Dim badgeWidth = Math.Min(Math.Max(缩放(72), 测量单行宽度(数据.状态文本, 正文字体) + 缩放(20)), Math.Max(缩放(72), width \ 2))
        Dim badgeRect As New RectangleF(Math.Max(0, width - badgeWidth), Math.Max(0, (headerHeight - badgeHeight) / 2.0F), badgeWidth, badgeHeight)

        Dim buttonSize = 缩放(30)
        Dim measuredTitleWidth = 测量单行宽度("插件详情", 标题字体)
        Dim preferredLeft = measuredTitleWidth + 缩放(10)
        Dim maximumLeft = Math.Max(0, CInt(badgeRect.Left) - 缩放(8) - buttonSize)
        Dim buttonLeft = Math.Min(preferredLeft, maximumLeft)
        设置按钮区域 = New RectangleF(buttonLeft, Math.Max(0, (headerHeight - buttonSize) / 2.0F), buttonSize, buttonSize)

        context.DrawText("插件详情", 标题字体, Color.Silver,
                         New RectangleF(0, 0, Math.Max(0, 设置按钮区域.Left - 缩放(4)), headerHeight),
                         TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
        context.FillRoundedRectangle(badgeRect, 缩放(9), Color.FromArgb(30, 数据.状态颜色))
        context.DrawText(数据.状态文本, 正文字体, 数据.状态颜色, badgeRect,
                         TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
        绘制设置按钮(context)
    End Sub

    Private Sub 绘制设置按钮(context As 详情画布)
        Dim backgroundColor As Color
        If Not 数据.设置入口可用 Then
            backgroundColor = Color.FromArgb(115, 10, 10, 10)
        ElseIf 设置按钮按下 Then
            backgroundColor = Color.FromArgb(80, 220, 220, 220)
        ElseIf 设置按钮悬停 Then
            backgroundColor = Color.FromArgb(60, 220, 220, 220)
        Else
            backgroundColor = Color.FromArgb(36, 220, 220, 220)
        End If
        context.FillRoundedRectangle(设置按钮区域, 缩放(8), backgroundColor)

        Dim iconColor = If(数据.设置入口可用, Color.CornflowerBlue, Color.FromArgb(105, 115, 120))

        Dim size = Math.Min(设置按钮区域.Width, 设置按钮区域.Height)
        Dim centerX = 设置按钮区域.Left + 设置按钮区域.Width / 2.0F
        Dim centerY = 设置按钮区域.Top + 设置按钮区域.Height / 2.0F
        Dim outerRadius = size * 0.29F
        Dim toothInnerRadius = size * 0.22F
        Dim ringRadius = size * 0.19F
        Dim hubRadius = size * 0.065F
        Dim stroke = Math.Max(1.4F, size * 0.052F)
        For index = 0 To 7
            Dim angle = index * Math.PI / 4.0R
            context.DrawLine(
                New Vector2(centerX + CSng(Math.Cos(angle) * toothInnerRadius), centerY + CSng(Math.Sin(angle) * toothInnerRadius)),
                New Vector2(centerX + CSng(Math.Cos(angle) * outerRadius), centerY + CSng(Math.Sin(angle) * outerRadius)),
                iconColor, stroke)
        Next
        context.StrokeCircle(New Vector2(centerX, centerY), ringRadius, iconColor, stroke)
        context.StrokeCircle(New Vector2(centerX, centerY), hubRadius, iconColor, stroke)
    End Sub

    Private Sub 绘制滚动内容(context As 详情画布, width As Integer, startY As Integer)
        Dim y = startY
        context.DrawText(数据.名称, 名称字体, Color.Silver, New RectangleF(0, y, width, 名称高度),
                         TextFormatFlags.WordBreak Or TextFormatFlags.EndEllipsis Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix)
        y += 名称高度

        Dim fileHeight = 缩放(28)
        context.DrawText(数据.文件名, 正文字体, Color.FromArgb(140, 255, 255, 255), New RectangleF(0, y, width, fileHeight),
                         TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
        y += fileHeight
        绘制插件资料(context, width, startY, y)
        y += 资料高度

        Dim separatorHeight = 缩放(12)
        context.FillRectangle(New RectangleF(0, y + separatorHeight / 2.0F, width, Math.Max(1.0F, 有效比例)), Color.FromArgb(80, 220, 220, 220))
        y += separatorHeight

        Dim rows = If(数据.信息行, Array.Empty(Of KeyValuePair(Of String, String))())
        Dim captionWidth = Math.Max(缩放(86), CInt(width * 0.46F))
        For index = 0 To rows.Count - 1
            Dim rowHeight = If(index < 信息行高度.Length, 信息行高度(index), 缩放(32))
            context.DrawText(rows(index).Key, 正文字体, Color.FromArgb(140, 255, 255, 255), New RectangleF(0, y, captionWidth, rowHeight),
                             TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
            context.DrawText(rows(index).Value, 正文字体, Color.Silver, New RectangleF(captionWidth, y, Math.Max(0, width - captionWidth), rowHeight),
                             TextFormatFlags.WordBreak Or TextFormatFlags.EndEllipsis Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix)
            y += rowHeight
        Next

        Dim sectionTitleHeight = 缩放(30)
        context.DrawText("文件位置", 正文字体, Color.FromArgb(140, 255, 255, 255), New RectangleF(0, y, width, sectionTitleHeight),
                         TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix)
        Dim pathRect As RectangleF = 路径区域
        pathRect.Offset(0, startY)
        If 可打开文件位置 Then
            Dim pathIndex = 链接区域.Length
            If pathIndex = 悬停链接 OrElse (Focused AndAlso pathIndex = 键盘链接) Then
                context.FillRoundedRectangle(pathRect, 缩放(6), Color.FromArgb(24, Color.CornflowerBlue))
            End If
        End If
        Dim pathColor = If(可打开文件位置, Color.LightSkyBlue, Color.Silver)
        context.DrawText(数据.文件路径, 正文字体, pathColor, pathRect, 路径文字标志)
        For Each segment In 路径下划线
            Dim underline = segment
            underline.Offset(pathRect.X, pathRect.Y)
            context.FillRectangle(underline, pathColor)
        Next
        y = startY + 路径区域.Bottom

        context.DrawText(数据.消息标题, 正文字体, 数据.消息标题颜色, New RectangleF(0, y, width, sectionTitleHeight),
                         TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
        y += sectionTitleHeight
        Dim messageRect As New RectangleF(0, y, width, 消息框高度)
        context.FillRoundedRectangle(messageRect, 缩放(8), 数据.消息背景颜色)
        messageRect.Inflate(-缩放(12), -缩放(9))
        context.DrawText(数据.消息内容, 正文字体, 数据.消息文字颜色, messageRect,
                         TextFormatFlags.WordBreak Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
    End Sub

    Private Sub 绘制插件资料(context As 详情画布, width As Integer, startY As Integer, y As Integer)
        If 描述高度 > 0 Then
            context.DrawText(数据.扩展元数据.描述, 正文字体, Color.Silver, New RectangleF(0, y, width, 描述高度),
                             TextFormatFlags.WordBreak Or TextFormatFlags.NoPrefix)
            y += 描述高度
        End If

        Dim labelWidth = 缩放(56)
        For Each row In 资料行
            context.DrawText(row.Caption, 正文字体, Color.FromArgb(140, 255, 255, 255),
                             New RectangleF(0, y, labelWidth, row.Height), TextFormatFlags.NoPrefix)
            context.DrawText(row.Value, 正文字体, Color.Silver, New RectangleF(labelWidth, y, Math.Max(0, width - labelWidth), row.Height),
                             TextFormatFlags.WordBreak Or TextFormatFlags.NoPrefix)
            y += row.Height
        Next

        Dim links = 资料链接
        For index = 0 To 链接区域.Length - 1
            Dim rect As RectangleF = 链接区域(index)
            rect.Offset(0, startY)
            If rect.Bottom <= 缩放(40) OrElse rect.Top >= ClientSize.Height Then Continue For
            Dim highlight = index = 悬停链接 OrElse (Focused AndAlso index = 键盘链接)
            Dim opacity = If(index = 按下链接, 55, If(highlight, 40, 22))
            context.FillRoundedRectangle(rect, 缩放(6), Color.FromArgb(opacity, Color.CornflowerBlue))
            rect.Inflate(-缩放(8), 0)
            context.DrawText(links(index).Key, 正文字体, Color.LightSkyBlue, rect,
                             TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
        Next
    End Sub

    Private Sub 绘制滚动条(context As 详情画布, headerHeight As Integer)
        Dim maximum = 最大滚动偏移()
        If maximum <= 0 Then
            滚动条滑块区域 = RectangleF.Empty
            Return
        End If

        Dim barWidth = 缩放(8)
        Dim margin = 缩放(3)
        Dim trackTop = headerHeight + margin
        Dim trackHeight = Math.Max(1, ClientSize.Height - trackTop - margin)
        Dim trackRect As New RectangleF(ClientSize.Width - barWidth, trackTop, barWidth, trackHeight)
        Dim viewportHeight = Math.Max(1, ClientSize.Height - headerHeight)
        Dim thumbHeight = Math.Max(缩放(30), CInt(Math.Round(trackHeight * Math.Min(1.0R, viewportHeight / CDbl(Math.Max(1, 内容总高度))))))
        Dim travel = Math.Max(0, trackHeight - thumbHeight)
        Dim thumbTop = trackTop + If(maximum = 0, 0, CSng(travel * (滚动偏移 / CDbl(maximum))))
        滚动条滑块区域 = New RectangleF(trackRect.Left, thumbTop, barWidth, thumbHeight)

        context.FillRoundedRectangle(trackRect, barWidth / 2.0F, Color.FromArgb(30, 220, 220, 220))
        context.FillRoundedRectangle(滚动条滑块区域, barWidth / 2.0F, Color.FromArgb(105, 220, 220, 220))
    End Sub

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        清除链接悬停()
        更新布局测量()
        请求GPU渲染()
    End Sub

    Protected Overrides Sub OnDpiChangedAfterParent(e As EventArgs)
        MyBase.OnDpiChangedAfterParent(e)
        清除链接悬停()
        更新布局测量()
        请求GPU渲染()
    End Sub

    Protected Overrides Sub OnMouseWheel(e As MouseEventArgs)
        MyBase.OnMouseWheel(e)
        If 最大滚动偏移() <= 0 OrElse e.Delta = 0 Then Return
        Dim steps = Math.Max(1, Math.Abs(e.Delta) \ SystemInformation.MouseWheelScrollDelta)
        Dim direction = If(e.Delta > 0, -1, 1)
        设置滚动偏移(滚动偏移 + direction * steps * 缩放(48))
    End Sub

    Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
        MyBase.OnMouseMove(e)
        If 正在拖动滚动条 Then
            Dim maximum = 最大滚动偏移()
            Dim trackHeight = Math.Max(1.0F, ClientSize.Height - 缩放(40) - 缩放(6))
            Dim travel = Math.Max(1.0F, trackHeight - 滚动条滑块区域.Height)
            设置滚动偏移(拖动起点偏移 + CInt(Math.Round((e.Y - 拖动起点Y) * maximum / travel)))
            Return
        End If

        Dim hover = 数据.设置入口可用 AndAlso 设置按钮区域.Contains(e.Location)
        Dim link = 查找链接(e.Location)
        If hover <> 设置按钮悬停 OrElse link <> 悬停链接 Then
            设置按钮悬停 = hover
            悬停链接 = link
            Cursor = If(hover OrElse link >= 0, Cursors.Hand, Cursors.Default)
            链接提示.SetToolTip(Me, If(link < 0, Nothing,
                If(link = 链接区域.Length, "在资源管理器中打开文件位置", 资料链接(link).Value.AbsoluteUri)))
            请求GPU渲染()
        End If
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        If 正在拖动滚动条 Then Return
        If 设置按钮悬停 OrElse 设置按钮按下 OrElse 悬停链接 >= 0 OrElse 按下链接 >= 0 Then
            设置按钮悬停 = False
            设置按钮按下 = False
            悬停链接 = -1
            按下链接 = -1
            链接提示.SetToolTip(Me, Nothing)
            Cursor = Cursors.Default
            请求GPU渲染()
        End If
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        If e.Button <> MouseButtons.Left Then Return
        If 数据.设置入口可用 AndAlso 设置按钮区域.Contains(e.Location) Then
            设置按钮按下 = True
            键盘链接 = -1
            Focus()
            请求GPU渲染()
            Return
        End If
        按下链接 = 查找链接(e.Location)
        If 按下链接 >= 0 Then
            键盘链接 = 按下链接
            Focus()
            请求GPU渲染()
            Return
        End If
        If Not 滚动条滑块区域.IsEmpty AndAlso 滚动条滑块区域.Contains(e.Location) Then
            正在拖动滚动条 = True
            拖动起点Y = e.Y
            拖动起点偏移 = 滚动偏移
            Capture = True
        ElseIf 最大滚动偏移() > 0 AndAlso e.X >= ClientSize.Width - 缩放(12) Then
            设置滚动偏移(滚动偏移 + If(e.Y < 滚动条滑块区域.Top, -1, 1) * Math.Max(缩放(64), ClientSize.Height - 缩放(80)))
        End If
    End Sub

    Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
        MyBase.OnMouseUp(e)
        If e.Button <> MouseButtons.Left Then Return
        If 正在拖动滚动条 Then
            正在拖动滚动条 = False
            Capture = False
        End If
        If 按下链接 >= 0 Then
            Dim index = 按下链接
            按下链接 = -1
            请求GPU渲染()
            If 查找链接(e.Location) = index Then 激活链接(index)
            Return
        End If
        If 设置按钮按下 Then
            Dim shouldOpen = 数据.设置入口可用 AndAlso 设置按钮区域.Contains(e.Location)
            设置按钮按下 = False
            请求GPU渲染()
            If shouldOpen Then RaiseEvent 设置入口点击(Me, EventArgs.Empty)
        End If
    End Sub

    Protected Overrides Function ProcessDialogKey(keyData As Keys) As Boolean
        If (keyData And (Keys.KeyCode Or Keys.Control Or Keys.Alt)) = Keys.Tab Then
            Dim direction = If((keyData And Keys.Shift) = Keys.Shift, -1, 1)
            Dim nextIndex = 键盘链接 + direction
            Dim linkCount = 链接区域.Length + If(可打开文件位置, 1, 0)
            If nextIndex >= If(数据.设置入口可用, -1, 0) AndAlso nextIndex < linkCount Then
                键盘链接 = nextIndex
                确保键盘链接可见()
                请求GPU渲染()
                Return True
            End If
        ElseIf (keyData = Keys.Enter OrElse keyData = Keys.Space) AndAlso 键盘链接 >= 0 Then
            激活链接(键盘链接)
            Return True
        ElseIf (keyData = Keys.Enter OrElse keyData = Keys.Space) AndAlso 数据.设置入口可用 Then
            RaiseEvent 设置入口点击(Me, EventArgs.Empty)
            Return True
        End If
        Return MyBase.ProcessDialogKey(keyData)
    End Function

    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        If (e.KeyCode = Keys.Space OrElse e.KeyCode = Keys.Enter) AndAlso ProcessDialogKey(e.KeyData) Then
            e.SuppressKeyPress = True
            Return
        End If
        MyBase.OnKeyDown(e)
    End Sub

    Protected Overrides Sub OnGotFocus(e As EventArgs)
        MyBase.OnGotFocus(e)
        If 按下链接 < 0 Then 确保键盘链接可见()
        请求GPU渲染()
    End Sub

    Protected Overrides Sub OnLostFocus(e As EventArgs)
        MyBase.OnLostFocus(e)
        键盘链接 = If(数据.设置入口可用 OrElse Not TabStop, -1, 0)
        请求GPU渲染()
    End Sub

    Private Function 查找链接(mouse As Point) As Integer
        Dim header = 缩放(40)
        If mouse.Y < header OrElse mouse.Y >= ClientSize.Height Then Return -1
        Dim contentPoint As New Point(mouse.X, mouse.Y - header + 滚动偏移)
        Dim index = Array.FindIndex(链接区域, Function(bounds) bounds.Contains(contentPoint))
        If index < 0 AndAlso 可打开文件位置 AndAlso 路径区域.Contains(contentPoint) Then Return 链接区域.Length
        Return index
    End Function

    Private Sub 激活链接(index As Integer)
        If index < 链接区域.Length Then
            RaiseEvent 链接点击(资料链接(index).Value)
        ElseIf 可打开文件位置 Then
            RaiseEvent 文件位置点击(数据.文件路径)
        End If
    End Sub

    Private Sub 确保键盘链接可见()
        If 键盘链接 < 0 Then Return
        Dim bounds = If(键盘链接 = 链接区域.Length, 路径区域, 链接区域(键盘链接))
        Dim viewport = Math.Max(1, ClientSize.Height - 缩放(40))
        Dim minimum = Math.Min(bounds.Top, Math.Max(0, bounds.Bottom - viewport))
        设置滚动偏移(Math.Clamp(滚动偏移, minimum, bounds.Top))
    End Sub

    Protected Overrides Sub OnVisibleChanged(e As EventArgs)
        MyBase.OnVisibleChanged(e)
        If Not Visible Then D3D_BackgroundPenetration.UnregisterConsumer(Me, 背景来源)
    End Sub

    Protected Overrides Sub OnHandleDestroyed(e As EventArgs)
        D3D_BackgroundPenetration.UnregisterConsumer(Me, 背景来源)
        MyBase.OnHandleDestroyed(e)
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            D3D_BackgroundPenetration.UnregisterConsumer(Me, 背景来源)
            标题字体.Dispose()
            名称字体.Dispose()
            正文字体.Dispose()
            链接提示.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    Private 有效比例 As Single = 1.0F

    Private Sub 更新布局测量()
        有效比例 = D3D_D2DInterop.GetCurrentDpiScale(Me)
        Dim width = Math.Max(缩放(120), 获取内容宽度())
        名称高度 = 测量多行高度(数据.名称, 名称字体, width, 缩放(38), 缩放(62))

        Dim rows = If(数据.信息行, Array.Empty(Of KeyValuePair(Of String, String))())
        Dim valueWidth = Math.Max(缩放(70), width - Math.Max(缩放(86), CInt(width * 0.46F)))
        If rows.Count = 0 Then
            信息行高度 = Array.Empty(Of Integer)()
        Else
            ReDim 信息行高度(rows.Count - 1)
            For index = 0 To rows.Count - 1
                信息行高度(index) = 测量多行高度(rows(index).Value, 正文字体, valueWidth, 缩放(32), 缩放(54))
            Next
        End If

        消息框高度 = 测量多行高度(数据.消息内容, 正文字体, Math.Max(缩放(40), width - 缩放(24)), 缩放(70), 缩放(220)) + 缩放(18)
        测量插件资料()

        Dim pathWidth = 获取内容宽度()
        Dim measuredPath = D3D_TextInterop.MeasureText(数据.文件路径, 正文字体,
            New Size(pathWidth, Integer.MaxValue), 路径文字标志, 有效比例)
        Dim pathTop = 名称高度 + 缩放(28) + 资料高度 + 缩放(12) + 信息行高度.Sum() + 缩放(30)
        路径区域 = New Rectangle(0, pathTop, pathWidth, Math.Max(缩放(24), measuredPath.Height + 缩放(4)))
        路径下划线 = 测量路径下划线(pathWidth)
        内容总高度 = 路径区域.Bottom + 缩放(30) + 消息框高度 + 缩放(8)
        滚动偏移 = Math.Min(滚动偏移, 最大滚动偏移())
    End Sub

    Private Function 测量路径下划线(width As Integer) As RectangleF()
        If Not 可打开文件位置 Then Return {}

        Dim dpiScale = 有效比例
        Dim size = D3D_D2DInterop.GetDWriteFontSizePx(正文字体, dpiScale)
        Dim lineHeight = CSng(Math.Ceiling(D3D_D2DInterop.GetDWriteLineHeightPx(正文字体, dpiScale)))
        Dim family = 正文字体.FontFamily
        Dim baseline = Math.Clamp(CSng(Math.Ceiling(size * family.GetCellAscent(正文字体.Style) / family.GetEmHeight(正文字体.Style))), 1.0F, lineHeight)
        Dim thickness = Math.Max(1.0F, dpiScale * 0.75F)
        Dim factory = D3D_D2DInterop.GetDWriteFactory()
        Using format = factory.CreateTextFormat(family.Name, size)
            format.WordWrapping = Vortice.DirectWrite.WordWrapping.Wrap
            format.SetLineSpacing(Vortice.DirectWrite.LineSpacingMethod.Uniform, lineHeight, baseline)
            Using layout = factory.CreateTextLayout(数据.文件路径, format, CSng(width), 100000.0F)
                ' 按 DirectWrite 的实际换行位置生成线段，绘制时与路径文字一起滚动。
                Return layout.HitTestTextRange(0UI, CUInt(数据.文件路径.Length), 0.0F, 0.0F).
                    Where(Function(run) run.Width > 0).
                    GroupBy(Function(run) run.Top).
                    Select(Function(line)
                               Dim left = line.Min(Function(run) run.Left)
                               Dim right = Math.Min(CSng(width), line.Max(Function(run) run.Left + run.Width))
                               Return New RectangleF(left, line.Key + baseline + dpiScale, right - left, thickness)
                           End Function).
                    Where(Function(rect) rect.Width > 0).
                    ToArray()
            End Using
        End Using
    End Function

    Private Sub 测量插件资料()
        Dim metadata = 数据.扩展元数据
        Dim width = 获取内容宽度()
        Dim description = If(metadata?.描述, "")
        描述高度 = If(description.Length = 0, 0, 测量多行高度(description, 正文字体, width, 缩放(24), Integer.MaxValue) + 缩放(6))

        Dim valueWidth = Math.Max(1, width - 缩放(56))
        资料行 = {("作者", metadata?.作者), ("贡献者", metadata?.贡献者), ("许可证", metadata?.许可证)}.
            Where(Function(pair) Not String.IsNullOrEmpty(pair.Item2)).
            Select(Function(pair) (pair.Item1, pair.Item2, 测量多行高度(pair.Item2, 正文字体, valueWidth, 缩放(22), Integer.MaxValue))).
            ToArray()

        Dim top = 名称高度 + 缩放(28)
        Dim bottom = top + 描述高度 + 资料行.Sum(Function(row) row.Height)
        Dim links = 资料链接
        If links.Count = 0 Then
            链接区域 = {}
        Else
            ReDim 链接区域(links.Count - 1)
            Dim x = 0
            Dim y = bottom + 缩放(4)
            Dim gap = 缩放(6)
            Dim height = 缩放(26)
            For index = 0 To links.Count - 1
                Dim linkWidth = Math.Min(width, 测量单行宽度(links(index).Key, 正文字体) + 缩放(18))
                If x <> 0 AndAlso x + linkWidth > width Then
                    x = 0
                    y += height + gap
                End If
                链接区域(index) = New Rectangle(x, y, linkWidth, height)
                x += linkWidth + gap
            Next
            bottom = y + height + gap
        End If
        资料高度 = bottom - top
    End Sub

    Private Function 获取内容宽度() As Integer
        Return Math.Max(1, ClientSize.Width - 缩放(14))
    End Function

    Private Function 最大滚动偏移() As Integer
        Return Math.Max(0, 内容总高度 - Math.Max(0, ClientSize.Height - 缩放(40)))
    End Function

    Private Sub 设置滚动偏移(value As Integer)
        Dim nextValue = Math.Max(0, Math.Min(最大滚动偏移(), value))
        If nextValue = 滚动偏移 Then Return
        滚动偏移 = nextValue
        清除链接悬停()
        请求GPU渲染()
    End Sub

    Private Sub 清除链接悬停()
        If 悬停链接 < 0 Then Return
        悬停链接 = -1
        链接提示.Hide(Me)
        链接提示.SetToolTip(Me, Nothing)
        Cursor = Cursors.Default
    End Sub

    Private Sub 请求GPU渲染()
        If IsDisposed Then Return
        D3D_RenderCore.RequestRender(Me, New Rectangle(Point.Empty, Size))
    End Sub

    Private Function 测量多行高度(text As String, font As Font, width As Integer, minimum As Integer, maximum As Integer) As Integer
        Dim proposedSize As New Size(Math.Max(1, width), 10000)
        Dim measured = D3D_TextInterop.MeasureText(If(text, "-"), font, proposedSize,
                                                TextFormatFlags.NoPrefix Or TextFormatFlags.WordBreak Or TextFormatFlags.TextBoxControl, 有效比例)
        Return Math.Max(minimum, Math.Min(maximum, measured.Height + 缩放(2)))
    End Function

    Private Function 测量单行宽度(text As String, font As Font) As Integer
        Return D3D_TextInterop.MeasureText(If(text, ""), font, New Size(Integer.MaxValue, Integer.MaxValue),
                                        TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine, 有效比例).Width
    End Function

    ''' <summary>仅用于 VS 设计器或 V5 设备不可用时的静态预览；正常运行不进入此路径。</summary>
    Private Sub 绘制设计时预览(graphics As Graphics)
        If graphics Is Nothing OrElse ClientSize.Width <= 0 OrElse ClientSize.Height <= 0 Then Return
        graphics.Clear(Color.FromArgb(48, 48, 48))
        TextRenderer.DrawText(graphics, "插件详情", 标题字体,
                              New Rectangle(0, 0, Math.Max(1, ClientSize.Width - 缩放(90)), 缩放(40)),
                              Color.Silver,
                              TextFormatFlags.NoPrefix Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis)
        TextRenderer.DrawText(graphics, 数据.名称, 名称字体,
                              New Rectangle(0, 缩放(40), ClientSize.Width, Math.Max(1, 名称高度)),
                              Color.Silver,
                              TextFormatFlags.NoPrefix Or TextFormatFlags.WordBreak Or TextFormatFlags.EndEllipsis)
    End Sub

    ' 两种 LakeUI 后端共享同一组布局和点击区域，只在绘制入口适配原生上下文。
    Private Structure 详情画布
        Private ReadOnly dx11 As D3D_PaintContext
        Private ReadOnly dx12 As D3D12_PaintContext
        Private ReadOnly dpiScale As Single

        Public Sub New(context As D3D_PaintContext)
            dx11 = context
        End Sub

        Public Sub New(context As D3D12_PaintContext, scale As Single)
            dx12 = context
            dpiScale = scale
        End Sub

        Public Function PushClip(bounds As RectangleF) As IDisposable
            Return If(dx12 IsNot Nothing, dx12.PushClip(bounds), dx11.PushClip(bounds))
        End Function

        Public Sub FillRectangle(bounds As RectangleF, color As Color)
            If dx12 IsNot Nothing Then
                dx12.FillRectangle(bounds, color)
            Else
                dx11.FillRectangle(bounds, color)
            End If
        End Sub

        Public Sub FillRoundedRectangle(bounds As RectangleF, radius As Single, color As Color)
            If dx12 IsNot Nothing Then
                dx12.FillRoundedRectangle(bounds, radius, color)
            Else
                dx11.FillRoundedRectangle(bounds, radius, color)
            End If
        End Sub

        Public Sub DrawText(value As String, font As Font, color As Color, bounds As RectangleF, flags As TextFormatFlags)
            If dx12 Is Nothing Then
                dx11.DrawText(value, font, color, bounds, flags)
                Return
            End If
            Dim alignment = If((flags And TextFormatFlags.HorizontalCenter) <> 0, DWriteTextAlignment.Center, DWriteTextAlignment.Leading)
            Dim vertical = If((flags And TextFormatFlags.VerticalCenter) <> 0, DWriteParagraphAlignment.Center, DWriteParagraphAlignment.Near)
            dx12.DrawText(value, font, color, bounds, dpiScale, alignment, vertical,
                          wordWrap:=(flags And TextFormatFlags.WordBreak) <> 0,
                          trim:=(flags And TextFormatFlags.EndEllipsis) <> 0)
        End Sub

        Public Sub DrawLine(start As Vector2, finish As Vector2, color As Color, width As Single)
            If dx12 IsNot Nothing Then
                dx12.DrawLine(start, finish, color, width)
            Else
                Dim brush = dx11.Compositor.BrushCache.GetSolidBrush(dx11.DeviceContext, color, dx11.DeviceGeneration)
                dx11.DeviceContext.DrawLine(start, finish, brush, width)
            End If
        End Sub

        Public Sub StrokeCircle(center As Vector2, radius As Single, color As Color, width As Single)
            If dx12 IsNot Nothing Then
                dx12.StrokeEllipse(New RectangleF(center.X - radius, center.Y - radius, 2 * radius, 2 * radius), color, width)
            Else
                Dim brush = dx11.Compositor.BrushCache.GetSolidBrush(dx11.DeviceContext, color, dx11.DeviceGeneration)
                dx11.DeviceContext.DrawEllipse(New Ellipse(center, radius, radius), brush, width)
            End If
        End Sub
    End Structure

    Private Function 缩放(value As Integer) As Integer
        Return Math.Max(1, CInt(Math.Round(value * 有效比例)))
    End Function
End Class
