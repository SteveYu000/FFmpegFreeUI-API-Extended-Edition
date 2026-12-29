Imports System.Drawing
Imports System.Runtime.CompilerServices
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

' 只有这里创建的实例加入主题和布局管理。Control.Tag 留给插件使用。
Friend MustInherit Class Ext主题控件
    Implements IExtControl

    Private Shared ReadOnly 登记表 As New ConditionalWeakTable(Of Control, Ext主题控件)
    Private ReadOnly 预设字号 As Single
    Private 自定字号 As Single?
    Private 自有字体 As Font
    Private 自身可用 As Boolean = True
    Private 自身可见 As Boolean = True
    Private 字段可用 As Boolean = True
    Private 字段可见 As Boolean = True

    Shared Sub New()
        AddHandler 界面主题_v6.插件字体或动画已更改, AddressOf 刷新控件设置
        AddHandler 界面主题_v6.主题已更改, AddressOf 刷新主题
        AddHandler 界面主题_v6.插件背景已更改, AddressOf 刷新背景
        AddHandler GlobalOptions.UIScaleChanged, AddressOf 刷新尺寸
    End Sub

    Protected Sub New(view As Control, Optional points As Single = 10)
        Control = view
        预设字号 = points
        view.Margin = Padding.Empty
        应用基础设置()
        界面主题_v6.登记插件控件(view)
        登记表.Add(view, Me)
        AddHandler view.Disposed, AddressOf 释放
        AddHandler view.ParentChanged, Sub() 连接父容器()
        AddHandler view.DpiChangedAfterParent, Sub() 尺寸更新()
    End Sub

    Private Sub 释放(sender As Object, e As EventArgs)
        登记表.Remove(Control)
        自有字体?.Dispose()
    End Sub

    Friend Shared Function 查找(view As Control) As Ext主题控件
        Dim item As Ext主题控件 = Nothing
        If view IsNot Nothing Then 登记表.TryGetValue(view, item)
        Return item
    End Function

    Friend Shared Function 取新控件(Of T As Ext主题控件)(item As IExtControl) As T
        Dim result = TryCast(item, T)
        If result Is Nothing Then Throw New ArgumentException("请传入 ControlFactory 创建的控件。", NameOf(item))
        If result.Control.IsDisposed Then Throw New ObjectDisposedException(NameOf(item))
        If result.Control.Parent IsNot Nothing OrElse (TryCast(result, Ext主题页面)?.导航 IsNot Nothing) Then Throw New InvalidOperationException("一个控件只能挂载一次，请为每个位置分别创建。")
        Return result
    End Function

    Friend Shared Function 最近背景(view As Control) As Control
        While view IsNot Nothing
            If TypeOf view Is ModernPanel OrElse TypeOf view Is Form OrElse TypeOf view Is V5_IGpuPresentationSource Then Return view
            view = view.Parent
        End While
        Return Nothing
    End Function

    ' 不改变插件原生控件的绘制路径。宿主自己管理的插槽另有明确的 GPU 来源。
    Friend Shared Sub 检查挂载(view As Control)
        If view Is Nothing Then Return
        For Each child As Control In view.Controls
            If 查找(child) IsNot Nothing AndAlso view.BackColor.A < 255 AndAlso
               Not TypeOf view Is ModernPanel AndAlso Not TypeOf view Is V5_IGpuPresentationSource Then
                Throw New InvalidOperationException("主题控件不能包在透明的原生容器内。请直接返回 Control，或改用 CreateSection / Backdrop.CreatePanel。")
            End If
            检查挂载(child)
        Next
    End Sub

    Protected Overridable Sub 连接父容器()
        Dim source = 最近背景(Control.Parent)
        Select Case True
            Case TypeOf Control Is ModernPanel
                DirectCast(Control, ModernPanel).BackgroundSource = source
            Case TypeOf Control Is HtmlColorLabel
                DirectCast(Control, HtmlColorLabel).BackgroundSource = source
            Case TypeOf Control Is ModernButton
                DirectCast(Control, ModernButton).BackgroundSource = source
            Case TypeOf Control Is ModernComboBox
                DirectCast(Control, ModernComboBox).BackgroundSource = source
            Case TypeOf Control Is ModernTextBox
                DirectCast(Control, ModernTextBox).BackgroundSource = source
            Case TypeOf Control Is ModernCheckBox
                DirectCast(Control, ModernCheckBox).BackgroundSource = source
            Case TypeOf Control Is ModernListBox
                DirectCast(Control, ModernListBox).BackgroundSource = source
            Case TypeOf Control Is UltraDetailListView
                DirectCast(Control, UltraDetailListView).BackgroundSource = source
            Case TypeOf Control Is ExcellentTrackBar
                DirectCast(Control, ExcellentTrackBar).BackgroundSource = source
            Case TypeOf Control Is BooleanSwitch
                DirectCast(Control, BooleanSwitch).BackgroundSource = source
            Case TypeOf Control Is ProgressRing
                DirectCast(Control, ProgressRing).BackgroundSource = source
            Case TypeOf Control Is ExcellentProgressBar
                DirectCast(Control, ExcellentProgressBar).BackgroundSource = source
        End Select
    End Sub

    Private Shared Function 现有控件() As Ext主题控件()
        Return 登记表.Select(Function(p) p.Value).Where(Function(x) Not x.Control.IsDisposed).ToArray()
    End Function

    Private Shared Sub 刷新控件设置()
        Dim controls = 现有控件()
        For Each item In controls
            item.应用基础设置()
            If TypeOf item Is Ext主题导航 Then DirectCast(item, Ext主题导航).应用侧栏设置()
        Next
        更新布局(controls)
    End Sub

    Private Shared Sub 刷新主题()
        For Each item In 现有控件()
            界面主题_v6.登记插件控件(item.Control)
            TryCast(item, Ext背景底板)?.刷新(False)
            TryCast(item, Ext主题导航)?.刷新侧栏()
            TryCast(item, Ext主题表格)?.刷新文字颜色()
        Next
    End Sub

    Private Shared Sub 刷新背景()
        For Each item In 现有控件().OfType(Of Ext背景底板)()
            item.刷新(True)
        Next
    End Sub

    Private Shared Sub 刷新尺寸(sender As Object, e As EventArgs)
        更新布局(现有控件())
    End Sub

    Private Shared Sub 更新布局(controls As Ext主题控件())
        For Each item In controls
            ' 分区一次测量所有子项，避免每个标题、编辑器再次触发整区布局。
            Dim parent = 查找(item.Control.Parent)
            If Not TypeOf parent Is Ext主题分区 AndAlso Not TypeOf parent Is Ext主题布局 Then
                item.尺寸更新()
            ElseIf TypeOf item Is Ext主题表格 Then
                DirectCast(item, Ext主题表格).调整列宽(True)
            End If
        Next
    End Sub

    Protected Property 设定字号 As Single?
        Get
            Return 自定字号
        End Get
        Set(value As Single?)
            If value.HasValue AndAlso (Not Single.IsFinite(value.Value) OrElse value.Value < 1 OrElse value.Value > 96) Then
                Throw New ArgumentOutOfRangeException(NameOf(value), "字号范围为 1 至 96 磅。")
            End If
            If Nullable.Equals(自定字号, value) Then Return
            自定字号 = value
            应用基础设置()
            尺寸更新()
        End Set
    End Property

    Protected Property 文字颜色 As Color?
        Get
            Return 界面主题_v6.读取插件自定义色(Control, NameOf(Control.ForeColor))
        End Get
        Set(value As Color?)
            If TypeOf Me Is Ext主题文本视图 AndAlso DirectCast(Me, Ext主题文本视图).Style <> ExtTextViewerStyle.Plain AndAlso
               value.HasValue AndAlso Not value.Value.IsEmpty Then Throw New InvalidOperationException("仅纯文本视图允许覆盖正文颜色。")
            界面主题_v6.设置插件自定义色(Control, NameOf(Control.ForeColor), value)
            If TryCast(Me, Ext主题按钮)?.Style = ExtButtonStyle.Toolbar Then
                界面主题_v6.设置插件自定义色(Control, NameOf(ModernButton.PressedBorderColor), value)
            End If
        End Set
    End Property

    Private Sub 应用基础设置()
        Dim 字号 = 自定字号.GetValueOrDefault(预设字号)
        Dim family = 设置_v6.实例对象.字体
        If String.IsNullOrWhiteSpace(family) Then family = SystemFonts.DefaultFont.Name
        If 自有字体 Is Nothing OrElse 自有字体.OriginalFontName <> family OrElse 自有字体.SizeInPoints <> 字号 Then
            Dim old = 自有字体
            自有字体 = New Font(family, 字号)
            Control.Font = 自有字体
            Dim input = TryCast(Control, ModernTextBox)
            If input IsNot Nothing Then
                Dim line = If(TypeOf Me Is Ext主题文本视图, 20, 25)
                input.LineHeight = If(自定字号.HasValue, Math.Max(line, CInt(Math.Ceiling(字号 * 1.8R))), line)
            End If
            old?.Dispose()
        End If
        Module1.应用控件动画设置(Control)
    End Sub

    Friend Overridable Sub 尺寸更新()
    End Sub

    Friend Event 需排版()
    Friend Sub 请求排版()
        RaiseEvent 需排版()
    End Sub

    Friend Shared Function 像素(view As Control, value As Integer) As Integer
        Return CInt(Math.Round(value * D3D_D2DInterop.GetCurrentDpiScale(view)))
    End Function

    Friend Shared Function 文字尺寸(view As Control, text As String) As Size
        Return D3D_TextInterop.MeasureText(If(text, ""), view.Font, New Size(Integer.MaxValue, Integer.MaxValue),
            TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine Or TextFormatFlags.NoPadding, D3D_D2DInterop.GetCurrentDpiScale(view))
    End Function

    Public ReadOnly Property Control As Control Implements IExtControl.Control

    Public Property Enabled As Boolean Implements IExtControl.Enabled
        Get
            Return 自身可用
        End Get
        Set(value As Boolean)
            自身可用 = value
            Control.Enabled = value AndAlso 字段可用
        End Set
    End Property

    Public Property Visible As Boolean Implements IExtControl.Visible
        Get
            Return 自身可见
        End Get
        Set(value As Boolean)
            If 自身可见 = value Then Return
            ' WinForms 不为隐藏的停靠项分配宽度。先用真实插槽宽度测量，避免首帧按初始宽度折行，
            ' 触发一次错误的滚动条和整页二次布局。
            If value AndAlso TypeOf Me Is Ext主题布局 AndAlso Control.Parent IsNot Nothing AndAlso
                (Control.Dock = DockStyle.Top OrElse Control.Dock = DockStyle.Bottom) Then
                Control.Width = Control.Parent.DisplayRectangle.Width
            End If
            ' 子布局显隐会移动或缩放兄弟项。按所属根布局合并提交，避免每个子窗口单独显示中间坐标。
            Dim owner = Control
            While TypeOf 查找(owner.Parent) Is Ext主题布局
                owner = owner.Parent
            End While
            Using update = If(owner IsNot Control AndAlso owner.IsHandleCreated AndAlso owner.Visible,
                              D3D_PaintBridge.BeginRenderUpdate(owner), Nothing)
                自身可见 = value
                Control.Visible = value AndAlso 字段可见
                请求排版()
            End Using
        End Set
    End Property

    Friend Sub 应用字段状态(enabled As Boolean, visible As Boolean)
        If 字段可用 <> enabled Then
            字段可用 = enabled
            Control.Enabled = enabled AndAlso 自身可用
        End If
        If 字段可见 <> visible Then
            字段可见 = visible
            Control.Visible = visible AndAlso 自身可见
        End If
    End Sub
