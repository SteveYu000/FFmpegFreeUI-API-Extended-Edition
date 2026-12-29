Imports System.Diagnostics
Imports System.Text.Json
Imports FFmpegFreeUI.Ext.PluginSdk

Partial Friend Module Ext插件扩展宿主

    Friend Function 解析插件命令参数(source As Ext插件命令解析上下文_v2) As List(Of Ext插件命令参数_v2)
        If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))
        Dim result As New List(Of Ext插件命令参数_v2)
        For Each registration In 获取命令参数提供器()
            Dim context = 创建插件命令上下文(source, registration.PluginId)
            Try
                registration.Provider.Callback.Invoke(context)
            Catch ex As Exception
                Throw New InvalidOperationException(
                    $"插件 {registration.PluginId} 的参数提供器 {registration.Provider.Id} 解析失败：{ex.Message}",
                    ex)
            End Try

            For Each argument In context.Arguments.
                Where(Function(item) item IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(item.Text)).
                OrderBy(Function(item) item.Order)
                result.Add(New Ext插件命令参数_v2 With {
                    .PluginId = registration.PluginId,
                    .ProviderId = registration.Provider.Id,
                    .Position = 转换命令参数位置(argument.Position),
                    .Text = argument.Text.Trim(),
                    .Order = argument.Order,
                    .Description = If(argument.Description, "").Trim()
                })
            Next
        Next
        Return result
    End Function

    Friend Function 解析插件命令步骤(source As Ext插件命令解析上下文_v2) As List(Of Ext插件命令步骤_v2)
        If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))
        Dim result As New List(Of Ext插件命令步骤_v2)
        For Each registration In 获取命令步骤提供器()
            Dim context = 创建插件命令上下文(source, registration.PluginId)
            Try
                registration.Provider.Callback.Invoke(context)
            Catch ex As Exception
                Throw New InvalidOperationException(
                    $"插件 {registration.PluginId} 的命令步骤提供器 {registration.Provider.Id} 解析失败：{ex.Message}",
                    ex)
            End Try

            Dim duplicateIds = context.Steps.
                Where(Function(item) item IsNot Nothing).
                GroupBy(Function(item) If(item.Id, "").Trim(), StringComparer.OrdinalIgnoreCase).
                FirstOrDefault(Function(group) group.Key = "" OrElse group.Count() > 1)
            If duplicateIds IsNot Nothing Then
                Throw New InvalidOperationException(
                    $"插件 {registration.PluginId} 的命令步骤提供器 {registration.Provider.Id} 包含空或重复的步骤 ID")
            End If

            For Each stepItem In context.Steps.
                Where(Function(item) item IsNot Nothing AndAlso (Not source.IsPreview OrElse item.IncludeInPreview)).
                OrderBy(Function(item) item.Order)
                If String.IsNullOrWhiteSpace(stepItem.ProcessFileName) Then
                    Throw New InvalidOperationException(
                        $"插件 {registration.PluginId} 的命令步骤 {stepItem.Id} 没有指定 ProcessFileName")
                End If
                result.Add(New Ext插件命令步骤_v2 With {
                    .PluginId = registration.PluginId,
                    .ProviderId = registration.Provider.Id,
                    .StepId = stepItem.Id.Trim(),
                    .DisplayName = If(String.IsNullOrWhiteSpace(stepItem.DisplayName), stepItem.Id.Trim(), stepItem.DisplayName.Trim()),
                    .ProcessFileName = stepItem.ProcessFileName.Trim(),
                    .Arguments = If(stepItem.Arguments, "").Trim(),
                    .WorkingDirectory = If(stepItem.WorkingDirectory, "").Trim(),
                    .Placement = If(stepItem.Placement = ExtPluginCommandStepPlacement.BeforeNative,
                                    Ext插件命令步骤位置_v2.原生步骤之前,
                                    Ext插件命令步骤位置_v2.原生步骤之后),
                    .Order = stepItem.Order,
                    .ParseFFmpegProgress = stepItem.ParseFFmpegProgress
                })
            Next
        Next
        Return result
    End Function

    Friend Function 解析插件预设总览行(source As Ext插件预设总览上下文_v2) As List(Of Ext插件预设总览行_v2)
        If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))
        Dim result As New List(Of Ext插件预设总览行_v2)
        For Each registration In 获取预设总览行提供器()
            Dim context As New ExtPluginPresetOverviewContext(
                registration.PluginId,
                If(source.PresetJson, ""),
                读取插件状态(source.PresetJson, registration.PluginId))
            Try
                registration.Provider.Callback.Invoke(context)
            Catch ex As Exception
                Debug.WriteLine(
                    $"[FFmpegFreeUI Ext Plugin] 插件 {registration.PluginId} 的预设总览提供器 " &
                    $"{registration.Provider.Id} 生成失败：{ex}")
                result.Add(New Ext插件预设总览行_v2 With {
                    .PluginId = registration.PluginId,
                    .ProviderId = registration.Provider.Id,
                    .Text = 规范化预设总览行文本($"插件 {registration.PluginId} 的预设总览生成失败：{ex.Message}"),
                    .Order = Integer.MaxValue,
                    .Level = Ext插件预设总览行级别_v2.错误
                })
                Continue For
            End Try

            For Each row In context.Rows.
                Where(Function(item) item IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(item.Text)).
                OrderBy(Function(item) item.Order)
                result.Add(New Ext插件预设总览行_v2 With {
                    .PluginId = registration.PluginId,
                    .ProviderId = registration.Provider.Id,
                    .Text = 规范化预设总览行文本(row.Text),
                    .Order = row.Order,
                    .Level = 转换预设总览行级别(row.Level)
                })
            Next
        Next
        Return result
    End Function

    Private Function 创建插件命令上下文(source As Ext插件命令解析上下文_v2,
                                  pluginId As String) As ExtPluginCommandContext
        Dim result As New ExtPluginCommandContext With {
            .PluginId = pluginId,
            .PresetJson = If(source.PresetJson, ""),
            .PluginStateJson = 读取插件状态(source.PresetJson, pluginId),
            .InputPath = If(source.InputPath, ""),
            .OutputPath = If(source.OutputPath, ""),
            .TaskId = If(source.TaskId, ""),
            .PhaseName = If(source.PhaseName, ""),
            .IsPreview = source.IsPreview
        }
        For Each pair In source.Properties
            result.Properties(pair.Key) = pair.Value
        Next
        Return result
    End Function

    Private Function 读取插件状态(presetJson As String, pluginId As String) As String
        If String.IsNullOrWhiteSpace(presetJson) OrElse String.IsNullOrWhiteSpace(pluginId) Then Return "{}"
        Try
            Using document = JsonDocument.Parse(presetJson)
                Dim extensionData As JsonElement
                If Not document.RootElement.TryGetProperty("插件扩展数据", extensionData) OrElse
                   extensionData.ValueKind <> JsonValueKind.Object Then Return "{}"
                For Each propertyItem In extensionData.EnumerateObject()
                    If Not String.Equals(propertyItem.Name, pluginId, StringComparison.OrdinalIgnoreCase) Then Continue For
                    If propertyItem.Value.ValueKind = JsonValueKind.String Then
                        Return 规范化状态Json(propertyItem.Value.GetString())
                    End If
                    Return 规范化状态Json(propertyItem.Value.GetRawText())
                Next
            End Using
        Catch ex As JsonException
            Return "{}"
        End Try
        Return "{}"
    End Function

    Private Function 转换预设总览行级别(level As ExtPluginPresetOverviewRowLevel) As Ext插件预设总览行级别_v2
        Select Case level
            Case ExtPluginPresetOverviewRowLevel.Warning
                Return Ext插件预设总览行级别_v2.警告
            Case ExtPluginPresetOverviewRowLevel.Error
                Return Ext插件预设总览行级别_v2.错误
            Case Else
                Return Ext插件预设总览行级别_v2.普通
        End Select
    End Function

    Private Function 规范化预设总览行文本(value As String) As String
        Return If(value, "").
            Replace(vbCrLf, " ").
            Replace(vbCr, " ").
            Replace(vbLf, " ").
            Trim()
    End Function

    Private Function 转换命令参数位置(position As ExtPluginCommandArgumentPosition) As Ext插件命令参数位置_v2
        Select Case position
            Case ExtPluginCommandArgumentPosition.Global : Return Ext插件命令参数位置_v2.全局
            Case ExtPluginCommandArgumentPosition.BeforeInput : Return Ext插件命令参数位置_v2.输入之前
            Case ExtPluginCommandArgumentPosition.AfterInput : Return Ext插件命令参数位置_v2.输入之后
            Case ExtPluginCommandArgumentPosition.BeforeOutput : Return Ext插件命令参数位置_v2.输出之前
            Case ExtPluginCommandArgumentPosition.AfterOutput : Return Ext插件命令参数位置_v2.输出之后
            Case Else : Throw New ArgumentOutOfRangeException(NameOf(position), position, "未知的插件命令参数位置")
        End Select
    End Function

    Private Function 注册命令参数提供器(pluginId As String,
                                  provider As ExtPluginCommandParameterProvider) As IDisposable
        If provider Is Nothing Then Throw New ArgumentNullException(NameOf(provider))
        If String.IsNullOrWhiteSpace(provider.Id) Then Throw New ArgumentException("命令参数提供器 ID 不能为空")
        If provider.Callback Is Nothing Then Throw New ArgumentException("命令参数提供器回调不能为空")
        Dim resourceRegistration = 注册资源声明(
            pluginId,
            New ExtPluginResourceClaim(
                "command-parameters:" & provider.Id,
                ExtFFmpegFreeUIPluginResources.CommandArguments,
                ExtPluginResourceAccess.OrderedTransform) With {
                .Purpose = "向 FFmpeg 命令的稳定位置贡献参数"
            })

        Try
            Dim registration As New 已注册命令参数提供器 With {.PluginId = pluginId, .Provider = provider}
            SyncLock 同步锁
                If 命令参数提供器列表.Any(
                    Function(item) String.Equals(item.PluginId, pluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                                   String.Equals(item.Provider.Id, provider.Id, StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidOperationException($"插件 {pluginId} 已注册命令参数提供器 {provider.Id}")
                End If
                命令参数提供器列表.Add(registration)
            End SyncLock
            Return New 注销句柄(
                Sub()
                    SyncLock 同步锁
                        命令参数提供器列表.Remove(registration)
                    End SyncLock
                    resourceRegistration.Dispose()
                End Sub)
        Catch
            resourceRegistration.Dispose()
            Throw
        End Try
    End Function

    Private Function 注册命令步骤提供器(pluginId As String,
                                  provider As ExtPluginCommandStepProvider) As IDisposable
        If provider Is Nothing Then Throw New ArgumentNullException(NameOf(provider))
        If String.IsNullOrWhiteSpace(provider.Id) Then Throw New ArgumentException("命令步骤提供器 ID 不能为空")
        If provider.Callback Is Nothing Then Throw New ArgumentException("命令步骤提供器回调不能为空")
        Dim resourceRegistration = 注册资源声明(
            pluginId,
            New ExtPluginResourceClaim(
                "command-steps:" & provider.Id,
                ExtFFmpegFreeUIPluginResources.CommandPlan,
                ExtPluginResourceAccess.OrderedTransform) With {
                .Purpose = "向任务命令计划贡献可预览的外部进程步骤"
            })

        Try
            Dim registration As New 已注册命令步骤提供器 With {.PluginId = pluginId, .Provider = provider}
            SyncLock 同步锁
                If 命令步骤提供器列表.Any(
                    Function(item) String.Equals(item.PluginId, pluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                                   String.Equals(item.Provider.Id, provider.Id, StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidOperationException($"插件 {pluginId} 已注册命令步骤提供器 {provider.Id}")
                End If
                命令步骤提供器列表.Add(registration)
            End SyncLock
            Return New 注销句柄(
                Sub()
                    SyncLock 同步锁
                        命令步骤提供器列表.Remove(registration)
                    End SyncLock
                    resourceRegistration.Dispose()
                End Sub)
        Catch
            resourceRegistration.Dispose()
            Throw
        End Try
    End Function

    Private Function 注册预设总览行提供器(pluginId As String,
                                    provider As ExtPluginPresetOverviewRowProvider) As IDisposable
        If provider Is Nothing Then Throw New ArgumentNullException(NameOf(provider))
        If String.IsNullOrWhiteSpace(provider.Id) Then Throw New ArgumentException("预设总览行提供器 ID 不能为空")
        If provider.Callback Is Nothing Then Throw New ArgumentException("预设总览行提供器回调不能为空")
        provider.Id = provider.Id.Trim()

        Dim registration As New 已注册预设总览行提供器 With {
            .PluginId = pluginId,
            .Provider = provider
        }
        SyncLock 同步锁
            If 预设总览行提供器列表.Any(
                Function(item) String.Equals(item.PluginId, pluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                               String.Equals(item.Provider.Id, provider.Id, StringComparison.OrdinalIgnoreCase)) Then
                Throw New InvalidOperationException($"插件 {pluginId} 已注册预设总览行提供器 {provider.Id}")
            End If
            预设总览行提供器列表.Add(registration)
        End SyncLock

        Return New 注销句柄(
            Sub()
                SyncLock 同步锁
                    预设总览行提供器列表.Remove(registration)
                End SyncLock
            End Sub)
    End Function

    Private Function 获取命令参数提供器() As List(Of 已注册命令参数提供器)
        SyncLock 同步锁
            Return 命令参数提供器列表.
                OrderBy(Function(item) 插件管理.获取插件处理顺序(item.PluginId)).
                ThenBy(Function(item) item.Provider.Order).
                ThenBy(Function(item) item.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(item) item.Provider.Id, StringComparer.OrdinalIgnoreCase).
                ToList()
        End SyncLock
    End Function

    Private Function 获取命令步骤提供器() As List(Of 已注册命令步骤提供器)
        SyncLock 同步锁
            Return 命令步骤提供器列表.
                OrderBy(Function(item) 插件管理.获取插件处理顺序(item.PluginId)).
                ThenBy(Function(item) item.Provider.Order).
                ThenBy(Function(item) item.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(item) item.Provider.Id, StringComparer.OrdinalIgnoreCase).
                ToList()
        End SyncLock
    End Function

    Private Function 获取预设总览行提供器() As List(Of 已注册预设总览行提供器)
        SyncLock 同步锁
            Return 预设总览行提供器列表.
                OrderBy(Function(item) 插件管理.获取插件处理顺序(item.PluginId)).
                ThenBy(Function(item) item.Provider.Order).
                ThenBy(Function(item) item.PluginId, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(item) item.Provider.Id, StringComparer.OrdinalIgnoreCase).
                ToList()
        End SyncLock
    End Function

    Private NotInheritable Class 插件预设总览注册表
        Implements IExtPluginPresetOverviewRegistry

        Private ReadOnly _pluginId As String
        Private ReadOnly _track As Action(Of IDisposable)

        Public Sub New(pluginId As String, track As Action(Of IDisposable))
            _pluginId = pluginId
            _track = track
        End Sub

        Public Function RegisterRowProvider(provider As ExtPluginPresetOverviewRowProvider) As IDisposable Implements IExtPluginPresetOverviewRegistry.RegisterRowProvider
            Dim registration = 注册预设总览行提供器(_pluginId, provider)
            _track.Invoke(registration)
            Return registration
        End Function
    End Class

    Private NotInheritable Class 插件命令注册表
        Implements IExtPluginCommandRegistry

        Private ReadOnly _pluginId As String
        Private ReadOnly _track As Action(Of IDisposable)

        Public Sub New(pluginId As String, track As Action(Of IDisposable))
            _pluginId = pluginId
            _track = track
        End Sub

        Public Function RegisterParameterProvider(provider As ExtPluginCommandParameterProvider) As IDisposable Implements IExtPluginCommandRegistry.RegisterParameterProvider
            Dim registration = 注册命令参数提供器(_pluginId, provider)
            _track.Invoke(registration)
            Return registration
        End Function

        Public Function RegisterStepProvider(provider As ExtPluginCommandStepProvider) As IDisposable Implements IExtPluginCommandRegistry.RegisterStepProvider
            Dim registration = 注册命令步骤提供器(_pluginId, provider)
            _track.Invoke(registration)
            Return registration
        End Function
    End Class

    Private NotInheritable Class 已注册命令参数提供器
        Public Property PluginId As String
        Public Property Provider As ExtPluginCommandParameterProvider
    End Class

    Private NotInheritable Class 已注册命令步骤提供器
        Public Property PluginId As String
        Public Property Provider As ExtPluginCommandStepProvider
    End Class

    Private NotInheritable Class 已注册预设总览行提供器
        Public Property PluginId As String
        Public Property Provider As ExtPluginPresetOverviewRowProvider
    End Class
End Module
