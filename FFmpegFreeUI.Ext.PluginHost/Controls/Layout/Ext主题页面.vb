Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

' 页面只负责纵向滚动和分区宽度。ModernPanel 维护滚动偏移，分区不自行修改页面坐标。
Friend NotInheritable Class Ext主题页面
    Inherits Ext背景底板
    Implements IExtPage

    Friend Property 导航 As Ext主题导航
    Private ReadOnly 卡片间距 As New List(Of Control)

    Public Sub New(accessibleName As String)
        底板.AccessibleName = accessibleName
        底板.ScrollBarMode = ModernPanel.ScrollMode.Vertical
        底板.Padding = New Padding(20)
        AddHandler 底板.VisibleChanged, Sub()
                                        If 底板.Visible Then 底板.PerformLayout()
                                    End Sub
    End Sub

    Private 填充布局 As Boolean

    Public Sub SetLayout(layout As IExtLayout) Implements IExtPage.SetLayout
        If 底板.Controls.Count <> 0 OrElse 填充布局 Then Throw New InvalidOperationException("SetLayout 需要空白页面。")
        Dim item = 取新控件(Of Ext主题布局)(layout)
        底板.SuspendLayout()
        Try
            底板.Padding = Padding.Empty
            item.填满页面 = True
            item.Control.Dock = DockStyle.Top
            AddHandler 底板.SizeChanged, Sub() item.尺寸更新()
            底板.Controls.Add(item.Control)
            填充布局 = True
            item.尺寸更新()
        Finally
            底板.ResumeLayout(True)
        End Try
    End Sub

    Public Sub AddLayout(layout As IExtLayout) Implements IExtPage.AddLayout
        添加内容(取新控件(Of Ext主题布局)(layout))
    End Sub

    Public Sub AddSection(section As IExtSection) Implements IExtPage.AddSection
        添加内容(取新控件(Of Ext主题分区)(section))
    End Sub

    Private Sub 添加内容(item As Ext主题控件)
        If 填充布局 Then Throw New InvalidOperationException("SetLayout 页面不可再追加独立内容。")
        底板.SuspendLayout()
        Try
            ' 卡片自身的底色到圆角为止。间距独立且透明，不创建 GPU 呈现表面。
            Dim previous = If(底板.Controls.Count = 0, Nothing, TryCast(查找(底板.Controls(0)), Ext主题分区))
            If previous IsNot Nothing AndAlso previous.有底色 Then
                Dim gap As Control = New ModernPanel With {
                    .Dock = DockStyle.Top, .BackColor = Color.Transparent, .BackColor1 = Color.Transparent,
                    .BorderSize = 0, .TabStop = False, .Visible = previous.Visible,
                    .TransparentRenderMode = ModernPanel.TransparentRenderModeEnum.SkipWhenFullyTransparent
                }
                gap.Height = 像素(Control, 20)
                卡片间距.Add(gap)
                AddHandler previous.需排版, Sub() gap.Visible = previous.Visible
                底板.Controls.Add(gap)
                底板.Controls.SetChildIndex(gap, 0)
            End If
            item.Control.Dock = DockStyle.Top
            底板.Controls.Add(item.Control)
            底板.Controls.SetChildIndex(item.Control, 0)
        Finally
            底板.ResumeLayout(True)
        End Try
    End Sub

    Friend Overrides Sub 尺寸更新()
        If 底板 Is Nothing Then Return
        For Each gap In 卡片间距
            If Not gap.IsDisposed Then gap.Height = 像素(Control, 20)
        Next
    End Sub
End Class