End Class

' 作用域按父子关系判断，布局变化或静默期间新加入的编辑器同样有效。
Friend MustInherit Class Ext可静默控件
    Inherits Ext主题控件
    Implements IExtValueNotificationScope

    Private 深度 As Integer
    Protected Sub New(view As Control, Optional points As Single = 10)
        MyBase.New(view, points)
    End Sub

    Protected ReadOnly Property 静默 As Boolean
        Get
            Dim current = Control
            While current IsNot Nothing
                Dim scope = TryCast(查找(current), Ext可静默控件)
                If scope IsNot Nothing AndAlso scope.深度 > 0 Then Return True
                ' 未首次打开的二级页面还没有 Parent，按所属导航查找静默范围。
                current = If(TryCast(scope, Ext主题页面)?.导航?.Control, current.Parent)
            End While
            Return False
        End Get
    End Property

    Public Function SuppressValueNotifications() As IDisposable Implements IExtValueNotificationScope.SuppressValueNotifications
        深度 += 1
        Return New 静默范围(Me)
    End Function

    Protected Friend Overridable Sub 确认当前值()
        For Each child As Control In Control.Controls
            TryCast(查找(child), Ext可静默控件)?.确认当前值()
        Next
    End Sub

    Private NotInheritable Class 静默范围
        Implements IDisposable
        Private 目标 As Ext可静默控件
        Public Sub New(item As Ext可静默控件)
            目标 = item
        End Sub
        Public Sub Dispose() Implements IDisposable.Dispose
            Dim item = 目标
            If item Is Nothing Then Return
            目标 = Nothing
            item.深度 -= 1
            If item.深度 = 0 AndAlso Not item.Control.IsDisposed Then item.确认当前值()
        End Sub
    End Class
End Class
