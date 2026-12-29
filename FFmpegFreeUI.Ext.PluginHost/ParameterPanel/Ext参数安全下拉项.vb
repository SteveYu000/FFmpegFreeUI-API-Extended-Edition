Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

Partial Friend Module Ext插件扩展宿主

    Private Function 注册安全下拉项(pluginId As String, extension As ExtPluginUiChoiceExtension) As IDisposable
        If extension Is Nothing Then Throw New ArgumentNullException(NameOf(extension))
        If String.IsNullOrWhiteSpace(extension.Id) Then Throw New ArgumentException("安全下拉项扩展 ID 不能为空")
        If String.IsNullOrWhiteSpace(extension.AnchorId) Then Throw New ArgumentException("下拉项锚点 ID 不能为空")
        If Not ExtFFmpegFreeUIUiChoiceAnchors.All.Contains(extension.AnchorId, StringComparer.OrdinalIgnoreCase) Then
            Throw New ArgumentException($"锚点 {extension.AnchorId} 不支持宿主管理下拉项")
        End If
        If String.IsNullOrWhiteSpace(extension.ChoiceId) Then Throw New ArgumentException("下拉项 ChoiceId 不能为空")
        If String.IsNullOrWhiteSpace(extension.DisplayText) Then Throw New ArgumentException("下拉项显示文本不能为空")
        If String.IsNullOrWhiteSpace(extension.NativeFallbackChoiceId) Then Throw New ArgumentException("原生回退 ChoiceId 不能为空")
        If ExtFFmpegFreeUIUiChoices.All.Contains(extension.ChoiceId, StringComparer.OrdinalIgnoreCase) Then
            Throw New ArgumentException($"下拉项 ChoiceId {extension.ChoiceId} 与原生选项冲突")
        End If
        If Not ExtFFmpegFreeUIUiChoices.All.Contains(extension.NativeFallbackChoiceId, StringComparer.OrdinalIgnoreCase) Then
            Throw New ArgumentException($"原生回退 ChoiceId {extension.NativeFallbackChoiceId} 不存在")
        End If

        Dim resourceRegistrations As New List(Of IDisposable)
        Dim registration As 已注册安全下拉项 = Nothing
        Try
            resourceRegistrations.Add(注册资源声明(
                pluginId,
                New ExtPluginResourceClaim(
                    "choice-items:" & extension.Id,
                    下拉项锚点资源ID(extension.AnchorId),
                    ExtPluginResourceAccess.OrderedTransform) With {
                    .Purpose = $"向 {extension.AnchorId} 添加宿主管理选项"
                }))
            If extension.ValueOverrides.Count > 0 OrElse extension.DisabledAnchors.Count > 0 Then
                resourceRegistrations.Add(注册资源声明(
                    pluginId,
                    New ExtPluginResourceClaim(
                        "choice-fields:" & extension.Id,
                        ExtFFmpegFreeUIPluginResources.ParametersVideoQualityFields,
                        ExtPluginResourceAccess.OrderedTransform) With {
                        .Purpose = $"应用安全选项 {extension.ChoiceId} 的字段状态"
                    }))
            End If

            registration = New 已注册安全下拉项 With {.PluginId = pluginId, .Extension = extension}
            Dim anchors As List(Of 已注册界面锚点)
            SyncLock 同步锁
                If 安全下拉项列表.Any(
                    Function(x) String.Equals(x.PluginId, pluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                                String.Equals(x.Extension.Id, extension.Id, StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidOperationException($"插件 {pluginId} 已注册安全下拉项扩展 {extension.Id}")
                End If
                If 安全下拉项列表.Any(
                    Function(x) String.Equals(x.Extension.AnchorId, extension.AnchorId, StringComparison.OrdinalIgnoreCase) AndAlso
                                String.Equals(x.Extension.ChoiceId, extension.ChoiceId, StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidOperationException($"锚点 {extension.AnchorId} 的 ChoiceId {extension.ChoiceId} 已被占用")
                End If
                安全下拉项列表.Add(registration)
                anchors = 界面锚点列表.
                    Where(Function(x) String.Equals(x.AnchorId, extension.AnchorId, StringComparison.OrdinalIgnoreCase)).
                    ToList()
            End SyncLock

            For Each anchor In anchors
                在控件线程执行(anchor.AnchorControl, Sub() 应用安全下拉项(anchor, registration))
            Next
            Return New 注销句柄(
                Sub()
                    注销安全下拉项(registration)
                    For index = resourceRegistrations.Count - 1 To 0 Step -1
                        resourceRegistrations(index).Dispose()
                    Next
                End Sub)
        Catch
            If registration IsNot Nothing Then 注销安全下拉项(registration)
            For index = resourceRegistrations.Count - 1 To 0 Step -1
                resourceRegistrations(index).Dispose()
            Next
            Throw
        End Try
    End Function

    Private Function 下拉项锚点资源ID(anchorId As String) As String
        Select Case anchorId
            Case ExtFFmpegFreeUIUiAnchors.ParametersVideoQualityMode
                Return ExtFFmpegFreeUIPluginResources.ParametersVideoQualityModeItems
            Case Else
                Throw New ArgumentException($"下拉项锚点 {anchorId} 没有对应的冲突资源")
        End Select
    End Function

    Private Sub 应用安全下拉项(anchor As 已注册界面锚点, registration As 已注册安全下拉项)
        If anchor.AnchorControl.IsDisposed Then Exit Sub
        If Not TypeOf anchor.AnchorControl Is ModernComboBox Then
            Throw New InvalidOperationException($"锚点 {anchor.AnchorId} 不是宿主支持的下拉框")
        End If

        Dim key = registration.PluginId & ":" & registration.Extension.Id
        SyncLock 同步锁
            If anchor.AppliedChoices.ContainsKey(key) Then Exit Sub
        End SyncLock

        Dim context As New 安全下拉项上下文(registration, anchor)
        Dim applied As New 已应用安全下拉项 With {
            .Registration = registration,
            .Context = context
        }
        context.Applied = applied
        SyncLock 同步锁
            anchor.AppliedChoices(key) = applied
            获取参数面板状态(anchor.Surface).ChoiceContexts.Add(context)
        End SyncLock

        If Not anchor.ChoiceEventAttached Then
            AddHandler DirectCast(anchor.AnchorControl, ModernComboBox).SelectedIndexChanged,
                Sub() 处理安全下拉项选择变更(anchor)
            anchor.ChoiceEventAttached = True
        End If
        重建安全下拉项(anchor)
    End Sub

    Private Sub 重建安全下拉项(anchor As 已注册界面锚点)
        If anchor.AnchorControl.IsDisposed Then Exit Sub
        Dim qualityPage = anchor.Surface.私有界面_质量
        Dim ordered As List(Of 已应用安全下拉项)
        SyncLock 同步锁
            ordered = anchor.AppliedChoices.Values.
                OrderBy(Function(x) x.Registration.Extension.Order).
                ThenBy(Function(x) x.Registration.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(x) x.Registration.Extension.Id, StringComparer.OrdinalIgnoreCase).
                ToList()
        End SyncLock

        qualityPage.设置插件质量选项(
            ordered.Select(
                Function(x) New String() {
                    x.Registration.Extension.ChoiceId,
                    x.Registration.Extension.DisplayText,
                    x.Registration.Extension.NativeFallbackChoiceId
                }))
        处理安全下拉项选择变更(anchor)
    End Sub

    Private Sub 处理安全下拉项选择变更(anchor As 已注册界面锚点)
        If anchor.AnchorControl.IsDisposed Then Exit Sub
        Dim qualityPage = anchor.Surface.私有界面_质量
        If qualityPage.正在更新插件质量选项() Then Exit Sub
        Dim selectedId = qualityPage.获取当前质量选项ID()
        Dim appliedChoices As List(Of 已应用安全下拉项)
        SyncLock 同步锁
            appliedChoices = anchor.AppliedChoices.Values.ToList()
        End SyncLock

        ' 先撤销所有旧选项，再应用新选项；这样多个插件修改同一目标控件时不受注册顺序影响。
        For Each applied In appliedChoices.Where(Function(item) item.IsSelected)
            If Not String.Equals(
                applied.Registration.Extension.ChoiceId,
                selectedId,
                StringComparison.OrdinalIgnoreCase) Then
                更新安全下拉项状态(anchor, applied, False)
            End If
        Next
        For Each applied In appliedChoices.Where(
            Function(item) String.Equals(
                item.Registration.Extension.ChoiceId,
                selectedId,
                StringComparison.OrdinalIgnoreCase))
            更新安全下拉项状态(anchor, applied, True)
        Next
    End Sub

    Private Sub 更新安全下拉项状态(anchor As 已注册界面锚点,
                                applied As 已应用安全下拉项,
                                isSelected As Boolean)
        If applied.IsSelected = isSelected Then Exit Sub
        Dim extension = applied.Registration.Extension

        If isSelected Then
            For Each targetAnchorId In extension.DisabledAnchors.Distinct(StringComparer.OrdinalIgnoreCase)
                Dim target = 获取同界面锚点控件(anchor.Surface, targetAnchorId)
                If target Is Nothing Then Continue For
                applied.EnabledSnapshots(targetAnchorId) = target.Enabled
                target.Enabled = False
            Next
            For Each pair In extension.ValueOverrides
                Dim target = 获取同界面锚点控件(anchor.Surface, pair.Key)
                If target Is Nothing Then Continue For
                target.Text = If(pair.Value, "")
            Next
        Else
            For Each pair In applied.EnabledSnapshots
                Dim target = 获取同界面锚点控件(anchor.Surface, pair.Key)
                If target IsNot Nothing Then target.Enabled = pair.Value
            Next
            applied.EnabledSnapshots.Clear()
        End If

        applied.IsSelected = isSelected
        applied.Context.IsSelectedValue = isSelected
        extension.SelectionChanged?.Invoke(applied.Context, isSelected)
        applied.Context.RequestParameterRefresh()
    End Sub

    Private Sub 注销安全下拉项(registration As 已注册安全下拉项)
        Dim removals As New List(Of Tuple(Of 已注册界面锚点, 已应用安全下拉项))
        Dim key = registration.PluginId & ":" & registration.Extension.Id
        SyncLock 同步锁
            安全下拉项列表.Remove(registration)
            For Each anchor In 界面锚点列表
                Dim applied As 已应用安全下拉项 = Nothing
                If anchor.AppliedChoices.TryGetValue(key, applied) Then
                    anchor.AppliedChoices.Remove(key)
                    获取参数面板状态(anchor.Surface).ChoiceContexts.Remove(applied.Context)
                    removals.Add(Tuple.Create(anchor, applied))
                End If
            Next
        End SyncLock

        For Each removal In removals
            在控件线程执行(
                removal.Item1.AnchorControl,
                Sub()
                    更新安全下拉项状态(removal.Item1, removal.Item2, False)
                    重建安全下拉项(removal.Item1)
                End Sub)
        Next
    End Sub

    Private NotInheritable Class 安全下拉项上下文
        Implements IExtPluginUiChoiceContext

        Private ReadOnly _registration As 已注册安全下拉项
        Private ReadOnly _anchor As 已注册界面锚点

        Public Sub New(registration As 已注册安全下拉项, anchor As 已注册界面锚点)
            _registration = registration
            _anchor = anchor
            PluginId = registration.PluginId
            ExtensionId = registration.Extension.Id
            AnchorId = registration.Extension.AnchorId
            ChoiceId = registration.Extension.ChoiceId
            SurfaceId = 获取参数面板状态(anchor.Surface).SurfaceId
        End Sub

        Friend Property Applied As 已应用安全下拉项
        Friend Property IsSelectedValue As Boolean
        Public ReadOnly Property PluginId As String Implements IExtPluginUiChoiceContext.PluginId
        Public ReadOnly Property ExtensionId As String Implements IExtPluginUiChoiceContext.ExtensionId
        Public ReadOnly Property AnchorId As String Implements IExtPluginUiChoiceContext.AnchorId
        Public ReadOnly Property ChoiceId As String Implements IExtPluginUiChoiceContext.ChoiceId
        Public ReadOnly Property SurfaceId As String Implements IExtPluginUiChoiceContext.SurfaceId
        Public ReadOnly Property IsSelected As Boolean Implements IExtPluginUiChoiceContext.IsSelected
            Get
                Return IsSelectedValue
            End Get
        End Property

        Public Property StateJson As String Implements IExtPluginUiChoiceContext.StateJson
            Get
                Return 读取界面状态(_anchor.Surface, PluginId)
            End Get
            Set(value As String)
                写入界面状态(_anchor.Surface, PluginId, value)
            End Set
        End Property

        Public Sub RequestParameterRefresh() Implements IExtPluginUiChoiceContext.RequestParameterRefresh
            在控件线程执行(_anchor.AnchorControl, Sub() _anchor.Surface.请求刷新参数状态())
        End Sub

        Friend Sub 通知状态已还原()
            Dim restore = _registration.Extension.RestoreSelection
            If restore Is Nothing Then Exit Sub
            在控件线程执行(
                _anchor.AnchorControl,
                Sub()
                    If restore.Invoke(Me) Then
                        _anchor.Surface.私有界面_质量.选择质量选项(ChoiceId)
                    ElseIf IsSelectedValue Then
                        _anchor.Surface.私有界面_质量.选择质量选项(_registration.Extension.NativeFallbackChoiceId)
                    End If
                End Sub)
        End Sub
    End Class

    Private NotInheritable Class 已注册安全下拉项
        Public Property PluginId As String
        Public Property Extension As ExtPluginUiChoiceExtension
    End Class

    Private NotInheritable Class 已应用安全下拉项
        Public Property Registration As 已注册安全下拉项
        Public Property Context As 安全下拉项上下文
        Public Property IsSelected As Boolean
        Public ReadOnly EnabledSnapshots As New Dictionary(Of String, Boolean)(StringComparer.OrdinalIgnoreCase)
    End Class
End Module
