Imports System.Diagnostics
Imports System.Threading
Imports FFmpegFreeUI.Ext.PluginSdk

Partial Friend Module Ext插件扩展宿主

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
End Module
