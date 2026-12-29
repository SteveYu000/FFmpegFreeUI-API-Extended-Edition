Imports System.Runtime.CompilerServices
Imports System.Windows.Forms
Imports LakeUI
Imports FFmpegFreeUI.Ext.PluginSdk

' 每个挂载点有自己的生命周期，导航栈按实际参数面板共享。不同窗口的子页、返回位置和未保存预设互不干扰。
Friend NotInheritable Class Ext参数面板上下文
    Implements IExtParameterPanel, IDisposable

    Private Shared ReadOnly 面板状态 As New ConditionalWeakTable(Of Form_v6_参数面板, 导航栈)
    Private ReadOnly 面板 As Form_v6_参数面板
    Private ReadOnly 线程 As Integer = Environment.CurrentManagedThreadId
    Private ReadOnly 已创建 As New HashSet(Of 子页)
    Private 已释放 As Boolean

    Public Sub New(surface As Form_v6_参数面板)
        面板 = surface
    End Sub

    Private Sub 检查访问()
        ObjectDisposedException.ThrowIf(已释放 OrElse 面板.IsDisposed OrElse 面板.Disposing OrElse 面板.ModernPanel1.IsDisposed, Me)
        If 线程 <> Environment.CurrentManagedThreadId Then Throw New InvalidOperationException("请在参数面板 UI 线程操作。")
    End Sub

    Public Function CapturePresetJson() As String Implements IExtParameterPanel.CapturePresetJson
        检查访问()
        Dim state = 面板状态.GetOrCreateValue(面板)
        If state.捕获中 OrElse Ext插件扩展宿主.执行捕获处理器中 Then
            Throw New InvalidOperationException("不能在捕获预设期间递归读取参数面板。请使用当前处理器的 PresetJson。")
        End If
        state.捕获中 = True
        Try
            Return Ext插件扩展桥接_v2.序列化预设(预设管理_v6.从面板创建预设(面板))
        Finally
            state.捕获中 = False
        End Try
    End Function

    Public Function CreateSubPage(createPage As Func(Of Control)) As IExtParameterSubPage Implements IExtParameterPanel.CreateSubPage
        检查访问()
        ArgumentNullException.ThrowIfNull(createPage)
        Dim page As New 子页(Me, createPage)
        已创建.Add(page)
        Return page
    End Function

    Public Sub Dispose() Implements IDisposable.Dispose
        If 已释放 Then Return
        已释放 = True
        For Each page In 已创建.ToArray()
            page.Dispose()
        Next
    End Sub

    Private NotInheritable Class 导航栈
        Public ReadOnly 页面 As New List(Of 子页)
        Public 捕获中 As Boolean
        Public 切换中 As Boolean
    End Class

    Private NotInheritable Class 子页
        Implements IExtParameterSubPage

        Private ReadOnly 来源 As Ext参数面板上下文
        Private ReadOnly 状态 As 导航栈
        Private 工厂 As Func(Of Control)
        Private 视图 As Control
        Private 已释放 As Boolean

        Public Sub New(owner As Ext参数面板上下文, factory As Func(Of Control))
            来源 = owner
            状态 = 面板状态.GetOrCreateValue(owner.面板)
            工厂 = factory
        End Sub

        Public ReadOnly Property IsCurrent As Boolean Implements IExtParameterSubPage.IsCurrent
            Get
                Return 状态.页面.LastOrDefault() Is Me
            End Get
        End Property

        Private Function 当前内容() As Control
            Return If(状态.页面.LastOrDefault()?.视图, 来源.面板.ModernTabListControl1)
        End Function

        Public Sub Show() Implements IExtParameterSubPage.Show
            来源.检查访问()
            ObjectDisposedException.ThrowIf(已释放, Me)
            If IsCurrent Then Return
            If 状态.切换中 OrElse 状态.页面.Contains(Me) Then Throw New InvalidOperationException("请先从当前子页返回。")
            Dim root As Control = 来源.面板.ModernPanel1
            Dim previous = 当前内容()
            状态.切换中 = True
            Try
                If 视图 Is Nothing Then
                    Dim created = 工厂()
                    If created Is Nothing OrElse created.IsDisposed OrElse created.Parent IsNot Nothing OrElse
                       created Is root OrElse created.Contains(root) OrElse (TypeOf created Is Form AndAlso DirectCast(created, Form).TopLevel) Then
                        Throw New InvalidOperationException("子页工厂必须返回新的、未挂载的子控件。")
                    End If
                    视图 = created
                    Ext主题控件.检查挂载(created)
                    created.Visible = False
                    created.Dock = DockStyle.Fill
                    TryCast(root.FindForm(), FormMain_v6)?.配置插件页面背景(created)
                    root.Controls.Add(created)
                    AddHandler created.Disposed, AddressOf 子页已关闭
                End If
                状态.页面.Add(Me)
                切换内容(root, previous, 视图)
            Catch
                状态.页面.Remove(Me)
                If 视图 IsNot Nothing Then
                    RemoveHandler 视图.Disposed, AddressOf 子页已关闭
                    视图.Dispose()
                    视图 = Nothing
                End If
                If Not previous.IsDisposed Then previous.Visible = True
                Throw
            Finally
                状态.切换中 = False
            End Try
        End Sub

        <System.Runtime.InteropServices.DllImport("dwmapi.dll")>
        Private Shared Function DwmFlush() As Integer
        End Function

        ' DX12 在一个批次能准备的子窗口有限。返回时由外到内准备选项卡、当前页、插件布局，最后换层。
        ' 只操作当前活动页面，插槽仍保留实测高度。
        Private Sub 切换内容(root As Control, previous As Control, nextPage As Control)
            If nextPage.IsDisposed Then Return
            Dim deferred = If(nextPage Is 来源.面板.ModernTabListControl1 AndAlso root.Visible AndAlso
                              GlobalOptions.ActiveBackend.GetValueOrDefault() = RenderBackend.Direct3D12,
                              Ext插件扩展宿主.获取当前页插件布局(来源.面板), Array.Empty(Of Ext主题布局)())
            Dim tabs = 来源.面板.ModernTabListControl1
            Dim current = If(deferred.Length > 0, tabs.SelectedTabPage?.BoundControl, Nothing)
            Dim board = TryCast(current?.Controls("ModernPanel1"), ModernPanel)
            Dim keep = tabs.SuppressBoundPageRefreshOnSwitch
            Try
                If board IsNot Nothing Then
                    tabs.SuppressBoundPageRefreshOnSwitch = False
                    board.Visible = False
                End If
                For Each item In deferred
                    item.Control.Visible = False
                Next
                Using D3D_PaintBridge.BeginRenderUpdate(nextPage)
                    nextPage.SendToBack()
                    nextPage.Visible = True
                    root.PerformLayout()
                    nextPage.PerformLayout()
                    nextPage.CreateControl()
                End Using
            Finally
                If board IsNot Nothing AndAlso Not tabs.IsDisposed Then tabs.SuppressBoundPageRefreshOnSwitch = keep
                If board IsNot Nothing AndAlso Not board.IsDisposed Then
                    Using D3D_PaintBridge.BeginRenderUpdate(board)
                        board.Visible = True
                    End Using
                End If
                For Each item In deferred
                    Dim child = item.Control
                    If child.IsDisposed OrElse Not item.Visible Then Continue For
                    Using update = If(child.Parent IsNot Nothing AndAlso child.Parent.Visible, D3D_PaintBridge.BeginRenderUpdate(child), Nothing)
                        child.Visible = True
                    End Using
                Next
            End Try
            nextPage.BringToFront()
            ' 旧页隐藏会立即拆除子窗口的合成目标。先把新页的层级变化交给桌面合成器，再释放旧页。
            If root.IsHandleCreated AndAlso root.Visible Then DwmFlush()
            If Not previous.IsDisposed AndAlso Not previous.Disposing Then previous.Visible = False
        End Sub

        Public Sub Back() Implements IExtParameterSubPage.Back
            If Not IsCurrent Then Return
            来源.检查访问()
            If 状态.切换中 Then Throw New InvalidOperationException("子页正在切换。")
            退出()
        End Sub

        Private Sub 退出()
            Dim wasCurrent = IsCurrent
            If Not 状态.页面.Remove(Me) OrElse Not wasCurrent Then Return
            Dim root As Control = 来源.面板.ModernPanel1
            If root.Disposing OrElse root.IsDisposed OrElse 来源.面板.Disposing Then Return
            状态.切换中 = True
            Try
                切换内容(root, 视图, 当前内容())
            Finally
                状态.切换中 = False
            End Try
        End Sub

        Private Sub 子页已关闭(sender As Object, e As EventArgs)
            Dispose()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            If 已释放 Then Return
            If 来源.线程 <> Environment.CurrentManagedThreadId Then Throw New InvalidOperationException("请在参数面板 UI 线程释放子页。")
            已释放 = True
            退出()
            来源.已创建.Remove(Me)
            工厂 = Nothing
            If 视图 IsNot Nothing Then
                RemoveHandler 视图.Disposed, AddressOf 子页已关闭
                If Not 视图.IsDisposed AndAlso Not 视图.Disposing Then 视图.Dispose()
                视图 = Nothing
            End If
        End Sub
    End Class
End Class
