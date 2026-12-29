Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

' 二级导航的底板仍是宿主认识的 ModernPanel1。子页采样这个底板，切换时只让 LakeUI 管理 BoundControl。
Friend NotInheritable Class Ext主题导航
    Inherits Ext背景底板
    Implements IExtTabList

    Private ReadOnly 侧栏 As ModernTabListControl
    Private ReadOnly 页面 As New List(Of Ext主题页面)

    Public Sub New()
        Dim hover = Drawing.Color.FromArgb(40, 200, 200, 200)
        Dim selected = Drawing.Color.FromArgb(80, 200, 200, 200)
        侧栏 = New ModernTabListControl With {
            .Dock = DockStyle.Fill, .BackgroundSource = 底板, .BackColor = Drawing.Color.Transparent,
            .TabStripBackColor = Drawing.Color.FromArgb(36, 36, 36), .TabStripWidth = 200,
            .TabItemHeight = 32, .TabItemSpacing = 0, .TabItemSelectedBackColor = selected,
            .TabItemHoverBackColor = hover, .SeparatorColor = selected, .ScrollBarWidth = 8,
            .ScrollBarThumbColor = hover, .ScrollBarThumbHoverColor = selected,
            .ScrollBarTrackColor = Drawing.Color.FromArgb(20, 200, 200, 200)
        }
        底板.Controls.Add(侧栏)
        应用侧栏设置()
        刷新侧栏()
        AddHandler BackgroundChanged, Sub() 刷新侧栏()
        AddHandler 侧栏.SelectedIndexChanged, Sub()
                                              If Not 静默 Then RaiseEvent SelectedIndexChanged(Me, EventArgs.Empty)
                                          End Sub
        AddHandler 底板.Disposed, Sub()
                                    ' LakeUI 在第一次选中时才把页面加入控件树。
                                    For Each item In 页面
                                        item.导航 = Nothing
                                        If Not item.Control.IsDisposed Then item.Control.Dispose()
                                    Next
                                    页面.Clear()
                                End Sub
    End Sub

    Friend Sub 应用侧栏设置()
        Module1.应用控件动画设置(侧栏)
    End Sub

    Friend Sub 刷新侧栏()
        If 侧栏.IsDisposed Then Return
        界面主题_v6.应用插件导航主题(侧栏, EffectiveMode = ExtBackdropMode.Inherit)
    End Sub

    Public Sub AddPage(title As String, page As IExtPage) Implements IExtTabList.AddPage
        ObjectDisposedException.ThrowIf(Control.IsDisposed, Me)
        ArgumentException.ThrowIfNullOrWhiteSpace(title)
        Dim item = 取新控件(Of Ext主题页面)(page)
        item.导航 = Me
        页面.Add(item)
        item.绑定(底板)
        侧栏.Items.Add(New ModernTabListControl.ModernTabPage(title) With {.BoundControl = item.Control})
        侧栏.RefreshItems()
        If 页面.Count = 1 Then 侧栏.SelectedIndex = 0
    End Sub

    Public Property SelectedIndex As Integer Implements IExtTabList.SelectedIndex
        Get
            Return 侧栏.SelectedIndex
        End Get
        Set(value As Integer)
            If value < 0 OrElse value >= 页面.Count Then Throw New ArgumentOutOfRangeException(NameOf(value))
            侧栏.SelectedIndex = value
        End Set
    End Property

    Protected Friend Overrides Sub 确认当前值()
        For Each item In 页面
            If Not item.Control.IsDisposed Then item.确认当前值()
        Next
    End Sub

    Public Event SelectedIndexChanged As EventHandler Implements IExtTabList.SelectedIndexChanged
End Class
