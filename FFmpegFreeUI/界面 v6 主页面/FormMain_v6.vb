Imports System.ComponentModel
Imports System.Diagnostics
Imports System.IO
Imports System.Reflection
Imports System.Text
Imports LakeUI

Public Class FormMain_v6
    Private 数量刷新已投递 As Integer
    Private 队列恢复错误 As String
    Private ReadOnly 插件选项卡页 As New Dictionary(Of String, ModernTabListControl.ModernTabPage)(StringComparer.CurrentCultureIgnoreCase)
    Private 插件主导航目标已注册 As Boolean
    Private 退出确认已完成 As Boolean = False
    Private 退出时清除所有任务 As Boolean = True
    Private 退出里程碑检查进行中 As Boolean = False
    Private 退出里程碑检查已完成 As Boolean = False
    Private 重启请求待执行 As Boolean = False
    Private 重启助手已启动 As Boolean = False
    Private 最近非最小化窗口状态 As FormWindowState = FormWindowState.Normal
    Private 首帧显示准备 As Task(Of Boolean)

    Private ReadOnly 设计最小尺寸 As Size
    Private 恢复后同步最小尺寸 As Boolean

    Public Sub New()
        ' 保留 Designer 中的逻辑最小值，避免把当前屏幕截断后的像素值带到下一台显示器。
        SuspendLayout()
        Try
            InitializeComponent()
            设计最小尺寸 = MinimumSize
        Finally
            ResumeLayout(False)
        End Try
    End Sub

    Private Sub FormMain_v6_Load(sender As Object, e As EventArgs) Handles Me.Load
        首帧显示准备 = GlobalOptions.DeferWindowDisplayUntilFirstFrameAsync(Me, fallbackToDx11:=True)
        UI同步上下文 = Threading.SynchronizationContext.Current
        设置_v6.启动时读取SP解锁器()
        设置_v6.启动时加载设置()
        设置_v6.初始化界面外观()
        '网络功能.启动时后台获取SPAgent端点()

        设置_v6.加载SP自定义图标()
        设置_v6.加载SP自定义起始页顶栏背景图()
        绑定主页面选项卡()
        Form_v6_参数面板.初始化默认参数()
        AddHandler 编码队列_v6.队列已变化, AddressOf 请求刷新任务数量选项卡
        AddHandler 编码队列_v6.任务需立即刷新, AddressOf 请求刷新任务数量选项卡
        AddHandler Form_v6_Agent.正在推理任务数量已变化, AddressOf 请求刷新任务数量选项卡
        刷新任务数量选项卡()
        应用窗口样式()
        AddHandler GlobalOptions.UIScaleChanged, AddressOf 主窗口缩放变化
        ' WinForms 和 LakeUI 处理完显示器切换后，再按新屏幕的工作区计算下限。
        AddHandler Me.DpiChanged, Sub() BeginInvoke(Sub() 同步主窗口最小尺寸())
        AddHandler Me.ResizeEnd, Sub() 同步主窗口最小尺寸(适应工作区:=False)
        同步主窗口最小尺寸()
        窗口布局_v6.恢复主窗口(Me)
        同步主页面内容区域()

        ' 先恢复旧任务，再允许插件和远程接口添加新任务。
        Try
            编码队列_v6.恢复持久化队列()
        Catch 异常 As Exception
            队列恢复错误 = If(设置_v6.实例对象.启用编码队列自恢复, "恢复编码队列失败：", "删除编码队列缓存失败：") & 异常.Message
        End Try
        ModernTabListControl1.SelectedIndex = 0
        ModernTextBox1.Parent = ModernTabListControl1
        确保注册插件主导航目标()
        Form_v6_参数面板.确保注册插件参数面板目录()
        Form_v6_编码队列.确保注册插件工具栏目标()
        If System.IO.Directory.Exists(System.IO.Path.Combine(Application.StartupPath, "Plugin")) Then
            插件管理.启动时加载插件()
        End If
        If 设置_v6.实例对象.是否监听端口 Then 端口监听_v6.启动客户端()
    End Sub

    Private Sub 主窗口缩放变化(sender As Object, e As EventArgs)
        同步主窗口最小尺寸()
    End Sub

    Private Sub 同步主窗口最小尺寸(Optional 适应工作区 As Boolean = True)
        If IsDisposed OrElse Disposing Then Return
        If ThisIsYourWindow1.IsFullScreen(Me) Then Return
        恢复后同步最小尺寸 = WindowState <> FormWindowState.Normal
        If WindowState = FormWindowState.Minimized Then Return

        Dim area = Screen.FromControl(Me).WorkingArea
        Dim minimum = 窗口布局_v6.主窗口最小尺寸(设计最小尺寸, DeviceDpi, GlobalOptions.UIScale, area.Size)
        If MinimumSize <> minimum Then
            MinimumSize = minimum
        ElseIf Not 适应工作区 Then
            Return
        End If
        If WindowState <> FormWindowState.Normal Then Return

        Dim target = 窗口布局_v6.限制窗口大小(Size, minimum, area.Size)
        Dim x = Math.Clamp(Left, area.Left, area.Right - target.Width)
        Dim y = Math.Clamp(Top, area.Top, area.Bottom - target.Height)
        If Left <> x OrElse Top <> y OrElse Size <> target Then SetBounds(x, y, target.Width, target.Height)
    End Sub

    Private Sub FormMain_v6_Layout(sender As Object, e As LayoutEventArgs) Handles Me.Layout
        同步主页面内容区域()
    End Sub

    Private Sub 同步主页面内容区域()
        If ModernTabListControl1 Is Nothing OrElse ModernTabListControl1.IsDisposed Then Return
        ' 最小化时 Windows 提供的是图标尺寸。此时 DX12 暂停提交，若把页面压到零高，
        ' 恢复后合并的脏区可能超出新纹理。保留最后一次有效布局，恢复时再按客户区重排。
        If WindowState = FormWindowState.Minimized Then Return

        Dim 圆角额外底部预留 = ThisIsYourWindow1.GetRoundedBottomExtraInset(Me)
        ModernTabListControl1.BottomCornerRadius = ThisIsYourWindow1.GetRoundedBottomCornerRadius(Me)
        ModernTabListControl1.Dock = DockStyle.None
        ModernTabListControl1.Anchor = AnchorStyles.Top Or AnchorStyles.Left

        Dim 左侧 = Padding.Left
        Dim 顶部 = Padding.Top
        Dim 右侧 = Math.Max(左侧, ClientSize.Width - Padding.Right)
        Dim 底部 = Math.Max(顶部, ClientSize.Height - Padding.Bottom + 圆角额外底部预留)
        ' 窗体客户区、Padding 和圆角预留都是设备像素。
        ModernTabListControl1.DeviceLayout.Bounds = Rectangle.FromLTRB(左侧, 顶部, 右侧, 底部)
    End Sub

    Private Sub FormMain_v6_FormClosed(发送者 As Object, 事件参数 As FormClosedEventArgs) Handles Me.FormClosed
        Form_v6_参数面板.私有界面_视频编码器.停止基准测试()
        RemoveHandler GlobalOptions.UIScaleChanged, AddressOf 主窗口缩放变化
        窗口布局_v6.记录主窗口(Me, 最近非最小化窗口状态)
        设置_v6.退出时保存设置()
        RemoveHandler 编码队列_v6.队列已变化, AddressOf 请求刷新任务数量选项卡
        RemoveHandler 编码队列_v6.任务需立即刷新, AddressOf 请求刷新任务数量选项卡
        RemoveHandler Form_v6_Agent.正在推理任务数量已变化, AddressOf 请求刷新任务数量选项卡
    End Sub

    Private Sub FormMain_v6_SizeChanged(sender As Object, e As EventArgs) Handles Me.SizeChanged
        If WindowState <> FormWindowState.Minimized Then 最近非最小化窗口状态 = WindowState
        If 恢复后同步最小尺寸 AndAlso WindowState = FormWindowState.Normal Then 同步主窗口最小尺寸()
    End Sub

    Private Async Sub 后台加载基准测试配置()
        Dim 配置 = Await Task.Run(AddressOf 视频编码器基准测试_v6.获取当前配置显示)
        If IsDisposed OrElse Disposing Then Return
        Form_v6_参数面板.私有界面_视频编码器.HCL_当前配置显示.Text = 配置
    End Sub

    <CodeAnalysis.SuppressMessage("Performance", "CA1861:不要将常量数组作为参数", Justification:="<挂起>")>
    Private Async Sub FormMain_v6_Shown(发送者 As Object, 事件参数 As EventArgs) Handles Me.Shown
        Await 首帧显示准备
        If IsDisposed OrElse Not Visible Then Return
        Form_v6_设置_LakeUI性能选项.同步DX版本()
        ModernTabListControl1.Focus()
        后台加载基准测试配置()
        If 队列恢复错误 IsNot Nothing Then
            ExOverlayMsgBox(Me, 队列恢复错误, MsgBoxStyle.Critical, "编码队列自恢复")
        End If
        启动参数响应_v6.处理首次启动参数()

        网络功能_v6_自动更新.检查上次更新结果()
        网络功能.启动时检查新版本()

        If 设置_v6.实例对象.启用性能计数器 = 0 Then
            MainAppUsageCounter.Start()
            PrecisionTimer1.Start()
        End If

        用户使用统计_v6.启动时后台检查(Me)

        If Not 设置_v6.实例对象.不再提示列表.Contains("LakeUI.DX12Available") Then
            If ExOverlayMsgBox(Me, $"{vbCrLf}如需切换至 DX12 渲染模式，可前往 LakeUI 性能选项中切换{vbCrLf}默认继续使用 DX11", {"稍后再说", "不再提示"}, "LakeUI DirectX 12 现已可用",, 1) = 1 Then
                设置_v6.保存不再提示选择("LakeUI.DX12Available")
            End If
        End If

        If 设置_v6.实例对象.启用编码队列自恢复 AndAlso Not 设置_v6.实例对象.不再提示列表.Contains("编码队列自恢复机制说明") Then
            If ExOverlayMsgBox(
                Me,
                $"{vbCrLf}编码队列会将任务状态写入磁盘，程序意外中断后可在下次启动时恢复队列。{vbCrLf}" &
                $"建议将程序放在速度足够且稳定的固态硬盘上。{vbCrLf}{vbCrLf}" &
                $"宿主会继续监视通过身份校验且仍在运行的编码进程。{vbCrLf}历史编码日志只在本次运行中保留。",
                {"稍后再说", "不再提示"},
                "编码队列自恢复机制说明",
                , 1) = 1 Then
                设置_v6.保存不再提示选择("编码队列自恢复机制说明")
            End If
        End If
    End Sub

    Sub 绑定选项卡(选项卡的根面板容器 As ModernPanel)
        绑定选项卡核心(选项卡的根面板容器)
    End Sub

    Public Sub 请求重启应用()
        If IsDisposed OrElse Disposing OrElse 重启助手已启动 Then Exit Sub
        重启请求待执行 = True
        Close()
    End Sub

    Private Function 确认首次使用PowerShell退出助手() As Boolean
        If 设置_v6.实例对象.插件管理_PowerShell重启说明已显示 Then Return True
        Return ExOverlayMsgBox(
            Me,
            "主程序更新或插件变更后重启宿主时，FFmpegFreeUI 会在后台以隐藏窗口方式运行 Windows PowerShell。" &
            "主程序更新会等当前程序退出后替换已下载并校验的文件；插件变更重启会等退出后启动新实例。" &
            Environment.NewLine & Environment.NewLine &
            "部分安全软件可能会提示这一行为。助手只执行本程序生成的本地命令，不下载或运行外部脚本。此说明只显示一次。",
            {"了解并继续", "取消退出"},
            "首次使用 PowerShell 退出助手",
            MsgBoxStyle.Information,
            1) = 0
    End Function

    Public Sub 添加插件选项卡(选项卡标题 As String, 面板 As Control)
        添加插件选项卡核心(选项卡标题, 面板)
    End Sub

    Public Sub 配置插件页面背景(页面 As Control)
        配置插件页面背景核心(页面)
    End Sub

    Private Sub 确保注册插件主导航目标()
        If 插件主导航目标已注册 Then Exit Sub
        插件主导航目标已注册 = True

        Dim targets As (Id As String, DisplayName As String, Index As Integer)() = {
            (Ext插件页面目标_v2.主导航_起始页面, "起始页面", 0),
            (Ext插件页面目标_v2.主导航_编码队列, "编码队列", 1),
            (Ext插件页面目标_v2.参数面板("overview"), "参数总览", 3),
            (Ext插件页面目标_v2.主导航_参数面板, "参数面板", 4),
            (Ext插件页面目标_v2.主导航_Agent, "Agent 智能体", 5),
            (Ext插件页面目标_v2.主导航_Studios, "3FUI Studios", 6),
            (Ext插件页面目标_v2.主导航_媒体信息, "ffprobe 媒体信息", 8),
            (Ext插件页面目标_v2.主导航_调试播放器, "ffplay 调试播放器", 9),
            (Ext插件页面目标_v2.主导航_性能监控, "性能监控", 10),
            (Ext插件页面目标_v2.主导航_集成工具, "集成工具", 11),
            (Ext插件页面目标_v2.主导航_软件设置, "软件设置", 13),
            (Ext插件页面目标_v2.主导航_支持者, "支持者", 14),
            (Ext插件页面目标_v2.主导航_插件管理, "插件管理", 16)
        }
        For Each target In targets
            Ext插件扩展桥接_v2.注册插件页面目标(
                target.Id,
                target.DisplayName,
                "main",
                ModernTabListControl1,
                ModernTabListControl1.Items(target.Index),
                parameterSurface:=If(target.Id = Ext插件页面目标_v2.参数面板("overview"), Form_v6_参数面板, Nothing),
                configurePage:=AddressOf 配置插件页面背景)
        Next
    End Sub

    Private Function 获取插件选项卡插入位置() As Integer
        ' 官方插件入口位于侧栏末尾；插件管理是该区域的固定首项，后注册的插件依次追加。
        Return ModernTabListControl1.Items.Count
    End Function

    Friend Function 查找可绑定背景映射的插件ModernPanel(根控件 As Control) As ModernPanel
        If 根控件 Is Nothing Then Return Nothing

        Dim 根控件类型 As Type = 根控件.GetType()
        While 根控件类型 IsNot Nothing
            Dim 字段 = 根控件类型.GetField("ModernPanel1", BindingFlags.Public Or BindingFlags.NonPublic Or BindingFlags.Instance)
            If 字段 IsNot Nothing Then
                Dim 面板 = TryCast(字段.GetValue(根控件), ModernPanel)
                If 插件ModernPanel可绑定背景映射(面板) Then Return 面板
            End If

            Dim 属性 = 根控件类型.GetProperty("ModernPanel1", BindingFlags.Public Or BindingFlags.NonPublic Or BindingFlags.Instance)
            If 属性 IsNot Nothing Then
                Dim 面板 = TryCast(属性.GetValue(根控件), ModernPanel)
                If 插件ModernPanel可绑定背景映射(面板) Then Return 面板
            End If

            根控件类型 = 根控件类型.BaseType
        End While

        Return 查找子控件中的插件ModernPanel(根控件)
    End Function

    Private Function 查找子控件中的插件ModernPanel(控件 As Control) As ModernPanel
        If 控件 Is Nothing Then Return Nothing

        Dim 面板 = TryCast(控件, ModernPanel)
        If 插件ModernPanel可绑定背景映射(面板) Then Return 面板

        For Each 子控件 As Control In 控件.Controls
            Dim 子面板 = 查找子控件中的插件ModernPanel(子控件)
            If 子面板 IsNot Nothing Then Return 子面板
        Next

        Return Nothing
    End Function

    Private Function 插件ModernPanel可绑定背景映射(面板 As ModernPanel) As Boolean
        Return 面板 IsNot Nothing AndAlso
               String.Equals(面板.Name, "ModernPanel1", StringComparison.Ordinal) AndAlso
               面板.Dock = DockStyle.Fill
    End Function

    Friend Sub 选中编码队列页面()
        For index = 0 To ModernTabListControl1.Items.Count - 1
            If ModernTabListControl1.Items(index).BoundControl Is Form_v6_编码队列 Then
                ModernTabListControl1.SelectedIndex = index
                Exit Sub
            End If
        Next
    End Sub

    Private Sub ModernTabListControl1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ModernTabListControl1.SelectedIndexChanged
        Dim selectedControl As Control = Nothing
        If ModernTabListControl1.SelectedIndex >= 0 AndAlso
           ModernTabListControl1.SelectedIndex < ModernTabListControl1.Items.Count Then
            selectedControl = ModernTabListControl1.Items(ModernTabListControl1.SelectedIndex).BoundControl
        End If

        If selectedControl Is Form_v6_参数面板.私有界面_参数总览 Then
            Form_v6_性能监控.停止()
            Form_v6_参数面板.刷新参数总览页()
        ElseIf selectedControl Is Form_v6_Agent Then
            Form_v6_性能监控.停止()
            Form_v6_Agent.检查并刷新模型列表()
        ElseIf selectedControl Is Form_v6_性能监控 Then
            Form_v6_性能监控.开始()
        Else
            Form_v6_性能监控.停止()
        End If

    End Sub

    <CodeAnalysis.SuppressMessage("Performance", "CA1861:不要将常量数组作为参数", Justification:="<挂起>")>
    Private Async Sub FormMain_v6_Closing(sender As Object, e As CancelEventArgs) Handles Me.FormClosing
        Await 执行关闭流程Async(e)
    End Sub

    Private Shared Sub 启动重启助手()
        Dim executablePath = System.Windows.Forms.Application.ExecutablePath
        If String.IsNullOrWhiteSpace(executablePath) OrElse Not File.Exists(executablePath) Then
            Throw New FileNotFoundException("找不到当前程序文件", executablePath)
        End If

        Dim command =
            $"$p = Get-Process -Id {Environment.ProcessId} -ErrorAction SilentlyContinue; " &
            "if ($null -ne $p) { $p.WaitForExit() }; " &
            $"Start-Process -FilePath {转换为PowerShell字符串(executablePath)} -WorkingDirectory {转换为PowerShell字符串(System.Windows.Forms.Application.StartupPath)}"
        启动隐藏PowerShell助手(command)
    End Sub

    Friend Shared Sub 启动隐藏PowerShell助手(command As String)
        Dim encodedCommand = Convert.ToBase64String(Encoding.Unicode.GetBytes(command))
        Dim powershellPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell\v1.0\powershell.exe")
        If Not File.Exists(powershellPath) Then powershellPath = "powershell.exe"

        Dim startInfo As New ProcessStartInfo With {
            .FileName = powershellPath,
            .UseShellExecute = False,
            .CreateNoWindow = True,
            .WindowStyle = ProcessWindowStyle.Hidden
        }
        startInfo.ArgumentList.Add("-NoLogo")
        startInfo.ArgumentList.Add("-NoProfile")
        startInfo.ArgumentList.Add("-NonInteractive")
        startInfo.ArgumentList.Add("-WindowStyle")
        startInfo.ArgumentList.Add("Hidden")
        startInfo.ArgumentList.Add("-EncodedCommand")
        startInfo.ArgumentList.Add(encodedCommand)
        Dim helper = Process.Start(startInfo)
        If helper Is Nothing Then Throw New InvalidOperationException("后台助手进程未能启动")
        helper.Dispose()
    End Sub

    Private Shared Function 转换为PowerShell字符串(value As String) As String
        Return "'" & If(value, "").Replace("'", "''") & "'"
    End Function

    Private Sub PrecisionTimer1_Tick(sender As Object, e As EventArgs) Handles PrecisionTimer1.Tick
        Dim t1 As String = "<Title>"
        t1 &= $"   |   CPU {MainAppUsageCounter.GetCpuUsagePercent():F1}%"
        t1 &= $"   |   RAM {MainAppUsageCounter.GetActivePrivateWorkingSetBytes() / 1024 / 1024:F0}M / {MainAppUsageCounter.GetCommitSizeBytes() / 1024 / 1024:F0}M"
        t1 &= $"   |   GPU {MainAppUsageCounter.GetGpuUsagePercent():F1}% {MainAppUsageCounter.GetGpuDedicatedMemoryBytes() / 1024 / 1024:F0}M + {MainAppUsageCounter.GetGpuSharedMemoryBytes() / 1024 / 1024:F0}M"
        Me.ThisIsYourWindow1.TitleTextPrivateProtocol = t1
    End Sub

    Private Sub 请求刷新任务数量选项卡()
        If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
        If Threading.Interlocked.Exchange(数量刷新已投递, 1) <> 0 Then Return
        Try
            BeginInvoke(Sub()
                            Threading.Interlocked.Exchange(数量刷新已投递, 0)
                            刷新任务数量选项卡()
                        End Sub)
        Catch ex As InvalidOperationException
            Threading.Interlocked.Exchange(数量刷新已投递, 0)
        End Try
    End Sub

    Private Sub 刷新任务数量选项卡()
        If IsDisposed OrElse Disposing OrElse ModernTabListControl1 Is Nothing Then Return
        Dim queueCount = 编码队列_v6.获取进行中任务数量()
        Dim agentCount = Form_v6_Agent.获取正在推理任务数量()
        ' Ext 插件可在任意入口前后插页，不能依赖设计器中的固定索引。
        For Each page As ModernTabListControl.ModernTabPage In ModernTabListControl1.Items
            If page.BoundControl Is Form_v6_编码队列 Then
                page.Text = If(queueCount > 0, $"编码队列 ({queueCount})", "编码队列")
            ElseIf page.BoundControl Is Form_v6_Agent Then
                page.Text = If(agentCount > 0, $"Agent 智能体 ({agentCount})", "Agent 智能体")
            End If
        Next
    End Sub
End Class
