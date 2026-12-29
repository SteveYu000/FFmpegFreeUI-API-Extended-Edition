Imports System.Diagnostics
Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

Partial Friend Module Ext插件扩展宿主

    Private Function 注册界面扩展(pluginId As String, extension As ExtPluginUiExtension,
                              Optional position As ExtParameterPosition = ExtParameterPosition.None,
                              Optional preferredWidth As Integer = 0) As IDisposable
        If extension Is Nothing Then Throw New ArgumentNullException(NameOf(extension))
        If String.IsNullOrWhiteSpace(extension.Id) Then Throw New ArgumentException("界面扩展 ID 不能为空")
        If String.IsNullOrWhiteSpace(extension.AnchorId) Then Throw New ArgumentException("界面锚点 ID 不能为空")
        If extension.CreateControl Is Nothing Then Throw New ArgumentException("界面控件工厂不能为空")

        Dim resourceRegistration As IDisposable = Nothing
        If extension.Mode = ExtPluginUiExtensionMode.ReplaceAnchor Then
            If String.IsNullOrWhiteSpace(extension.ResourceId) OrElse extension.ResourceAccess <> ExtPluginResourceAccess.Exclusive Then
                Throw New InvalidOperationException("替换原生 UI 必须声明 ResourceId，并使用 Exclusive 资源访问")
            End If
            Dim expectedResourceId = 替换锚点资源ID(extension.AnchorId)
            If Not String.Equals(extension.ResourceId, expectedResourceId, StringComparison.OrdinalIgnoreCase) Then
                Throw New InvalidOperationException(
                    $"替换锚点 {extension.AnchorId} 必须独占资源 {expectedResourceId}，不能声明 {extension.ResourceId}")
            End If
            resourceRegistration = 注册资源声明(pluginId,
                New ExtPluginResourceClaim("ui:" & extension.Id, extension.ResourceId, ExtPluginResourceAccess.Exclusive) With {
                    .Purpose = $"替换 UI 锚点 {extension.AnchorId}"
                })
        ElseIf position <> ExtParameterPosition.None Then
            Dim targetResource = 替换锚点资源ID(extension.AnchorId)
            If Not String.IsNullOrWhiteSpace(extension.ResourceId) AndAlso
                Not String.Equals(targetResource, extension.ResourceId, StringComparison.OrdinalIgnoreCase) Then
                Throw New ArgumentException("参数行扩展只能声明目标控件的资源。", NameOf(extension))
            End If
            resourceRegistration = 注册资源声明(pluginId,
                New ExtPluginResourceClaim("ui:" & extension.Id, targetResource, ExtPluginResourceAccess.OrderedTransform) With {
                    .Purpose = $"相对原生参数控件 {extension.AnchorId} 插入"
                })
        ElseIf Not String.IsNullOrWhiteSpace(extension.ResourceId) Then
            resourceRegistration = 注册资源声明(pluginId,
                New ExtPluginResourceClaim("ui:" & extension.Id, extension.ResourceId, extension.ResourceAccess) With {
                    .Purpose = $"扩展 UI 锚点 {extension.AnchorId}"
                })
        End If

        Dim registration As 已注册界面扩展 = Nothing
        Try
            registration = New 已注册界面扩展 With {
                .PluginId = pluginId, .Extension = extension, .Position = position, .PreferredWidth = preferredWidth
            }
            Dim anchors As List(Of 已注册界面锚点)
            SyncLock 同步锁
                If 界面扩展列表.Any(Function(x) String.Equals(x.PluginId, pluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                                                 String.Equals(x.Extension.Id, extension.Id, StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidOperationException($"插件 {pluginId} 已注册界面扩展 {extension.Id}")
                End If
                界面扩展列表.Add(registration)
                anchors = 界面锚点列表.
                    Where(Function(x) String.Equals(x.AnchorId, extension.AnchorId, StringComparison.OrdinalIgnoreCase)).
                    ToList()
            End SyncLock

            For Each anchor In anchors
                在控件线程执行(anchor.AnchorControl, Sub() 应用界面扩展(anchor, registration))
            Next
            Return New 注销句柄(
                Sub()
                    注销界面扩展(registration)
                    resourceRegistration?.Dispose()
                End Sub)
        Catch
            If registration IsNot Nothing Then 注销界面扩展(registration)
            resourceRegistration?.Dispose()
            Throw
        End Try
    End Function

    Private Function 替换锚点资源ID(anchorId As String) As String
        SyncLock 同步锁
            Dim descriptor = 参数控件目录.Values.FirstOrDefault(
                Function(item) String.Equals(item.AnchorId, anchorId, StringComparison.OrdinalIgnoreCase))
            If descriptor IsNot Nothing Then Return descriptor.ResourceId
        End SyncLock

        Dim legacyResourceId = 尝试获取传统锚点资源ID(anchorId)
        If legacyResourceId <> "" Then Return legacyResourceId
        Throw New InvalidOperationException(
            $"锚点 {anchorId} 是插入位置而不是可替换原生控件；请使用默认插入模式")
    End Function

    Private Function 尝试获取传统锚点资源ID(anchorId As String) As String
        Select Case anchorId
            Case ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityMode
                Return ExtFFmpegFreeUIPluginResources.ParametersVideoQualityModeControl
            Case ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityParameterName,
                 ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityValue
                Return ExtFFmpegFreeUIPluginResources.ParametersVideoQualityFields
            Case Else
                Return ""
        End Select
    End Function

    Private Function 参数控件传统锚点(pageId As String, controlName As String) As String
        If Not String.Equals(If(pageId, "").Trim(), "video-quality", StringComparison.OrdinalIgnoreCase) Then Return ""
        Select Case If(controlName, "").Trim()
            Case "MCB_全局质量控制方式"
                Return ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityMode
            Case "MCB_质量参数名称"
                Return ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityParameterName
            Case "MTB_质量值"
                Return ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityValue
            Case Else
                Return ""
        End Select
    End Function

    Private Sub 应用界面扩展(anchor As 已注册界面锚点, registration As 已注册界面扩展)
        If anchor.AnchorControl.IsDisposed Then Exit Sub
        Dim key = registration.PluginId & ":" & registration.Extension.Id
        SyncLock 同步锁
            If anchor.Applied.ContainsKey(key) Then Exit Sub
        End SyncLock

        If anchor.Position <> Ext插件界面锚点位置_v2.装饰目标控件 Then 获取或创建插入槽(anchor)
        Dim context As New 插件界面上下文(registration.PluginId, registration.Extension.Id, anchor)
        Dim applied As New 已应用界面扩展 With {.Registration = registration, .Context = context}
        Try
            Dim control = registration.Extension.CreateControl.Invoke(context)
            If control IsNot Nothing AndAlso (control.IsDisposed OrElse control.Parent IsNot Nothing OrElse
               (TypeOf control Is Form AndAlso DirectCast(control, Form).TopLevel)) Then
                Throw New InvalidOperationException($"界面扩展 {registration.Extension.Id} 必须为每个挂载点返回新的子控件。")
            End If
            applied.Control = control
            If registration.Extension.Mode = ExtPluginUiExtensionMode.ReplaceAnchor AndAlso control Is Nothing Then
                Throw New InvalidOperationException($"替换型界面扩展 {registration.Extension.Id} 必须返回控件")
            End If
            If registration.Position <> ExtParameterPosition.None Then
                If control Is Nothing Then Throw New InvalidOperationException("参数行扩展必须返回新控件。")
            ElseIf registration.Extension.Mode = ExtPluginUiExtensionMode.Default AndAlso
               anchor.Position = Ext插件界面锚点位置_v2.装饰目标控件 AndAlso control IsNot Nothing Then
                Throw New InvalidOperationException($"装饰型锚点 {anchor.AnchorId} 的控件工厂必须返回 null/Nothing")
            End If
            Ext主题控件.检查挂载(control)
            SyncLock 同步锁
                anchor.Applied(key) = applied
                获取参数面板状态(anchor.Surface).Contexts.Add(context)
            End SyncLock
            If control Is Nothing Then Return
            If registration.Position <> ExtParameterPosition.None Then
                applied.Insertion = Ext参数行.挂载(anchor.AnchorControl, control, registration.Position,
                    registration.PreferredWidth, registration.Extension.Order, registration.PluginId, registration.Extension.Id)
            ElseIf registration.Extension.Mode = ExtPluginUiExtensionMode.ReplaceAnchor Then
                替换原生锚点(anchor, applied)
            Else
                加入插入槽(anchor, applied)
            End If
        Catch
            SyncLock 同步锁
                anchor.Applied.Remove(key)
                获取参数面板状态(anchor.Surface).Contexts.Remove(context)
            End SyncLock
            移除已挂载项(anchor, applied)
            Throw
        End Try
    End Sub

    Private Sub 替换原生锚点(anchor As 已注册界面锚点, applied As 已应用界面扩展)
        Dim replacement = applied.Control
        Dim parent = anchor.AnchorControl.Parent
        If replacement Is Nothing OrElse parent Is Nothing Then
            Throw New InvalidOperationException($"界面锚点 {anchor.AnchorId} 尚未加入父容器，无法替换")
        End If

        Dim targetIndex = parent.Controls.GetChildIndex(anchor.AnchorControl)
        replacement.Name = If(replacement.Name, "")
        replacement.Bounds = anchor.AnchorControl.Bounds
        replacement.Dock = anchor.AnchorControl.Dock
        replacement.Anchor = anchor.AnchorControl.Anchor
        replacement.Margin = anchor.AnchorControl.Margin
        parent.Controls.Add(replacement)
        parent.Controls.SetChildIndex(replacement, targetIndex)
        anchor.AnchorControl.Visible = False
        anchor.AnchorControl.Enabled = False
        applied.ReplacedAnchor = True
    End Sub

    Friend Function 获取当前页插件布局(surface As Form_v6_参数面板) As Ext主题布局()
        Dim current = surface.ModernTabListControl1.SelectedTabPage?.BoundControl
        If current Is Nothing Then Return Array.Empty(Of Ext主题布局)()
        Dim mounts As Control()
        SyncLock 同步锁
            mounts = 界面锚点列表.Where(Function(a) a.Surface Is surface AndAlso TypeOf a.Container Is ModernPanel).
                SelectMany(Function(a) a.Applied.Values).Select(Function(item) item.Mount).ToArray()
        End SyncLock
        Return mounts.Where(Function(c) c IsNot Nothing AndAlso Not c.IsDisposed AndAlso current.Contains(c)).
            Select(Function(c) Ext主题控件.查找(c)).OfType(Of Ext主题布局)().Where(Function(item) item.Visible).ToArray()
    End Function

    ' 先确定锚点共用的外层容器，再调用插件工厂。增删、排序或混排不会替换 ContainerControl。
    Private Function 获取或创建插入槽(anchor As 已注册界面锚点) As Control
        If anchor.Container IsNot Nothing AndAlso Not anchor.Container.IsDisposed Then Return anchor.Container
        Dim pageSlot = anchor.Position = Ext插件界面锚点位置_v2.容器顶部 OrElse anchor.Position = Ext插件界面锚点位置_v2.容器底部
        Dim parent = If(pageSlot, anchor.AnchorControl, anchor.AnchorControl.Parent)
        If parent Is Nothing Then Throw New InvalidOperationException($"界面锚点 {anchor.AnchorId} 尚未加入父容器")
        Dim dock = If(pageSlot, If(anchor.Position = Ext插件界面锚点位置_v2.容器顶部, DockStyle.Top, DockStyle.Bottom), anchor.AnchorControl.Dock)
        If dock <> DockStyle.Top AndAlso dock <> DockStyle.Bottom Then
            Throw New InvalidOperationException($"插入型界面锚点 {anchor.AnchorId} 必须引用 DockStyle.Top 或 DockStyle.Bottom 控件")
        End If

        Dim slot As Control
        Dim source = Ext主题控件.最近背景(parent)
        If TypeOf source Is V5_IGpuPresentationSource OrElse TypeOf source Is ModernPanel Then
            ' 纯主题插槽只转发底板采样，避免每次伸缩时重建一块与插槽等大的空白 GPU 表面。
            ' 加入 WinForms 原生控件前再启用实体表面，不影响混排和现有的 ContainerControl。
            slot = New ModernPanel With {
                .BackColor = Color.Transparent, .BackColor1 = Color.Transparent, .BorderSize = 0,
                .BorderRadius = 0, .BackgroundSource = source, .Height = 0,
                .TransparentRenderMode = ModernPanel.TransparentRenderModeEnum.SkipWhenFullyTransparent
            }
        Else
            slot = 创建原生插入表()
        End If
        slot.Name = "PluginSlot_" & anchor.AnchorId.Replace("."c, "_"c).Replace("/"c, "_"c)
        slot.Dock = dock
        slot.Margin = Padding.Empty
        slot.Padding = Padding.Empty
        parent.Controls.Add(slot)
        If Not pageSlot Then
            Dim before = anchor.Position = Ext插件界面锚点位置_v2.在目标之前
            Dim index = parent.Controls.GetChildIndex(anchor.AnchorControl) + If(before = (dock = DockStyle.Top), 1, 0)
            parent.Controls.SetChildIndex(slot, index)
        End If
        anchor.Container = slot
        Return slot
    End Function

    Private Function 创建原生插入表() As TableLayoutPanel
        Dim table As New TableLayoutPanel With {
            .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .BackColor = Color.FromArgb(24, 24, 24),
            .ColumnCount = 1, .RowCount = 0, .Dock = DockStyle.Top, .Margin = Padding.Empty, .Padding = Padding.Empty
        }
        table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Return table
    End Function

    Private Sub 加入插入槽(anchor As 已注册界面锚点, applied As 已应用界面扩展)
        Dim slot = anchor.Container
        Dim view = applied.Control
        Dim themed = Ext主题控件.查找(view)
        view.Margin = Padding.Empty
        view.Dock = DockStyle.Top
        Dim section = TryCast(themed, Ext主题分区)
        If section IsNot Nothing Then
            section.嵌入参数面板 = True
            section.排版()
        End If

        Dim mount = view
        If TypeOf slot Is ModernPanel Then
            If themed Is Nothing Then
                DirectCast(slot, ModernPanel).TransparentRenderMode = ModernPanel.TransparentRenderModeEnum.Normal
                ' 原生布局仍由表格测量，实色背景只覆盖该行，不隔断相邻的 GPU 控件。
                Dim table = 创建原生插入表()
                table.Controls.Add(view, 0, 0)
                mount = table
            Else
                AddHandler themed.需排版, Sub() 更新插入槽高度(anchor)
            End If
            AddHandler mount.SizeChanged, Sub() 更新插入槽高度(anchor)
            AddHandler mount.VisibleChanged, Sub() 更新插入槽高度(anchor)
        End If
        applied.Mount = mount
        If mount.Parent IsNot slot Then slot.Controls.Add(mount)
        重排插入槽(anchor)
    End Sub

    Private Sub 重排插入槽(anchor As 已注册界面锚点)
        Dim slot = anchor.Container
        If slot Is Nothing OrElse slot.IsDisposed OrElse slot.Disposing Then Return
        Dim ordered As List(Of Control)
        SyncLock 同步锁
            ordered = anchor.Applied.Values.
                Where(Function(x) x.Mount IsNot Nothing AndAlso Not x.Mount.IsDisposed).
                OrderBy(Function(x) x.Registration.Extension.Order).
                ThenBy(Function(x) x.Registration.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(x) x.Registration.Extension.Id, StringComparer.OrdinalIgnoreCase).
                Select(Function(x) x.Mount).ToList()
        End SyncLock
        slot.SuspendLayout()
        Try
            Dim table = TryCast(slot, TableLayoutPanel)
            If table IsNot Nothing Then
                table.RowCount = ordered.Count
                table.RowStyles.Clear()
                For i = 0 To ordered.Count - 1
                    table.SetCellPosition(ordered(i), New TableLayoutPanelCellPosition(0, i))
                    table.RowStyles.Add(New RowStyle(SizeType.AutoSize))
                Next
            Else
                For i = 0 To ordered.Count - 1
                    slot.Controls.SetChildIndex(ordered(i), ordered.Count - 1 - i)
                Next
            End If
        Finally
            slot.ResumeLayout(True)
        End Try
        更新插入槽高度(anchor)
    End Sub

    Private Sub 更新插入槽高度(anchor As 已注册界面锚点)
        Dim slot = TryCast(anchor.Container, ModernPanel)
        If slot Is Nothing OrElse slot.IsDisposed OrElse slot.Disposing Then Return
        Dim height = 0
        For Each child As Control In slot.Controls
            Dim themed = Ext主题控件.查找(child)
            ' 隐藏的父选项卡会使 WinForms.Visible 全部为 False。受管项保留插件自己的显隐意愿。
            If If(themed Is Nothing, Not slot.Visible OrElse child.Visible, themed.Visible) Then height += child.Height
        Next
        If slot.DeviceLayout.Height = height Then Return
        ' 插槽高度改变时，同级的停靠项会移动，填充项也会改变尺寸。将这一次布局引起的失效一起提交，
        ' 避免 DX12 在底部输入框扩大后先呈现尚未绘制的区域。未显示的页面留给首次切页处理。
        Using update = If(slot.IsHandleCreated AndAlso slot.Visible,
                          D3D_PaintBridge.BeginRenderUpdate(slot), Nothing)
            slot.DeviceLayout.Height = height
        End Using
    End Sub

    Private Sub 注销界面扩展(registration As 已注册界面扩展)
        Dim removals As New List(Of Tuple(Of 已注册界面锚点, 已应用界面扩展))
        Dim key = registration.PluginId & ":" & registration.Extension.Id
        SyncLock 同步锁
            界面扩展列表.Remove(registration)
            For Each anchor In 界面锚点列表
                Dim applied As 已应用界面扩展 = Nothing
                If anchor.Applied.TryGetValue(key, applied) AndAlso applied.Registration Is registration Then
                    anchor.Applied.Remove(key)
                    获取参数面板状态(anchor.Surface).Contexts.Remove(applied.Context)
                    removals.Add(Tuple.Create(anchor, applied))
                End If
            Next
        End SyncLock

        For Each removal In removals
            在控件线程执行(removal.Item1.AnchorControl, Sub() 移除已挂载项(removal.Item1, removal.Item2))
        Next
    End Sub

    Private Sub 移除已挂载项(anchor As 已注册界面锚点, item As 已应用界面扩展)
        清理界面扩展(item)
        If item.ReplacedAnchor Then
            ' Visible/Enabled 的读取值会合并父容器状态，不能作为控件自身快照。
            anchor.AnchorControl.Visible = True
            anchor.AnchorControl.Enabled = True
        End If
        Dim owned = If(item.Mount, item.Control)
        owned?.Dispose()
        重排插入槽(anchor)
    End Sub

    Private Sub 清理界面扩展(applied As 已应用界面扩展)
        If applied Is Nothing Then Exit Sub
        SyncLock applied
            If applied.CleanupCalled Then Exit Sub
            applied.CleanupCalled = True
        End SyncLock
        Try
            applied.Registration.Extension.Cleanup?.Invoke(applied.Context)
        Catch ex As Exception
            Debug.WriteLine(
                $"[FFmpegFreeUI Plugin/Warning] {applied.Registration.PluginId}: " &
                $"清理界面扩展 {applied.Registration.Extension.Id} 失败：{ex}")
        Finally
            applied.Insertion?.Dispose()
            applied.Context.面板上下文.Dispose()
        End Try
    End Sub

    Private NotInheritable Class 插件界面注册表
        Implements IExtPluginUiRegistry, IExtParameterInsertionRegistry

        Private ReadOnly _pluginId As String
        Private ReadOnly _track As Action(Of IDisposable)

        Public Sub New(pluginId As String, track As Action(Of IDisposable))
            _pluginId = pluginId
            _track = track
        End Sub

        Public ReadOnly Property AvailableAnchors As IReadOnlyCollection(Of String) Implements IExtPluginUiRegistry.AvailableAnchors
            Get
                Return 获取可用界面锚点()
            End Get
        End Property

        Public ReadOnly Property AvailableChoiceAnchors As IReadOnlyCollection(Of String) Implements IExtPluginUiRegistry.AvailableChoiceAnchors
            Get
                Return ExtFFmpegFreeUIUiChoiceAnchors.All
            End Get
        End Property

        Public Function Register(extension As ExtPluginUiExtension) As IDisposable Implements IExtPluginUiRegistry.Register
            Dim registration = 注册界面扩展(_pluginId, extension)
            _track.Invoke(registration)
            Return registration
        End Function

        Public Function GetPositions(anchorId As String) As ExtParameterPosition Implements IExtParameterInsertionRegistry.GetPositions
            SyncLock 同步锁
                Return 参数插入位置.GetValueOrDefault(If(anchorId, ""))
            End SyncLock
        End Function

        Public Function RegisterControl(extension As ExtPluginUiExtension, position As ExtParameterPosition,
                                       Optional preferredWidth As Integer = 0) As IDisposable Implements IExtParameterInsertionRegistry.RegisterControl
            ArgumentNullException.ThrowIfNull(extension)
            If Not [Enum].IsDefined(position) OrElse position = ExtParameterPosition.None Then Throw New ArgumentOutOfRangeException(NameOf(position))
            If preferredWidth < 0 OrElse preferredWidth > 65535 Then Throw New ArgumentOutOfRangeException(NameOf(preferredWidth))
            If extension.Mode <> ExtPluginUiExtensionMode.Default Then Throw New ArgumentException("相对插入不能同时替换原控件。", NameOf(extension))
            If (GetPositions(extension.AnchorId) And position) = 0 Then
                Throw New NotSupportedException($"参数控件 {extension.AnchorId} 不支持 {position} 插入。")
            End If
            Dim registration = 注册界面扩展(_pluginId, extension, position, preferredWidth)
            _track.Invoke(registration)
            Return registration
        End Function

        Public Function RegisterChoice(extension As ExtPluginUiChoiceExtension) As IDisposable Implements IExtPluginUiRegistry.RegisterChoice
            Dim registration = 注册安全下拉项(_pluginId, extension)
            _track.Invoke(registration)
            Return registration
        End Function
    End Class

    Private NotInheritable Class 已注册界面扩展
        Public Property PluginId As String
        Public Property Extension As ExtPluginUiExtension
        Public Property Position As ExtParameterPosition
        Public Property PreferredWidth As Integer
    End Class

    Private NotInheritable Class 已应用界面扩展
        Public Property Insertion As IDisposable
        Public Property Registration As 已注册界面扩展
        Public Property Context As 插件界面上下文
        Public Property Control As Control
        Public Property Mount As Control
        Public Property ReplacedAnchor As Boolean
        Public Property CleanupCalled As Boolean
    End Class
End Module
