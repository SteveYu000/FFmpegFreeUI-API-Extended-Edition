Option Strict On
Option Explicit On

Imports System.Diagnostics
Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

Friend Interface IExt参数面板状态接收器_v2
    Sub 通知状态已还原()
End Interface

''' <summary>Ext API v2.4 的页面入口和编码队列工具栏扩展实现。</summary>
Friend Module Ext插件页面与工具栏宿主
    Private ReadOnly 同步锁 As New Object
    Private ReadOnly 页面目标表 As New Dictionary(Of String, 已注册页面目标)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly 工具栏目标表 As New Dictionary(Of String, 已注册工具栏目标)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly 页面扩展列表 As New List(Of 已注册页面扩展)
    Private ReadOnly 工具栏扩展列表 As New List(Of 已注册工具栏扩展)
    Private 页面目标下一序号 As Integer
    Private 工具栏目标下一序号 As Integer

    Friend Sub 注册页面目标(targetId As String,
                         displayName As String,
                         surfaceName As String,
                         tabListControl As Control,
                         targetPageObject As Object,
                         parameterSurfaceControl As Control,
                         configurePage As Action(Of Control))
        Dim id = 必需文本(targetId, NameOf(targetId))
        Dim tabList = TryCast(tabListControl, ModernTabListControl)
        Dim targetPage = TryCast(targetPageObject, ModernTabListControl.ModernTabPage)
        If tabList Is Nothing OrElse targetPage Is Nothing Then
            Throw New ArgumentException($"页面目标 {id} 没有提供有效的 ModernTabListControl 和 ModernTabPage")
        End If

        Dim area = 解析页面区域(surfaceName)
        Dim parameterSurface = TryCast(parameterSurfaceControl, Form_v6_参数面板)
        ' 导航所在区域与预设状态能力独立：准备文件不保存预设状态；移到主导航的总览仍关联原参数面板。

        Dim target As 已注册页面目标 = Nothing
        Dim registrations As List(Of 已注册页面扩展)
        SyncLock 同步锁
            If 页面目标表.TryGetValue(id, target) Then Exit Sub
            target = New 已注册页面目标 With {
                .TargetId = id,
                .DisplayName = If(displayName, "").Trim(),
                .Area = area,
                .RegistrationOrder = 页面目标下一序号,
                .TabList = tabList,
                .TargetPage = targetPage,
                .ParameterSurface = parameterSurface,
                .ConfigurePage = configurePage
            }
            页面目标下一序号 += 1
            页面目标表.Add(id, target)
            registrations = 页面扩展列表.
                Where(Function(item) String.Equals(item.Extension.TargetId, id, StringComparison.OrdinalIgnoreCase)).
                ToList()
        End SyncLock

        AddHandler tabList.Disposed, Sub() 移除页面目标(target)
        For Each registration In registrations
            在控件线程执行(tabList, Sub() 应用页面扩展(target, registration))
        Next
    End Sub

    Friend Sub 注册工具栏目标(targetId As String,
                           displayName As String,
                           toolbarControl As Control,
                           targetControl As Control,
                           refreshLayout As Action)
        Dim id = 必需文本(targetId, NameOf(targetId))
        If toolbarControl Is Nothing OrElse targetControl Is Nothing Then
            Throw New ArgumentException($"工具栏目标 {id} 没有提供有效控件")
        End If
        If targetControl.Parent IsNot toolbarControl Then
            Throw New InvalidOperationException($"工具栏目标 {id} 不在指定的工具栏容器中")
        End If

        Dim target As 已注册工具栏目标 = Nothing
        Dim registrations As List(Of 已注册工具栏扩展)
        SyncLock 同步锁
            If 工具栏目标表.TryGetValue(id, target) Then Exit Sub
            target = New 已注册工具栏目标 With {
                .TargetId = id,
                .DisplayName = If(displayName, "").Trim(),
                .RegistrationOrder = 工具栏目标下一序号,
                .Toolbar = toolbarControl,
                .TargetControl = targetControl,
                .RefreshLayout = refreshLayout
            }
            工具栏目标下一序号 += 1
            工具栏目标表.Add(id, target)
            registrations = 工具栏扩展列表.
                Where(Function(item) String.Equals(item.Extension.TargetId, id, StringComparison.OrdinalIgnoreCase)).
                ToList()
        End SyncLock

        AddHandler targetControl.Disposed, Sub() 移除工具栏目标(target)
        For Each registration In registrations
            在控件线程执行(toolbarControl, Sub() 应用工具栏扩展(target, registration))
        Next
    End Sub

    Friend Function 获取页面目标() As IReadOnlyCollection(Of ExtPluginPageTargetDescriptor)
        SyncLock 同步锁
            Return 页面目标表.Values.
                OrderBy(Function(item) item.Area).
                ThenBy(Function(item) item.RegistrationOrder).
                Select(Function(item) New ExtPluginPageTargetDescriptor(item.TargetId, item.DisplayName, item.Area)).
                ToArray()
        End SyncLock
    End Function

    Friend Function 获取工具栏目标() As IReadOnlyCollection(Of ExtPluginToolbarTargetDescriptor)
        SyncLock 同步锁
            Return 工具栏目标表.Values.
                OrderBy(Function(item) item.RegistrationOrder).
                Select(Function(item) New ExtPluginToolbarTargetDescriptor(item.TargetId, item.DisplayName)).
                ToArray()
        End SyncLock
    End Function

    Friend Function 注册页面扩展(pluginId As String, extension As ExtPluginPageExtension) As IDisposable
        If extension Is Nothing Then Throw New ArgumentNullException(NameOf(extension))
        Dim id = 必需文本(extension.Id, NameOf(extension.Id))
        Dim targetId = 必需文本(extension.TargetId, NameOf(extension.TargetId))
        If String.IsNullOrWhiteSpace(extension.Title) Then Throw New ArgumentException("插件页面标题不能为空")
        If extension.CreatePage Is Nothing Then Throw New ArgumentException("插件页面工厂不能为空")
        If Not [Enum].IsDefined(GetType(ExtPluginRelativePosition), extension.Position) Then
            Throw New ArgumentOutOfRangeException(NameOf(extension.Position))
        End If
        extension.Id = id
        extension.TargetId = targetId
        extension.Title = extension.Title.Trim()

        Dim registration As New 已注册页面扩展 With {.PluginId = pluginId, .Extension = extension}
        Dim target As 已注册页面目标 = Nothing
        SyncLock 同步锁
            If 页面扩展列表.Any(Function(item) String.Equals(item.PluginId, pluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                                               String.Equals(item.Extension.Id, id, StringComparison.OrdinalIgnoreCase)) Then
                Throw New InvalidOperationException($"插件 {pluginId} 已注册页面入口 {id}")
            End If
            If Not 页面目标表.TryGetValue(targetId, target) Then
                Throw New InvalidOperationException($"宿主不提供页面目标 {targetId}；请先检查 PageEntries.AvailableTargets")
            End If
            页面扩展列表.Add(registration)
        End SyncLock

        Try
            在控件线程执行(target.TabList, Sub() 应用页面扩展(target, registration))
            Return New 界面扩展注销句柄(Sub() 注销页面扩展(registration))
        Catch
            SyncLock 同步锁
                页面扩展列表.Remove(registration)
            End SyncLock
            Throw
        End Try
    End Function

    Friend Function 注册工具栏扩展(pluginId As String, extension As ExtPluginToolbarControlExtension) As IDisposable
        If extension Is Nothing Then Throw New ArgumentNullException(NameOf(extension))
        Dim id = 必需文本(extension.Id, NameOf(extension.Id))
        Dim targetId = 必需文本(extension.TargetId, NameOf(extension.TargetId))
        If extension.CreateControl Is Nothing Then Throw New ArgumentException("插件工具栏控件工厂不能为空")
        If Not [Enum].IsDefined(GetType(ExtPluginRelativePosition), extension.Position) Then
            Throw New ArgumentOutOfRangeException(NameOf(extension.Position))
        End If
        extension.Id = id
        extension.TargetId = targetId

        Dim registration As New 已注册工具栏扩展 With {.PluginId = pluginId, .Extension = extension}
        Dim target As 已注册工具栏目标 = Nothing
        SyncLock 同步锁
            If 工具栏扩展列表.Any(Function(item) String.Equals(item.PluginId, pluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                                                 String.Equals(item.Extension.Id, id, StringComparison.OrdinalIgnoreCase)) Then
                Throw New InvalidOperationException($"插件 {pluginId} 已注册工具栏控件 {id}")
            End If
            If Not 工具栏目标表.TryGetValue(targetId, target) Then
                Throw New InvalidOperationException($"宿主不提供工具栏目标 {targetId}；请先检查 EncodingQueueToolbar.AvailableTargets")
            End If
            工具栏扩展列表.Add(registration)
        End SyncLock

        Try
            在控件线程执行(target.Toolbar, Sub() 应用工具栏扩展(target, registration))
            Return New 界面扩展注销句柄(Sub() 注销工具栏扩展(registration))
        Catch
            SyncLock 同步锁
                工具栏扩展列表.Remove(registration)
            End SyncLock
            Throw
        End Try
    End Function

    Private Sub 应用页面扩展(target As 已注册页面目标, registration As 已注册页面扩展)
        If target.TabList.IsDisposed Then Exit Sub
        Dim key = 注册键(registration.PluginId, registration.Extension.Id)
        SyncLock 同步锁
            If target.Applied.ContainsKey(key) Then Exit Sub
        End SyncLock

        Dim context As New 插件页面上下文(registration, target)
        Dim pageControl As Control = Nothing
        Dim applied As 已应用页面扩展 = Nothing
        Dim stateRegistered As Boolean
        Try
            pageControl = registration.Extension.CreatePage.Invoke(context)
            If pageControl Is Nothing OrElse pageControl.IsDisposed Then
                Throw New InvalidOperationException($"插件页面 {registration.Extension.Id} 的工厂没有返回有效控件")
            End If
            If pageControl.Parent IsNot Nothing Then
                pageControl = Nothing
                Throw New InvalidOperationException("插件页面工厂必须返回尚未加入其他容器的新控件")
            End If
            Dim pageForm = TryCast(pageControl, Form)
            If pageForm IsNot Nothing AndAlso pageForm.TopLevel Then
                pageForm.TopLevel = False
                pageForm.FormBorderStyle = FormBorderStyle.None
            End If
            Ext主题控件.检查挂载(pageControl)
            pageControl.Dock = DockStyle.Fill
            target.ConfigurePage?.Invoke(pageControl)

            Dim page As New ModernTabListControl.ModernTabPage With {
                .Text = registration.Extension.Title.Trim(),
                .BoundControl = pageControl
            }
            applied = New 已应用页面扩展 With {
                .Registration = registration,
                .Context = context,
                .Page = page,
                .Control = pageControl
            }
            context.PageControl = pageControl
            SyncLock 同步锁
                target.Applied.Add(key, applied)
            End SyncLock
            If target.ParameterSurface IsNot Nothing Then
                Ext插件扩展宿主.注册布局页面状态上下文(target.ParameterSurface, context)
                stateRegistered = True
            End If
            重排页面扩展(target, Nothing)
        Catch
            If applied IsNot Nothing Then
                SyncLock 同步锁
                    target.Applied.Remove(key)
                End SyncLock
                If stateRegistered Then
                    Ext插件扩展宿主.注销布局页面状态上下文(target.ParameterSurface, context)
                End If
                target.TabList.Items.Remove(applied.Page)
                清理页面扩展(applied)
            Else
                context.面板上下文?.Dispose()
            End If
            pageControl?.Dispose()
            Throw
        End Try
    End Sub

    Private Sub 重排页面扩展(target As 已注册页面目标,
                         Optional removedPage As ModernTabListControl.ModernTabPage = Nothing)
        Dim selectedPage As ModernTabListControl.ModernTabPage = Nothing
        If target.TabList.SelectedIndex >= 0 AndAlso target.TabList.SelectedIndex < target.TabList.Items.Count Then
            selectedPage = target.TabList.Items(target.TabList.SelectedIndex)
        End If

        Dim applied As List(Of 已应用页面扩展)
        SyncLock 同步锁
            applied = target.Applied.Values.
                OrderBy(Function(item) item.Registration.Extension.Order).
                ThenBy(Function(item) item.Registration.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(item) item.Registration.Extension.Id, StringComparer.OrdinalIgnoreCase).
                ToList()
        End SyncLock

        target.TabList.SuspendLayout()
        Try
            For Each item In applied
                target.TabList.Items.Remove(item.Page)
            Next
            If removedPage IsNot Nothing Then target.TabList.Items.Remove(removedPage)

            Dim targetIndex = target.TabList.Items.IndexOf(target.TargetPage)
            If targetIndex < 0 Then Throw New InvalidOperationException($"页面目标 {target.TargetId} 已从导航中移除")

            For Each item In applied.Where(
                Function(value) value.Registration.Extension.Position = ExtPluginRelativePosition.Before)
                target.TabList.Items.Insert(targetIndex, item.Page)
                targetIndex += 1
            Next

            Dim afterIndex = target.TabList.Items.IndexOf(target.TargetPage) + 1
            For Each item In applied.Where(
                Function(value) value.Registration.Extension.Position = ExtPluginRelativePosition.After)
                target.TabList.Items.Insert(afterIndex, item.Page)
                afterIndex += 1
            Next

            Dim selectedIndex = If(selectedPage Is Nothing, -1, target.TabList.Items.IndexOf(selectedPage))
            If selectedIndex < 0 Then selectedIndex = target.TabList.Items.IndexOf(target.TargetPage)
            If selectedIndex >= 0 Then target.TabList.SelectedIndex = selectedIndex
            target.TabList.Invalidate()
        Finally
            target.TabList.ResumeLayout(True)
        End Try
    End Sub

    Private Sub 注销页面扩展(registration As 已注册页面扩展)
        Dim removal As 已应用页面扩展 = Nothing
        Dim target As 已注册页面目标 = Nothing
        Dim key = 注册键(registration.PluginId, registration.Extension.Id)
        SyncLock 同步锁
            页面扩展列表.Remove(registration)
            If 页面目标表.TryGetValue(registration.Extension.TargetId, target) Then
                target.Applied.TryGetValue(key, removal)
                If removal IsNot Nothing Then target.Applied.Remove(key)
            End If
        End SyncLock
        If removal Is Nothing OrElse target Is Nothing Then Exit Sub

        If target.ParameterSurface IsNot Nothing Then
            Ext插件扩展宿主.注销布局页面状态上下文(target.ParameterSurface, removal.Context)
        End If
        在控件线程执行(
            target.TabList,
            Sub()
                重排页面扩展(target, removal.Page)
                清理页面扩展(removal)
                removal.Control?.Dispose()
            End Sub)
    End Sub

    Private Sub 应用工具栏扩展(target As 已注册工具栏目标, registration As 已注册工具栏扩展)
        If target.Toolbar.IsDisposed OrElse target.TargetControl.IsDisposed Then Exit Sub
        Dim key = 注册键(registration.PluginId, registration.Extension.Id)
        SyncLock 同步锁
            If target.Applied.ContainsKey(key) Then Exit Sub
        End SyncLock

        Dim context As New 插件工具栏上下文(registration, target)
        Dim control As Control = Nothing
        Dim applied As 已应用工具栏扩展 = Nothing
        Try
            control = registration.Extension.CreateControl.Invoke(context)
            If control Is Nothing OrElse control.IsDisposed Then
                Throw New InvalidOperationException($"工具栏扩展 {registration.Extension.Id} 的工厂没有返回有效控件")
            End If
            Dim form = TryCast(control, Form)
            If form IsNot Nothing AndAlso form.TopLevel Then
                Throw New InvalidOperationException("工具栏扩展必须返回普通 Control 或非顶级窗体")
            End If
            If control.Parent IsNot Nothing Then
                control = Nothing
                Throw New InvalidOperationException("工具栏扩展工厂必须返回尚未加入其他容器的新控件")
            End If
            Ext主题控件.检查挂载(control)
            control.Dock = DockStyle.None
            control.Margin = Padding.Empty
            control.Height = context.RecommendedHeight
            context.ExtensionControl = control

            applied = New 已应用工具栏扩展 With {
                .Registration = registration,
                .Context = context,
                .Control = control
            }
            SyncLock 同步锁
                target.Applied.Add(key, applied)
            End SyncLock
            ' 每个原生插件保留 FlowLayoutPanel，主题按钮直接按设备像素参与宿主停靠。
            ' 按单个注册排序，才能在两个传统控件之间插入主题控件。
            If Ext主题控件.查找(control) Is Nothing Then
                Dim slot As New FlowLayoutPanel With {
                    .Name = $"ExtToolbarSlot_{target.TargetId.Replace("."c, "_"c)}_{registration.Extension.Position}",
                    .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    .BackColor = Color.Transparent, .Dock = DockStyle.Left,
                    .FlowDirection = FlowDirection.LeftToRight, .Margin = Padding.Empty,
                    .Padding = Padding.Empty, .WrapContents = False
                }
                applied.Mount = slot
                slot.Controls.Add(control)
                AddHandler slot.SizeChanged, Sub() target.RefreshLayout?.Invoke()
            Else
                applied.Mount = control
                control.Dock = DockStyle.Left
                Dim button = TryCast(Ext主题控件.查找(control), Ext主题按钮)
                If button IsNot Nothing Then button.顶栏项 = True
            End If
            target.Toolbar.Controls.Add(applied.Mount)
            重排工具栏原生插入槽(target.Toolbar)
            target.RefreshLayout?.Invoke()
        Catch
            If applied IsNot Nothing Then
                SyncLock 同步锁
                    target.Applied.Remove(key)
                End SyncLock
                清理工具栏扩展(applied)
                applied.Mount?.Dispose()
                重排工具栏原生插入槽(target.Toolbar)
                target.RefreshLayout?.Invoke()
            End If
            control?.Dispose()
            Throw
        End Try
    End Sub

    Private Sub 重排工具栏原生插入槽(toolbar As Control)
        If toolbar Is Nothing OrElse toolbar.IsDisposed OrElse toolbar.Disposing Then Return
        Dim targets As List(Of 已注册工具栏目标)
        SyncLock 同步锁
            targets = 工具栏目标表.Values.Where(Function(item) item.Toolbar Is toolbar).ToList()
        End SyncLock
        Dim slots = targets.SelectMany(Function(t) t.Applied.Values).Select(Function(a) a.Mount).ToHashSet()
        Dim ordered As New List(Of Control)
        For Each item In toolbar.Controls.Cast(Of Control)().Reverse()
            ' 窄窗口会临时取消换行按钮的左停靠，但它仍是一个有效目标。
            If slots.Contains(item) OrElse (item.Dock <> DockStyle.Left AndAlso Not TypeOf item Is ModernButton) Then Continue For
            Dim target = targets.FirstOrDefault(Function(t) t.TargetControl Is item)
            If target Is Nothing Then
                ordered.Add(item)
                Continue For
            End If
            Dim controls = target.Applied.Values.
                Where(Function(a) a.Mount IsNot Nothing AndAlso a.Mount.Parent Is toolbar).
                OrderBy(Function(a) a.Registration.Extension.Order).
                ThenBy(Function(a) a.Registration.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(a) a.Registration.Extension.Id, StringComparer.OrdinalIgnoreCase).ToArray()
            ordered.AddRange(controls.Where(Function(a) a.Registration.Extension.Position = ExtPluginRelativePosition.Before).Select(Function(a) a.Mount))
            ordered.Add(item)
            ordered.AddRange(controls.Where(Function(a) a.Registration.Extension.Position = ExtPluginRelativePosition.After).Select(Function(a) a.Mount))
        Next
        ' Dock.Left 的显示顺序与集合索引相反，非 Left 控件仍保留在最前面。
        toolbar.SuspendLayout()
        Try
            For i = 0 To ordered.Count - 1
                toolbar.Controls.SetChildIndex(ordered(i), toolbar.Controls.Count - i - 1)
            Next
        Finally
            toolbar.ResumeLayout(True)
        End Try
    End Sub

    Private Sub 注销工具栏扩展(registration As 已注册工具栏扩展)
        Dim removal As 已应用工具栏扩展 = Nothing
        Dim target As 已注册工具栏目标 = Nothing
        Dim key = 注册键(registration.PluginId, registration.Extension.Id)
        SyncLock 同步锁
            工具栏扩展列表.Remove(registration)
            If 工具栏目标表.TryGetValue(registration.Extension.TargetId, target) Then
                target.Applied.TryGetValue(key, removal)
                If removal IsNot Nothing Then target.Applied.Remove(key)
            End If
        End SyncLock
        If removal Is Nothing OrElse target Is Nothing Then Exit Sub

        在控件线程执行(
            target.Toolbar,
            Sub()
                清理工具栏扩展(removal)
                removal.Mount?.Dispose()
                重排工具栏原生插入槽(target.Toolbar)
                target.RefreshLayout?.Invoke()
            End Sub)
    End Sub

    Private Sub 移除页面目标(target As 已注册页面目标)
        Dim applied As List(Of 已应用页面扩展)
        SyncLock 同步锁
            页面目标表.Remove(target.TargetId)
            applied = target.Applied.Values.ToList()
            target.Applied.Clear()
        End SyncLock
        For Each item In applied
            If target.ParameterSurface IsNot Nothing Then
                Ext插件扩展宿主.注销布局页面状态上下文(target.ParameterSurface, item.Context)
            End If
            清理页面扩展(item)
            item.Control?.Dispose()
        Next
    End Sub

    Private Sub 移除工具栏目标(target As 已注册工具栏目标)
        Dim applied As List(Of 已应用工具栏扩展)
        SyncLock 同步锁
            工具栏目标表.Remove(target.TargetId)
            applied = target.Applied.Values.ToList()
            target.Applied.Clear()
        End SyncLock
        For Each item In applied
            清理工具栏扩展(item)
            item.Mount?.Dispose()
        Next
        重排工具栏原生插入槽(target.Toolbar)
    End Sub

    Private Sub 清理页面扩展(applied As 已应用页面扩展)
        If applied Is Nothing OrElse applied.CleanupCalled Then Exit Sub
        applied.CleanupCalled = True
        Try
            applied.Registration.Extension.Cleanup?.Invoke(applied.Context)
        Catch ex As Exception
            Debug.WriteLine($"[FFmpegFreeUI Plugin/Warning] {applied.Registration.PluginId}: 清理布局页面失败：{ex}")
        Finally
            applied.Context.面板上下文?.Dispose()
        End Try
    End Sub

    Private Sub 清理工具栏扩展(applied As 已应用工具栏扩展)
        If applied Is Nothing OrElse applied.CleanupCalled Then Exit Sub
        applied.CleanupCalled = True
        Try
            applied.Registration.Extension.Cleanup?.Invoke(applied.Context)
        Catch ex As Exception
            Debug.WriteLine($"[FFmpegFreeUI Plugin/Warning] {applied.Registration.PluginId}: 清理工具栏扩展失败：{ex}")
        End Try
    End Sub

    Private Function 解析页面区域(value As String) As ExtPluginPageEntryArea
        Select Case If(value, "").Trim().ToLowerInvariant()
            Case "main"
                Return ExtPluginPageEntryArea.MainTabList
            Case "parameters"
                Return ExtPluginPageEntryArea.ParameterPanelTabList
            Case Else
                Throw New ArgumentException($"未知的插件页面区域：{value}")
        End Select
    End Function

    Private Function 必需文本(value As String, parameterName As String) As String
        Dim result = If(value, "").Trim()
        If result = "" Then Throw New ArgumentException("ID 不能为空", parameterName)
        Return result
    End Function

    Private Function 注册键(pluginId As String, extensionId As String) As String
        Return pluginId & ":" & extensionId
    End Function

    Private Sub 在控件线程执行(control As Control, action As Action)
        If control Is Nothing OrElse control.IsDisposed OrElse action Is Nothing Then Exit Sub
        If control.IsHandleCreated AndAlso control.InvokeRequired Then
            control.Invoke(action)
        Else
            action()
        End If
    End Sub

    Private NotInheritable Class 已注册页面目标
        Public Property TargetId As String = ""
        Public Property DisplayName As String = ""
        Public Property Area As ExtPluginPageEntryArea
        Public Property RegistrationOrder As Integer
        Public Property TabList As ModernTabListControl
        Public Property TargetPage As ModernTabListControl.ModernTabPage
        Public Property ParameterSurface As Form_v6_参数面板
        Public Property ConfigurePage As Action(Of Control)
        Public ReadOnly Applied As New Dictionary(Of String, 已应用页面扩展)(StringComparer.OrdinalIgnoreCase)
    End Class

    Private NotInheritable Class 已注册工具栏目标
        Public Property TargetId As String = ""
        Public Property DisplayName As String = ""
        Public Property RegistrationOrder As Integer
        Public Property Toolbar As Control
        Public Property TargetControl As Control
        Public Property RefreshLayout As Action
        Public ReadOnly Applied As New Dictionary(Of String, 已应用工具栏扩展)(StringComparer.OrdinalIgnoreCase)
    End Class

    Private NotInheritable Class 已注册页面扩展
        Public Property PluginId As String = ""
        Public Property Extension As ExtPluginPageExtension
    End Class

    Private NotInheritable Class 已注册工具栏扩展
        Public Property PluginId As String = ""
        Public Property Extension As ExtPluginToolbarControlExtension
    End Class

    Private NotInheritable Class 已应用页面扩展
        Public Property Registration As 已注册页面扩展
        Public Property Context As 插件页面上下文
        Public Property Page As ModernTabListControl.ModernTabPage
        Public Property Control As Control
        Public Property CleanupCalled As Boolean
    End Class

    Private NotInheritable Class 已应用工具栏扩展
        Public Property Mount As Control
        Public Property Registration As 已注册工具栏扩展
        Public Property Context As 插件工具栏上下文
        Public Property Control As Control
        Public Property CleanupCalled As Boolean
    End Class

    Private NotInheritable Class 插件页面上下文
        Implements IExtPluginPageContext, IExtParameterPanelProvider, IExt参数面板状态接收器_v2

        Friend ReadOnly 面板上下文 As Ext参数面板上下文
        Private ReadOnly _target As 已注册页面目标
        Private _sessionStateJson As String = "{}"

        Public Sub New(registration As 已注册页面扩展, target As 已注册页面目标)
            PluginId = registration.PluginId
            ExtensionId = registration.Extension.Id
            TargetId = target.TargetId
            Area = target.Area
            Position = registration.Extension.Position
            _target = target
            If target.ParameterSurface IsNot Nothing Then 面板上下文 = New Ext参数面板上下文(target.ParameterSurface)
        End Sub

        Public ReadOnly Property ParameterPanel As IExtParameterPanel Implements IExtParameterPanelProvider.ParameterPanel
            Get
                Return 面板上下文
            End Get
        End Property

        Public Property PageControl As Control Implements IExtPluginPageContext.PageControl
        Public ReadOnly Property PluginId As String Implements IExtPluginPageContext.PluginId
        Public ReadOnly Property ExtensionId As String Implements IExtPluginPageContext.ExtensionId
        Public ReadOnly Property TargetId As String Implements IExtPluginPageContext.TargetId
        Public ReadOnly Property Area As ExtPluginPageEntryArea Implements IExtPluginPageContext.Area
        Public ReadOnly Property Position As ExtPluginRelativePosition Implements IExtPluginPageContext.Position
        Public ReadOnly Property SupportsPresetState As Boolean Implements IExtPluginPageContext.SupportsPresetState
            Get
                Return _target.ParameterSurface IsNot Nothing
            End Get
        End Property

        Public Property StateJson As String Implements IExtPluginPageContext.StateJson
            Get
                If SupportsPresetState Then
                    Return Ext插件扩展宿主.读取布局页面状态(_target.ParameterSurface, PluginId)
                End If
                Return _sessionStateJson
            End Get
            Set(value As String)
                If SupportsPresetState Then
                    Ext插件扩展宿主.写入布局页面状态(_target.ParameterSurface, PluginId, value)
                Else
                    _sessionStateJson = Ext插件扩展宿主.规范化布局状态Json(value)
                End If
            End Set
        End Property

        Public Event StateRestored As EventHandler Implements IExtPluginPageContext.StateRestored

        Public Sub RequestParameterRefresh() Implements IExtPluginPageContext.RequestParameterRefresh
            If _target.ParameterSurface Is Nothing Then Exit Sub
            在控件线程执行(_target.TabList, Sub() _target.ParameterSurface.请求刷新参数状态())
        End Sub

        Public Sub 通知状态已还原() Implements IExt参数面板状态接收器_v2.通知状态已还原
            在控件线程执行(_target.TabList, Sub() RaiseEvent StateRestored(Me, EventArgs.Empty))
        End Sub
    End Class

    Private NotInheritable Class 插件工具栏上下文
        Implements IExtPluginToolbarContext

        Private ReadOnly _target As 已注册工具栏目标

        Public Sub New(registration As 已注册工具栏扩展, target As 已注册工具栏目标)
            PluginId = registration.PluginId
            ExtensionId = registration.Extension.Id
            TargetId = target.TargetId
            Position = registration.Extension.Position
            _target = target
        End Sub

        Public ReadOnly Property PluginId As String Implements IExtPluginToolbarContext.PluginId
        Public ReadOnly Property ExtensionId As String Implements IExtPluginToolbarContext.ExtensionId
        Public ReadOnly Property TargetId As String Implements IExtPluginToolbarContext.TargetId
        Public ReadOnly Property Position As ExtPluginRelativePosition Implements IExtPluginToolbarContext.Position
        Public Property ExtensionControl As Control Implements IExtPluginToolbarContext.ExtensionControl
        Public ReadOnly Property ToolbarControl As Control Implements IExtPluginToolbarContext.ToolbarControl
            Get
                Return _target.Toolbar
            End Get
        End Property
        Public ReadOnly Property TargetControl As Control Implements IExtPluginToolbarContext.TargetControl
            Get
                Return _target.TargetControl
            End Get
        End Property
        Public ReadOnly Property RecommendedHeight As Integer Implements IExtPluginToolbarContext.RecommendedHeight
            Get
                Return Math.Max(1, _target.TargetControl.Height)
            End Get
        End Property
        Public ReadOnly Property DeviceDpi As Integer Implements IExtPluginToolbarContext.DeviceDpi
            Get
                Return _target.TargetControl.DeviceDpi
            End Get
        End Property
    End Class

    Private NotInheritable Class 界面扩展注销句柄
        Implements IDisposable

        Private _disposeAction As Action

        Public Sub New(disposeAction As Action)
            _disposeAction = disposeAction
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            Dim action = Threading.Interlocked.Exchange(_disposeAction, Nothing)
            action?.Invoke()
        End Sub
    End Class
End Module

Friend NotInheritable Class Ext插件页面入口注册表_v2
    Implements IExtPluginPageEntryRegistry

    Private ReadOnly _pluginId As String
    Private ReadOnly _track As Action(Of IDisposable)

    Public Sub New(pluginId As String, track As Action(Of IDisposable))
        _pluginId = pluginId
        _track = track
    End Sub

    Public ReadOnly Property AvailableTargets As IReadOnlyCollection(Of ExtPluginPageTargetDescriptor) Implements IExtPluginPageEntryRegistry.AvailableTargets
        Get
            Return Ext插件页面与工具栏宿主.获取页面目标()
        End Get
    End Property

    Public Function RegisterPage(extension As ExtPluginPageExtension) As IDisposable Implements IExtPluginPageEntryRegistry.RegisterPage
        Dim registration = Ext插件页面与工具栏宿主.注册页面扩展(_pluginId, extension)
        _track.Invoke(registration)
        Return registration
    End Function
End Class

Friend NotInheritable Class Ext编码队列工具栏注册表_v2
    Implements IExtPluginEncodingQueueToolbarRegistry

    Private ReadOnly _pluginId As String
    Private ReadOnly _track As Action(Of IDisposable)

    Public Sub New(pluginId As String, track As Action(Of IDisposable))
        _pluginId = pluginId
        _track = track
    End Sub

    Public ReadOnly Property AvailableTargets As IReadOnlyCollection(Of ExtPluginToolbarTargetDescriptor) Implements IExtPluginEncodingQueueToolbarRegistry.AvailableTargets
        Get
            Return Ext插件页面与工具栏宿主.获取工具栏目标()
        End Get
    End Property

    Public Function RegisterControl(extension As ExtPluginToolbarControlExtension) As IDisposable Implements IExtPluginEncodingQueueToolbarRegistry.RegisterControl
        Dim registration = Ext插件页面与工具栏宿主.注册工具栏扩展(_pluginId, extension)
        _track.Invoke(registration)
        Return registration
    End Function
End Class
