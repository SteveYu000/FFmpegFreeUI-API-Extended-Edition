Option Strict On

Imports System.Diagnostics
Imports System.Threading
Imports FFmpegFreeUI.Ext.PluginSdk

Friend Module Ext编码队列右键菜单宿主_v2
    Private ReadOnly 注册锁 As New Object
    Private ReadOnly 注册列表 As New List(Of 菜单注册)

    Friend Function 解析菜单项(selectedTasks As Ext插件编码队列菜单任务_v2(),
                               clickedTask As Ext插件编码队列菜单任务_v2) As List(Of Ext插件编码队列菜单项_v2)
        Dim registrations As 菜单注册()
        SyncLock 注册锁
            If 注册列表.Count = 0 Then Return Nothing
            registrations = 注册列表.ToArray()
        End SyncLock

        Dim context As New ExtPluginEncodingQueueMenuContext(
            If(clickedTask Is Nothing, Nothing, 创建任务快照(clickedTask)),
            Array.AsReadOnly(selectedTasks.Select(AddressOf 创建任务快照).ToArray()))
        Dim result As New List(Of Ext插件编码队列菜单项_v2)
        Dim replaced As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim ordered = registrations.Select(Function(value) (Registration:=value, Key:=插件管理.获取插件排序键(value.PluginId))).
            OrderBy(Function(value) value.Key.Order).
            ThenBy(Function(value) value.Key.FileName, StringComparer.OrdinalIgnoreCase)
        For Each item In ordered
            Dim entry = item.Registration
            If entry.Disposed Then Continue For
            If entry.Replacement IsNot Nothing AndAlso replaced.Contains(entry.TargetId) Then Continue For
            Try
                Dim condition = If(entry.Item?.IsVisible, entry.Replacement?.When)
                If condition IsNot Nothing AndAlso Not condition.Invoke(context) Then Continue For
                If entry.Disposed Then Continue For
                Dim execute = If(entry.Item?.Execute, entry.Replacement?.Execute)
                result.Add(New Ext插件编码队列菜单项_v2 With {
                    .TargetId = entry.TargetId,
                    .Position = entry.Position,
                    .Text = If(entry.Item?.Text, entry.Replacement?.Text),
                    .Execute = If(execute Is Nothing, Nothing, Sub() 执行菜单操作(entry, execute, context))
                })
                If entry.Replacement IsNot Nothing Then replaced.Add(entry.TargetId)
            Catch ex As Exception
                Trace.TraceWarning($"[FFmpegFreeUI Ext Plugin] {entry.PluginId} 的右键菜单条件执行失败：{ex}")
            End Try
        Next
        Return result
    End Function

    Private Sub 执行菜单操作(entry As 菜单注册,
                           execute As Action(Of ExtPluginEncodingQueueMenuContext),
                           context As ExtPluginEncodingQueueMenuContext)
        If entry.Disposed Then Return
        Try
            execute.Invoke(context)
        Catch ex As Exception
            Trace.TraceError($"[FFmpegFreeUI Ext Plugin] {entry.PluginId} 的右键菜单操作执行失败：{ex}")
        End Try
    End Sub

    Private Function 创建任务快照(task As Ext插件编码队列菜单任务_v2) As ExtPluginEncodingQueueMenuTask
        Return New ExtPluginEncodingQueueMenuTask(task.TaskId, task.DisplayName, task.InputPath, task.OutputPath, task.Status)
    End Function

    Private Function 规范目标(targetId As String) As String
        Dim normalized = If(targetId, "").Trim()
        Dim known = ExtFFmpegFreeUIEncodingQueueMenuTargets.All.FirstOrDefault(
            Function(id) String.Equals(id, normalized, StringComparison.OrdinalIgnoreCase))
        If known Is Nothing Then Throw New ArgumentException($"未知编码队列菜单项 {targetId}", NameOf(targetId))
        Return known
    End Function

    Friend NotInheritable Class 注册表
        Implements IExtPluginContextMenuRegistry

        Private ReadOnly 插件标识 As String
        Private ReadOnly 跟踪 As Action(Of IDisposable)

        Public Sub New(pluginId As String, track As Action(Of IDisposable))
            插件标识 = pluginId
            跟踪 = track
        End Sub

        Public ReadOnly Property AvailableTargets As IReadOnlyCollection(Of String) Implements IExtPluginContextMenuRegistry.AvailableTargets
            Get
                Return ExtFFmpegFreeUIEncodingQueueMenuTargets.All
            End Get
        End Property

        Public Function RegisterItem(item As ExtPluginContextMenuItem) As IDisposable Implements IExtPluginContextMenuRegistry.RegisterItem
            ArgumentNullException.ThrowIfNull(item)
            ArgumentException.ThrowIfNullOrWhiteSpace(item.Id)
            ArgumentException.ThrowIfNullOrWhiteSpace(item.Text)
            ArgumentNullException.ThrowIfNull(item.Execute)
            If Not [Enum].IsDefined(item.Position) Then Throw New ArgumentOutOfRangeException(NameOf(item.Position))
            Dim target = If(String.IsNullOrWhiteSpace(item.TargetId), "", 规范目标(item.TargetId))
            Dim position = If(target = "", Ext插件编码队列菜单位置_v2.末尾,
                              If(item.Position = ExtPluginRelativePosition.Before,
                                 Ext插件编码队列菜单位置_v2.上方, Ext插件编码队列菜单位置_v2.下方))
            Return 注册(New 菜单注册(插件标识, item.Id.Trim(), target, position, item, Nothing))
        End Function

        Public Function ReplaceItem(targetId As String, replacement As ExtPluginContextMenuReplacement) As IDisposable Implements IExtPluginContextMenuRegistry.ReplaceItem
            ArgumentNullException.ThrowIfNull(replacement)
            If replacement.Text IsNot Nothing Then ArgumentException.ThrowIfNullOrWhiteSpace(replacement.Text)
            If replacement.Text Is Nothing AndAlso replacement.Execute Is Nothing Then
                Throw New ArgumentException("必须指定替换文字或操作", NameOf(replacement))
            End If
            Dim target = 规范目标(targetId)
            Return 注册(New 菜单注册(插件标识, target, target, Ext插件编码队列菜单位置_v2.替换, Nothing, replacement))
        End Function

        Private Function 注册(entry As 菜单注册) As IDisposable
            SyncLock 注册锁
                If 注册列表.Any(Function(value) Not value.Disposed AndAlso
                    String.Equals(value.PluginId, entry.PluginId, StringComparison.OrdinalIgnoreCase) AndAlso
                    String.Equals(value.Id, entry.Id, StringComparison.OrdinalIgnoreCase) AndAlso
                    (value.Replacement Is Nothing) = (entry.Replacement Is Nothing)) Then
                    Throw New InvalidOperationException($"插件 {entry.PluginId} 已注册右键菜单项 {entry.Id}")
                End If
                注册列表.Add(entry)
            End SyncLock
            跟踪.Invoke(entry)
            Return entry
        End Function
    End Class

    Private NotInheritable Class 菜单注册
        Implements IDisposable

        Public ReadOnly PluginId As String
        Public ReadOnly Id As String
        Public ReadOnly TargetId As String
        Public ReadOnly Position As Ext插件编码队列菜单位置_v2
        Public ReadOnly Item As ExtPluginContextMenuItem
        Public ReadOnly Replacement As ExtPluginContextMenuReplacement
        Private 已注销 As Integer

        Public Sub New(pluginId As String, id As String, targetId As String, position As Ext插件编码队列菜单位置_v2,
                       item As ExtPluginContextMenuItem, replacement As ExtPluginContextMenuReplacement)
            Me.PluginId = pluginId
            Me.Id = id
            Me.TargetId = targetId
            Me.Position = position
            Me.Item = item
            Me.Replacement = replacement
        End Sub

        Public ReadOnly Property Disposed As Boolean
            Get
                Return Volatile.Read(已注销) <> 0
            End Get
        End Property

        Public Sub Dispose() Implements IDisposable.Dispose
            If Interlocked.Exchange(已注销, 1) <> 0 Then Return
            SyncLock 注册锁
                注册列表.Remove(Me)
            End SyncLock
        End Sub
    End Class
End Module
