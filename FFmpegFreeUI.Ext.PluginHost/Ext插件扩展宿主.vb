Imports System.Reflection
Imports System.Runtime.CompilerServices
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk

''' <summary>
''' FFmpegFreeUI Ext 插件 API v2 的内部宿主。公开给插件的对象均由插件 ID 限定作用域，插件不能冒充其他插件。
''' </summary>
Partial Friend Module Ext插件扩展宿主

    ' 各分部共用的锁和注册表集中在此初始化。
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

    Private Sub 在控件线程执行(control As Control, action As Action)
        If control Is Nothing OrElse control.IsDisposed OrElse action Is Nothing Then Exit Sub
        If control.IsHandleCreated AndAlso control.InvokeRequired Then
            control.Invoke(action)
        Else
            action()
        End If
    End Sub
End Module
