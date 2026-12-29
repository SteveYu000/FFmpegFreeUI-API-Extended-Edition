Imports System.Diagnostics
Imports System.Drawing
Imports System.Reflection
Imports System.Runtime.CompilerServices
Imports System.Text.Json
Imports System.Threading
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

''' <summary>
''' FFmpegFreeUI Ext 插件 API v2 的内部宿主。公开给插件的对象均由插件 ID 限定作用域，插件不能冒充其他插件。
''' </summary>
Friend Module Ext插件扩展宿主

    Private ReadOnly 支持API版本 As New Version(2, 7, 0)
    Private ReadOnly 同步锁 As New Object
    Private ReadOnly 界面扩展列表 As New List(Of 已注册界面扩展)
    Private ReadOnly 安全下拉项列表 As New List(Of 已注册安全下拉项)
    Private ReadOnly 处理器列表 As New List(Of 已注册处理器)
    Private ReadOnly 行为处理器列表 As New List(Of 已注册行为处理器)
    Private ReadOnly 资源声明列表 As New List(Of 已注册资源声明)
    Private ReadOnly 命令参数提供器列表 As New List(Of 已注册命令参数提供器)
    Private ReadOnly 命令步骤提供器列表 As New List(Of 已注册命令步骤提供器)
    Private ReadOnly 预设总览行提供器列表 As New List(Of 已注册预设总览行提供器)
    Private ReadOnly 界面锚点列表 As New List(Of 已注册界面锚点)
    Private ReadOnly 插件设置页表 As New Dictionary(Of String, 已注册插件设置页)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly 参数页面目录 As New Dictionary(Of String, ExtPluginParameterPageDescriptor)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly 参数控件目录 As New Dictionary(Of String, ExtPluginParameterControlDescriptor)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly 参数插入位置 As New Dictionary(Of String, ExtParameterPosition)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly 参数面板状态表 As New ConditionalWeakTable(Of Form_v6_参数面板, 参数面板插件状态)
    Private ReadOnly 插件实例表 As New Dictionary(Of String, IExtFFmpegFreeUIPlugin)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly 插件宿主表 As New Dictionary(Of String, IExtFFmpegFreeUIHost)(StringComparer.OrdinalIgnoreCase)

    ''' <summary>尝试从程序集发现并初始化 v2 插件；没有 v2 入口时返回 False。</summary>
    Friend Function 尝试加载Ext插件(程序集 As Assembly) As Boolean
        If 程序集 Is Nothing Then Throw New ArgumentNullException(NameOf(程序集))
        Dim pluginTypes = 获取可加载类型(程序集).
            Where(Function(type) GetType(IExtFFmpegFreeUIPlugin).IsAssignableFrom(type) AndAlso
                                 Not type.IsAbstract AndAlso
                                 Not type.IsInterface AndAlso
                                 type.GetConstructor(Type.EmptyTypes) IsNot Nothing).
            OrderBy(Function(type) type.FullName, StringComparer.Ordinal).
            ToList()
        If pluginTypes.Count = 0 Then Return False

        For Each pluginType In pluginTypes
            Dim plugin = DirectCast(Activator.CreateInstance(pluginType), IExtFFmpegFreeUIPlugin)
            Dim pluginId = If(plugin.Id, "").Trim()
            If pluginId = "" Then Throw New InvalidOperationException($"{pluginType.FullName} 的插件 ID 为空")
            If 插件实例表.ContainsKey(pluginId) Then Throw New InvalidOperationException($"插件 ID {pluginId} 已被占用")

            插件管理.注册Ext插件信息(pluginId, plugin.DisplayName, 程序集.Location)
            Dim host = 创建插件作用域(pluginId, plugin.DisplayName)
            Try
                plugin.Initialize(host)
            Catch
                TryCast(host, IDisposable)?.Dispose()
                Throw
            End Try
            插件实例表.Add(pluginId, plugin)
            插件宿主表.Add(pluginId, host)
        Next
        Return True
    End Function

    Private Function 获取可加载类型(程序集 As Assembly) As IEnumerable(Of Type)
        Try
            Return 程序集.GetTypes()
        Catch ex As ReflectionTypeLoadException
            Dim loaderMessages = ex.LoaderExceptions.
                Where(Function(item) item IsNot Nothing).
                Select(Function(item) item.Message)
            Throw New InvalidOperationException(
                $"读取插件类型失败：{String.Join("；", loaderMessages)}",
                ex)
        End Try
    End Function

    Friend Function 获取插件编码队列右键菜单项(selectedTasks As Ext插件编码队列菜单任务_v2(),
                                              clickedTask As Ext插件编码队列菜单任务_v2) As List(Of Ext插件编码队列菜单项_v2)
        Return Ext编码队列右键菜单宿主.解析菜单项(selectedTasks, clickedTask)
    End Function

    Friend Function 创建插件作用域(pluginId As String, displayName As String) As IExtFFmpegFreeUIHost
        Dim id = If(pluginId, "").Trim()
        If id = "" Then Throw New ArgumentException("插件 ID 不能为空", NameOf(pluginId))
        Return New 插件作用域宿主(id, If(displayName, "").Trim())
    End Function

    Private Function 注册插件设置页(pluginId As String, extension As ExtPluginSettingsPageExtension) As IDisposable
        Dim id = If(pluginId, "").Trim()
        If id = "" Then Throw New ArgumentException("插件 ID 不能为空", NameOf(pluginId))
        If extension Is Nothing Then Throw New ArgumentNullException(NameOf(extension))
        If extension.CreatePage Is Nothing Then Throw New ArgumentException("插件设置页工厂不能为空", NameOf(extension))

        Dim registration As New 已注册插件设置页 With {
            .PluginId = id,
            .Extension = extension
        }
        SyncLock 同步锁
            If 插件设置页表.ContainsKey(id) Then
                Throw New InvalidOperationException($"插件 {id} 已注册设置页；每个 Ext 插件只能注册一个设置页")
            End If
            插件设置页表.Add(id, registration)
        End SyncLock

        Try
            插件管理.注册Ext插件设置入口(id, Function() 创建插件设置页实例(registration))
        Catch
            SyncLock 同步锁
                插件设置页表.Remove(id)
                registration.Disposed = True
            End SyncLock
            Throw
        End Try

        Return New 注销句柄(Sub() 注销插件设置页(registration))
    End Function

    Private Function 创建插件设置页实例(registration As 已注册插件设置页) As Control
        If registration Is Nothing Then Throw New ArgumentNullException(NameOf(registration))

        SyncLock 同步锁
            If registration.Disposed Then Throw New ObjectDisposedException("插件设置页注册")
        End SyncLock

        Dim context As New 插件设置页上下文(registration.PluginId)
        Dim page As Control = Nothing
        Try
            If registration.Extension.CreatePage Is Nothing Then Throw New InvalidOperationException("插件设置页工厂已失效")
            page = registration.Extension.CreatePage.Invoke(context)
            If page Is Nothing OrElse page.IsDisposed Then
                Throw New InvalidOperationException($"插件 {registration.PluginId} 的设置页工厂没有返回有效控件")
            End If
            If page.Parent IsNot Nothing Then
                page = Nothing
                Throw New InvalidOperationException("插件设置页工厂必须返回尚未加入其他容器的新控件")
            End If
            Ext主题控件.检查挂载(page)
            Dim pageForm = TryCast(page, Form)
            If pageForm IsNot Nothing AndAlso pageForm.TopLevel Then
                pageForm.TopLevel = False
                pageForm.FormBorderStyle = FormBorderStyle.None
            End If

            context.设置页面控件(page)
            Dim instance As New 已创建插件设置页 With {
                .Registration = registration,
                .Context = context,
                .Control = page
            }
            ' 先挂接释放通知，再把实例放入注册表，避免插件注销与页面创建并发时漏掉 Cleanup。
            AddHandler page.Disposed, Sub() 清理插件设置页实例(instance)
            SyncLock 同步锁
                If registration.Disposed OrElse page.IsDisposed Then Throw New ObjectDisposedException("插件设置页注册")
                registration.Instances.Add(instance)
            End SyncLock
            Return page
        Catch
            page?.Dispose()
            Throw
        End Try
    End Function

    Private Sub 注销插件设置页(registration As 已注册插件设置页)
        If registration Is Nothing Then Exit Sub

        Dim instances As List(Of 已创建插件设置页)
        SyncLock 同步锁
            If registration.Disposed Then Exit Sub
            registration.Disposed = True
            Dim current As 已注册插件设置页 = Nothing
            If 插件设置页表.TryGetValue(registration.PluginId, current) AndAlso current Is registration Then
                插件设置页表.Remove(registration.PluginId)
            End If
            instances = registration.Instances.ToList()
            registration.Instances.Clear()
        End SyncLock

        插件管理.注销Ext插件设置入口(registration.PluginId)
        For Each instance In instances
            Dim page = instance.Control
            If page Is Nothing OrElse page.IsDisposed Then
                清理插件设置页实例(instance)
            Else
                在控件线程执行(page, Sub() page.Dispose())
            End If
        Next
    End Sub

    Private Sub 清理插件设置页实例(instance As 已创建插件设置页)
        If instance Is Nothing Then Exit Sub
        SyncLock instance
            If instance.CleanupCalled Then Exit Sub
            instance.CleanupCalled = True
        End SyncLock

        SyncLock 同步锁
            instance.Registration?.Instances.Remove(instance)
        End SyncLock
        Try
            instance.Registration?.Extension.Cleanup?.Invoke(instance.Context)
        Catch ex As Exception
            Debug.WriteLine($"[FFmpegFreeUI Plugin/Warning] {instance.Registration?.PluginId}: 清理插件设置页失败：{ex}")
        End Try
    End Sub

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

    ''' <summary>v2.4：注册主导航或参数面板一级导航中的稳定相对插入目标。</summary>
    Friend Sub 注册插件页面目标(targetId As String,
                           displayName As String,
                           surfaceName As String,
                           tabListControl As Control,
                           targetPageObject As Object,
                           parameterSurface As Control,
                           configurePage As Action(Of Control))
        Ext插件页面与工具栏宿主.注册页面目标(
            targetId,
            displayName,
            surfaceName,
            tabListControl,
            targetPageObject,
            parameterSurface,
            configurePage)
    End Sub

    ''' <summary>v2.4：注册编码队列工具栏中一个原生按钮的稳定相对插入目标。</summary>
    Friend Sub 注册插件工具栏目标(targetId As String,
                             displayName As String,
                             toolbarControl As Control,
                             targetControl As Control,
                             refreshLayout As Action)
        Ext插件页面与工具栏宿主.注册工具栏目标(
            targetId,
            displayName,
            toolbarControl,
            targetControl,
            refreshLayout)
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

    Private Function 包装处理器异常(registration As 已注册处理器, stageId As String, ex As Exception) As Exception
        Dim actual = If(TypeOf ex Is Reflection.TargetInvocationException AndAlso ex.InnerException IsNot Nothing, ex.InnerException, ex)
        Return New InvalidOperationException(
            $"插件 {registration.PluginId} 的处理器 {registration.Handler.Id} 在阶段 {stageId} 失败：{actual.Message}",
            actual)
    End Function

    Private Sub 在控件线程执行(control As Control, action As Action)
        If control Is Nothing OrElse control.IsDisposed OrElse action Is Nothing Then Exit Sub
        If control.IsHandleCreated AndAlso control.InvokeRequired Then
            control.Invoke(action)
        Else
            action()
        End If
    End Sub

    Private NotInheritable Class 插件作用域宿主
        Implements IExtFFmpegFreeUIHost, IDisposable

        Private ReadOnly _pluginId As String
        Private ReadOnly _displayName As String
        Private ReadOnly _ui As IExtPluginUiRegistry
        Private ReadOnly _pageEntries As IExtPluginPageEntryRegistry
        Private ReadOnly _encodingQueueToolbar As IExtPluginEncodingQueueToolbarRegistry
        Private ReadOnly _contextMenus As IExtPluginContextMenuRegistry
        Private ReadOnly _pluginSettings As IExtPluginSettingsRegistry
        Private ReadOnly _presetOverview As IExtPluginPresetOverviewRegistry
        Private ReadOnly _pipeline As IExtPluginPipelineRegistry
        Private ReadOnly _behaviors As IExtPluginBehaviorRegistry
        Private ReadOnly _resources As IExtPluginResourceRegistry
        Private ReadOnly _parameterPanel As IExtPluginParameterPanelCatalog
        Private ReadOnly _commands As IExtPluginCommandRegistry
        Private ReadOnly _registrations As New List(Of IDisposable)
        Private ReadOnly _registrationLock As New Object
        Private _disposed As Boolean

        Public Sub New(pluginId As String, displayName As String)
            _pluginId = pluginId
            _displayName = displayName
            _ui = New 插件界面注册表(pluginId, AddressOf 跟踪注册)
            ControlFactory = New Ext主题控件工厂()
            Backdrop = New Ext背景映射服务()
            _pageEntries = New Ext插件页面入口注册表_v2(pluginId, AddressOf 跟踪注册)
            _encodingQueueToolbar = New Ext编码队列工具栏注册表_v2(pluginId, AddressOf 跟踪注册)
            _contextMenus = New Ext编码队列右键菜单宿主.注册表(pluginId, AddressOf 跟踪注册)
            _pluginSettings = New 插件设置注册表(pluginId, AddressOf 跟踪注册)
            _presetOverview = New 插件预设总览注册表(pluginId, AddressOf 跟踪注册)
            _pipeline = New 插件处理注册表(pluginId, AddressOf 跟踪注册)
            _behaviors = New 插件行为注册表(pluginId, AddressOf 跟踪注册)
            _resources = New 插件资源注册表(pluginId, AddressOf 跟踪注册)
            _parameterPanel = New 插件参数面板目录()
            _commands = New 插件命令注册表(pluginId, AddressOf 跟踪注册)
        End Sub

        Public ReadOnly Property ApiVersion As Version Implements IExtFFmpegFreeUIHost.ApiVersion
            Get
                ' 返回实际宿主能力，而不是动态读取 SDK 声明，避免版本错配时误报支持。
                Return 支持API版本
            End Get
        End Property

        Public ReadOnly Property HostVersion As String Implements IExtFFmpegFreeUIHost.HostVersion
            Get
                Return GetType(插件管理).Assembly.GetName().Version?.ToString()
            End Get
        End Property

        Public ReadOnly Property Ui As IExtPluginUiRegistry Implements IExtFFmpegFreeUIHost.Ui
            Get
                Return _ui
            End Get
        End Property

        Public ReadOnly Property PageEntries As IExtPluginPageEntryRegistry Implements IExtFFmpegFreeUIHost.PageEntries
            Get
                Return _pageEntries
            End Get
        End Property

        Public ReadOnly Property EncodingQueueToolbar As IExtPluginEncodingQueueToolbarRegistry Implements IExtFFmpegFreeUIHost.EncodingQueueToolbar
            Get
                Return _encodingQueueToolbar
            End Get
        End Property

        Public ReadOnly Property ControlFactory As IExtPluginControlFactory Implements IExtFFmpegFreeUIHost.ControlFactory
        Public ReadOnly Property ParameterInsertions As IExtParameterInsertionRegistry Implements IExtFFmpegFreeUIHost.ParameterInsertions
            Get
                Return DirectCast(_ui, IExtParameterInsertionRegistry)
            End Get
        End Property
        Public ReadOnly Property Backdrop As IExtPluginBackdropService Implements IExtFFmpegFreeUIHost.Backdrop

        Public ReadOnly Property ContextMenus As IExtPluginContextMenuRegistry Implements IExtFFmpegFreeUIHost.ContextMenus
            Get
                Return _contextMenus
            End Get
        End Property

        Public ReadOnly Property PluginSettings As IExtPluginSettingsRegistry Implements IExtFFmpegFreeUIHost.PluginSettings
            Get
                Return _pluginSettings
            End Get
        End Property

        Public ReadOnly Property PresetOverview As IExtPluginPresetOverviewRegistry Implements IExtFFmpegFreeUIHost.PresetOverview
            Get
                Return _presetOverview
            End Get
        End Property

        Public ReadOnly Property Pipeline As IExtPluginPipelineRegistry Implements IExtFFmpegFreeUIHost.Pipeline
            Get
                Return _pipeline
            End Get
        End Property

        Public ReadOnly Property Resources As IExtPluginResourceRegistry Implements IExtFFmpegFreeUIHost.Resources
            Get
                Return _resources
            End Get
        End Property

        Public ReadOnly Property Behaviors As IExtPluginBehaviorRegistry Implements IExtFFmpegFreeUIHost.Behaviors
            Get
                Return _behaviors
            End Get
        End Property

        Public ReadOnly Property ParameterPanel As IExtPluginParameterPanelCatalog Implements IExtFFmpegFreeUIHost.ParameterPanel
            Get
                Return _parameterPanel
            End Get
        End Property

        Public ReadOnly Property Commands As IExtPluginCommandRegistry Implements IExtFFmpegFreeUIHost.Commands
            Get
                Return _commands
            End Get
        End Property

        Public Sub Log(level As ExtPluginLogLevel, message As String, Optional exception As Exception = Nothing) Implements IExtFFmpegFreeUIHost.Log
            Dim prefix = If(_displayName = "", _pluginId, _displayName)
            Debug.WriteLine($"[FFmpegFreeUI Plugin/{level}] {prefix}: {message}{If(exception Is Nothing, "", " " & exception.ToString())}")
        End Sub

        Private Sub 跟踪注册(registration As IDisposable)
            SyncLock _registrationLock
                If _disposed Then
                    registration.Dispose()
                    Throw New ObjectDisposedException(NameOf(插件作用域宿主))
                End If
                _registrations.Add(registration)
            End SyncLock
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            Dim registrations As List(Of IDisposable)
            SyncLock _registrationLock
                If _disposed Then Exit Sub
                _disposed = True
                registrations = _registrations.ToList()
                _registrations.Clear()
            End SyncLock
            For index = registrations.Count - 1 To 0 Step -1
                registrations(index).Dispose()
            Next
        End Sub
    End Class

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

    Private NotInheritable Class 插件设置注册表
        Implements IExtPluginSettingsRegistry

        Private ReadOnly _pluginId As String
        Private ReadOnly _track As Action(Of IDisposable)

        Public Sub New(pluginId As String, track As Action(Of IDisposable))
            _pluginId = pluginId
            _track = track
        End Sub

        Public Function RegisterPage(extension As ExtPluginSettingsPageExtension) As IDisposable Implements IExtPluginSettingsRegistry.RegisterPage
            Dim registration = 注册插件设置页(_pluginId, extension)
            _track.Invoke(registration)
            Return registration
        End Function
    End Class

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

    Private NotInheritable Class 注销句柄
        Implements IDisposable

        Private _disposeAction As Action

        Public Sub New(disposeAction As Action)
            _disposeAction = disposeAction
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            Dim action = Interlocked.Exchange(_disposeAction, Nothing)
            action?.Invoke()
        End Sub
    End Class

    Private NotInheritable Class 参数面板插件状态
        Public ReadOnly SurfaceId As String = Guid.NewGuid().ToString("N")
        Public ReadOnly Values As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Public ReadOnly Contexts As New List(Of 插件界面上下文)
        Public ReadOnly ChoiceContexts As New List(Of 安全下拉项上下文)
        Public ReadOnly LayoutContexts As New List(Of IExt参数面板状态接收器_v2)
    End Class

    Private NotInheritable Class 已注册界面扩展
        Public Property PluginId As String
        Public Property Extension As ExtPluginUiExtension
        Public Property Position As ExtParameterPosition
        Public Property PreferredWidth As Integer
    End Class

    Private NotInheritable Class 已注册安全下拉项
        Public Property PluginId As String
        Public Property Extension As ExtPluginUiChoiceExtension
    End Class

    Private NotInheritable Class 已注册处理器
        Public Property PluginId As String
        Public Property Handler As ExtPluginPipelineHandler
    End Class

    Private NotInheritable Class 已注册行为处理器
        Public Property PluginId As String
        Public Property Handler As ExtPluginBehaviorHandler
    End Class

    Private NotInheritable Class 已注册资源声明
        Public Property PluginId As String
        Public Property Claim As ExtPluginResourceClaim
    End Class

    Private NotInheritable Class 已注册插件设置页
        Public Property PluginId As String = ""
        Public Property Extension As ExtPluginSettingsPageExtension
        Public Property Disposed As Boolean
        Public ReadOnly Instances As New List(Of 已创建插件设置页)
    End Class

    Private NotInheritable Class 已创建插件设置页
        Public Property Registration As 已注册插件设置页
        Public Property Context As 插件设置页上下文
        Public Property Control As Control
        Public Property CleanupCalled As Boolean
    End Class

    Private NotInheritable Class 插件设置页上下文
        Implements IExtPluginSettingsPageContext

        Private _pageControl As Control

        Public Sub New(pluginId As String)
            Me.PluginId = pluginId
        End Sub

        Public ReadOnly Property PluginId As String Implements IExtPluginSettingsPageContext.PluginId

        Public ReadOnly Property PageControl As Control Implements IExtPluginSettingsPageContext.PageControl
            Get
                Return _pageControl
            End Get
        End Property

        Public Sub 设置页面控件(control As Control)
            _pageControl = control
        End Sub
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

    Private NotInheritable Class 已应用界面扩展
        Public Property Insertion As IDisposable
        Public Property Registration As 已注册界面扩展
        Public Property Context As 插件界面上下文
        Public Property Control As Control
        Public Property Mount As Control
        Public Property ReplacedAnchor As Boolean
        Public Property CleanupCalled As Boolean
    End Class

    Private NotInheritable Class 已应用安全下拉项
        Public Property Registration As 已注册安全下拉项
        Public Property Context As 安全下拉项上下文
        Public Property IsSelected As Boolean
        Public ReadOnly EnabledSnapshots As New Dictionary(Of String, Boolean)(StringComparer.OrdinalIgnoreCase)
    End Class

End Module
