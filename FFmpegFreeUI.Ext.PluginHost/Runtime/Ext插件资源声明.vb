Imports FFmpegFreeUI.Ext.PluginSdk

Partial Friend Module Ext插件扩展宿主

    Private Function 获取可用资源() As IReadOnlyCollection(Of String)
        SyncLock 同步锁
            Return ExtFFmpegFreeUIPluginResources.All.
                Concat(参数控件目录.Values.Select(Function(item) item.ResourceId)).
                Distinct(StringComparer.OrdinalIgnoreCase).
                OrderBy(Function(item) item, StringComparer.OrdinalIgnoreCase).
                ToList().
                AsReadOnly()
        End SyncLock
    End Function

    Private Function 注册资源声明(pluginId As String, claim As ExtPluginResourceClaim) As IDisposable
        If claim Is Nothing Then Throw New ArgumentNullException(NameOf(claim))
        If String.IsNullOrWhiteSpace(claim.Id) Then Throw New ArgumentException("资源声明 ID 不能为空")
        If String.IsNullOrWhiteSpace(claim.ResourceId) Then Throw New ArgumentException("资源 ID 不能为空")
        If Not 是已公开资源(claim.ResourceId) Then
            Throw New ArgumentException($"宿主未公开资源 {claim.ResourceId}")
        End If

        Dim registration As New 已注册资源声明 With {.PluginId = pluginId, .Claim = claim}
        SyncLock 同步锁
            If 资源声明列表.Any(
                Function(x) String.Equals(x.PluginId, pluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                            String.Equals(x.Claim.Id, claim.Id, StringComparison.OrdinalIgnoreCase)) Then
                Throw New InvalidOperationException($"插件 {pluginId} 已注册资源声明 {claim.Id}")
            End If

            Dim conflicting = 资源声明列表.FirstOrDefault(
                Function(x) 资源标识冲突(x.Claim.ResourceId, claim.ResourceId) AndAlso
                            Not String.Equals(x.PluginId, pluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                            资源访问冲突(x.Claim.Access, claim.Access))
            If conflicting IsNot Nothing Then
                Throw New InvalidOperationException(
                    $"资源 {claim.ResourceId} 冲突：插件 {pluginId}/{claim.Id} 请求 {claim.Access}，" &
                    $"但插件 {conflicting.PluginId}/{conflicting.Claim.Id} 已声明 {conflicting.Claim.Access}")
            End If
            资源声明列表.Add(registration)
        End SyncLock

        Return New 注销句柄(
            Sub()
                SyncLock 同步锁
                    资源声明列表.Remove(registration)
                End SyncLock
            End Sub)
    End Function

    Private Function 资源访问冲突(existingAccess As ExtPluginResourceAccess, requestedAccess As ExtPluginResourceAccess) As Boolean
        If existingAccess = ExtPluginResourceAccess.Observe OrElse requestedAccess = ExtPluginResourceAccess.Observe Then Return False
        Return existingAccess = ExtPluginResourceAccess.Exclusive OrElse requestedAccess = ExtPluginResourceAccess.Exclusive
    End Function

    Private Function 资源标识冲突(existingResourceId As String, requestedResourceId As String) As Boolean
        If String.Equals(existingResourceId, requestedResourceId, StringComparison.OrdinalIgnoreCase) Then Return True

        ' 原始整段命令行是声明式参数的父资源；独占接管整段命令时应排除参数提供器。
        If String.Equals(existingResourceId, ExtFFmpegFreeUIPluginResources.CommandLine, StringComparison.OrdinalIgnoreCase) AndAlso
           String.Equals(requestedResourceId, ExtFFmpegFreeUIPluginResources.CommandArguments, StringComparison.OrdinalIgnoreCase) Then Return True
        If String.Equals(requestedResourceId, ExtFFmpegFreeUIPluginResources.CommandLine, StringComparison.OrdinalIgnoreCase) AndAlso
           String.Equals(existingResourceId, ExtFFmpegFreeUIPluginResources.CommandArguments, StringComparison.OrdinalIgnoreCase) Then Return True

        ' 整个质量模式控件是选项集合和模式联动行为的父资源；接管父资源时必须排除两类子扩展。
        Dim qualityModeChildren = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            ExtFFmpegFreeUIPluginResources.ParametersVideoQualityModeItems,
            ExtFFmpegFreeUIPluginResources.ParametersVideoQualityModeBehavior
        }
        If String.Equals(existingResourceId, ExtFFmpegFreeUIPluginResources.ParametersVideoQualityModeControl, StringComparison.OrdinalIgnoreCase) Then
            Return qualityModeChildren.Contains(requestedResourceId)
        End If
        If String.Equals(requestedResourceId, ExtFFmpegFreeUIPluginResources.ParametersVideoQualityModeControl, StringComparison.OrdinalIgnoreCase) Then
            Return qualityModeChildren.Contains(existingResourceId)
        End If
        Return False
    End Function

    Private Function 是已公开资源(resourceId As String) As Boolean
        If ExtFFmpegFreeUIPluginResources.All.Contains(resourceId, StringComparer.OrdinalIgnoreCase) Then Return True
        SyncLock 同步锁
            Return 参数控件目录.Values.Any(
                Function(item) String.Equals(item.ResourceId, resourceId, StringComparison.OrdinalIgnoreCase))
        End SyncLock
    End Function

    Private NotInheritable Class 插件资源注册表
        Implements IExtPluginResourceRegistry

        Private ReadOnly _pluginId As String
        Private ReadOnly _track As Action(Of IDisposable)

        Public Sub New(pluginId As String, track As Action(Of IDisposable))
            _pluginId = pluginId
            _track = track
        End Sub

        Public ReadOnly Property AvailableResources As IReadOnlyCollection(Of String) Implements IExtPluginResourceRegistry.AvailableResources
            Get
                Return 获取可用资源()
            End Get
        End Property

        Public Function Claim(resourceClaim As ExtPluginResourceClaim) As IDisposable Implements IExtPluginResourceRegistry.Claim
            Dim registration = 注册资源声明(_pluginId, resourceClaim)
            _track.Invoke(registration)
            Return registration
        End Function
    End Class

    Private NotInheritable Class 已注册资源声明
        Public Property PluginId As String
        Public Property Claim As ExtPluginResourceClaim
    End Class
End Module
