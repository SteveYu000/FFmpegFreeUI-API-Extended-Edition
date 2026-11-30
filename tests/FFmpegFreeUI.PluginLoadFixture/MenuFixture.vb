Imports FFmpegFreeUI.Ext.PluginSdk

Public NotInheritable Class MenuFixture
    Private Shared ReadOnly Registrations As New List(Of IDisposable)

    Friend Shared Sub Register(host As IExtFFmpegFreeUIHost)
        Dim menu = host.ContextMenus
        If menu Is Nothing OrElse menu.AvailableTargets.Count <> 4 Then Throw New InvalidOperationException("Queue menu catalog missing")
        Dim copyTarget = ExtFFmpegFreeUIEncodingQueueMenuTargets.CopyCommandLine
        Registrations.Add(menu.RegisterItem(
            New ExtPluginContextMenuItem("copy-paths", "Fixture before",
                Sub(context) Entry.Events.Add($"menu:{context.ClickedTask?.TaskId}/{String.Join(",", context.SelectedTasks.Select(Function(task) task.TaskId))}/{context.ClickedTask?.Status}")) With {
                .TargetId = copyTarget,
                .Position = ExtPluginRelativePosition.Before,
                .IsVisible = Function(context) context.ClickedTask IsNot Nothing
            }))
        Registrations.Add(menu.RegisterItem(
            New ExtPluginContextMenuItem("after", "Fixture after", Sub(context) Entry.Events.Add("menu:after")) With {.TargetId = copyTarget}))
        Registrations.Add(menu.RegisterItem(
            New ExtPluginContextMenuItem("append", "Fixture append", Sub(context) Entry.Events.Add("menu:append"))))
        Registrations.Add(menu.RegisterItem(
            New ExtPluginContextMenuItem("bad-condition", "Hidden on error", Sub(context) Entry.Events.Add("menu:error")) With {
                .IsVisible = AddressOf FailCondition
            }))
        Registrations.Add(menu.ReplaceItem(copyTarget, New ExtPluginContextMenuReplacement With {
            .Text = "Primary copy",
            .When = Function(context) context.SelectedTasks.Count > 0
        }))
        Registrations.Add(menu.ReplaceItem(ExtFFmpegFreeUIEncodingQueueMenuTargets.ViewTaskParameters,
            New ExtPluginContextMenuReplacement With {.Execute = Sub(context) Entry.Events.Add("menu:replacement")}))
    End Sub

    Private Shared Function FailCondition(context As ExtPluginEncodingQueueMenuContext) As Boolean
        Throw New InvalidOperationException("Fixture visibility error")
    End Function

    Public Shared Function RegisterAlternate(host As IExtFFmpegFreeUIHost) As IDisposable
        Return host.ContextMenus.ReplaceItem(ExtFFmpegFreeUIEncodingQueueMenuTargets.CopyCommandLine,
            New ExtPluginContextMenuReplacement With {.Text = "Alternate copy"})
    End Function

    Public Shared Sub Unregister()
        For Each registration In Registrations
            registration.Dispose()
        Next
        Registrations.Clear()
    End Sub
End Class