' 分区仅负责排版。全透明时由 LakeUI 向底板转发背景采样，滚动时不再移动一整块独立的呈现表面。
Friend NotInheritable Class Ext主题分区
    Inherits Ext可静默控件
    Implements IExtSection

    Private ReadOnly 面板 As ModernPanel
    Private ReadOnly 标题栏 As Ext主题标签
    Private ReadOnly 帮助栏 As Ext主题标签
    Private ReadOnly 内容 As New List(Of Func(Of Integer, Integer, Integer))
    Private ReadOnly 操作 As New List(Of Ext主题按钮)
    Private 正在排版 As Boolean
    Private 上次宽度 As Integer
    Friend Property 嵌入参数面板 As Boolean
    Friend ReadOnly Property 有底色 As Boolean
    Friend ReadOnly Property 内距 As Integer
        Get
            Return If(有底色, 像素(Control, 15), 0)
        End Get
    End Property
    Private 标题 As String
    Private 说明 As String

    Private Shared Function 创建底板(options As ExtSectionOptions) As ModernPanel
        Dim fill = Color.Transparent
        Select Case options?.Surface
            Case ExtSurfaceStyle.Card : fill = 表面(40)
            Case ExtSurfaceStyle.Subtle : fill = 表面(20)
            Case ExtSurfaceStyle.Contrast : fill = Color.FromArgb(120, Color.Black)
        End Select
        fill = If(options?.SurfaceColor, fill)
        Return New ModernPanel With {
            .BackColor = Color.Transparent, .BackColor1 = fill, .BorderSize = 0,
            .TransparentRenderMode = If(fill.A = 0, ModernPanel.TransparentRenderModeEnum.SkipWhenFullyTransparent, ModernPanel.TransparentRenderModeEnum.Normal),
            .BorderRadius = If(fill.A = 0, 0, 10), .Width = 480, .ScrollBarMode = ModernPanel.ScrollMode.None
        }
    End Function

    Public Sub New(title As String, options As ExtSectionOptions)
        MyBase.New(创建底板(options))
        面板 = DirectCast(Control, ModernPanel)
        有底色 = 面板.BorderRadius > 0
        AddHandler 面板.ControlAdded, Sub(sender, e)
                                         ' 自绘或原生插件控件可能依赖父窗口的实体表面。仅纯工厂分区可省略它。
                                         If 查找(e.Control) Is Nothing Then 面板.TransparentRenderMode = ModernPanel.TransparentRenderModeEnum.Normal
                                     End Sub
        标题栏 = 新说明()
        标题栏.ToolTip = options?.ToolTip
        帮助栏 = 新说明()
        标题 = If(title, "")
        说明 = options?.Description
        更新标题()
        Help = options?.Help
        AddHandler 面板.SizeChanged, Sub()
                                       If 上次宽度 <> Control.ClientSize.Width Then 排版()
                                   End Sub
        AddHandler 面板.VisibleChanged, Sub()
                                          If 面板.Visible Then 排版()
                                      End Sub
        排版()
    End Sub

    Friend Function 新说明() As Ext主题标签
        Dim label As New Ext主题标签("", ExtControlTone.Default)
        界面主题_v6.更新插件前景(label.Control, 提示色)
        接管(label)
        Return label
    End Function

    Friend Sub 接管(item As Ext主题控件)
        item.Control.TabIndex = Control.Controls.Count
        Control.Controls.Add(item.Control)
        AddHandler item.需排版, AddressOf 排版
    End Sub

    Public Property Title As String Implements IExtSection.Title
        Get
            Return 标题
        End Get
        Set(value As String)
            标题 = If(value, "")
            更新标题()
            排版()
        End Set
    End Property

    Public Property Description As String Implements IExtSection.Description
        Get
            Return 说明
        End Get
        Set(value As String)
            说明 = value
            更新标题()
            排版()
        End Set
    End Property

    Private Sub 更新标题()
        Dim html = If(标题.Length = 0, "", $"<span style=""font-size:13; color:Silver"">{纯文本(标题)}</span>")
        If Not String.IsNullOrEmpty(说明) Then html &= If(标题.Length = 0, "", "   ") & 纯文本(说明)
        界面主题_v6.更新插件标题(DirectCast(标题栏.Control, HtmlColorLabel), html)
        标题栏.Visible = html.Length > 0
    End Sub

    Public Property Help As String Implements IExtSection.Help
        Get
            Return 帮助栏.Text
        End Get
        Set(value As String)
            帮助栏.Text = value
            帮助栏.Visible = Not String.IsNullOrEmpty(value)
        End Set
    End Property

    Public Function AddEditor(editor As IExtEditor, Optional options As ExtFieldOptions = Nothing) As IExtField Implements IExtSection.AddEditor
        Dim group As New Ext主题字段组(Me, False)
        Dim field = group.AddField(editor, options)
        内容.Add(AddressOf group.排列)
        排版()
        Return field
    End Function

    Public Function AddFieldGroup() As IExtFieldGroup Implements IExtSection.AddFieldGroup
        Dim group As New Ext主题字段组(Me, True)
        内容.Add(AddressOf group.排列)
        Return group
    End Function

    Public Sub AddLayout(layout As IExtLayout) Implements IExtSection.AddLayout
        Dim item = 取新控件(Of Ext主题布局)(layout)
        接管(item)
        内容.Add(Function(y, width)
                   If Not item.Visible Then Return y
                   Dim top = 起点(y)
                   Dim height = item.测量高度(width)
                   item.Control.SetBounds(内距, top, width, height)
                   Return If(height > 0, top + height, y)
               End Function)
        排版()
    End Sub

    Public Sub AddLabel(label As IExtLabel) Implements IExtSection.AddLabel
        Dim item = 取新控件(Of Ext主题标签)(label)
        接管(item)
        内容.Add(Function(y, width) 排列说明(item, y, width))
        排版()
    End Sub

    Public Sub AddAction(button As IExtButton) Implements IExtSection.AddAction
        Dim item = 取新控件(Of Ext主题按钮)(button)
        接管(item)
        操作.Add(item)
        排版()
    End Sub

    Public Sub AddCustomControl(view As Control, Optional preferredHeight As Integer? = Nothing) Implements IExtSection.AddCustomControl
        ArgumentNullException.ThrowIfNull(view)
        If view.IsDisposed OrElse view.Parent IsNot Nothing OrElse view Is Control OrElse
           (TypeOf view Is Form AndAlso DirectCast(view, Form).TopLevel) OrElse 查找(view) IsNot Nothing Then
            Throw New ArgumentException("请传入尚未挂载的自定义子控件，主题控件请用对应的 Add 方法。", NameOf(view))
        End If
        If preferredHeight.HasValue AndAlso preferredHeight.Value < 1 Then Throw New ArgumentOutOfRangeException(NameOf(preferredHeight))
        检查挂载(view)
        view.Dock = DockStyle.None
        view.Anchor = AnchorStyles.Top Or AnchorStyles.Left
        view.TabIndex = Control.Controls.Count
        Control.Controls.Add(view)
        Dim initial = Math.Max(1, view.Height)
        内容.Add(Function(y, width)
                   If view.IsDisposed OrElse view.Parent IsNot Control Then Return y
                   Dim height = If(preferredHeight.HasValue, 像素(Control, preferredHeight.Value), view.GetPreferredSize(New Size(width, 0)).Height)
                   If height <= 0 Then height = initial
                   Dim top = 起点(y)
                   view.SetBounds(内距, top, width, height)
                   Return top + height
               End Function)
        排版()
    End Sub

    Friend Overrides Sub 尺寸更新()
        排版()
    End Sub

    Friend Function 起点(y As Integer) As Integer
        Return If(y = 0, 内距, y + 像素(Control, 10))
    End Function

    Private Function 排列说明(item As Ext主题标签, y As Integer, width As Integer, Optional topInset As Integer = 0) As Integer
        If Not item.Visible Then Return y
        Dim top = 起点(y) + topInset
        Dim height = 标签高度(item.Control, width)
        item.Control.SetBounds(内距, top, width, height)
        Return top + height
    End Function

    Friend Shared Function 标签高度(view As Control, width As Integer) As Integer
        Dim label = DirectCast(view, HtmlColorLabel)
        Return label.GetPreferredSizeForText(label.Text, New Size(Math.Max(1, width), 0)).Height + 像素(view, 2)
    End Function

    Friend Sub 排版()
        If 正在排版 OrElse Control.IsDisposed OrElse Control.Disposing OrElse 帮助栏 Is Nothing Then Return
        正在排版 = True
        Control.SuspendLayout()
        Try
            上次宽度 = Control.ClientSize.Width
            Dim width = Math.Max(1, 上次宽度 - 2 * 内距)
            Dim y = 排列说明(标题栏, 0, width, If(嵌入参数面板, 像素(Control, 20), 0))
            For Each block In 内容
                y = block(y, width)
            Next
            y = 排列说明(帮助栏, y, width)
            If 操作.Any(Function(b) b.Visible) Then y = 排列按钮(操作, 内距, 起点(y), width, 像素(Control, 10))
            Dim height = If(y = 0, 0, y + If(有底色, 内距, 像素(Control, 20)))
            If Control.Height <> height Then Control.Height = height
        Finally
            Control.ResumeLayout(True)
            正在排版 = False
        End Try
    End Sub

    Friend Shared Function 排列按钮(buttons As IEnumerable(Of Ext主题按钮), x As Integer, y As Integer, width As Integer, gap As Integer) As Integer
        Dim left = x
        Dim height = 0
        For Each button In buttons
            If Not button.Visible Then Continue For
            Dim size = button.首选尺寸()
            If left > x AndAlso left + size.Width > x + width Then
                left = x
                y += height + gap
                height = 0
            End If
            button.Control.SetBounds(left, y, Math.Min(width, size.Width), size.Height)
            left += size.Width + gap
            height = Math.Max(height, size.Height)
        Next
        Return y + height
    End Function
End Class
