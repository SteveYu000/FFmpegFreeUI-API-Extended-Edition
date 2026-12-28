Imports System.Threading.Tasks
Imports System.IO
Imports LakeUI
Imports 完成文件查询 = FFmpegFreeUI.旧版兼容编码队列展示策略_v6.完成文件查询

Public Class Form_v6_编码队列
    Private DPI As Single = 1.0F
    Private Shared ReadOnly 非任务列常用文本 As String() = {"正在处理", "100.0%", "1000%", "99.00 GB - 99.0 GB", "质量0", "100.00 Mbps", "99h99m99s - 99h99m99s"}
    Private Const 任务名称列最小宽度基准 As Integer = 96
    Private Const 列宽滚动条预留宽度基准 As Integer = 18
    Private Const 列宽文本预留宽度基准 As Integer = 20

    Private ReadOnly 任务行 As New Dictionary(Of String, UltraDetailListView.ListItem)
    Private ReadOnly 待查文件 As New Queue(Of 完成文件查询)
    Private ReadOnly 文件查询取消源 As New Threading.CancellationTokenSource
    Private 正在查询文件 As Boolean
    Private ReadOnly 展示策略 As I编码队列展示策略_v6 = New 旧版兼容编码队列展示策略_v6(AddressOf 待查文件.Enqueue)
    Private WithEvents 列宽调整计时器 As New System.Windows.Forms.Timer With {.Interval = 80}
    Private 上次列宽有效总宽度 As Integer = -1
    Private 上次列宽Dpi As Single = -1
    Private 正在刷新列表 As Boolean = False
    Private 插件工具栏目标已注册 As Boolean
    Private 正在排列顶栏 As Boolean
    Private 顶栏按钮已换行 As Boolean
    Private 正在定位文件 As Boolean
    Private 原生右键菜单项 As ModernContextMenu.ModernMenuItem()
    Private 右键菜单已应用插件内容 As Boolean
    ' ID 与 Ext SDK 的 ExtFFmpegFreeUIEncodingQueueMenuTargets 定义对应。
    Private ReadOnly 原生右键菜单目标 As (Id As String, Execute As Action)() = {
        ("ext.context-menu.encoding-queue.open-task-log", New Action(AddressOf 打开任务日志)),
        ("ext.context-menu.encoding-queue.locate-input", Sub() 定位任务文件(仅定位输入:=True)),
        ("ext.context-menu.encoding-queue.locate-output", Sub() 定位任务文件(仅定位输入:=False)),
        ("ext.context-menu.encoding-queue.copy-command-line", New Action(AddressOf 复制选中任务命令行)),
        ("ext.context-menu.encoding-queue.view-task-parameters", New Action(AddressOf 查看任务参数))
    }
    Private ReadOnly 刷新锁 As New Object
    Private ReadOnly 待刷新任务 As New Dictionary(Of String, 编码任务_v6)(StringComparer.Ordinal)
    Private 待刷新整表 As Boolean
    Private 立即刷新已投递 As Boolean
    Private Shared ReadOnly 刷新间隔 As Integer() = {200, 500, 1000, 2000, 3000}
    Private WithEvents 队列刷新计时器 As New System.Windows.Forms.Timer With {.Interval = 1000}

    Private Sub Form_v6_编码队列_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        UltraDetailListView1.Items.Clear()
        UltraDetailListView1.AllowDrop = True
        UltraDetailListView1.AllowDragReorder = True
        调整顶部按钮组居中()
        绑定菜单事件()
        AddHandler 编码队列_v6.队列已变化, AddressOf 队列已变化
        AddHandler 编码队列_v6.任务已更新, AddressOf 任务已更新
        AddHandler 编码队列_v6.任务需立即刷新, AddressOf 请求立即刷新
        AddHandler 界面主题_v6.主题已更改, AddressOf 刷新整表
        刷新整表()
        队列刷新计时器.Start()
        请求校准编码队列列宽()
    End Sub

    Private Sub Form_v6_编码队列_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        DPI = 获取列宽Dpi比例()
        重置列宽校准缓存()
        请求校准编码队列列宽()
    End Sub

    Private Sub Form_v6_编码队列_DpiChanged(sender As Object, e As DpiChangedEventArgs) Handles Me.DpiChanged
        DPI = 获取列宽Dpi比例()
        重置列宽校准缓存()
        请求校准编码队列列宽()
    End Sub

    Private Sub Form_v6_编码队列_FormClosed(sender As Object, e As FormClosedEventArgs) Handles Me.FormClosed
        RemoveHandler 编码队列_v6.队列已变化, AddressOf 队列已变化
        RemoveHandler 编码队列_v6.任务已更新, AddressOf 任务已更新
        RemoveHandler 编码队列_v6.任务需立即刷新, AddressOf 请求立即刷新
        RemoveHandler 界面主题_v6.主题已更改, AddressOf 刷新整表
        队列刷新计时器.Stop()
        队列刷新计时器.Dispose()
        列宽调整计时器.Stop()
        列宽调整计时器.Dispose()
    End Sub

    Private Sub 停止文件查询() Handles Me.Disposed
        If 文件查询取消源.IsCancellationRequested Then Return
        文件查询取消源.Cancel()
        文件查询取消源.Dispose()
        待查文件.Clear()
    End Sub

    Private Sub 队列已变化()
        SyncLock 刷新锁
            待刷新整表 = True
        End SyncLock
        请求立即刷新()
    End Sub

    Private Sub 任务已更新(任务 As 编码任务_v6)
        If 任务 Is Nothing Then Exit Sub
        SyncLock 刷新锁
            待刷新任务(任务.ID) = 任务
        End SyncLock
    End Sub

    Private Sub 队列刷新计时器_Tick(sender As Object, e As EventArgs) Handles 队列刷新计时器.Tick
        队列刷新计时器.Interval = 刷新间隔(Math.Clamp(设置_v6.实例对象.编码队列刷新速度, 0, 刷新间隔.Length - 1))
        刷新待处理更改()
    End Sub

    Private Sub 请求立即刷新()
        If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Exit Sub
        SyncLock 刷新锁
            If 立即刷新已投递 Then Exit Sub
            立即刷新已投递 = True
        End SyncLock
        Try
            ' Coalesce a batch of commands into the next UI turn without waiting for the progress timer.
            BeginInvoke(Sub()
                            SyncLock 刷新锁
                                立即刷新已投递 = False
                            End SyncLock
                            If Not IsDisposed AndAlso Not Disposing Then 刷新待处理更改()
                        End Sub)
        Catch ex As InvalidOperationException
            SyncLock 刷新锁
                立即刷新已投递 = False
            End SyncLock
        End Try
    End Sub

    Private Sub 刷新待处理更改()
        If 正在刷新列表 Then Return
        Dim reload As Boolean
        Dim changed As List(Of 编码任务_v6)
        SyncLock 刷新锁
            reload = 待刷新整表
            If Not reload AndAlso 待刷新任务.Count = 0 Then Exit Sub
            changed = 待刷新任务.Values.ToList()
            待刷新任务.Clear()
            待刷新整表 = False
        End SyncLock
        If reload Then
            刷新整表()
            Exit Sub
        End If
        UltraDetailListView1.BeginUpdate()
        Try
            For Each task In changed
                刷新任务行(task)
            Next
        Finally
            UltraDetailListView1.EndUpdate()
        End Try
        更新标题(编码队列_v6.获取队列快照())
        查询完成文件大小()
    End Sub

    Private Async Sub 刷新整表()
        If 正在刷新列表 Then
            SyncLock 刷新锁
                待刷新整表 = True
            End SyncLock
            Return
        End If
        正在刷新列表 = True
        Dim updating As Boolean
        Try
            Dim snapshot = 编码队列_v6.获取队列快照()
            Dim oldRows = New Dictionary(Of String, UltraDetailListView.ListItem)(任务行)
            UltraDetailListView1.BeginUpdate()
            updating = True
            UltraDetailListView1.Items.Clear()
            任务行.Clear()
            For index = 0 To snapshot.Count - 1
                If IsDisposed OrElse Disposing Then Return
                Dim task = snapshot(index)
                Dim item As UltraDetailListView.ListItem = Nothing
                If Not oldRows.TryGetValue(task.ID, item) Then item = 创建任务行(task)
                ' 复用的行也在挂回列表前更新，避免每次文本变化都使整表高度缓存失效。
                展示策略.应用(task, item)
                UltraDetailListView1.Items.Add(item)
                任务行(task.ID) = item
                If (index + 1) Mod 200 = 0 AndAlso index + 1 < snapshot.Count Then
                    ' Keep the control update suspended across yields so each batch does not rebuild every row.
                    Await System.Threading.Tasks.Task.Yield()
                    If IsDisposed OrElse Disposing Then Return
                End If
            Next
            更新标题(snapshot)
        Catch ex As Exception
            Trace.TraceWarning("刷新编码队列列表失败：" & ex.Message)
        Finally
            If updating AndAlso Not IsDisposed AndAlso Not Disposing Then UltraDetailListView1.EndUpdate()
            正在刷新列表 = False
        End Try
        If IsDisposed OrElse Disposing Then Return
        查询完成文件大小()
        ' 列表分批构建期间仍可能收到进度、文件大小或队列变动。
        刷新待处理更改()
    End Sub

    Private Async Sub 查询完成文件大小()
        If 正在查询文件 OrElse 待查文件.Count = 0 OrElse IsDisposed OrElse Disposing Then Return
        正在查询文件 = True
        Dim token = 文件查询取消源.Token
        Try
            ' 首批优先显示前几行。其后加大批量，减少大队列的布局次数。始终只用一个后台读取者。
            Dim batchSize = 32
            While 待查文件.Count > 0
                Dim batch As New List(Of 完成文件查询)(batchSize)
                While 待查文件.Count > 0 AndAlso batch.Count < batchSize
                    Dim query = 待查文件.Dequeue()
                    If query.仍适用(编码队列_v6.根据ID获取任务(query.任务.ID)) Then batch.Add(query)
                End While
                If batch.Count = 0 Then Exit While
                batchSize = 256
                Dim sizes = Await Task.Run(Function() batch.TakeWhile(Function(q) Not token.IsCancellationRequested).
                                                           Select(Function(q) q.读取大小()).ToArray())
                If token.IsCancellationRequested OrElse IsDisposed OrElse Disposing Then Return

                Dim changed As Boolean = False
                For i = 0 To batch.Count - 1
                    Dim query = batch(i)
                    If Not sizes(i).输出.HasValue OrElse Not query.仍适用(编码队列_v6.根据ID获取任务(query.任务.ID)) Then Continue For
                    query.大小 = sizes(i)
                    changed = True
                    Dim item As UltraDetailListView.ListItem = Nothing
                    If Not 正在刷新列表 AndAlso 任务行.TryGetValue(query.任务.ID, item) Then query.回填大小(item)
                Next
                If Not changed Then Continue While
                If 正在刷新列表 Then
                    ' 整表刷新可能正处于两批之间，等所有行挂回后再用缓存刷新。
                    队列已变化()
                Else
                    UltraDetailListView1.RefreshItems()
                End If
            End While
        Catch ex As Exception
            Trace.TraceWarning("查询已完成任务文件大小失败：" & ex.Message)
        Finally
            正在查询文件 = False
        End Try
    End Sub

    Private Function 创建任务行(task As 编码任务_v6) As UltraDetailListView.ListItem
        Dim item As New UltraDetailListView.ListItem With {.Tag = task.ID}
        For i = 0 To 7
            item.SubItems.Add(New UltraDetailListView.ListSubItem())
        Next
        Return item
    End Function

    Private Sub 刷新任务行(task As 编码任务_v6)
        If task Is Nothing Then Exit Sub
        Dim item As UltraDetailListView.ListItem = Nothing
        If Not 任务行.TryGetValue(task.ID, item) Then Exit Sub
        展示策略.应用(task, item)
        item.InvalidateCache()
    End Sub

    Private Function 获取选中任务ID() As List(Of String)
        Return UltraDetailListView1.SelectedItems.
            Select(Function(item) TryCast(item.Tag, String)).
            Where(Function(id) Not String.IsNullOrWhiteSpace(id)).
            ToList()
    End Function

    Private Function 获取选中任务() As List(Of 编码任务_v6)
        Return 获取选中任务ID().
            Select(AddressOf 编码队列_v6.根据ID获取任务).
            Where(Function(task) task IsNot Nothing).
            ToList()
    End Function

    Private Sub 更新标题(items As List(Of 编码任务_v6))
        Dim running As Integer = 0
        Dim errors As Integer = 0
        Dim completed As Integer = 0
        For Each task In items
            If task.状态 = 编码任务状态_v6.正在处理 OrElse task.状态 = 编码任务状态_v6.已暂停 Then running += 1
            If task.状态 = 编码任务状态_v6.错误 Then errors += 1
            If task.状态 = 编码任务状态_v6.已完成 Then completed += 1
        Next
        Dim 标签颜色 = System.Drawing.ColorTranslator.ToHtml(界面主题_v6.获取当前主题前景色(Color.DarkGray))
        HtmlColorLabel1.Text =
            $"<span style=""color:{标签颜色}"">数量 </span><span style=""font-size:14pt; font-weight:bold; color:CornflowerBlue"">{completed}/{items.Count}</span>" &
            $"   <span style=""color:{标签颜色}"">运行 </span><span style=""font-size:14pt; font-weight:bold; color:YellowGreen"">{running}</span>" &
            $"   <span style=""color:{标签颜色}"">错误 </span><span style=""font-size:14pt; font-weight:bold; color:{界面配色_v6.错误文本色Html}"">{errors}</span>"
    End Sub

    Private Sub 顶栏布局变化(sender As Object, e As EventArgs) Handles Panel1.Layout, Panel1.VisibleChanged, HtmlColorLabel1.TextChanged
        调整顶部按钮组居中()
    End Sub

    Private Sub 调整顶部按钮组居中()
        If 正在排列顶栏 OrElse Panel1 Is Nothing OrElse JustEmptyControl1 Is Nothing OrElse HtmlColorLabel1 Is Nothing OrElse Not Panel1.Visible Then Return
        正在排列顶栏 = True
        Try
            排列顶栏(Panel1.DeviceLayout, JustEmptyControl1.DeviceLayout, HtmlColorLabel1.DeviceLayout)
        Finally
            正在排列顶栏 = False
        End Try
    End Sub

    Private Sub 排列顶栏(toolbar As Control, spacer As Control, status As Control)
        ' LakeUI 的逻辑尺寸不能与 WinForms 插件槽的像素宽度混算。统一读取、写入设备像素。
        Dim leftWidth = toolbar.Padding.Left
        Dim groupWidth = 0
        Dim inGroup = False
        ' DockStyle.Left 按控件集合的逆序排列。间隔前属于菜单，间隔后属于居中按钮组。
        For index = toolbar.Controls.Count - 1 To 0 Step -1
            Dim item As Control = toolbar.Controls(index)
            If item Is spacer Then
                inGroup = True
            ElseIf item IsNot status AndAlso item.Visible Then
                If inGroup Then
                    groupWidth += item.Width
                Else
                    leftWidth += item.Width
                End If
            End If
        Next
        If Not inGroup Then Return

        Dim centerGap = (toolbar.ClientSize.Width - groupWidth) \ 2 - leftWidth
        Dim remaining = toolbar.ClientSize.Width - leftWidth - groupWidth - toolbar.Padding.Right
        Dim statusWidth = HtmlColorLabel1.GetPreferredSizeForText(HtmlColorLabel1.Text, New Size(Integer.MaxValue, 0)).Width
        Dim separateRow = remaining < statusWidth OrElse remaining < 0
        Dim gap = Math.Max(0, If(separateRow, centerGap, Math.Min(centerGap, remaining - statusWidth)))
        If spacer.Width <> gap Then spacer.Width = gap

        ' 先将统计移到下一行。若按钮仍放不下，首行保持 Dock.Left，溢出的项在下方按原顺序排列。
        Const rowHeight As Integer = 35 ' 与设计器中顶部按钮的逻辑高度一致。
        Dim inset = Panel1.Padding.Top
        Dim row = 0
        Dim x = toolbar.Padding.Left
        Dim right = toolbar.ClientSize.Width - toolbar.Padding.Right
        Dim rowPixels = CInt(Math.Round(rowHeight * D3D_D2DInterop.GetCurrentDpiScale(toolbar)))
        If remaining < 0 OrElse 顶栏按钮已换行 Then
            For index = toolbar.Controls.Count - 1 To 0 Step -1
                Dim item = toolbar.Controls(index)
                If item Is spacer OrElse item Is status Then Continue For
                If item.Visible AndAlso x > toolbar.Padding.Left AndAlso x + item.Width > right Then
                    row += 1
                    x = toolbar.Padding.Left
                End If
                If row = 0 OrElse Not item.Visible Then
                    If item.Dock <> DockStyle.Left Then item.Dock = DockStyle.Left
                Else
                    If item.Dock <> DockStyle.None Then item.Dock = DockStyle.None
                    item.SetBounds(x, toolbar.Padding.Top + row * rowPixels, item.Width, rowPixels)
                End If
                If item.Visible Then x += item.Width
            Next
            顶栏按钮已换行 = row > 0
        End If
        If separateRow AndAlso (row = 0 OrElse x + statusWidth > right) Then
            row += 1
            x = toolbar.Padding.Left
        End If
        Dim bottom = row * rowHeight + inset
        If Panel1.Padding.Bottom <> bottom Then Panel1.Padding = New Padding(inset, inset, inset, bottom)
        Dim height = inset + rowHeight + bottom
        If Panel1.Height <> height Then Panel1.Height = height
        If separateRow Then
            If status.Dock <> DockStyle.None Then status.Dock = DockStyle.None
            status.SetBounds(x, toolbar.Padding.Top + row * rowPixels, Math.Max(1, right - x), rowPixels)
        ElseIf status.Dock <> DockStyle.Fill Then
            status.Dock = DockStyle.Fill
        End If
    End Sub

    Friend Sub 确保注册插件工具栏目标()
        If 插件工具栏目标已注册 Then Exit Sub
        插件工具栏目标已注册 = True

        Dim targets As (Id As String, DisplayName As String, Button As Control)() = {
            (Ext插件工具栏目标_v2.任务管理菜单, "任务管理菜单", ModernButton8),
            (Ext插件工具栏目标_v2.开始, "开始", ModernButton1),
            (Ext插件工具栏目标_v2.暂停, "暂停", ModernButton2),
            (Ext插件工具栏目标_v2.恢复, "恢复", ModernButton3),
            (Ext插件工具栏目标_v2.停止, "停止", ModernButton4),
            (Ext插件工具栏目标_v2.移除, "移除", ModernButton5),
            (Ext插件工具栏目标_v2.重置, "重置", ModernButton6),
            (Ext插件工具栏目标_v2.定位, "定位", ModernButton7)
        }
        For Each target In targets
            Ext插件扩展桥接_v2.注册插件工具栏目标(
                target.Id,
                target.DisplayName,
                Panel1,
                target.Button,
                AddressOf 调整顶部按钮组居中)
        Next
    End Sub

    Private Sub 绑定菜单事件()
        AddHandler 任务菜单.Items(0).Click, AddressOf 添加文件到队列
        AddHandler 任务菜单.Items(1).Click, AddressOf 复制选中任务命令行
        AddHandler 任务菜单.Items(2).Click, AddressOf 打开任务日志
        AddHandler 任务菜单.Items(3).Click, AddressOf 将任务参数覆盖到参数面板
        AddHandler 任务菜单.Items(4).Click, AddressOf 将参数面板应用到选中任务
        AddHandler 任务菜单.Items(6).Click, AddressOf 全选任务
        AddHandler 任务菜单.Items(7).Click, AddressOf 选中错误任务
        AddHandler 任务菜单.Items(8).Click, Sub() 编码队列_v6.上移任务(获取选中任务ID())
        AddHandler 任务菜单.Items(9).Click, Sub() 编码队列_v6.下移任务(获取选中任务ID())

        原生右键菜单项 = 右键菜单.Items.ToArray()
        For index = 0 To 原生右键菜单目标.Length - 1
            Dim execute = 原生右键菜单目标(index).Execute
            AddHandler 原生右键菜单项(index).Click, Sub() execute.Invoke()
        Next
    End Sub

    Private Sub 应用右键菜单扩展(extensions As List(Of Ext插件编码队列菜单项_v2))
        Dim hasExtensions = extensions IsNot Nothing AndAlso extensions.Count > 0
        If Not hasExtensions AndAlso Not 右键菜单已应用插件内容 Then Return

        ' LakeUI 的弹窗在关闭动画期间仍读取 Items。先关闭旧弹窗，再换这一轮的菜单项。
        Dim animation = 右键菜单.AnimationDuration
        Try
            右键菜单.AnimationDuration = 0
            右键菜单.Close()
        Finally
            右键菜单.AnimationDuration = animation
        End Try

        Dim items = 右键菜单.Items
        items.Clear()
        右键菜单已应用插件内容 = hasExtensions
        If Not hasExtensions Then
            items.AddRange(原生右键菜单项)
            Return
        End If

        Dim groups = extensions.ToLookup(Function(value) value.TargetId, StringComparer.OrdinalIgnoreCase)
        For index = 0 To 原生右键菜单项.Length - 1
            Dim original = 原生右键菜单项(index)
            If index >= 原生右键菜单目标.Length Then
                items.Add(original)
                Continue For
            End If

            Dim target = 原生右键菜单目标(index)
            Dim group = groups(target.Id)
            items.AddRange(group.Where(Function(value) value.Position = Ext插件编码队列菜单位置_v2.上方).
                Select(Function(value) 创建插件右键菜单项(value)))
            Dim replacement = group.FirstOrDefault(Function(value) value.Position = Ext插件编码队列菜单位置_v2.替换)
            items.Add(If(replacement Is Nothing, original, 创建插件右键菜单项(replacement, original, target.Execute)))
            items.AddRange(group.Where(Function(value) value.Position = Ext插件编码队列菜单位置_v2.下方).
                Select(Function(value) 创建插件右键菜单项(value)))
        Next
        items.AddRange(groups("").Select(Function(value) 创建插件右键菜单项(value)))
    End Sub

    Private Shared Function 创建插件右键菜单项(extension As Ext插件编码队列菜单项_v2,
                                              Optional original As ModernContextMenu.ModernMenuItem = Nothing,
                                              Optional nativeAction As Action = Nothing) As ModernContextMenu.ModernMenuItem
        Dim item As New ModernContextMenu.ModernMenuItem With {
            .Text = If(extension.Text, original?.Text),
            .Font = original?.Font,
            .ForeColor = If(original?.ForeColor, Color.Empty),
            .Icon = original?.Icon,
            .CloseOnClick = If(original?.CloseOnClick, True)
        }
        Dim execute = If(extension.Execute, nativeAction)
        AddHandler item.Click, Sub() execute?.Invoke()
        Return item
    End Function

    Private Async Sub 添加文件到队列()
        Dim files As String()
        Using d As New OpenFileDialog With {.Multiselect = True, .Filter = "所有文件|*.*"}
            If d.ShowDialog(Me) <> DialogResult.OK Then Exit Sub
            files = d.FileNames
        End Using
        ModernButton8.Enabled = False
        Try
            Dim count = Await 编码队列_v6.添加来自参数面板的文件Async(files, Form_v6_参数面板)
            If count > 0 Then ExFloatingTip(ModernButton8, $"已添加 {count} 个任务", 1200)
        Catch ex As Exception
            ExFloatingTip(ModernButton8, $"添加任务失败：{ex.Message}", 3000)
        Finally
            If Not IsDisposed AndAlso Not Disposing Then ModernButton8.Enabled = True
        End Try
    End Sub

    Private Sub 复制选中任务命令行()
        Dim tasks = 获取选中任务()
        If tasks.Count = 0 Then
            ExFloatingTip(UltraDetailListView1, "请先选择任务", 1200)
            Return
        End If

        Dim commands = tasks.Select(AddressOf 编码队列_v6.获取任务实际命令行文本).
            Where(Function(command) Not String.IsNullOrWhiteSpace(command)).
            ToArray()
        If commands.Length = 0 Then
            ExFloatingTip(UltraDetailListView1, "没有可复制的命令行", 1200)
            Return
        End If

        Clipboard.SetText(String.Join(vbCrLf, commands))
        ExFloatingTip(UltraDetailListView1, $"已复制 {commands.Length} 个任务的命令行", 1200)
    End Sub

    Private Sub 将任务参数覆盖到参数面板()
        Dim ids = 获取选中任务ID()
        If ids.Count <> 1 Then Exit Sub
        Dim task = 编码队列_v6.根据ID获取任务(ids(0))
        If task?.预设数据 Is Nothing Then Exit Sub
        预设管理_v6.显示预设(编码队列_v6.克隆预设(task.预设数据), Form_v6_参数面板)
    End Sub

    Private Sub 将参数面板应用到选中任务()
        Dim ids = 获取选中任务ID()
        If ids.Count = 0 Then
            ExFloatingTip(ModernButton8, "请先选择任务", 1200)
            Exit Sub
        End If

        Dim preset = 预设管理_v6.从面板创建预设(Form_v6_参数面板)
        Dim result = 编码队列_v6.同步指定未处理预设任务(ids, preset)
        Dim parts As New List(Of String) From {$"已更新 {result.已更新} 个任务"}
        If result.已跳过非预设任务 > 0 Then parts.Add($"跳过 {result.已跳过非预设任务} 个命令行任务")
        If result.已跳过不可修改任务 > 0 Then parts.Add($"跳过 {result.已跳过不可修改任务} 个已开始或已结束任务")
        ExFloatingTip(ModernButton8, String.Join("，", parts), 1600)
    End Sub

    Private Sub 全选任务()
        UltraDetailListView1.SelectAll()
    End Sub

    Private Sub 选中错误任务()
        Dim snapshot = 编码队列_v6.获取队列快照()
        Dim index = snapshot.FindIndex(Function(x) x.状态 = 编码任务状态_v6.错误)
        If index >= 0 Then
            UltraDetailListView1.SelectedIndex = index
            UltraDetailListView1.EnsureVisible(index)
        End If
    End Sub

    Private Async Sub 定位任务文件(仅定位输入 As Boolean)
        If 正在定位文件 Then Return
        Dim tasks = 获取选中任务()
        If tasks.Count = 0 Then
            ExFloatingTip(UltraDetailListView1, "请先选择任务", 1200)
            Return
        End If

        Dim candidates = tasks.Select(Function(task) (
            未开始:=task.状态 = 编码任务状态_v6.未处理,
            输出文件:=task.输出文件,
            输入文件:=task.输入文件)).ToArray()
        Dim title = If(仅定位输入, "定位输入", "定位输出")
        正在定位文件 = True
        Try
            Dim files = Await Task.Run(
                Function()
                    Dim targets As New List(Of String)
                    Dim fallbackInputs As New List(Of String)
                    Dim inputTargets = If(仅定位输入, targets, fallbackInputs)
                    Dim missingCount = 0
                    For Each candidate In candidates
                        If Not 仅定位输入 AndAlso Not candidate.未开始 AndAlso File.Exists(candidate.输出文件) Then
                            targets.Add(candidate.输出文件)
                        ElseIf File.Exists(candidate.输入文件) Then
                            inputTargets.Add(candidate.输入文件)
                        Else
                            missingCount += 1
                        End If
                    Next
                    Return (目标:=targets, 备选输入:=fallbackInputs, 无可定位文件数:=missingCount)
                End Function)
            If IsDisposed OrElse Disposing Then Return

            If files.目标.Count + files.备选输入.Count = 0 Then
                ExMsgBox(Me, If(仅定位输入, "没有找到可定位的输入文件。", "没有可定位的输出文件，输入文件也不存在。"), MsgBoxStyle.Information, title)
                Return
            End If

            Dim missingMessage = If(files.无可定位文件数 = 0, "", $"另有 {files.无可定位文件数} 个任务没有可定位的文件。")
            If files.备选输入.Count > 0 Then
                Dim prompt As String
                If candidates.Length = 1 Then
                    prompt = If(candidates(0).未开始,
                                "任务尚未开始，没有可定位的输出文件。是否改为定位输入文件？",
                                "没有找到输出文件。是否改为定位输入文件？")
                Else
                    prompt = $"有 {files.备选输入.Count} 个任务没有可定位的输出文件。是否一并定位这些任务的输入文件？"
                    If missingMessage <> "" Then prompt &= vbCrLf & missingMessage
                End If
                If ExMsgBox(Me, prompt, MsgBoxStyle.YesNo Or MsgBoxStyle.Question, "定位输出") = MsgBoxResult.Yes Then
                    files.目标.AddRange(files.备选输入)
                End If
            ElseIf missingMessage <> "" Then
                ExFloatingTip(UltraDetailListView1, missingMessage, 1800)
            End If

            If files.目标.Count = 0 OrElse IsDisposed OrElse Disposing Then Return
            Dim failures = Await 资源管理器_v6.定位文件Async(files.目标)
            If failures.Count > 0 AndAlso Not IsDisposed AndAlso Not Disposing Then
                Dim details = String.Join(vbCrLf, failures.Take(5))
                If failures.Count > 5 Then details &= vbCrLf & $"另有 {failures.Count - 5} 个文件或目录定位失败。"
                ExMsgBox(Me, "无法在资源管理器中定位以下文件或目录：" & vbCrLf & details, MsgBoxStyle.Exclamation, title)
            End If
        Catch ex As Exception
            If Not IsDisposed AndAlso Not Disposing Then ExMsgBox(Me, title & "失败：" & ex.Message, MsgBoxStyle.Exclamation, title)
        Finally
            正在定位文件 = False
        End Try
    End Sub

    Private Sub 打开输出文件(task As 编码任务_v6)
        If task Is Nothing OrElse Not File.Exists(task.输出文件) Then Exit Sub
        Process.Start(New ProcessStartInfo With {
            .FileName = Path.GetFullPath(task.输出文件),
            .UseShellExecute = True
        })
    End Sub

    Private Sub 打开任务日志()
        Dim tasks = 获取选中任务()
        If tasks.Count = 0 Then
            ExFloatingTip(UltraDetailListView1, "请先选择任务", 1200)
            Return
        End If
        Form_v6_编码队列_任务日志.打开或激活(Me, tasks)
    End Sub

    Private Sub 查看任务参数()
        Dim tasks = 获取选中任务()
        If tasks.Count = 0 Then
            ExFloatingTip(UltraDetailListView1, "请先选择任务", 1200)
            Return
        End If
        Form_v6_编码队列_查看参数.打开或激活(Me, tasks)
    End Sub

    Private Sub 开始选中任务()
        编码队列_v6.开始任务(获取选中任务ID())
    End Sub

    Private Sub 暂停选中任务()
        编码队列_v6.暂停任务(获取选中任务ID())
    End Sub

    Private Sub 恢复选中任务()
        编码队列_v6.恢复任务(获取选中任务ID())
    End Sub

    Private Sub 暂停或恢复选中任务()
        Dim ids = 获取选中任务ID()
        If ids.Count = 0 Then Exit Sub

        Dim 存在暂停任务 = ids.
            Select(Function(id) 编码队列_v6.根据ID获取任务(id)).
            Any(Function(task) task IsNot Nothing AndAlso task.状态 = 编码任务状态_v6.已暂停)
        If 存在暂停任务 Then
            编码队列_v6.恢复任务(ids)
        Else
            编码队列_v6.暂停任务(ids)
        End If
    End Sub

    Private Sub 移除选中任务()
        编码队列_v6.移除任务(获取选中任务ID())
    End Sub

    Private Sub UltraDetailListView1_ItemOrderChanged(sender As Object, e As EventArgs) Handles UltraDetailListView1.ItemOrderChanged
        If 正在刷新列表 Then Exit Sub
        Dim ids = UltraDetailListView1.Items.Select(Function(x) TryCast(x.Tag, String)).Where(Function(x) Not String.IsNullOrWhiteSpace(x)).ToList()
        If Not 编码队列_v6.重新排序(ids) Then
            ExFloatingTip(UltraDetailListView1, "运行中的任务不能排序", 1200)
            刷新整表()
        End If
    End Sub

    Private Sub UltraDetailListView1_AfterLabelEdit(sender As Object, e As UltraDetailListView.LabelEditEventArgs) Handles UltraDetailListView1.AfterLabelEdit
        If e.ColumnIndex <> 0 Then
            e.CancelEdit = True
            Exit Sub
        End If

        Dim id = TryCast(e.Item?.Tag, String)
        If String.IsNullOrWhiteSpace(id) Then
            e.CancelEdit = True
            Exit Sub
        End If

        e.CancelEdit = Not 编码队列_v6.重命名任务(id, e.Label)
    End Sub

    Private Sub UltraDetailListView1_DragEnter(sender As Object, e As DragEventArgs) Handles UltraDetailListView1.DragEnter
        e.Effect = If(e.Data.GetDataPresent(DataFormats.FileDrop), DragDropEffects.Copy, DragDropEffects.None)
    End Sub

    Private Async Sub UltraDetailListView1_DragDrop(sender As Object, e As DragEventArgs) Handles UltraDetailListView1.DragDrop
        Dim files = TryCast(e.Data.GetData(DataFormats.FileDrop), String())
        If files Is Nothing OrElse files.Length = 0 Then Exit Sub
        Try
            Dim count = Await 编码队列_v6.添加来自参数面板的文件Async(files, Form_v6_参数面板)
            If count > 0 Then ExFloatingTip(UltraDetailListView1, $"已添加 {count} 个任务", 1200)
        Catch ex As Exception
            ExFloatingTip(UltraDetailListView1, $"添加任务失败：{ex.Message}", 3000)
        End Try
    End Sub

    Private Sub UltraDetailListView1_MouseUp(sender As Object, e As MouseEventArgs) Handles UltraDetailListView1.MouseUp
        If e.Button <> MouseButtons.Right Then Return
        Dim item = UltraDetailListView1.GetItemAt(e.X, e.Y)
        If item IsNot Nothing AndAlso Not item.Selected Then
            UltraDetailListView1.SelectedIndex = UltraDetailListView1.HitTest(e.X, e.Y)
        End If
        If Ext插件扩展桥接_v2.可用 Then
            Dim clickedId = TryCast(item?.Tag, String)
            Dim clickedTask = If(String.IsNullOrWhiteSpace(clickedId), Nothing, 编码队列_v6.根据ID获取任务(clickedId))
            应用右键菜单扩展(Ext插件扩展桥接_v2.获取插件编码队列右键菜单项(获取选中任务(), clickedTask))
        End If
        右键菜单.Show(UltraDetailListView1, e.X, e.Y)
    End Sub

    Private Sub UltraDetailListView1_ItemDoubleClick(sender As Object, e As UltraDetailListView.ListItemEventArgs) Handles UltraDetailListView1.ItemDoubleClick
        Dim id = TryCast(e.Item?.Tag, String)
        If String.IsNullOrWhiteSpace(id) Then
            打开任务日志()
            Exit Sub
        End If

        Dim task = 编码队列_v6.根据ID获取任务(id)
        If task Is Nothing Then Exit Sub

        Select Case task.状态
            Case 编码任务状态_v6.已完成
                打开输出文件(task)
            Case 编码任务状态_v6.未处理
                Form_v6_编码队列_查看参数.打开或激活(Me, {task})
            Case Else
                Form_v6_编码队列_任务日志.打开或激活(Me, {task})
        End Select
    End Sub

    Private Sub UltraDetailListView1_KeyDown(sender As Object, e As KeyEventArgs) Handles UltraDetailListView1.KeyDown
        Select Case e.KeyCode
            Case Keys.Enter
                开始选中任务()
            Case Keys.Delete
                移除选中任务()
            Case Keys.Space
                暂停或恢复选中任务()
            Case Else
                Exit Sub
        End Select

        e.Handled = True
        e.SuppressKeyPress = True
    End Sub

    Private Sub ModernButton1_Click(sender As Object, e As EventArgs) Handles ModernButton1.Click
        开始选中任务()
    End Sub

    Private Sub ModernButton2_Click(sender As Object, e As EventArgs) Handles ModernButton2.Click
        暂停选中任务()
    End Sub

    Private Sub ModernButton3_Click(sender As Object, e As EventArgs) Handles ModernButton3.Click
        恢复选中任务()
    End Sub

    Private Sub ModernButton4_Click(sender As Object, e As EventArgs) Handles ModernButton4.Click
        编码队列_v6.停止任务(获取选中任务ID())
    End Sub

    Private Sub ModernButton5_Click(sender As Object, e As EventArgs) Handles ModernButton5.Click
        移除选中任务()
    End Sub

    Private Sub ModernButton6_Click(sender As Object, e As EventArgs) Handles ModernButton6.Click
        编码队列_v6.重置任务(获取选中任务ID())
    End Sub

    Private Sub ModernButton7_Click(sender As Object, e As EventArgs) Handles ModernButton7.Click
        定位任务文件(仅定位输入:=False)
    End Sub

    Private Sub ModernButton8_Click(sender As Object, e As EventArgs) Handles ModernButton8.Click
        任务菜单.Show(ModernButton8, 0, ModernButton8.DeviceLayout.Height)
    End Sub

    Private Sub UltraDetailListView1_SizeChanged(sender As Object, e As EventArgs) Handles UltraDetailListView1.SizeChanged
        请求校准编码队列列宽()
    End Sub

    Private Sub UltraDetailListView1_DpiChangedAfterParent(sender As Object, e As EventArgs) Handles UltraDetailListView1.DpiChangedAfterParent
        DPI = 获取列宽Dpi比例()
        重置列宽校准缓存()
        请求校准编码队列列宽()
    End Sub

    Private Sub UltraDetailListView1_FontChanged(sender As Object, e As EventArgs) Handles UltraDetailListView1.FontChanged
        重置列宽校准缓存()
        请求校准编码队列列宽()
    End Sub

    Private Sub 列宽调整计时器_Tick(sender As Object, e As EventArgs) Handles 列宽调整计时器.Tick
        列宽调整计时器.Stop()
        校准编码队列列宽()
    End Sub

    Private Sub 请求校准编码队列列宽()
        If IsDisposed OrElse UltraDetailListView1 Is Nothing Then Exit Sub
        列宽调整计时器.Stop()
        列宽调整计时器.Start()
    End Sub

    Private Sub 重置列宽校准缓存()
        上次列宽有效总宽度 = -1
        上次列宽Dpi = -1
    End Sub

    Private Function 获取列宽Dpi比例() As Single
        Return D3D_D2DInterop.GetCurrentDpiScale(UltraDetailListView1)
    End Function

    Private Sub 校准编码队列列宽()
        If IsDisposed OrElse UltraDetailListView1 Is Nothing OrElse UltraDetailListView1.Columns.Count < 8 Then Exit Sub

        DPI = 获取列宽Dpi比例()
        Dim 有效总宽度 = 获取内容像素宽度(UltraDetailListView1) -
                          缩放宽度(列宽滚动条预留宽度基准, DPI)

        If 有效总宽度 <= 0 Then Exit Sub
        If 有效总宽度 = 上次列宽有效总宽度 AndAlso Math.Abs(DPI - 上次列宽Dpi) < 0.001F Then Exit Sub
        上次列宽有效总宽度 = 有效总宽度
        上次列宽Dpi = DPI

        Dim 非任务列宽 = 获取非任务列最大宽度()
        Dim 任务名称列最小宽度 = 缩放宽度(任务名称列最小宽度基准, DPI)
        Dim 非任务列总宽度 = 非任务列宽.Sum()

        If 有效总宽度 - 非任务列总宽度 < 任务名称列最小宽度 Then
            Dim 非任务列目标宽度 = Math.Max(0, 有效总宽度 - 任务名称列最小宽度)
            非任务列宽 = 按最大值压缩列宽(非任务列宽, 非任务列目标宽度)
            非任务列总宽度 = 非任务列宽.Sum()
        End If

        UltraDetailListView1.BeginUpdate()
        Try
            设置列宽(0, Math.Max(缩放宽度(60, DPI), 有效总宽度 - 非任务列总宽度))
            For i = 0 To 非任务列宽.Length - 1
                设置列宽(i + 1, 非任务列宽(i))
            Next
        Finally
            UltraDetailListView1.EndUpdate()
        End Try
    End Sub

    Private Function 获取非任务列最大宽度() As Integer()
        Dim result(非任务列常用文本.Length - 1) As Integer
        For i = 0 To 非任务列常用文本.Length - 1
            result(i) = 测量列文本宽度(非任务列常用文本(i))
        Next
        Return result
    End Function

    Private Function 测量列文本宽度(text As String) As Integer
        Dim flags = TextFormatFlags.Left Or TextFormatFlags.Top Or TextFormatFlags.NoPadding Or TextFormatFlags.SingleLine
        Dim size = D3D_TextInterop.MeasureText(If(text, ""), UltraDetailListView1.Font, New Size(Integer.MaxValue, Integer.MaxValue), flags, DPI)
        Return size.Width + 缩放宽度(列宽文本预留宽度基准, DPI)
    End Function

    Private Shared Function 按最大值压缩列宽(最大宽度 As Integer(), 目标总宽度 As Integer) As Integer()
        Dim 最大总宽度 = 最大宽度.Sum()
        If 目标总宽度 >= 最大总宽度 Then Return DirectCast(最大宽度.Clone(), Integer())

        Dim result(最大宽度.Length - 1) As Integer
        If 目标总宽度 <= 0 OrElse 最大总宽度 <= 0 Then Return result

        Dim 缩放比例 = 目标总宽度 / CDbl(最大总宽度)
        For i = 0 To 最大宽度.Length - 1
            result(i) = CInt(Math.Floor(最大宽度(i) * 缩放比例))
        Next
        Return result
    End Function

    Private Shared Function 缩放宽度(value As Integer, dpi As Single) As Integer
        Return Math.Max(1, CInt(Math.Round(value * dpi)))
    End Function

    Private Sub 设置列宽(columnIndex As Integer, width As Integer)
        If UltraDetailListView1.Columns(columnIndex).Width <> width Then UltraDetailListView1.Columns(columnIndex).Width = width
    End Sub
End Class
