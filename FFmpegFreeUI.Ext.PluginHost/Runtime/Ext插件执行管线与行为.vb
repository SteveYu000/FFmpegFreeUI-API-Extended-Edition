Imports System.Threading
Imports FFmpegFreeUI.Ext.PluginSdk

Partial Friend Module Ext插件扩展宿主

    <ThreadStatic> Private 捕获回调深度 As Integer

    Friend ReadOnly Property 执行捕获处理器中 As Boolean
        Get
            Return 捕获回调深度 > 0
        End Get
    End Property

    Friend Sub 执行同步阶段(stageId As String, context As Ext插件管线上下文_v2)
        If context Is Nothing Then Throw New ArgumentNullException(NameOf(context))
        context.StageId = stageId
        Dim capturing = stageId = ExtFFmpegFreeUIPipelineStages.PresetBeforeCapture OrElse stageId = ExtFFmpegFreeUIPipelineStages.PresetAfterCapture
        For Each registration In 获取阶段处理器(stageId)
            Dim sdkContext = 转换到SDK上下文(context, registration.PluginId)
            Try
                If capturing Then 捕获回调深度 += 1
                Dim pending = registration.Handler.Callback.Invoke(sdkContext, CancellationToken.None)
                If Not pending.IsCompleted Then
                    Throw New InvalidOperationException($"阶段 {stageId} 是同步阶段，处理器不能执行异步等待")
                End If
                pending.GetAwaiter().GetResult()
            Catch ex As Exception
                Throw 包装处理器异常(registration, stageId, ex)
            Finally
                If capturing Then 捕获回调深度 -= 1
            End Try
            应用SDK上下文(sdkContext, context)
        Next
    End Sub

    Friend Async Function 执行异步阶段Async(stageId As String,
                                       context As Ext插件管线上下文_v2,
                                       cancellationToken As CancellationToken) As Task
        If context Is Nothing Then Throw New ArgumentNullException(NameOf(context))
        context.StageId = stageId
        For Each registration In 获取阶段处理器(stageId)
            cancellationToken.ThrowIfCancellationRequested()
            Dim sdkContext = 转换到SDK上下文(context, registration.PluginId)
            Try
                Await registration.Handler.Callback.Invoke(sdkContext, cancellationToken).AsTask().ConfigureAwait(False)
            Catch ex As OperationCanceledException When cancellationToken.IsCancellationRequested
                Throw
            Catch ex As Exception
                Throw 包装处理器异常(registration, stageId, ex)
            End Try
            应用SDK上下文(sdkContext, context)
        Next
    End Function

    Private Function 转换到SDK上下文(source As Ext插件管线上下文_v2, pluginId As String) As ExtPluginPipelineContext
        Dim result As New ExtPluginPipelineContext(
            Sub(progress) source.ReportProgress(progress.Message, progress.Fraction),
            Sub(taskResult) source.ReportResult(
                pluginId,
                taskResult.Key,
                taskResult.Value,
                taskResult.DisplayName,
                taskResult.Unit)) With {
            .StageId = source.StageId,
            .PresetJson = source.PresetJson,
            .InputPath = source.InputPath,
            .OutputPath = source.OutputPath,
            .CommandLine = source.CommandLine,
            .ProcessFileName = source.ProcessFileName,
            .TaskId = source.TaskId,
            .SurfaceId = source.SurfaceId,
            .PhaseName = source.PhaseName,
            .IsPreview = source.IsPreview,
            .ExitCode = source.ExitCode,
            .TaskStatus = 转换任务状态(source.TaskStatus)
        }
        For Each pair In source.Properties
            result.Properties(pair.Key) = pair.Value
        Next
        Return result
    End Function

    Private Sub 应用SDK上下文(source As ExtPluginPipelineContext, target As Ext插件管线上下文_v2)
        target.PresetJson = source.PresetJson
        target.InputPath = source.InputPath
        target.OutputPath = source.OutputPath
        target.CommandLine = source.CommandLine
        target.ProcessFileName = source.ProcessFileName
        target.TaskId = source.TaskId
        target.SurfaceId = source.SurfaceId
        target.PhaseName = source.PhaseName
        target.IsPreview = source.IsPreview
        target.ExitCode = source.ExitCode
        target.Properties.Clear()
        For Each pair In source.Properties
            target.Properties(pair.Key) = pair.Value
        Next
    End Sub

    Private Function 转换任务状态(value As String) As ExtPluginTaskStatus
        Select Case If(value, "").Trim().ToLowerInvariant()
            Case "pending" : Return ExtPluginTaskStatus.Pending
            Case "running" : Return ExtPluginTaskStatus.Running
            Case "paused" : Return ExtPluginTaskStatus.Paused
            Case "succeeded" : Return ExtPluginTaskStatus.Succeeded
            Case "failed" : Return ExtPluginTaskStatus.Failed
            Case "canceled" : Return ExtPluginTaskStatus.Canceled
            Case Else : Return ExtPluginTaskStatus.Unknown
        End Select
    End Function

    Friend Sub 执行行为点(behaviorId As String,
                      context As Ext插件行为上下文_v2,
                      nativeAction As Action(Of Ext插件行为上下文_v2))
        If context Is Nothing Then Throw New ArgumentNullException(NameOf(context))
        context.BehaviorId = behaviorId
        Dim handlers = 获取行为处理器(behaviorId)

        For Each registration In handlers.Where(Function(x) x.Handler.Phase = ExtPluginBehaviorPhase.BeforeNative)
            执行行为处理器(registration, context)
        Next

        Dim replacement = handlers.SingleOrDefault(Function(x) x.Handler.Phase = ExtPluginBehaviorPhase.ReplaceNative)
        If replacement Is Nothing Then
            nativeAction?.Invoke(context)
        Else
            执行行为处理器(replacement, context)
        End If

        For Each registration In handlers.Where(Function(x) x.Handler.Phase = ExtPluginBehaviorPhase.AfterNative)
            执行行为处理器(registration, context)
        Next
    End Sub

    Private Sub 执行行为处理器(registration As 已注册行为处理器, context As Ext插件行为上下文_v2)
        Dim sdkContext As New ExtPluginBehaviorContext With {
            .BehaviorId = context.BehaviorId,
            .SurfaceId = context.SurfaceId
        }
        For Each pair In context.Properties
            sdkContext.Properties(pair.Key) = pair.Value
        Next

        Try
            registration.Handler.Callback.Invoke(sdkContext)
        Catch ex As Exception
            Throw New InvalidOperationException(
                $"插件 {registration.PluginId} 的行为处理器 {registration.Handler.Id} 在 {context.BehaviorId} 失败：{ex.Message}",
                ex)
        End Try

        context.SurfaceId = sdkContext.SurfaceId
        context.Properties.Clear()
        For Each pair In sdkContext.Properties
            context.Properties(pair.Key) = If(pair.Value, "")
        Next
    End Sub

    Private Function 注册处理器(pluginId As String, handler As ExtPluginPipelineHandler) As IDisposable
        If handler Is Nothing Then Throw New ArgumentNullException(NameOf(handler))
        If String.IsNullOrWhiteSpace(handler.Id) Then Throw New ArgumentException("处理器 ID 不能为空")
        If String.IsNullOrWhiteSpace(handler.StageId) Then Throw New ArgumentException("处理阶段 ID 不能为空")
        If handler.Callback Is Nothing Then Throw New ArgumentException("处理器回调不能为空")
        If Not ExtFFmpegFreeUIPipelineStages.All.Contains(handler.StageId, StringComparer.OrdinalIgnoreCase) Then
            Throw New ArgumentException($"FFmpegFreeUI 不支持处理阶段 {handler.StageId}")
        End If

        Dim resourceRegistration As IDisposable = Nothing
        Dim handlerResourceId = If(String.IsNullOrWhiteSpace(handler.ResourceId),
                                   推断处理阶段资源ID(handler.StageId),
                                   handler.ResourceId.Trim())
        If handlerResourceId <> "" Then
            resourceRegistration = 注册资源声明(pluginId,
                New ExtPluginResourceClaim("pipeline:" & handler.Id, handlerResourceId, handler.ResourceAccess) With {
                    .Purpose = $"处理阶段 {handler.StageId}"
                })
        End If

        Try
            Dim registration As New 已注册处理器 With {.PluginId = pluginId, .Handler = handler}
            SyncLock 同步锁
                If 处理器列表.Any(Function(x) String.Equals(x.PluginId, pluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                                               String.Equals(x.Handler.Id, handler.Id, StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidOperationException($"插件 {pluginId} 已注册处理器 {handler.Id}")
                End If
                处理器列表.Add(registration)
            End SyncLock
            Return New 注销句柄(
                Sub()
                    SyncLock 同步锁
                        处理器列表.Remove(registration)
                    End SyncLock
                    resourceRegistration?.Dispose()
                End Sub)
        Catch
            resourceRegistration?.Dispose()
            Throw
        End Try
    End Function

    Private Function 推断处理阶段资源ID(stageId As String) As String
        Select Case stageId
            Case ExtFFmpegFreeUIPipelineStages.PresetBeforeCapture,
                 ExtFFmpegFreeUIPipelineStages.PresetAfterCapture,
                 ExtFFmpegFreeUIPipelineStages.PresetBeforeApply,
                 ExtFFmpegFreeUIPipelineStages.PresetAfterApply,
                 ExtFFmpegFreeUIPipelineStages.QueueBeforeAdd,
                 ExtFFmpegFreeUIPipelineStages.TaskBeforePrepare,
                 ExtFFmpegFreeUIPipelineStages.TaskAfterPrepare
                Return ExtFFmpegFreeUIPluginResources.PresetDocument
            Case ExtFFmpegFreeUIPipelineStages.CommandBeforeBuild,
                 ExtFFmpegFreeUIPipelineStages.CommandAfterBuild
                Return ExtFFmpegFreeUIPluginResources.CommandLine
            Case ExtFFmpegFreeUIPipelineStages.TaskAfterComplete,
                 ExtFFmpegFreeUIPipelineStages.TaskAfterFailed,
                 ExtFFmpegFreeUIPipelineStages.TaskAfterFinish
                Return ExtFFmpegFreeUIPluginResources.TaskAfterProcessing
            Case Else
                Return ""
        End Select
    End Function

    Private Function 注册行为处理器(pluginId As String, handler As ExtPluginBehaviorHandler) As IDisposable
        If handler Is Nothing Then Throw New ArgumentNullException(NameOf(handler))
        If String.IsNullOrWhiteSpace(handler.Id) Then Throw New ArgumentException("行为处理器 ID 不能为空")
        If String.IsNullOrWhiteSpace(handler.BehaviorId) Then Throw New ArgumentException("行为点 ID 不能为空")
        If handler.Callback Is Nothing Then Throw New ArgumentException("行为处理器回调不能为空")
        If Not ExtFFmpegFreeUIBehaviors.All.Contains(handler.BehaviorId, StringComparer.OrdinalIgnoreCase) Then
            Throw New ArgumentException($"宿主未公开行为点 {handler.BehaviorId}")
        End If

        Dim access = If(handler.Phase = ExtPluginBehaviorPhase.ReplaceNative,
                        ExtPluginResourceAccess.Exclusive,
                        ExtPluginResourceAccess.OrderedTransform)
        Dim resourceRegistration = 注册资源声明(
            pluginId,
            New ExtPluginResourceClaim(
                "behavior:" & handler.Id,
                行为点资源ID(handler.BehaviorId),
                access) With {
                .Purpose = If(handler.Phase = ExtPluginBehaviorPhase.ReplaceNative,
                              $"替换原生行为 {handler.BehaviorId}",
                              $"在原生行为 {handler.BehaviorId} 的 {handler.Phase} 阶段变换上下文")
            })

        Try
            Dim registration As New 已注册行为处理器 With {.PluginId = pluginId, .Handler = handler}
            SyncLock 同步锁
                If 行为处理器列表.Any(
                    Function(x) String.Equals(x.PluginId, pluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                                String.Equals(x.Handler.Id, handler.Id, StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidOperationException($"插件 {pluginId} 已注册行为处理器 {handler.Id}")
                End If
                If handler.Phase = ExtPluginBehaviorPhase.ReplaceNative AndAlso
                   行为处理器列表.Any(
                       Function(x) String.Equals(x.Handler.BehaviorId, handler.BehaviorId, StringComparison.OrdinalIgnoreCase) AndAlso
                                   x.Handler.Phase = ExtPluginBehaviorPhase.ReplaceNative) Then
                    Throw New InvalidOperationException($"行为点 {handler.BehaviorId} 已有替换处理器")
                End If
                行为处理器列表.Add(registration)
            End SyncLock
            Return New 注销句柄(
                Sub()
                    SyncLock 同步锁
                        行为处理器列表.Remove(registration)
                    End SyncLock
                    resourceRegistration?.Dispose()
                End Sub)
        Catch
            resourceRegistration?.Dispose()
            Throw
        End Try
    End Function

    Private Function 获取行为处理器(behaviorId As String) As List(Of 已注册行为处理器)
        SyncLock 同步锁
            Return 行为处理器列表.
                Where(Function(x) String.Equals(x.Handler.BehaviorId, behaviorId, StringComparison.OrdinalIgnoreCase)).
                OrderBy(Function(x) x.Handler.Phase).
                ThenBy(Function(x) 插件管理.获取插件处理顺序(x.PluginId)).
                ThenBy(Function(x) x.Handler.Order).
                ThenBy(Function(x) x.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(x) x.Handler.Id, StringComparer.OrdinalIgnoreCase).
                ToList()
        End SyncLock
    End Function

    Private Function 行为点资源ID(behaviorId As String) As String
        Select Case behaviorId
            Case ExtFFmpegFreeUIBehaviors.ParametersVideoQualityModeChanged
                Return ExtFFmpegFreeUIPluginResources.ParametersVideoQualityModeBehavior
            Case Else
                Throw New ArgumentException($"行为点 {behaviorId} 没有对应的冲突资源")
        End Select
    End Function

    Private Function 获取阶段处理器(stageId As String) As List(Of 已注册处理器)
        SyncLock 同步锁
            Return 处理器列表.
                Where(Function(x) String.Equals(x.Handler.StageId, stageId, StringComparison.OrdinalIgnoreCase)).
                OrderBy(Function(x) 插件管理.获取插件处理顺序(x.PluginId)).
                ThenBy(Function(x) x.Handler.Order).
                ThenBy(Function(x) x.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(x) x.Handler.Id, StringComparer.OrdinalIgnoreCase).
                ToList()
        End SyncLock
    End Function

    Private Function 包装处理器异常(registration As 已注册处理器, stageId As String, ex As Exception) As Exception
        Dim actual = If(TypeOf ex Is Reflection.TargetInvocationException AndAlso ex.InnerException IsNot Nothing, ex.InnerException, ex)
        Return New InvalidOperationException(
            $"插件 {registration.PluginId} 的处理器 {registration.Handler.Id} 在阶段 {stageId} 失败：{actual.Message}",
            actual)
    End Function

    Private NotInheritable Class 插件行为注册表
        Implements IExtPluginBehaviorRegistry

        Private ReadOnly _pluginId As String
        Private ReadOnly _track As Action(Of IDisposable)

        Public Sub New(pluginId As String, track As Action(Of IDisposable))
            _pluginId = pluginId
            _track = track
        End Sub

        Public ReadOnly Property AvailableBehaviors As IReadOnlyCollection(Of String) Implements IExtPluginBehaviorRegistry.AvailableBehaviors
            Get
                Return ExtFFmpegFreeUIBehaviors.All
            End Get
        End Property

        Public Function Register(handler As ExtPluginBehaviorHandler) As IDisposable Implements IExtPluginBehaviorRegistry.Register
            Dim registration = 注册行为处理器(_pluginId, handler)
            _track.Invoke(registration)
            Return registration
        End Function
    End Class

    Private NotInheritable Class 插件处理注册表
        Implements IExtPluginPipelineRegistry

        Private ReadOnly _pluginId As String
        Private ReadOnly _track As Action(Of IDisposable)

        Public Sub New(pluginId As String, track As Action(Of IDisposable))
            _pluginId = pluginId
            _track = track
        End Sub

        Public ReadOnly Property AvailableStages As IReadOnlyCollection(Of String) Implements IExtPluginPipelineRegistry.AvailableStages
            Get
                Return ExtFFmpegFreeUIPipelineStages.All
            End Get
        End Property

        Public Function Register(handler As ExtPluginPipelineHandler) As IDisposable Implements IExtPluginPipelineRegistry.Register
            Dim registration = 注册处理器(_pluginId, handler)
            _track.Invoke(registration)
            Return registration
        End Function
    End Class

    Private NotInheritable Class 已注册处理器
        Public Property PluginId As String
        Public Property Handler As ExtPluginPipelineHandler
    End Class

    Private NotInheritable Class 已注册行为处理器
        Public Property PluginId As String
        Public Property Handler As ExtPluginBehaviorHandler
    End Class
End Module
