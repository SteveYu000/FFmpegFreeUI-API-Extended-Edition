Option Strict On
Option Explicit On

Imports System.Diagnostics
Imports System.ComponentModel
Imports System.IO
Imports LakeUI
Imports LakeUI.MarkdownViewerCore

<DesignerCategory("Form")>
Public Class Form_v6_插件管理
    Private Const 页面标题文本 As String = "<span style=""font-size:13; color:Silver"">插件管理</span>   查看插件状态、接口兼容性和事件处理顺序"
    Private Const 设置页面标题文本 As String = "<span style=""font-size:13; color:Silver"">插件管理</span>   插件设置"

    Private ReadOnly 快照 As New Dictionary(Of String, 插件信息_v6)(StringComparer.OrdinalIgnoreCase)
    Private 当前插件设置页 As Control
    Private 当前设置页插件标识 As String = ""
    Private 正在填充列表 As Boolean
    Private 忽略管理器通知 As Boolean
    Private 已订阅插件列表变化 As Boolean
    Private 概览原文 As String = ""
    Private 管理页正在排版 As Boolean

    Public Sub New()
        InitializeComponent()
        If 是设计器宿主() Then Return

        配置LakeUI5渲染结构()
        AddHandler 界面主题_v6.主题已更改, AddressOf 应用详情配色
        AddHandler GlobalOptions.UIScaleChanged, AddressOf 详情尺寸变化
        AddHandler 界面主题_v6.插件字体或动画已更改, AddressOf 更新详情布局
        注册插件拖放目标(Me)
        AddHandler 插件管理.插件列表已变化, AddressOf 插件列表变化
        已订阅插件列表变化 = True
    End Sub

    ''' <summary>
    ''' LakeUI 5 的控件各自拥有 HWND 与交换链。这里把插件管理页的容器全部接入同一条
    ''' GPU 背景依赖链，并使用单一的绝对布局所有者，避免 WinForms 透明布局容器与
    ''' ModernPanel 的 presenter 同时争用子控件几何。
    ''' </summary>
    Private Sub 配置LakeUI5渲染结构()
        插件设置布局.BackgroundSource = ModernPanel1
        P_插件设置标题栏.BackgroundSource = 插件设置布局
        P_插件设置内容.BackgroundSource = 插件设置布局
        MB_返回插件详情.BackgroundSource = P_插件设置标题栏
        HCL_插件设置标题.BackgroundSource = P_插件设置标题栏

        管理工具栏.BackgroundSource = ModernPanel1
        FLP_管理操作.BackgroundSource = 管理工具栏
        HCL_概览.BackgroundSource = 管理工具栏
        For Each button In {MB_打开目录, MB_刷新, MB_切换启用, MB_上移, MB_下移, MB_重启应用}
            button.BackgroundSource = FLP_管理操作
        Next

        管理内容布局.BackgroundSource = ModernPanel1
        P_插件列表区域.BackgroundSource = 管理内容布局
        UDLV_插件列表.BackgroundSource = P_插件列表区域
        P_空状态.BackgroundSource = P_插件列表区域
        TLP_空状态.BackgroundSource = P_空状态
        L_空状态标题.BackgroundSource = TLP_空状态
        L_空状态说明.BackgroundSource = TLP_空状态

        MP_插件详情.BackgroundSource = 管理内容布局
        配置详情控件()
        HCL_说明.BackgroundSource = ModernPanel1
        HCL_页面标题.BackgroundSource = ModernPanel1

        AddHandler ModernPanel1.SizeChanged, AddressOf 页面布局尺寸变化
        AddHandler 管理内容布局.SizeChanged, AddressOf 页面布局尺寸变化
        AddHandler 管理工具栏.SizeChanged, AddressOf 页面布局尺寸变化
        AddHandler TLP_空状态.SizeChanged, AddressOf 页面布局尺寸变化
        AddHandler Me.DpiChangedAfterParent, AddressOf 页面布局尺寸变化
        更新页面布局()
    End Sub

    Private Sub 页面布局尺寸变化(sender As Object, e As EventArgs)
        更新页面布局()
    End Sub

    Private Sub 更新页面布局()
        If 管理页正在排版 OrElse IsDisposed OrElse Disposing OrElse 当前插件设置页 IsNot Nothing Then Return
        管理页正在排版 = True
        Try
            Dim compact = ModernPanel1.ClientSize.Height < 410
            ModernPanel1.Padding = If(compact, New Padding(8), New Padding(20))
            ' 设计器用子控件的位置预览间距，运行时再设置内边距，避免保存窗体时重复计入偏移。
            管理工具栏.Padding = If(compact, New Padding(0, 4, 0, 4), New Padding(0, 10, 0, 10))
            HCL_说明.Visible = Not compact
            HCL_页面标题.ToolTipText = If(compact, HCL_说明.Text, "")
            更新管理工具栏布局()
            更新管理双栏布局()
            更新空状态布局()
        Finally
            管理页正在排版 = False
        End Try
    End Sub

    Private Sub 更新管理双栏布局()
        Dim width = 管理内容布局.ClientSize.Width
        Dim height = 管理内容布局.ClientSize.Height
        If width <= 0 OrElse height <= 0 Then Return

        Dim gap = 10
        Const minimumListWidth = 470
        Const minimumDetailWidth = 280
        MP_插件详情.Padding = If(height < 315, New Padding(12, 4, 12, 6), New Padding(20))
        If width < minimumListWidth + gap + minimumDetailWidth Then
            ' 放大后可用逻辑宽度不足时，上下排列，两个区域均可独立滚动。
            Dim listHeight = Math.Max(1, Math.Min(height - gap - 94, Math.Max(94, CInt((height - gap) * 0.42R))))
            P_插件列表区域.SetBounds(0, 0, width, listHeight)
            MP_插件详情.SetBounds(0, listHeight + gap, width, Math.Max(1, height - listHeight - gap))
            Return
        End If

        Dim detailWidth = Math.Max(minimumDetailWidth, CInt(Math.Round(width * 0.31R)))
        Dim listWidth = Math.Max(1, width - gap - detailWidth)

        P_插件列表区域.SetBounds(0, 0, listWidth, height)
        MP_插件详情.SetBounds(listWidth + gap, 0, detailWidth, height)
    End Sub

    Private Sub 更新管理工具栏布局()
        Dim clientWidth = 管理工具栏.ClientSize.Width
        Dim clientHeight = 管理工具栏.ClientSize.Height
        If clientWidth <= 0 OrElse clientHeight <= 0 Then Return

        Dim small = clientWidth < 590
        Dim gap = If(small, 6, 10)
        Dim x = 0, y = 0
        Dim buttons = {MB_打开目录, MB_刷新, MB_切换启用, MB_上移, MB_下移, MB_重启应用}
        Dim widths = {130, 70, 100, 65, 65, 110}
        Dim rowHeight = MB_打开目录.Height
        MB_打开目录.Text = If(small, "目录", "打开插件目录")
        MB_重启应用.Text = If(small, "重启", "重启并应用")
        MB_打开目录.ToolTipText = If(small, "打开插件目录", "")
        MB_重启应用.ToolTipText = If(small, "重启并应用", "")
        更新启停文字(获取选中插件())
        For index = 0 To buttons.Length - 1
            Dim button = buttons(index)
            button.Width = If(small, 56, widths(index))
            If x > 0 AndAlso x + button.Width > clientWidth Then
                x = 0
                y += rowHeight + gap
            End If
            button.Location = New Point(x, y)
            x += button.Width + gap
        Next
        Dim contentHeight = y + rowHeight
        Dim barHeight = contentHeight + 管理工具栏.Padding.Vertical
        If 管理工具栏.Height <> barHeight Then 管理工具栏.Height = barHeight
        FLP_管理操作.SetBounds(0, 管理工具栏.Padding.Top, If(y > 0, clientWidth, x - gap), contentHeight)
        Dim compact = y > 0 OrElse clientWidth - x < 260
        HCL_概览.Visible = Not compact
        If Not compact Then HCL_概览.SetBounds(x, 管理工具栏.Padding.Top, clientWidth - x, rowHeight)
        If 当前插件设置页 Is Nothing Then
            界面主题_v6.更新插件标题(HCL_页面标题, If(compact, "<span style=""font-size:13; color:Silver"">插件管理</span>   " & 概览原文, 页面标题文本))
        End If
    End Sub

    Private Sub 更新启停文字(plugin As 插件信息_v6)
        Dim verb = If(plugin IsNot Nothing AndAlso plugin.已启用, "停用", "启用")
        Dim small = 管理工具栏.ClientSize.Width < 590
        MB_切换启用.Text = If(small, verb, verb & "插件")
        MB_切换启用.ToolTipText = If(small, verb & "插件", "")
    End Sub

    Private Sub 更新空状态布局()
        Dim width = TLP_空状态.ClientSize.Width
        Dim height = TLP_空状态.ClientSize.Height
        If width <= 0 OrElse height <= 0 Then Return

        Dim titleHeight = 44
        Dim descriptionHeight = 38
        Dim y = Math.Max(0, (height - titleHeight - descriptionHeight) \ 2)

        L_空状态标题.SetBounds(0, y, width, titleHeight)
        L_空状态说明.SetBounds(0, y + titleHeight, width, descriptionHeight)
    End Sub

    Private Shared Function 是设计器宿主() As Boolean
        If LicenseManager.UsageMode = LicenseUsageMode.Designtime Then Return True

        Dim processName = Process.GetCurrentProcess().ProcessName
        Return processName.Equals("devenv", StringComparison.OrdinalIgnoreCase) OrElse
               processName.StartsWith("DesignToolsServer", StringComparison.OrdinalIgnoreCase) OrElse
               processName.StartsWith("XDesProc", StringComparison.OrdinalIgnoreCase)
    End Function

    Private Sub 释放运行时资源()
        关闭当前插件设置页()
        插件资料菜单?.Close()
        插件资料菜单?.Dispose()
        If 已订阅插件列表变化 Then
            RemoveHandler 界面主题_v6.主题已更改, AddressOf 应用详情配色
            RemoveHandler GlobalOptions.UIScaleChanged, AddressOf 详情尺寸变化
            RemoveHandler 界面主题_v6.插件字体或动画已更改, AddressOf 更新详情布局
            RemoveHandler 插件管理.插件列表已变化, AddressOf 插件列表变化
            已订阅插件列表变化 = False
        End If
    End Sub

    Private Sub Form_v6_插件管理_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If 是设计器宿主() Then Exit Sub
        刷新列表(重新扫描:=False)
    End Sub

    Private Sub 插件列表变化(sender As Object, e As EventArgs)
        If 忽略管理器通知 OrElse IsDisposed Then Exit Sub
        If InvokeRequired Then
            BeginInvoke(Sub() 刷新列表(重新扫描:=False))
        Else
            刷新列表(重新扫描:=False)
        End If
    End Sub

    Private Sub 刷新列表(重新扫描 As Boolean)
        Dim selectedKey = 获取选中插件键()
        If 重新扫描 Then
            忽略管理器通知 = True
            Try
                插件管理.刷新插件目录()
            Finally
                忽略管理器通知 = False
            End Try
        End If

        Dim plugins = 插件管理.获取插件列表()
        快照.Clear()
        For Each plugin In plugins
            快照(plugin.插件键) = plugin
        Next
        更新概览(plugins)

        正在填充列表 = True
        ModernPanel1.SuspendLayout()
        UDLV_插件列表.BeginUpdate()
        Try
            UDLV_插件列表.Items.Clear()
            For index = 0 To plugins.Count - 1
                UDLV_插件列表.Items.Add(创建列表项(plugins(index), index + 1))
            Next

            Dim isEmpty = plugins.Count = 0
            UDLV_插件列表.Visible = Not isEmpty
            P_空状态.Visible = isEmpty
            If isEmpty Then
                P_空状态.BringToFront()
            Else
                Dim targetIndex = plugins.FindIndex(Function(item) String.Equals(item.插件键, selectedKey, StringComparison.OrdinalIgnoreCase))
                targetIndex = If(targetIndex >= 0, targetIndex, 0)
                ' BeginUpdate 期间尚未重建显示行，只能设置数据项的选中状态。
                UDLV_插件列表.Items(targetIndex).Selected = True
                UDLV_插件列表.BringToFront()
            End If
        Finally
            UDLV_插件列表.EndUpdate()
            正在填充列表 = False
            ModernPanel1.ResumeLayout(performLayout:=True)
        End Try
        If 插件设置布局 IsNot Nothing AndAlso 插件设置布局.Visible AndAlso 当前设置页插件标识 <> "" AndAlso
           Not plugins.Any(Function(item) item.Ext设置页插件标识.Contains(当前设置页插件标识, StringComparer.OrdinalIgnoreCase)) Then
            显示插件管理视图()
        ElseIf 插件设置布局 Is Nothing OrElse Not 插件设置布局.Visible Then
            显示选中插件详情()
        End If
        调整列宽()
    End Sub

    Private Sub 更新概览(plugins As IReadOnlyCollection(Of 插件信息_v6))
        Dim enabledCount = 0
        Dim pendingCount = 0
        For Each plugin In plugins
            If plugin.已启用 Then enabledCount += 1
            If plugin.等待重启 Then pendingCount += 1
        Next
        Dim restartText = If(
            pendingCount = 0,
            "<span style=""color:DarkGray"">无需重启</span>",
            $"<span style=""color:Goldenrod"">{pendingCount} 项待重启</span>")
        概览原文 = $"<span style=""color:Silver"">{plugins.Count} 个插件</span>   <span style=""color:YellowGreen"">{enabledCount} 个已启用</span>   {restartText}"
        界面主题_v6.更新插件标题(HCL_概览, 概览原文)
        更新管理工具栏布局()
    End Sub

    Private Function 创建列表项(plugin As 插件信息_v6, displayOrder As Integer) As UltraDetailListView.ListItem
        Dim enabledText = If(plugin.已启用, "启用", "禁用")
        If plugin.等待重启 Then enabledText &= " *"
        Return New UltraDetailListView.ListItem(
            New UltraDetailListView.ListSubItem(displayOrder.ToString()),
            New UltraDetailListView.ListSubItem(enabledText),
            New UltraDetailListView.ListSubItem(空值替代(plugin.显示名称)),
            New UltraDetailListView.ListSubItem(接口类型文本(plugin.接口类型)),
            New UltraDetailListView.ListSubItem(空值替代(plugin.加载状态))
        ) With {.Tag = plugin.插件键}
    End Function

    Private Shared Function 空值替代(value As String) As String
        Return If(String.IsNullOrWhiteSpace(value), "-", value.Trim())
    End Function

    Private Shared Function 接口类型文本(value As 插件接口类型_v6) As String
        Select Case value
            Case 插件接口类型_v6.官方API
                Return "官方 API"
            Case 插件接口类型_v6.ExtAPI
                Return "Ext API"
            Case 插件接口类型_v6.官方与Ext
                Return "官方 + Ext"
            Case Else
                Return "未识别"
        End Select
    End Function

    Private Function 获取选中插件键() As String
        Dim item = UDLV_插件列表.SelectedItem
        Return If(TryCast(item?.Tag, String), "")
    End Function

    Private Function 获取选中插件() As 插件信息_v6
        Dim key = 获取选中插件键()
        Dim plugin As 插件信息_v6 = Nothing
        If key <> "" AndAlso 快照.TryGetValue(key, plugin) Then Return plugin
        Return Nothing
    End Function

#Region "插件详情"

    Private 资料按钮 As ModernButton()
    Private 当前文件位置 As String = ""
    Private 详情排版中 As Boolean
    Private 状态基色 As Color
    Private 提示基色 As Color

    Friend Event 链接点击(address As Uri)
    Friend Event 文件位置点击(path As String)

    ' 路径是字面值，不能把文件名中的 []、() 或 Markdown 标记解析成第二个地址。
    Private NotInheritable Class 文件位置解析器
        Inherits MarkdownParser

        Public Overrides Function Parse(text As String) As MarkdownDocument
            Dim doc As New MarkdownDocument()
            Dim block As New MarkdownBlock(BlockKind.Paragraph, text)
            block.Inlines.Add(New MarkdownInline(If(Path.IsPathFullyQualified(text), InlineKind.Link, InlineKind.Text), text, text))
            doc.Blocks.Add(block)
            Return doc
        End Function
    End Class

    Private Sub 配置详情控件()
        资料按钮 = {MB_资料链接1, MB_资料链接2, MB_资料链接3, MB_资料链接4, MB_资料链接5, MB_资料链接6}
        P_详情标题栏.BackgroundSource = MP_插件详情
        P_详情滚动区.BackgroundSource = MP_插件详情
        P_详情正文.BackgroundSource = P_详情滚动区
        For Each parent As ModernPanel In {P_详情标题栏, P_详情正文}
            For Each child As Control In parent.Controls
                If TypeOf child Is HtmlColorLabel Then DirectCast(child, HtmlColorLabel).BackgroundSource = parent
                If TypeOf child Is ModernButton Then DirectCast(child, ModernButton).BackgroundSource = parent
            Next
        Next
        P_详情分隔线.BackgroundSource = P_详情正文
        MDV_文件位置.BackgroundSource = P_详情正文

        MDV_文件位置.Parser = New 文件位置解析器()
        For Each button In 资料按钮
            AddHandler button.Click, AddressOf 资料按钮点击
        Next
        For Each action As Control In 资料按钮.Cast(Of Control)().Concat({MB_更多链接, MB_插件设置, DirectCast(MDV_文件位置, Control)})
            AddHandler action.PreviewKeyDown, AddressOf 详情操作预览按键
            AddHandler action.KeyDown, AddressOf 详情操作按键
            AddHandler action.Enter, AddressOf 详情操作获得焦点
        Next
        AddHandler P_详情正文.SizeChanged, AddressOf 详情尺寸变化
        AddHandler P_详情正文.VisibleChanged, AddressOf 详情尺寸变化
        AddHandler P_详情标题栏.SizeChanged, AddressOf 详情尺寸变化
        AddHandler MDV_文件位置.ContentHeightChanged, AddressOf 详情尺寸变化
    End Sub

    Private Sub 显示选中插件详情(Optional preferredPlugin As 插件信息_v6 = Nothing)
        ' SuspendLayout 只合并 WinForms 布局。LakeUI 的子窗口还有各自的呈现表面，
        ' 批量提交可避免上一项的标题和下一项的元数据交替出现在同一帧。
        Using scope = If(MP_插件详情.IsHandleCreated, D3D_PaintBridge.BeginRenderUpdate(MP_插件详情), Nothing)
            详情排版中 = True
            P_详情正文.SuspendLayout()
            Try
                绑定插件详情(If(preferredPlugin, 获取选中插件()))
            Finally
                P_详情正文.ResumeLayout(False)
                详情排版中 = False
            End Try
            更新详情布局()
        End Using
    End Sub

    Private Sub 绑定插件详情(plugin As 插件信息_v6)
        Dim enabled = plugin IsNot Nothing AndAlso plugin.已启用
        Dim pending = plugin IsNot Nothing AndAlso plugin.等待重启
        Dim usesExt = plugin IsNot Nothing AndAlso
            (plugin.接口类型 = 插件接口类型_v6.ExtAPI OrElse plugin.接口类型 = 插件接口类型_v6.官方与Ext)

        更新启停文字(plugin)
        界面主题_v6.更新插件前景(MB_切换启用, If(enabled, 界面配色_v6.危险操作色, 界面配色_v6.成功提示色), True)
        MB_切换启用.Enabled = plugin IsNot Nothing
        MB_上移.Enabled = plugin IsNot Nothing AndAlso UDLV_插件列表.SelectedIndex > 0
        MB_下移.Enabled = plugin IsNot Nothing AndAlso UDLV_插件列表.SelectedIndex >= 0 AndAlso UDLV_插件列表.SelectedIndex < UDLV_插件列表.Items.Count - 1
        MB_插件设置.Enabled = plugin IsNot Nothing AndAlso plugin.已加载 AndAlso plugin.Ext设置页插件标识.Count > 0
        MB_插件设置.AccessibleDescription = If(MB_插件设置.Enabled, "打开插件设置", "当前插件没有可用的设置页")

        Dim emptyTitle = If(快照.Count = 0, "暂无插件", "未选择")
        HCL_插件状态.Text = If(plugin Is Nothing, emptyTitle, If(pending, "等待重启", If(enabled, "已启用", "已停用")))
        状态基色 = If(pending, 界面配色_v6.等待提示色, If(enabled, 界面配色_v6.成功提示色, 界面配色_v6.次要文本色))
        Dim title = If(plugin Is Nothing, If(快照.Count = 0, "插件目录为空", "请选择一个插件"), 空值替代(plugin.显示名称))
        Dim meta = plugin?.扩展元数据
        Dim path = If(plugin Is Nothing, 插件管理.插件文件夹路径, 空值替代(plugin.文件路径))
        If Not String.Equals(path, 当前文件位置, StringComparison.OrdinalIgnoreCase) Then P_详情滚动区.ScrollTo(0, 0)

        HCL_插件名称.Text = 界面主题_v6.标签纯文本(title)
        HCL_插件文件名.Text = 界面主题_v6.标签纯文本(空值替代(plugin?.文件名))
        HCL_插件描述.Text = 界面主题_v6.标签纯文本(meta?.描述)
        HCL_插件作者.Text = 界面主题_v6.标签纯文本(meta?.作者)
        HCL_插件贡献者.Text = 界面主题_v6.标签纯文本(meta?.贡献者)
        HCL_插件许可.Text = 界面主题_v6.标签纯文本(meta?.许可证)
        绑定资料链接(If(meta?.链接, Array.Empty(Of KeyValuePair(Of String, Uri))()))
        HCL_接口类型.Text = If(plugin Is Nothing, "-", 接口类型文本(plugin.接口类型))
        HCL_插件版本.Text = 界面主题_v6.标签纯文本(空值替代(plugin?.插件版本))
        HCL_加载状态.Text = 界面主题_v6.标签纯文本(空值替代(plugin?.加载状态))
        Dim noSdk = If(plugin Is Nothing, "-", "不适用")
        HCL_SDK引用.Text = If(usesExt, 界面主题_v6.标签纯文本(空值替代(plugin.ExtSDK程序集版本)), noSdk)
        HCL_最低API.Text = If(usesExt, 界面主题_v6.标签纯文本(空值替代(plugin.ExtAPI最低版本)), noSdk)
        HCL_插件ID.Text = If(plugin Is Nothing OrElse plugin.Ext插件标识.Count = 0, "-", 界面主题_v6.标签纯文本(String.Join("、", plugin.Ext插件标识)))
        HCL_程序集版本.Text = 界面主题_v6.标签纯文本(空值替代(plugin?.程序集版本))
        If 当前文件位置 <> path Then
            当前文件位置 = path
            MDV_文件位置.TabStop = IO.Path.IsPathFullyQualified(path)
            MDV_文件位置.SetMarkdownImmediate(path, resetScroll:=True, clearSelectionOnApply:=True)
        End If
        设置运行提示(plugin)
        应用详情配色()
    End Sub

    Private Sub 设置运行提示(plugin As 插件信息_v6)
        Dim errors As New List(Of String)
        If Not String.IsNullOrWhiteSpace(plugin?.加载错误) Then errors.Add($"加载错误：{plugin.加载错误}")
        If Not String.IsNullOrWhiteSpace(plugin?.元数据错误) Then errors.Add($"元数据错误：{plugin.元数据错误}")
        Dim configError = 插件管理.获取配置错误()
        If Not String.IsNullOrWhiteSpace(configError) Then errors.Add($"配置错误：{configError}")
        提示基色 = Color.Empty
        If errors.Count > 0 Then
            HCL_运行提示标题.Text = If(plugin Is Nothing, "配置异常", "需要处理")
            HCL_运行提示.Text = 界面主题_v6.标签纯文本(String.Join(Environment.NewLine, errors))
            提示基色 = 界面配色_v6.错误文本色
        ElseIf plugin Is Nothing Then
            HCL_运行提示标题.Text = If(快照.Count = 0, "安装插件", "使用提示")
            HCL_运行提示.Text = If(快照.Count = 0, "拖放 *.3fui.dll 到本页安装并启用。手动放入目录后，刷新并启用插件。", "从列表选择插件后，可查看接口、版本和加载信息。")
        ElseIf plugin.等待重启 Then
            HCL_运行提示标题.Text = "等待应用"
            HCL_运行提示.Text = If(plugin.有待安装更新, "插件更新已经暂存，重启应用后会在加载插件前完成替换。", "启用状态已经保存，重启应用后生效。")
            提示基色 = 界面配色_v6.等待提示色
        Else
            HCL_运行提示标题.Text = "运行状态"
            HCL_运行提示.Text = "未发现加载错误。处理顺序的调整会立即用于下一次插件事件。"
        End If
    End Sub

    ' 固定文字由宿主按设计器快照换色，运行时状态和链接从同一套主题取色。
    Private Sub 应用详情配色()
        If IsDisposed OrElse Disposing OrElse 资料按钮 Is Nothing Then Return
        Dim primary = 界面主题_v6.获取当前主题前景色(界面配色_v6.主要操作色, 6.0R)
        Dim subtle = 界面主题_v6.获取当前主题前景色(界面配色_v6.次要文本色)
        Dim tint = UDLV_插件列表.SelectionRectFillColor.A
        HCL_插件状态.ForeColor = 界面主题_v6.获取当前主题前景色(状态基色)
        HCL_插件状态.BackColor1 = Color.FromArgb(tint, HCL_插件状态.ForeColor)
        MB_插件设置.ForeColor = If(MB_插件设置.Enabled, primary, subtle)
        MB_插件设置.DisabledOverlayColor = Color.Transparent
        MDV_文件位置.LinkColor = primary
        P_详情分隔线.BackColor1 = UDLV_插件列表.HeaderBorderColor
        HCL_运行提示标题.ForeColor = If(提示基色.IsEmpty, subtle, 界面主题_v6.获取当前主题前景色(提示基色))
        HCL_运行提示.BackColor1 = If(提示基色.IsEmpty, UDLV_插件列表.ScrollBarTrackColor, Color.FromArgb(tint, HCL_运行提示标题.ForeColor))
        For Each button In 资料按钮.Append(MB_更多链接)
            button.ForeColor = primary
            button.BackColor1 = Color.FromArgb(tint, primary)
        Next
    End Sub

    Private Sub 绑定资料链接(links As IReadOnlyList(Of KeyValuePair(Of String, Uri)))
        ' LakeUI 关闭动画仍会读取旧的菜单项，必须在换数据前结束旧弹层。
        Dim duration = 插件资料菜单.AnimationDuration
        Try
            插件资料菜单.AnimationDuration = 0
            插件资料菜单.Close()
        Finally
            插件资料菜单.AnimationDuration = duration
        End Try
        插件资料菜单.Items.Clear()
        For i = 0 To 资料按钮.Length - 1
            Dim button = 资料按钮(i)
            button.Visible = i < links.Count
            button.Tag = If(i < links.Count, links(i).Value, Nothing)
            button.AccessibleName = If(i < links.Count, links(i).Key.ReplaceLineEndings(" "), "")
            button.Text = button.AccessibleName.Replace("&", "&&")
            button.ToolTipText = If(i < links.Count, links(i).Value.AbsoluteUri, "")
        Next
        For Each pair In links.Skip(资料按钮.Length)
            Dim item As New ModernContextMenu.ModernMenuItem(pair.Key.ReplaceLineEndings(" "))
            Dim address = pair.Value
            AddHandler item.Click, Sub() RaiseEvent 链接点击(address)
            插件资料菜单.Items.Add(item)
        Next
        MB_更多链接.Visible = 插件资料菜单.Items.Count > 0
    End Sub

    Private Sub 资料按钮点击(sender As Object, e As EventArgs) Handles MB_更多链接.Click
        Dim button = DirectCast(sender, ModernButton)
        If button Is MB_更多链接 Then
            界面主题_v6.应用插件菜单主题(插件资料菜单)
            插件资料菜单.Show(button, 0, button.DeviceLayout.Height)
        ElseIf TypeOf button.Tag Is Uri Then
            RaiseEvent 链接点击(DirectCast(button.Tag, Uri))
        End If
    End Sub

    Private Sub 点击文件位置(sender As Object, e As LakeUI.LinkClickedEventArgs) Handles MDV_文件位置.LinkClicked
        If e.LinkText = 当前文件位置 AndAlso Path.IsPathFullyQualified(当前文件位置) Then RaiseEvent 文件位置点击(当前文件位置)
    End Sub

    Private Sub 详情操作预览按键(sender As Object, e As PreviewKeyDownEventArgs)
        If e.KeyCode = Keys.Enter OrElse e.KeyCode = Keys.Space Then e.IsInputKey = True
    End Sub

    Private Sub 详情操作按键(sender As Object, e As KeyEventArgs)
        If e.KeyData <> Keys.Enter AndAlso e.KeyData <> Keys.Space Then Return
        e.SuppressKeyPress = True
        If sender Is MDV_文件位置 Then
            If Path.IsPathFullyQualified(当前文件位置) Then RaiseEvent 文件位置点击(当前文件位置)
        ElseIf sender Is MB_插件设置 Then
            MB_插件设置_Click(sender, EventArgs.Empty)
        Else
            资料按钮点击(sender, EventArgs.Empty)
        End If
    End Sub

    Private Sub 详情操作获得焦点(sender As Object, e As EventArgs)
        Dim child = DirectCast(sender, Control)
        If child.Parent IsNot P_详情正文 Then Return
        Dim current = P_详情滚动区.VerticalScrollOffset
        Dim viewport = P_详情滚动区.DeviceLayout.ClientSize.Height
        P_详情滚动区.ScrollTo(0, Math.Clamp(current, Math.Min(child.Top, Math.Max(0, child.Bottom - viewport)), child.Top))
    End Sub

    Private Sub 详情尺寸变化(sender As Object, e As EventArgs)
        更新详情布局()
    End Sub

    ' 只有这一张透明正文板跟着 ModernPanel 滚动。内部坐标和文本测量统一使用设备像素。
    Private Sub 更新详情布局()
        If 详情排版中 OrElse Disposing OrElse IsDisposed OrElse 资料按钮 Is Nothing Then Return
        Dim body As Control = P_详情正文
        Dim scale = D3D_D2DInterop.GetCurrentDpiScale(body)
        Dim width = Math.Min(body.ClientSize.Width, P_详情滚动区.DeviceLayout.ClientSize.Width - CInt(15 * scale))
        If width <= 0 Then Return
        详情排版中 = True
        body.SuspendLayout()
        Try
            Dim gap = CInt(Math.Ceiling(6 * scale))
            Dim y = 0
            Dim lineHeight = CInt(Math.Ceiling(32 * scale))
            Dim keyWidth = Math.Min(width \ 2, Math.Max(CInt(88 * scale), HCL_SDK引用标题.GetPreferredSizeForText(HCL_SDK引用标题.Text, Size.Empty).Width + gap))
            Dim head As Control = P_详情标题栏
            Dim gear As Control = MB_插件设置
            Dim badge As Control = HCL_插件状态
            Dim titleWidth = HCL_详情标题.GetPreferredSizeForText(HCL_详情标题.Text, Size.Empty).Width + gap
            Dim badgeWidth = Math.Max(CInt(72 * scale), HCL_插件状态.GetPreferredSizeForText(HCL_插件状态.Text, Size.Empty).Width + 2 * gap)
            Dim gearLeft = Math.Max(0, Math.Min(titleWidth, head.ClientSize.Width - badgeWidth - gear.Width - gap))
            DirectCast(HCL_详情标题, Control).SetBounds(0, 0, gearLeft, head.ClientSize.Height)
            gear.Location = New Point(gearLeft, (head.ClientSize.Height - gear.Height) \ 2)
            badge.SetBounds(head.ClientSize.Width - badgeWidth, (head.ClientSize.Height - badge.Height) \ 2, badgeWidth, badge.Height)

            y = 排列详情文本(HCL_插件名称, 0, y, width, lineHeight, gap)
            y = 排列详情文本(HCL_插件文件名, 0, y, width, 0, gap)
            y = 排列详情文本(HCL_插件描述, 0, y, width, 0, gap)
            Dim shortKey = Math.Min(keyWidth, CInt(58 * scale))
            y = 排列详情字段(HCL_插件作者标题, HCL_插件作者, y, width, shortKey, 0, gap)
            y = 排列详情字段(HCL_插件贡献者标题, HCL_插件贡献者, y, width, shortKey, 0, gap)
            y = 排列详情字段(HCL_插件许可标题, HCL_插件许可, y, width, shortKey, 0, gap)

            Dim x = 0
            For Each button In 资料按钮.Append(MB_更多链接)
                If button.Tag Is Nothing AndAlso (button IsNot MB_更多链接 OrElse 插件资料菜单.Items.Count = 0) Then Continue For
                Dim view As Control = button
                Dim caption = If(button Is MB_更多链接, button.Text, button.AccessibleName)
                Dim desired = 按钮文字宽度(caption, view.Font, scale)
                If TypeOf button.Tag Is Uri Then
                    Dim shortened = desired + 3 * gap > width
                    Dim address = DirectCast(button.Tag, Uri).AbsoluteUri
                    Dim display = If(shortened, 缩短链接标题(caption, view.Font, scale, width - 3 * gap), caption)
                    button.Text = display.Replace("&", "&&")
                    button.ToolTipText = If(shortened, caption & Environment.NewLine & address, address)
                End If
                Dim btnWidth = Math.Min(width, desired + 3 * gap)
                If x > 0 AndAlso x + btnWidth > width Then
                    x = 0
                    y += lineHeight
                End If
                view.SetBounds(x, y, btnWidth, lineHeight - gap)
                x += btnWidth + gap
            Next
            If x > 0 Then y += lineHeight
            DirectCast(P_详情分隔线, Control).SetBounds(0, y + gap, width, Math.Max(1, CInt(scale)))
            y += gap * 2

            y = 排列详情字段(HCL_接口类型标题, HCL_接口类型, y, width, keyWidth, lineHeight, gap)
            y = 排列详情字段(HCL_插件版本标题, HCL_插件版本, y, width, keyWidth, lineHeight, gap)
            y = 排列详情字段(HCL_加载状态标题, HCL_加载状态, y, width, keyWidth, lineHeight, gap)
            y = 排列详情字段(HCL_SDK引用标题, HCL_SDK引用, y, width, keyWidth, lineHeight, gap)
            y = 排列详情字段(HCL_最低API标题, HCL_最低API, y, width, keyWidth, lineHeight, gap)
            y = 排列详情字段(HCL_插件ID标题, HCL_插件ID, y, width, keyWidth, lineHeight, gap)
            y = 排列详情字段(HCL_程序集版本标题, HCL_程序集版本, y, width, keyWidth, lineHeight, gap)
            y = 排列详情文本(HCL_文件位置标题, 0, y, width, lineHeight, gap)
            Dim file As Control = MDV_文件位置
            file.Width = width
            file.SetBounds(0, y, width, Math.Max(lineHeight, MDV_文件位置.ContentHeight + gap))
            y = 排列详情文本(HCL_运行提示标题, 0, file.Bottom, width, lineHeight, gap)
            body.Height = 排列详情文本(HCL_运行提示, 0, y, width, lineHeight, gap) + gap
        Finally
            body.ResumeLayout(True)
            详情排版中 = False
        End Try
    End Sub

    Private Shared Function 按钮文字宽度(value As String, font As Font, scale As Single) As Integer
        Return D3D_TextInterop.MeasureText(value, font, New Size(Integer.MaxValue, Integer.MaxValue),
            TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine, scale).Width
    End Function

    ' 联系人姓名可能比卡片宽。用文本元素截取，避免从 emoji 或组合字符中间切开。
    Private Shared Function 缩短链接标题(caption As String, font As Font, scale As Single, available As Integer) As String
        Dim starts = Globalization.StringInfo.ParseCombiningCharacters(caption)
        Dim left = 0, right = starts.Length - 1
        While left < right
            Dim mid = (left + right + 1) \ 2
            If 按钮文字宽度(caption.Substring(0, starts(mid)) & "…", font, scale) <= available Then
                left = mid
            Else
                right = mid - 1
            End If
        End While
        Return If(left = 0, "", caption.Substring(0, starts(left))) & "…"
    End Function

    Private Shared Function 排列详情文本(label As HtmlColorLabel, x As Integer, y As Integer,
                                      width As Integer, minimum As Integer, gap As Integer) As Integer
        Dim view As Control = label
        view.Visible = label.Text.Length > 0
        If label.Text.Length = 0 Then Return y
        Dim h = label.GetPreferredSizeForText(label.Text, New Size(Math.Max(1, width), 0)).Height
        view.SetBounds(x, y, width, Math.Max(minimum, h + gap))
        Return view.Bottom
    End Function

    Private Shared Function 排列详情字段(title As HtmlColorLabel, value As HtmlColorLabel, y As Integer,
                                      width As Integer, captionWidth As Integer, minimum As Integer, gap As Integer) As Integer
        Dim bottom = 排列详情文本(value, captionWidth, y, Math.Max(1, width - captionWidth), minimum, gap)
        title.Visible = bottom > y
        If bottom <= y Then Return y
        bottom = 排列详情文本(title, 0, y, Math.Max(1, captionWidth - gap), bottom - y, gap)
        DirectCast(value, Control).Height = bottom - y
        Return bottom
    End Function

    Private Sub 打开资料链接(address As Uri) Handles Me.链接点击
        Try
            Process.Start(New ProcessStartInfo(address.AbsoluteUri) With {.UseShellExecute = True})
        Catch ex As Exception
            ExOverlayMsgBox(FormMain_v6, $"打开插件链接失败：{ex.Message}", MsgBoxStyle.Critical, "插件管理")
        End Try
    End Sub

    Private Async Sub 打开插件位置(path As String) Handles Me.文件位置点击
        If String.Equals(path, 插件管理.插件文件夹路径, StringComparison.OrdinalIgnoreCase) Then
            打开插件目录()
            Return
        End If

        Try
            Dim failures = Await 资源管理器_v6.定位文件Async({path})
            If failures.Count > 0 Then
                ExOverlayMsgBox(FormMain_v6, String.Join(Environment.NewLine, failures), MsgBoxStyle.Exclamation, "无法定位插件文件")
            End If
        Catch ex As Exception
            ExOverlayMsgBox(FormMain_v6, ex.Message, MsgBoxStyle.Exclamation, "无法定位插件文件")
        End Try
    End Sub

#End Region

    Private Sub MB_插件设置_Click(sender As Object, e As EventArgs) Handles MB_插件设置.Click
        Dim plugin = 获取选中插件()
        If plugin Is Nothing OrElse Not plugin.已加载 Then Exit Sub
        Dim pluginId = plugin.Ext设置页插件标识.FirstOrDefault()
        If String.IsNullOrWhiteSpace(pluginId) Then Exit Sub

        Dim page As Control = Nothing
        Try
            page = 插件管理.创建Ext插件设置页(pluginId)
            显示插件设置页(plugin, pluginId, page)
        Catch ex As Exception
            page?.Dispose()
            ExOverlayMsgBox(FormMain_v6, $"打开插件设置失败：{ex.Message}", MsgBoxStyle.Critical, "插件设置")
        End Try
    End Sub

    Private Sub 显示插件设置页(plugin As 插件信息_v6, pluginId As String, page As Control)
        If plugin Is Nothing Then Throw New ArgumentNullException(NameOf(plugin))
        If page Is Nothing OrElse page.IsDisposed Then Throw New ArgumentException("插件设置页无效", NameOf(page))

        关闭当前插件设置页()
        page.Dock = DockStyle.Fill
        page.Margin = Padding.Empty
        P_插件设置内容.Controls.Add(page)
        ' 设置页与普通插件页面一样：仅对约定的 GPU 根容器接入背景来源。
        ' 原生 WinForms 控件继续由插件自行选择不透明背景，不改变既有 SDK 合同。
        Dim gpuRoot = FormMain_v6.查找可绑定背景映射的插件ModernPanel(page)
        If gpuRoot IsNot Nothing AndAlso Not 界面主题_v6.尝试绑定插件底板(gpuRoot, P_插件设置内容) Then
            If SP_UnLock AndAlso 设置_v6.实例对象.SP_毛玻璃模式 > 0 Then
                gpuRoot.BackColor = Color.Transparent
                gpuRoot.BackColor1 = Color.Transparent
            End If
            gpuRoot.BackgroundSource = P_插件设置内容
        End If
        当前插件设置页 = page
        当前设置页插件标识 = pluginId

        Dim displayName = 界面主题_v6.标签纯文本(空值替代(plugin.显示名称))
        界面主题_v6.更新插件标题(HCL_插件设置标题, $"<span style=""font-size:12; color:Silver"">{displayName}</span>   插件设置")
        界面主题_v6.更新插件标题(HCL_页面标题, 设置页面标题文本)
        管理工具栏.Visible = False
        管理内容布局.Visible = False
        HCL_说明.Visible = False
        插件设置布局.Visible = True
        插件设置布局.BringToFront()
        page.Focus()
    End Sub

    Private Sub MB_返回插件详情_Click(sender As Object, e As EventArgs) Handles MB_返回插件详情.Click
        显示插件管理视图()
    End Sub

    Private Sub 显示插件管理视图()
        关闭当前插件设置页()
        If 插件设置布局 IsNot Nothing Then 插件设置布局.Visible = False
        If 管理内容布局 IsNot Nothing Then
            管理内容布局.Visible = True
            管理内容布局.BringToFront()
        End If
        If 管理工具栏 IsNot Nothing Then 管理工具栏.Visible = True
        更新页面布局()
        显示选中插件详情()
    End Sub

    Private Sub 关闭当前插件设置页()
        Dim page = 当前插件设置页
        当前插件设置页 = Nothing
        当前设置页插件标识 = ""
        If page Is Nothing Then Exit Sub
        If page.Parent Is P_插件设置内容 Then P_插件设置内容.Controls.Remove(page)
        If Not page.IsDisposed Then page.Dispose()
    End Sub

    Private Shared Function 确认首次启用插件() As Boolean
        Const 提示标识 As String = "PluginManager.FirstEnableSafety"
        If 设置_v6.实例对象.不再提示列表.Contains(提示标识) Then Return True

        Dim result = ExOverlayMsgBox(
            FormMain_v6,
            "请自行判断插件和下载来源的安全性，只安装和启用您信任的开发者发布的插件。" & Environment.NewLine & Environment.NewLine &
            "插件和 FFmpegFreeUI 拥有相同的系统访问权限，可以读取、修改文件，访问网络或运行其他程序。恶意插件可能窃取数据、破坏文件或损害系统。",
            {"我已了解，继续", "取消"},
            "插件安全提示",
            MsgBoxStyle.Exclamation,
            1)
        If result <> 0 Then Return False
        设置_v6.保存不再提示选择(提示标识)
        Return True
    End Function

    Private Sub MB_切换启用_Click(sender As Object, e As EventArgs) Handles MB_切换启用.Click
        Dim plugin = 获取选中插件()
        If plugin Is Nothing Then Exit Sub
        Dim enable = Not plugin.已启用
        Try
            If enable AndAlso Not 确认首次启用插件() Then Exit Sub
            忽略管理器通知 = True
            Try
                插件管理.设置插件启用状态(plugin.插件键, enable)
            Finally
                忽略管理器通知 = False
            End Try
            刷新列表(重新扫描:=False)
        Catch ex As Exception
            ExOverlayMsgBox(FormMain_v6, $"保存插件状态失败：{ex.Message}", MsgBoxStyle.Critical, "插件管理")
            Exit Sub
        End Try

        Dim result = ExOverlayMsgBox(
            FormMain_v6,
            "插件的启用状态已经保存，需重启程序才能生效。",
            {"立即重启", "稍后"},
            "需要重启",
            MsgBoxStyle.Question,
            1)
        If result = 0 Then FormMain_v6.请求重启应用()
    End Sub

    Private Sub MB_上移_Click(sender As Object, e As EventArgs) Handles MB_上移.Click
        移动选中项(-1)
    End Sub

    Private Sub MB_下移_Click(sender As Object, e As EventArgs) Handles MB_下移.Click
        移动选中项(1)
    End Sub

    Private Sub 移动选中项(direction As Integer)
        Dim index = UDLV_插件列表.SelectedIndex
        Dim target = index + direction
        If index < 0 OrElse target < 0 OrElse target >= UDLV_插件列表.Items.Count Then Exit Sub
        正在填充列表 = True
        Try
            Dim moving = UDLV_插件列表.Items(index)
            UDLV_插件列表.Items.RemoveAt(index)
            UDLV_插件列表.Items.Insert(target, moving)
            moving.Selected = True
        Finally
            正在填充列表 = False
        End Try
        保存当前顺序()
    End Sub

    Private Sub UDLV_插件列表_ItemOrderChanged(sender As Object, e As EventArgs) Handles UDLV_插件列表.ItemOrderChanged
        If Not 正在填充列表 Then 保存当前顺序()
    End Sub

    Private Sub 保存当前顺序()
        Try
            Dim keys = UDLV_插件列表.Items.Select(Function(item) If(TryCast(item.Tag, String), "")).ToList()
            忽略管理器通知 = True
            Try
                插件管理.保存插件处理顺序(keys)
            Finally
                忽略管理器通知 = False
            End Try
            刷新列表(重新扫描:=False)
        Catch ex As Exception
            ExOverlayMsgBox(FormMain_v6, $"保存插件顺序失败：{ex.Message}", MsgBoxStyle.Critical, "插件管理")
        End Try
    End Sub

    Private Sub MB_刷新_Click(sender As Object, e As EventArgs) Handles MB_刷新.Click
        Try
            刷新列表(重新扫描:=True)
            ExFloatingTip(UDLV_插件列表, "插件目录已刷新，手动放入的新插件需在此启用", 1800)
        Catch ex As Exception
            ExOverlayMsgBox(FormMain_v6, $"刷新插件目录失败：{ex.Message}", MsgBoxStyle.Critical, "插件管理")
        End Try
    End Sub

    Private Sub 打开插件目录() Handles MB_打开目录.Click
        Try
            Directory.CreateDirectory(插件管理.插件文件夹路径)
            Dim startInfo As New ProcessStartInfo With {.FileName = "explorer.exe", .UseShellExecute = True}
            startInfo.ArgumentList.Add(插件管理.插件文件夹路径)
            Process.Start(startInfo)
        Catch ex As Exception
            ExOverlayMsgBox(FormMain_v6, $"打开插件目录失败：{ex.Message}", MsgBoxStyle.Critical, "插件管理")
        End Try
    End Sub

    Private Sub MB_重启应用_Click(sender As Object, e As EventArgs) Handles MB_重启应用.Click
        Dim result = ExOverlayMsgBox(FormMain_v6, "确定要重启 FFmpegFreeUI 以应用插件变更吗？", {"重启", "取消"}, "重启应用", MsgBoxStyle.Question, 1)
        If result = 0 Then FormMain_v6.请求重启应用()
    End Sub

    Private Sub UDLV_插件列表_SelectedIndexChanged(sender As Object, e As EventArgs) Handles UDLV_插件列表.SelectedIndexChanged
        If Not 正在填充列表 Then 显示选中插件详情()
    End Sub

    Private Sub 注册插件拖放目标(target As Control)
        target.AllowDrop = True
        AddHandler target.DragEnter, AddressOf 插件拖放_DragEnter
        AddHandler target.DragDrop, AddressOf 插件拖放_DragDrop
        For Each child As Control In target.Controls
            注册插件拖放目标(child)
        Next
    End Sub

    Private Sub 插件拖放_DragEnter(sender As Object, e As DragEventArgs)
        Dim files = 获取拖放文件(e.Data)
        If files.Any(Function(file) 插件管理.是插件程序集文件(file)) Then e.Effect = DragDropEffects.Copy
    End Sub

    Private Sub 插件拖放_DragDrop(sender As Object, e As DragEventArgs)
        Dim files = 获取拖放文件(e.Data)
        If Not files.Any(Function(file) 插件管理.是插件程序集文件(file)) Then Exit Sub

        Dim existing = files.
            Where(Function(source) 插件管理.是插件程序集文件(source) AndAlso File.Exists(source) AndAlso 是不同位置的已安装文件(source)).
            Select(Function(file) Path.GetFileName(file)).
            Distinct(StringComparer.OrdinalIgnoreCase).
            ToList()
        Dim replaceExisting = False
        If existing.Count > 0 Then
            Dim choice = ExOverlayMsgBox(
                FormMain_v6,
                $"插件目录中已有同名文件：{文件名摘要(existing)}{Environment.NewLine}已加载的插件会先暂存更新，并在重启时安全替换。",
                {"替换已有插件", "仅安装新插件", "取消"},
                "安装插件",
                MsgBoxStyle.Question,
                2)
            If choice = 2 OrElse choice < 0 Then Exit Sub
            replaceExisting = choice = 0
        End If

        Dim installResult As 插件安装结果_v6
        Try
            installResult = 插件管理.安装插件文件(files, replaceExisting, AddressOf 确认首次启用插件)
            If installResult.已取消 Then Exit Sub
            If installResult.有变更 Then 刷新列表(重新扫描:=True)
        Catch ex As Exception
            ExOverlayMsgBox(FormMain_v6, $"安装插件失败：{ex.Message}", MsgBoxStyle.Critical, "插件管理")
            Exit Sub
        End Try

        Dim summary = 创建安装结果摘要(installResult)
        If installResult.有变更 Then
            Dim choice = ExOverlayMsgBox(
                FormMain_v6,
                summary & Environment.NewLine & Environment.NewLine & "重启后应用插件变更，是否立即重启？",
                {"立即重启", "稍后"},
                "插件已安装",
                If(installResult.错误.Count > 0, MsgBoxStyle.Exclamation, MsgBoxStyle.Question),
                1)
            If choice = 0 Then FormMain_v6.请求重启应用()
        Else
            ExOverlayMsgBox(FormMain_v6, summary, If(installResult.错误.Count > 0, MsgBoxStyle.Critical, MsgBoxStyle.Information), "未安装插件")
        End If
    End Sub

    Private Shared Function 获取拖放文件(data As IDataObject) As List(Of String)
        If data Is Nothing OrElse Not data.GetDataPresent(DataFormats.FileDrop) Then Return New List(Of String)
        Dim values = TryCast(data.GetData(DataFormats.FileDrop), String())
        If values Is Nothing Then Return New List(Of String)
        Return values.Where(Function(value) Not String.IsNullOrWhiteSpace(value)).ToList()
    End Function

    Private Shared Function 是不同位置的已安装文件(source As String) As Boolean
        Try
            Dim target = Path.Combine(插件管理.插件文件夹路径, Path.GetFileName(source))
            Return File.Exists(target) AndAlso Not String.Equals(Path.GetFullPath(source), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase)
        Catch
            Return False
        End Try
    End Function

    Private Shared Function 创建安装结果摘要(result As 插件安装结果_v6) As String
        Dim parts As New List(Of String)
        If result.已安装文件.Count > 0 Then parts.Add($"已安装并启用 {result.已安装文件.Count} 个新插件：{文件名摘要(result.已安装文件)}")
        If result.待重启替换文件.Count > 0 Then parts.Add($"已暂存 {result.待重启替换文件.Count} 个插件更新：{文件名摘要(result.待重启替换文件)}")
        If result.已跳过文件.Count > 0 Then parts.Add($"已跳过 {result.已跳过文件.Count} 个已有文件：{文件名摘要(result.已跳过文件)}")
        If result.无效文件.Count > 0 Then parts.Add($"不是 *.3fui.dll，已忽略：{文件名摘要(result.无效文件)}")
        If result.错误.Count > 0 Then parts.Add("失败：" & 文件名摘要(result.错误))
        If parts.Count = 0 Then parts.Add("拖放内容中没有可安装的插件文件。")
        Return String.Join(Environment.NewLine, parts)
    End Function

    Private Shared Function 文件名摘要(files As IEnumerable(Of String)) As String
        Dim values = files.Where(Function(value) Not String.IsNullOrWhiteSpace(value)).Take(4).ToList()
        Dim total = files.Count(Function(value) Not String.IsNullOrWhiteSpace(value))
        Dim text = String.Join("、", values)
        If total > values.Count Then text &= $" 等 {total} 个"
        Return text
    End Function

    Private Sub UDLV_插件列表_SizeChanged(sender As Object, e As EventArgs) Handles UDLV_插件列表.SizeChanged
        调整列宽()
    End Sub

    Private Sub 调整列宽()
        If UDLV_插件列表.Columns.Count < 5 Then Return
        ' LakeUI 容器按逻辑单位布局，列表列宽与可用内容宽度都按设备像素计算。
        Dim scale = LakeUI.D3D_D2DInterop.GetCurrentDpiScale(UDLV_插件列表)
        Dim available = UDLV_插件列表.DeviceLayout.ClientSize.Width - UDLV_插件列表.DeviceLayout.Padding.Horizontal -
                        CInt((UDLV_插件列表.ScrollBarWidth + 4) * scale)
        If available <= 0 Then Return
        Dim narrow = available < CInt(423 * scale)
        Dim shortList = UDLV_插件列表.DeviceLayout.ClientSize.Height < CInt(130 * scale)
        With UDLV_插件列表
            .HeaderHeight = If(shortList, 28, 40)
            .ContentPadding = If(shortList, New Padding(0, 2, 0, 2), New Padding(0, 10, 0, 10))
            .ItemPadding = If(shortList, New Padding(8, 3, 5, 3), New Padding(10, 6, 10, 6))
        End With
        With UDLV_插件列表.Columns
            .Item(0).Width = CInt(If(narrow, 44, 48) * scale)
            .Item(1).Width = CInt(If(narrow, 52, 56) * scale)
            .Item(3).Width = CInt(If(narrow, 76, 84) * scale)
            .Item(4).Width = CInt(If(narrow, 78, 100) * scale)
            Dim fixedWidth = .Item(0).Width + .Item(1).Width + .Item(3).Width + .Item(4).Width
            .Item(2).Width = Math.Max(CInt(96 * scale), available - fixedWidth)
        End With
    End Sub
End Class
