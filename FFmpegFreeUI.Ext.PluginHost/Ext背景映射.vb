Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

Friend NotInheritable Class Ext背景映射服务
    Implements IExtPluginBackdropService

    Public Function CreatePanel() As IExtBackdropPanel Implements IExtPluginBackdropService.CreatePanel
        Return New Ext背景底板()
    End Function
End Class

Friend Class Ext背景底板
    Inherits Ext可静默控件
    Implements IExtBackdropPanel

    Protected ReadOnly 底板 As ModernPanel
    Private 挂载来源 As Control
    Private 已指定来源 As Boolean
    Private 请求模式 As ExtBackdropMode
    Private 指定颜色 As Drawing.Color
    Private 实际模式 As ExtBackdropMode = ExtBackdropMode.Solid
    Private 上次底色 As Drawing.Color

    Public Sub New()
        MyBase.New(New ModernPanel With {
            .Name = "ModernPanel1", .Dock = DockStyle.Fill, .BorderSize = 0, .BorderRadius = 0,
            .BackColor = Drawing.Color.Transparent, .BackColor1 = Drawing.Color.Transparent
        })
        底板 = DirectCast(Control, ModernPanel)
        界面主题_v6.登记插件底板(底板, AddressOf 绑定)
        AddHandler 底板.Disposed, Sub() 挂载来源 = Nothing
        刷新(False)
    End Sub

    ' 只有挂载点知道应该采样主窗体还是插件设置内容区。切换 Solid 时仍记住该来源。
    Friend Sub 绑定(source As Control)
        已指定来源 = True
        挂载来源 = source
        刷新(False)
    End Sub

    Protected Overrides Sub 连接父容器()
        ' TabList 可以在选中前就绑定来源。临时移除或隐藏子页不应改变绑定。
        If 已指定来源 OrElse 底板.Disposing Then Return
        挂载来源 = 最近背景(底板.Parent)
        刷新(False)
    End Sub

    Public Property Mode As ExtBackdropMode Implements IExtBackdropPanel.Mode
        Get
            Return 请求模式
        End Get
        Set(value As ExtBackdropMode)
            If value <> ExtBackdropMode.Inherit AndAlso value <> ExtBackdropMode.Solid Then Throw New ArgumentOutOfRangeException(NameOf(value))
            请求模式 = value
            刷新(False)
        End Set
    End Property

    Public ReadOnly Property EffectiveMode As ExtBackdropMode Implements IExtBackdropPanel.EffectiveMode
        Get
            Return 实际模式
        End Get
    End Property

    Public Property Color As Drawing.Color Implements IExtBackdropPanel.Color
        Get
            Return 指定颜色
        End Get
        Set(value As Drawing.Color)
            If Not value.IsEmpty AndAlso value.A <> 255 Then Throw New ArgumentException("实色背景必须不透明。", NameOf(value))
            指定颜色 = value
            刷新(False)
        End Set
    End Property

    Public Event BackgroundChanged As EventHandler Implements IExtBackdropPanel.BackgroundChanged

    Friend Sub 刷新(来源内容变化 As Boolean)
        If 底板 Is Nothing OrElse 底板.IsDisposed Then Return
        Dim settings = 设置_v6.实例对象
        Dim mapped = 请求模式 = ExtBackdropMode.Inherit AndAlso 挂载来源 IsNot Nothing AndAlso Not 挂载来源.IsDisposed AndAlso
                     Module1.SP_UnLock AndAlso settings.窗口样式 = 2 AndAlso settings.SP_毛玻璃模式 > 0
        Dim source = If(mapped, 挂载来源, Nothing)
        Dim fallback = If(界面主题_v6.当前为浅色模式, Drawing.Color.White, Drawing.Color.FromArgb(24, 24, 24))
        Dim fill = If(mapped, Drawing.Color.Transparent, If(指定颜色.IsEmpty, fallback, 指定颜色))
        Dim changed = 上次底色 <> fill OrElse 底板.BackgroundSource IsNot source
        If changed Then
            实际模式 = If(mapped, ExtBackdropMode.Inherit, ExtBackdropMode.Solid)
            上次底色 = fill
            底板.BackgroundSource = source
            界面主题_v6.更新插件底色(底板, fill)
        End If
        If changed OrElse (mapped AndAlso 来源内容变化) Then
            Try
                RaiseEvent BackgroundChanged(Me, EventArgs.Empty)
            Catch ex As Exception
                ' 一个插件的回调不能中断宿主的全局主题切换或其他页面的映射。
                Diagnostics.Trace.TraceWarning($"[FFmpegFreeUI Plugin] 背景变更回调失败：{ex}")
            End Try
        End If
    End Sub
End Class
