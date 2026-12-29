Imports System.Diagnostics
Imports System.Text.Json
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk

Partial Friend Module Ext插件扩展宿主

    Friend Sub 注册界面锚点(anchorId As String,
                         anchorControl As Control,
                         surface As Form_v6_参数面板,
                         position As Ext插件界面锚点位置_v2)
        If String.IsNullOrWhiteSpace(anchorId) OrElse anchorControl Is Nothing OrElse surface Is Nothing Then Exit Sub
        Dim anchor As 已注册界面锚点
        Dim extensions As List(Of 已注册界面扩展)
        Dim choices As List(Of 已注册安全下拉项)

        SyncLock 同步锁
            anchor = 界面锚点列表.FirstOrDefault(
                Function(x) x.Surface Is surface AndAlso String.Equals(x.AnchorId, anchorId, StringComparison.OrdinalIgnoreCase))
            If anchor IsNot Nothing Then Exit Sub

            anchor = New 已注册界面锚点 With {
                .AnchorId = anchorId.Trim(),
                .AnchorControl = anchorControl,
                .Surface = surface,
                .Position = position
            }
            界面锚点列表.Add(anchor)
            Dim legacyResourceId = 尝试获取传统锚点资源ID(anchor.AnchorId)
            If legacyResourceId <> "" Then
                For Each aliasAnchor In 界面锚点列表.Where(
                    Function(item) item.AnchorControl Is anchorControl AndAlso
                                   item.AnchorId.StartsWith(ExtFFmpegFreeUIParameterPanelIds.ControlAnchorPrefix, StringComparison.OrdinalIgnoreCase))
                    Dim descriptor As ExtPluginParameterControlDescriptor = Nothing
                    If 参数控件目录.TryGetValue(aliasAnchor.AnchorId, descriptor) AndAlso
                       Not String.Equals(descriptor.ResourceId, legacyResourceId, StringComparison.OrdinalIgnoreCase) Then
                        参数控件目录(aliasAnchor.AnchorId) = New ExtPluginParameterControlDescriptor(
                            descriptor.ControlId,
                            descriptor.PageId,
                            descriptor.ControlPath,
                            descriptor.ControlName,
                            descriptor.ControlTypeName,
                            descriptor.AnchorId,
                            legacyResourceId,
                            descriptor.ValuePropertyName)
                    End If
                Next
            End If
            extensions = 界面扩展列表.
                Where(Function(x) String.Equals(x.Extension.AnchorId, anchor.AnchorId, StringComparison.OrdinalIgnoreCase)).
                OrderBy(Function(x) x.Extension.Order).
                ThenBy(Function(x) x.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(x) x.Extension.Id, StringComparer.OrdinalIgnoreCase).
                ToList()
            choices = 安全下拉项列表.
                Where(Function(x) String.Equals(x.Extension.AnchorId, anchor.AnchorId, StringComparison.OrdinalIgnoreCase)).
                OrderBy(Function(x) x.Extension.Order).
                ThenBy(Function(x) x.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(x) x.Extension.Id, StringComparer.OrdinalIgnoreCase).
                ToList()
        End SyncLock

        AddHandler anchorControl.Disposed, Sub() 移除界面锚点(anchor)
        For Each extension In extensions
            Try
                应用界面扩展(anchor, extension)
            Catch ex As Exception
                ' 新的参数窗口可能在插件已注册之后才创建。单个工厂失败不应阻止窗口或其他插件打开。
                Trace.TraceWarning($"[FFmpegFreeUI Plugin] {extension.PluginId}/{extension.Extension.Id} 挂载到 {anchor.AnchorId} 失败：{ex}")
            End Try
        Next
        For Each choice In choices
            应用安全下拉项(anchor, choice)
        Next
    End Sub

    Friend Sub 注册参数面板页面(pageId As String,
                            displayName As String,
                            pageRoot As Control,
                            surface As Form_v6_参数面板)
        Dim id = If(pageId, "").Trim().ToLowerInvariant()
        If id = "" OrElse pageRoot Is Nothing OrElse surface Is Nothing Then Exit Sub
        Dim topAnchorId = ExtFFmpegFreeUIParameterPanelIds.PageTop(id)
        Dim bottomAnchorId = ExtFFmpegFreeUIParameterPanelIds.PageBottom(id)
        ' 先记录原生行边界。之后插件挂载的控件不再成为新的插入目标。
        Ext参数行.登记页面(id, pageRoot)
        SyncLock 同步锁
            If Not 参数页面目录.ContainsKey(id) Then
                参数页面目录(id) = New ExtPluginParameterPageDescriptor(
                    id,
                    If(displayName, "").Trim(),
                    topAnchorId,
                    bottomAnchorId)
            End If
        End SyncLock
        注册界面锚点(topAnchorId, pageRoot, surface, Ext插件界面锚点位置_v2.容器顶部)
        注册界面锚点(bottomAnchorId, pageRoot, surface, Ext插件界面锚点位置_v2.容器底部)
    End Sub

    Friend Sub 注册参数面板控件(controlId As String,
                            pageId As String,
                            controlPath As String,
                            controlName As String,
                            controlTypeName As String,
                            valuePropertyName As String,
                            control As Control,
                            surface As Form_v6_参数面板)
        Dim id = If(controlId, "").Trim()
        If id = "" OrElse control Is Nothing OrElse surface Is Nothing Then Exit Sub
        Dim resourceId = ExtFFmpegFreeUIParameterPanelIds.ControlResource(id)
        Dim legacyId = 参数控件传统锚点(pageId, controlName)
        Dim knownLegacyResourceId = 尝试获取传统锚点资源ID(legacyId)
        If knownLegacyResourceId <> "" Then resourceId = knownLegacyResourceId
        SyncLock 同步锁
            Dim positions = Ext参数行.可用位置(control)
            If positions <> ExtParameterPosition.None Then
                参数插入位置(id) = positions
                If legacyId <> "" Then 参数插入位置(legacyId) = positions
            End If
            Dim legacyResourceId = 界面锚点列表.
                Where(Function(item) item.AnchorControl Is control).
                Select(Function(item) 尝试获取传统锚点资源ID(item.AnchorId)).
                FirstOrDefault(Function(item) item <> "")
            If legacyResourceId <> "" Then resourceId = legacyResourceId
            If Not 参数控件目录.ContainsKey(id) Then
                参数控件目录(id) = New ExtPluginParameterControlDescriptor(
                    id,
                    If(pageId, "").Trim().ToLowerInvariant(),
                    If(controlPath, "").Trim(),
                    If(controlName, "").Trim(),
                    If(controlTypeName, "").Trim(),
                    id,
                    resourceId,
                    If(valuePropertyName, "").Trim())
            End If
        End SyncLock
        注册界面锚点(id, control, surface, Ext插件界面锚点位置_v2.装饰目标控件)
    End Sub

    Friend Sub 还原参数面板插件状态(surface As Form_v6_参数面板, values As IDictionary(Of String, String))
        If surface Is Nothing Then Exit Sub
        Dim state = 获取参数面板状态(surface)
        Dim contexts As List(Of 插件界面上下文)
        Dim choiceContexts As List(Of 安全下拉项上下文)
        Dim layoutContexts As List(Of IExt参数面板状态接收器_v2)
        SyncLock 同步锁
            state.Values.Clear()
            If values IsNot Nothing Then
                For Each pair In values
                    If Not String.IsNullOrWhiteSpace(pair.Key) Then
                        state.Values(pair.Key.Trim()) = 规范化状态Json(pair.Value)
                    End If
                Next
            End If
            contexts = state.Contexts.ToList()
            choiceContexts = state.ChoiceContexts.ToList()
            layoutContexts = state.LayoutContexts.ToList()
        End SyncLock

        For Each context In contexts
            context.通知状态已还原()
        Next
        For Each context In choiceContexts
            context.通知状态已还原()
        Next
        For Each context In layoutContexts
            context.通知状态已还原()
        Next
    End Sub

    Friend Function 捕获参数面板插件状态(surface As Form_v6_参数面板) As Dictionary(Of String, String)
        Dim result As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        If surface Is Nothing Then Return result
        Dim state = 获取参数面板状态(surface)
        SyncLock 同步锁
            For Each pair In state.Values
                result(pair.Key) = 规范化状态Json(pair.Value)
            Next
        End SyncLock
        Return result
    End Function

    Friend Function 获取界面标识(surface As Form_v6_参数面板) As String
        If surface Is Nothing Then Return ""
        Return 获取参数面板状态(surface).SurfaceId
    End Function

    Private Function 获取可用界面锚点() As IReadOnlyCollection(Of String)
        SyncLock 同步锁
            Return ExtFFmpegFreeUIUiAnchors.All.
                Concat(界面锚点列表.Select(Function(item) item.AnchorId)).
                Distinct(StringComparer.OrdinalIgnoreCase).
                OrderBy(Function(item) item, StringComparer.OrdinalIgnoreCase).
                ToList().
                AsReadOnly()
        End SyncLock
    End Function

    Private Function 获取参数页面目录() As IReadOnlyCollection(Of ExtPluginParameterPageDescriptor)
        SyncLock 同步锁
            Return 参数页面目录.Values.
                OrderBy(Function(item) item.PageId, StringComparer.OrdinalIgnoreCase).
                ToList().
                AsReadOnly()
        End SyncLock
    End Function

    Private Function 获取参数控件目录() As IReadOnlyCollection(Of ExtPluginParameterControlDescriptor)
        SyncLock 同步锁
            Return 参数控件目录.Values.
                OrderBy(Function(item) item.ControlId, StringComparer.OrdinalIgnoreCase).
                ToList().
                AsReadOnly()
        End SyncLock
    End Function

    Private Sub 移除界面锚点(anchor As 已注册界面锚点)
        Dim appliedItems As List(Of 已应用界面扩展)
        SyncLock 同步锁
            界面锚点列表.Remove(anchor)
            Dim state = 获取参数面板状态(anchor.Surface)
            For Each item In anchor.Applied.Values
                state.Contexts.Remove(item.Context)
            Next
            For Each item In anchor.AppliedChoices.Values
                state.ChoiceContexts.Remove(item.Context)
            Next
            appliedItems = anchor.Applied.Values.ToList()
            anchor.Applied.Clear()
            anchor.AppliedChoices.Clear()
        End SyncLock
        For Each item In appliedItems
            清理界面扩展(item)
        Next
        anchor.Container?.Dispose()
    End Sub

    Private Function 获取参数面板状态(surface As Form_v6_参数面板) As 参数面板插件状态
        Return 参数面板状态表.GetValue(surface, Function(ignored) New 参数面板插件状态)
    End Function

    Private Function 读取界面状态(surface As Form_v6_参数面板, pluginId As String) As String
        Dim state = 获取参数面板状态(surface)
        SyncLock 同步锁
            Dim value As String = Nothing
            If state.Values.TryGetValue(pluginId, value) Then Return 规范化状态Json(value)
        End SyncLock
        Return "{}"
    End Function

    Private Function 获取同界面锚点控件(surface As Form_v6_参数面板, anchorId As String) As Control
        If surface Is Nothing OrElse String.IsNullOrWhiteSpace(anchorId) Then Return Nothing
        SyncLock 同步锁
            Dim anchor = 界面锚点列表.FirstOrDefault(
                Function(x) x.Surface Is surface AndAlso
                            String.Equals(x.AnchorId, anchorId.Trim(), StringComparison.OrdinalIgnoreCase))
            If anchor Is Nothing OrElse anchor.AnchorControl.IsDisposed Then Return Nothing
            Return anchor.AnchorControl
        End SyncLock
    End Function

    Private Sub 写入界面状态(surface As Form_v6_参数面板, pluginId As String, value As String)
        Dim state = 获取参数面板状态(surface)
        SyncLock 同步锁
            state.Values(pluginId) = 规范化状态Json(value)
        End SyncLock
    End Sub

    Friend Function 读取布局页面状态(surface As Form_v6_参数面板, pluginId As String) As String
        Return 读取界面状态(surface, pluginId)
    End Function

    Friend Sub 写入布局页面状态(surface As Form_v6_参数面板, pluginId As String, value As String)
        写入界面状态(surface, pluginId, value)
    End Sub

    Friend Function 规范化布局状态Json(value As String) As String
        Return 规范化状态Json(value)
    End Function

    Friend Sub 注册布局页面状态上下文(surface As Form_v6_参数面板,
                                context As IExt参数面板状态接收器_v2)
        If surface Is Nothing OrElse context Is Nothing Then Exit Sub
        Dim state = 获取参数面板状态(surface)
        SyncLock 同步锁
            If Not state.LayoutContexts.Contains(context) Then state.LayoutContexts.Add(context)
        End SyncLock
    End Sub

    Friend Sub 注销布局页面状态上下文(surface As Form_v6_参数面板,
                                context As IExt参数面板状态接收器_v2)
        If surface Is Nothing OrElse context Is Nothing Then Exit Sub
        Dim state = 获取参数面板状态(surface)
        SyncLock 同步锁
            state.LayoutContexts.Remove(context)
        End SyncLock
    End Sub

    Private Function 规范化状态Json(value As String) As String
        If String.IsNullOrWhiteSpace(value) Then Return "{}"
        Using document = JsonDocument.Parse(value)
            Return document.RootElement.GetRawText()
        End Using
    End Function

    Private NotInheritable Class 插件参数面板目录
        Implements IExtPluginParameterPanelCatalog

        Public ReadOnly Property AvailablePages As IReadOnlyCollection(Of ExtPluginParameterPageDescriptor) Implements IExtPluginParameterPanelCatalog.AvailablePages
            Get
                Return 获取参数页面目录()
            End Get
        End Property

        Public ReadOnly Property AvailableControls As IReadOnlyCollection(Of ExtPluginParameterControlDescriptor) Implements IExtPluginParameterPanelCatalog.AvailableControls
            Get
                Return 获取参数控件目录()
            End Get
        End Property
    End Class

    Private NotInheritable Class 插件界面上下文
        Implements IExtPluginUiContext, IExtParameterPanelProvider

        Private ReadOnly _anchor As 已注册界面锚点
        Friend ReadOnly 面板上下文 As Ext参数面板上下文
        Public ReadOnly Property ParameterPanel As IExtParameterPanel Implements IExtParameterPanelProvider.ParameterPanel
            Get
                Return 面板上下文
            End Get
        End Property

        Public Sub New(pluginId As String, extensionId As String, anchor As 已注册界面锚点)
            Me.PluginId = pluginId
            Me.ExtensionId = extensionId
            面板上下文 = New Ext参数面板上下文(anchor.Surface)
            Me.AnchorId = anchor.AnchorId
            Me.SurfaceId = 获取参数面板状态(anchor.Surface).SurfaceId
            _anchor = anchor
        End Sub

        Public ReadOnly Property PluginId As String Implements IExtPluginUiContext.PluginId
        Public ReadOnly Property ExtensionId As String Implements IExtPluginUiContext.ExtensionId
        Public ReadOnly Property AnchorId As String Implements IExtPluginUiContext.AnchorId
        Public ReadOnly Property SurfaceId As String Implements IExtPluginUiContext.SurfaceId

        Public ReadOnly Property AnchorControl As Control Implements IExtPluginUiContext.AnchorControl
            Get
                Return _anchor.AnchorControl
            End Get
        End Property

        Public ReadOnly Property ContainerControl As Control Implements IExtPluginUiContext.ContainerControl
            Get
                Return _anchor.Container
            End Get
        End Property

        Public Function GetAnchorControl(anchorId As String) As Control Implements IExtPluginUiContext.GetAnchorControl
            Return 获取同界面锚点控件(_anchor.Surface, anchorId)
        End Function

        Public Property StateJson As String Implements IExtPluginUiContext.StateJson
            Get
                Return 读取界面状态(_anchor.Surface, PluginId)
            End Get
            Set(value As String)
                写入界面状态(_anchor.Surface, PluginId, value)
            End Set
        End Property

        Public Event StateRestored As EventHandler Implements IExtPluginUiContext.StateRestored

        Friend Sub 通知状态已还原()
            Dim notify As Action = Sub() RaiseEvent StateRestored(Me, EventArgs.Empty)
            在控件线程执行(_anchor.AnchorControl, notify)
        End Sub

        Public Sub RequestParameterRefresh() Implements IExtPluginUiContext.RequestParameterRefresh
            在控件线程执行(_anchor.AnchorControl, Sub() _anchor.Surface.请求刷新参数状态())
        End Sub
    End Class

    Private NotInheritable Class 参数面板插件状态
        Public ReadOnly SurfaceId As String = Guid.NewGuid().ToString("N")
        Public ReadOnly Values As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Public ReadOnly Contexts As New List(Of 插件界面上下文)
        Public ReadOnly ChoiceContexts As New List(Of 安全下拉项上下文)
        Public ReadOnly LayoutContexts As New List(Of IExt参数面板状态接收器_v2)
    End Class

    Private NotInheritable Class 已注册界面锚点
        Public Property AnchorId As String
        Public Property AnchorControl As Control
        Public Property Surface As Form_v6_参数面板
        Public Property Position As Ext插件界面锚点位置_v2
        Public Property Container As Control
        Public ReadOnly Applied As New Dictionary(Of String, 已应用界面扩展)(StringComparer.OrdinalIgnoreCase)
        Public ReadOnly AppliedChoices As New Dictionary(Of String, 已应用安全下拉项)(StringComparer.OrdinalIgnoreCase)
        Public Property ChoiceEventAttached As Boolean
    End Class
End Module
