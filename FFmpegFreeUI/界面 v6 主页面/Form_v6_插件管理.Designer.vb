<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class Form_v6_插件管理
    Inherits System.Windows.Forms.Form

    'Form 重写 Dispose，以清理组件列表和运行时订阅。
    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing Then
                释放运行时资源()
                If components IsNot Nothing Then components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Windows 窗体设计器所必需的
    Private components As System.ComponentModel.IContainer

    '注意: 以下过程是 Windows 窗体设计器所必需的
    '可以使用 Windows 窗体设计器修改它。
    '不要使用代码编辑器修改它。
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Dim ListColumn1 As LakeUI.UltraDetailListView.ListColumn = New LakeUI.UltraDetailListView.ListColumn()
        Dim ListColumn2 As LakeUI.UltraDetailListView.ListColumn = New LakeUI.UltraDetailListView.ListColumn()
        Dim ListColumn3 As LakeUI.UltraDetailListView.ListColumn = New LakeUI.UltraDetailListView.ListColumn()
        Dim ListColumn4 As LakeUI.UltraDetailListView.ListColumn = New LakeUI.UltraDetailListView.ListColumn()
        Dim ListColumn5 As LakeUI.UltraDetailListView.ListColumn = New LakeUI.UltraDetailListView.ListColumn()
        ModernPanel1 = New LakeUI.ModernPanel()
        管理内容布局 = New LakeUI.ModernPanel()
        P_插件列表区域 = New LakeUI.ModernPanel()
        UDLV_插件列表 = New LakeUI.UltraDetailListView()
        P_空状态 = New LakeUI.ModernPanel()
        TLP_空状态 = New LakeUI.ModernPanel()
        L_空状态标题 = New LakeUI.HtmlColorLabel()
        L_空状态说明 = New LakeUI.HtmlColorLabel()
        MP_插件详情 = New LakeUI.ModernPanel()
        P_详情滚动区 = New LakeUI.ModernPanel()
        P_详情正文 = New LakeUI.ModernPanel()
        HCL_插件名称 = New LakeUI.HtmlColorLabel()
        HCL_插件文件名 = New LakeUI.HtmlColorLabel()
        HCL_插件描述 = New LakeUI.HtmlColorLabel()
        HCL_插件作者标题 = New LakeUI.HtmlColorLabel()
        HCL_插件作者 = New LakeUI.HtmlColorLabel()
        HCL_插件贡献者标题 = New LakeUI.HtmlColorLabel()
        HCL_插件贡献者 = New LakeUI.HtmlColorLabel()
        HCL_插件许可标题 = New LakeUI.HtmlColorLabel()
        HCL_插件许可 = New LakeUI.HtmlColorLabel()
        HCL_接口类型标题 = New LakeUI.HtmlColorLabel()
        HCL_接口类型 = New LakeUI.HtmlColorLabel()
        HCL_插件版本标题 = New LakeUI.HtmlColorLabel()
        HCL_插件版本 = New LakeUI.HtmlColorLabel()
        HCL_加载状态标题 = New LakeUI.HtmlColorLabel()
        HCL_加载状态 = New LakeUI.HtmlColorLabel()
        HCL_SDK引用标题 = New LakeUI.HtmlColorLabel()
        HCL_SDK引用 = New LakeUI.HtmlColorLabel()
        HCL_最低API标题 = New LakeUI.HtmlColorLabel()
        HCL_最低API = New LakeUI.HtmlColorLabel()
        HCL_插件ID标题 = New LakeUI.HtmlColorLabel()
        HCL_插件ID = New LakeUI.HtmlColorLabel()
        HCL_程序集版本标题 = New LakeUI.HtmlColorLabel()
        HCL_程序集版本 = New LakeUI.HtmlColorLabel()
        MB_资料链接1 = New LakeUI.ModernButton()
        MB_资料链接2 = New LakeUI.ModernButton()
        MB_资料链接3 = New LakeUI.ModernButton()
        MB_资料链接4 = New LakeUI.ModernButton()
        MB_资料链接5 = New LakeUI.ModernButton()
        MB_资料链接6 = New LakeUI.ModernButton()
        MB_更多链接 = New LakeUI.ModernButton()
        P_详情分隔线 = New LakeUI.ModernPanel()
        HCL_文件位置标题 = New LakeUI.HtmlColorLabel()
        MDV_文件位置 = New LakeUI.MarkDownViewer()
        HCL_运行提示标题 = New LakeUI.HtmlColorLabel()
        HCL_运行提示 = New LakeUI.HtmlColorLabel()
        P_详情标题栏 = New LakeUI.ModernPanel()
        HCL_详情标题 = New LakeUI.HtmlColorLabel()
        MB_插件设置 = New LakeUI.ModernButton()
        HCL_插件状态 = New LakeUI.HtmlColorLabel()
        插件设置布局 = New LakeUI.ModernPanel()
        P_插件设置内容 = New LakeUI.ModernPanel()
        P_插件设置标题栏 = New LakeUI.ModernPanel()
        HCL_插件设置标题 = New LakeUI.HtmlColorLabel()
        MB_返回插件详情 = New LakeUI.ModernButton()
        HCL_说明 = New LakeUI.HtmlColorLabel()
        管理工具栏 = New LakeUI.ModernPanel()
        HCL_概览 = New LakeUI.HtmlColorLabel()
        FLP_管理操作 = New LakeUI.ModernPanel()
        MB_打开目录 = New LakeUI.ModernButton()
        MB_刷新 = New LakeUI.ModernButton()
        MB_切换启用 = New LakeUI.ModernButton()
        MB_上移 = New LakeUI.ModernButton()
        MB_下移 = New LakeUI.ModernButton()
        MB_重启应用 = New LakeUI.ModernButton()
        HCL_页面标题 = New LakeUI.HtmlColorLabel()
        插件资料菜单 = New LakeUI.ModernContextMenu()
        ModernPanel1.SuspendLayout()
        管理内容布局.SuspendLayout()
        P_插件列表区域.SuspendLayout()
        P_空状态.SuspendLayout()
        TLP_空状态.SuspendLayout()
        MP_插件详情.SuspendLayout()
        P_详情滚动区.SuspendLayout()
        P_详情正文.SuspendLayout()
        P_详情标题栏.SuspendLayout()
        插件设置布局.SuspendLayout()
        P_插件设置标题栏.SuspendLayout()
        管理工具栏.SuspendLayout()
        FLP_管理操作.SuspendLayout()
        SuspendLayout()
        '
        ' ModernPanel1
        '
        ModernPanel1.BackColor = Color.Transparent
        ModernPanel1.BackColor1 = Color.Transparent
        ModernPanel1.BorderSize = 0
        ModernPanel1.Controls.Add(管理内容布局)
        ModernPanel1.Controls.Add(插件设置布局)
        ModernPanel1.Controls.Add(HCL_说明)
        ModernPanel1.Controls.Add(管理工具栏)
        ModernPanel1.Controls.Add(HCL_页面标题)
        ModernPanel1.Dock = DockStyle.Fill
        ModernPanel1.Location = New Point(0, 0)
        ModernPanel1.Name = "ModernPanel1"
        ModernPanel1.Padding = New Padding(20)
        ModernPanel1.Size = New Size(1040, 862)
        ModernPanel1.TabIndex = 0
        '
        ' 管理内容布局
        '
        管理内容布局.BackColor = Color.Transparent
        管理内容布局.BackColor1 = Color.Transparent
        管理内容布局.BorderSize = 0
        管理内容布局.Controls.Add(P_插件列表区域)
        管理内容布局.Controls.Add(MP_插件详情)
        管理内容布局.Dock = DockStyle.Fill
        管理内容布局.Location = New Point(20, 97)
        管理内容布局.Name = "管理内容布局"
        管理内容布局.ScrollBarMode = LakeUI.ModernPanel.ScrollMode.Horizontal
        管理内容布局.ScrollBarThumbColor = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        管理内容布局.ScrollBarThumbHoverColor = Color.FromArgb(CByte(120), CByte(220), CByte(220), CByte(220))
        管理内容布局.ScrollBarTrackColor = Color.FromArgb(CByte(20), CByte(220), CByte(220), CByte(220))
        管理内容布局.ScrollBarWidth = 8
        管理内容布局.Size = New Size(1000, 718)
        管理内容布局.TabIndex = 3
        '
        ' P_插件列表区域
        '
        P_插件列表区域.BackColor = Color.Transparent
        P_插件列表区域.BackColor1 = Color.Transparent
        P_插件列表区域.BorderSize = 0
        P_插件列表区域.Controls.Add(UDLV_插件列表)
        P_插件列表区域.Controls.Add(P_空状态)
        P_插件列表区域.Location = New Point(0, 0)
        P_插件列表区域.Margin = New Padding(0, 0, 5, 0)
        P_插件列表区域.Name = "P_插件列表区域"
        P_插件列表区域.Size = New Size(680, 718)
        P_插件列表区域.TabIndex = 0
        '
        ' UDLV_插件列表
        '
        UDLV_插件列表.AllowDragReorder = True
        UDLV_插件列表.BackgroundColor = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        UDLV_插件列表.BorderRadius = 10
        UDLV_插件列表.BorderSize = 0
        UDLV_插件列表.CheckBoxCheckedBackColor = Color.FromArgb(CByte(0), CByte(120), CByte(215))
        ListColumn1.Text = "顺序"
        ListColumn1.Width = 60
        ListColumn2.Text = "状态"
        ListColumn2.Width = 76
        ListColumn3.Text = "插件"
        ListColumn3.Width = 275
        ListColumn4.Text = "接口"
        ListColumn5.Text = "加载状态"
        ListColumn5.Width = 134
        UDLV_插件列表.Columns.Add(ListColumn1)
        UDLV_插件列表.Columns.Add(ListColumn2)
        UDLV_插件列表.Columns.Add(ListColumn3)
        UDLV_插件列表.Columns.Add(ListColumn4)
        UDLV_插件列表.Columns.Add(ListColumn5)
        UDLV_插件列表.Dock = DockStyle.Fill
        UDLV_插件列表.DragSelectZoneWidth = 300
        UDLV_插件列表.ForeColor = Color.Silver
        UDLV_插件列表.GroupBackColor = Color.FromArgb(CByte(36), CByte(36), CByte(36))
        UDLV_插件列表.GroupBorderColor = Color.Silver
        UDLV_插件列表.GroupForeColor = Color.Gainsboro
        UDLV_插件列表.GroupHeight = 35
        UDLV_插件列表.HeaderBackColor = Color.Transparent
        UDLV_插件列表.HeaderBorderColor = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        UDLV_插件列表.HeaderBorderWidth = 2
        UDLV_插件列表.HeaderForeColor = Color.DarkGray
        UDLV_插件列表.HeaderHeight = 40
        UDLV_插件列表.ItemCornerRadius = 10
        UDLV_插件列表.ItemPadding = New Padding(10, 6, 10, 6)
        UDLV_插件列表.ItemSelectedBackColor = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        UDLV_插件列表.Location = New Point(0, 0)
        UDLV_插件列表.MultiSelect = False
        UDLV_插件列表.Name = "UDLV_插件列表"
        UDLV_插件列表.Padding = New Padding(5, 0, 5, 5)
        UDLV_插件列表.ScrollBarThumbColor = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        UDLV_插件列表.ScrollBarThumbHoverColor = Color.FromArgb(CByte(120), CByte(220), CByte(220), CByte(220))
        UDLV_插件列表.ScrollBarTrackColor = Color.FromArgb(CByte(20), CByte(220), CByte(220), CByte(220))
        UDLV_插件列表.SelectionRectBorderColor = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        UDLV_插件列表.SelectionRectFillColor = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        UDLV_插件列表.Size = New Size(680, 718)
        UDLV_插件列表.TabIndex = 0
        '
        ' P_空状态
        '
        P_空状态.BackColor = Color.Transparent
        P_空状态.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        P_空状态.BorderRadius = 10
        P_空状态.BorderSize = 0
        P_空状态.Controls.Add(TLP_空状态)
        P_空状态.Dock = DockStyle.Fill
        P_空状态.Location = New Point(0, 0)
        P_空状态.Name = "P_空状态"
        P_空状态.Size = New Size(680, 718)
        P_空状态.TabIndex = 1
        P_空状态.Visible = False
        '
        ' TLP_空状态
        '
        TLP_空状态.BackColor = Color.Transparent
        TLP_空状态.BackColor1 = Color.Transparent
        TLP_空状态.BorderSize = 0
        TLP_空状态.Controls.Add(L_空状态标题)
        TLP_空状态.Controls.Add(L_空状态说明)
        TLP_空状态.Dock = DockStyle.Fill
        TLP_空状态.Location = New Point(5, 5)
        TLP_空状态.Name = "TLP_空状态"
        TLP_空状态.Size = New Size(670, 708)
        TLP_空状态.TabIndex = 0
        '
        ' L_空状态标题
        '
        L_空状态标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        L_空状态标题.BackColor = Color.Transparent
        L_空状态标题.Font = New Font("Microsoft YaHei UI", 13F)
        L_空状态标题.Location = New Point(0, 313)
        L_空状态标题.Margin = New Padding(2)
        L_空状态标题.Name = "L_空状态标题"
        L_空状态标题.Size = New Size(670, 44)
        L_空状态标题.TabIndex = 0
        L_空状态标题.Text = "没有找到插件"
        L_空状态标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.Center
        '
        ' L_空状态说明
        '
        L_空状态说明.AutoSizeMode = AutoSizeMode.GrowAndShrink
        L_空状态说明.BackColor = Color.Transparent
        L_空状态说明.Font = New Font("Microsoft YaHei UI", 10F)
        L_空状态说明.ForeColor = Color.FromArgb(CByte(150), CByte(255), CByte(255), CByte(255))
        L_空状态说明.Location = New Point(0, 357)
        L_空状态说明.Margin = New Padding(2)
        L_空状态说明.Name = "L_空状态说明"
        L_空状态说明.Size = New Size(670, 38)
        L_空状态说明.TabIndex = 1
        L_空状态说明.Text = "拖放 *.3fui.dll 到本页安装，或手动放入plugin目录。"
        L_空状态说明.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.Center
        '
        ' MP_插件详情
        '
        MP_插件详情.BackColor = Color.Transparent
        MP_插件详情.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MP_插件详情.BorderRadius = 10
        MP_插件详情.BorderSize = 0
        MP_插件详情.Controls.Add(P_详情滚动区)
        MP_插件详情.Controls.Add(P_详情标题栏)
        MP_插件详情.Location = New Point(690, 0)
        MP_插件详情.Margin = New Padding(5, 0, 0, 0)
        MP_插件详情.Name = "MP_插件详情"
        MP_插件详情.Padding = New Padding(20)
        MP_插件详情.Size = New Size(310, 718)
        MP_插件详情.TabIndex = 1
        '
        ' P_详情滚动区
        '
        P_详情滚动区.BackColor = Color.Transparent
        P_详情滚动区.BackColor1 = Color.Transparent
        P_详情滚动区.BorderSize = 0
        P_详情滚动区.Controls.Add(P_详情正文)
        P_详情滚动区.Dock = DockStyle.Fill
        P_详情滚动区.Location = New Point(25, 65)
        P_详情滚动区.Margin = New Padding(0)
        P_详情滚动区.Name = "P_详情滚动区"
        P_详情滚动区.ScrollBarMode = LakeUI.ModernPanel.ScrollMode.Vertical
        P_详情滚动区.ScrollBarThumbColor = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        P_详情滚动区.ScrollBarThumbHoverColor = Color.FromArgb(CByte(120), CByte(220), CByte(220), CByte(220))
        P_详情滚动区.ScrollBarTrackColor = Color.FromArgb(CByte(20), CByte(220), CByte(220), CByte(220))
        P_详情滚动区.ScrollBarWidth = 8
        P_详情滚动区.Size = New Size(260, 628)
        P_详情滚动区.TabIndex = 1
        P_详情滚动区.VerticalScrollStep = 48
        '
        ' P_详情正文
        '
        P_详情正文.BackColor = Color.Transparent
        P_详情正文.BackColor1 = Color.Transparent
        P_详情正文.BorderSize = 0
        P_详情正文.Controls.Add(HCL_插件名称)
        P_详情正文.Controls.Add(HCL_插件文件名)
        P_详情正文.Controls.Add(HCL_插件描述)
        P_详情正文.Controls.Add(HCL_插件作者标题)
        P_详情正文.Controls.Add(HCL_插件作者)
        P_详情正文.Controls.Add(HCL_插件贡献者标题)
        P_详情正文.Controls.Add(HCL_插件贡献者)
        P_详情正文.Controls.Add(HCL_插件许可标题)
        P_详情正文.Controls.Add(HCL_插件许可)
        P_详情正文.Controls.Add(HCL_接口类型标题)
        P_详情正文.Controls.Add(HCL_接口类型)
        P_详情正文.Controls.Add(HCL_插件版本标题)
        P_详情正文.Controls.Add(HCL_插件版本)
        P_详情正文.Controls.Add(HCL_加载状态标题)
        P_详情正文.Controls.Add(HCL_加载状态)
        P_详情正文.Controls.Add(HCL_SDK引用标题)
        P_详情正文.Controls.Add(HCL_SDK引用)
        P_详情正文.Controls.Add(HCL_最低API标题)
        P_详情正文.Controls.Add(HCL_最低API)
        P_详情正文.Controls.Add(HCL_插件ID标题)
        P_详情正文.Controls.Add(HCL_插件ID)
        P_详情正文.Controls.Add(HCL_程序集版本标题)
        P_详情正文.Controls.Add(HCL_程序集版本)
        P_详情正文.Controls.Add(MB_资料链接1)
        P_详情正文.Controls.Add(MB_资料链接2)
        P_详情正文.Controls.Add(MB_资料链接3)
        P_详情正文.Controls.Add(MB_资料链接4)
        P_详情正文.Controls.Add(MB_资料链接5)
        P_详情正文.Controls.Add(MB_资料链接6)
        P_详情正文.Controls.Add(MB_更多链接)
        P_详情正文.Controls.Add(P_详情分隔线)
        P_详情正文.Controls.Add(HCL_文件位置标题)
        P_详情正文.Controls.Add(MDV_文件位置)
        P_详情正文.Controls.Add(HCL_运行提示标题)
        P_详情正文.Controls.Add(HCL_运行提示)
        P_详情正文.Dock = DockStyle.Top
        P_详情正文.Font = New Font("Microsoft YaHei UI", 9F)
        P_详情正文.Location = New Point(0, 0)
        P_详情正文.Margin = New Padding(0)
        P_详情正文.Name = "P_详情正文"
        P_详情正文.Size = New Size(260, 628)
        P_详情正文.TabIndex = 0
        P_详情正文.TransparentRenderMode = LakeUI.ModernPanel.TransparentRenderModeEnum.SkipWhenFullyTransparent
        '
        ' HCL_插件名称
        '
        HCL_插件名称.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_插件名称.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件名称.Font = New Font("Microsoft YaHei UI", 12F)
        HCL_插件名称.Location = New Point(0, 0)
        HCL_插件名称.Margin = New Padding(0)
        HCL_插件名称.Name = "HCL_插件名称"
        HCL_插件名称.Size = New Size(245, 32)
        HCL_插件名称.TabIndex = 0
        HCL_插件名称.TabStop = False
        HCL_插件名称.Text = "请选择一个插件"
        HCL_插件名称.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件文件名
        '
        HCL_插件文件名.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_插件文件名.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件文件名.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_插件文件名.Location = New Point(0, 32)
        HCL_插件文件名.Margin = New Padding(0)
        HCL_插件文件名.Name = "HCL_插件文件名"
        HCL_插件文件名.Size = New Size(245, 21)
        HCL_插件文件名.TabIndex = 1
        HCL_插件文件名.TabStop = False
        HCL_插件文件名.Text = "-"
        HCL_插件文件名.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件描述
        '
        HCL_插件描述.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_插件描述.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件描述.Location = New Point(0, 53)
        HCL_插件描述.Margin = New Padding(0)
        HCL_插件描述.Name = "HCL_插件描述"
        HCL_插件描述.Size = New Size(245, 21)
        HCL_插件描述.TabIndex = 2
        HCL_插件描述.TabStop = False
        HCL_插件描述.Text = "插件描述"
        HCL_插件描述.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件作者标题
        '
        HCL_插件作者标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件作者标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_插件作者标题.Location = New Point(0, 74)
        HCL_插件作者标题.Margin = New Padding(0)
        HCL_插件作者标题.Name = "HCL_插件作者标题"
        HCL_插件作者标题.Size = New Size(52, 21)
        HCL_插件作者标题.TabIndex = 3
        HCL_插件作者标题.TabStop = False
        HCL_插件作者标题.Text = "作者"
        HCL_插件作者标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件作者
        '
        HCL_插件作者.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_插件作者.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件作者.Location = New Point(58, 74)
        HCL_插件作者.Margin = New Padding(0)
        HCL_插件作者.Name = "HCL_插件作者"
        HCL_插件作者.Size = New Size(187, 21)
        HCL_插件作者.TabIndex = 4
        HCL_插件作者.TabStop = False
        HCL_插件作者.Text = "-"
        HCL_插件作者.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件贡献者标题
        '
        HCL_插件贡献者标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件贡献者标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_插件贡献者标题.Location = New Point(0, 95)
        HCL_插件贡献者标题.Margin = New Padding(0)
        HCL_插件贡献者标题.Name = "HCL_插件贡献者标题"
        HCL_插件贡献者标题.Size = New Size(52, 21)
        HCL_插件贡献者标题.TabIndex = 5
        HCL_插件贡献者标题.TabStop = False
        HCL_插件贡献者标题.Text = "贡献者"
        HCL_插件贡献者标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件贡献者
        '
        HCL_插件贡献者.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_插件贡献者.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件贡献者.Location = New Point(58, 95)
        HCL_插件贡献者.Margin = New Padding(0)
        HCL_插件贡献者.Name = "HCL_插件贡献者"
        HCL_插件贡献者.Size = New Size(187, 21)
        HCL_插件贡献者.TabIndex = 6
        HCL_插件贡献者.TabStop = False
        HCL_插件贡献者.Text = "-"
        HCL_插件贡献者.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件许可标题
        '
        HCL_插件许可标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件许可标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_插件许可标题.Location = New Point(0, 116)
        HCL_插件许可标题.Margin = New Padding(0)
        HCL_插件许可标题.Name = "HCL_插件许可标题"
        HCL_插件许可标题.Size = New Size(52, 21)
        HCL_插件许可标题.TabIndex = 7
        HCL_插件许可标题.TabStop = False
        HCL_插件许可标题.Text = "许可证"
        HCL_插件许可标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件许可
        '
        HCL_插件许可.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_插件许可.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件许可.Location = New Point(58, 116)
        HCL_插件许可.Margin = New Padding(0)
        HCL_插件许可.Name = "HCL_插件许可"
        HCL_插件许可.Size = New Size(187, 21)
        HCL_插件许可.TabIndex = 8
        HCL_插件许可.TabStop = False
        HCL_插件许可.Text = "-"
        HCL_插件许可.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_接口类型标题
        '
        HCL_接口类型标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_接口类型标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_接口类型标题.Location = New Point(0, 245)
        HCL_接口类型标题.Margin = New Padding(0)
        HCL_接口类型标题.Name = "HCL_接口类型标题"
        HCL_接口类型标题.Size = New Size(82, 32)
        HCL_接口类型标题.TabIndex = 9
        HCL_接口类型标题.TabStop = False
        HCL_接口类型标题.Text = "接口类型"
        HCL_接口类型标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_接口类型
        '
        HCL_接口类型.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_接口类型.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_接口类型.Location = New Point(88, 245)
        HCL_接口类型.Margin = New Padding(0)
        HCL_接口类型.Name = "HCL_接口类型"
        HCL_接口类型.Size = New Size(157, 32)
        HCL_接口类型.TabIndex = 10
        HCL_接口类型.TabStop = False
        HCL_接口类型.Text = "-"
        HCL_接口类型.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件版本标题
        '
        HCL_插件版本标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件版本标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_插件版本标题.Location = New Point(0, 277)
        HCL_插件版本标题.Margin = New Padding(0)
        HCL_插件版本标题.Name = "HCL_插件版本标题"
        HCL_插件版本标题.Size = New Size(82, 32)
        HCL_插件版本标题.TabIndex = 11
        HCL_插件版本标题.TabStop = False
        HCL_插件版本标题.Text = "插件版本"
        HCL_插件版本标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件版本
        '
        HCL_插件版本.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_插件版本.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件版本.Location = New Point(88, 277)
        HCL_插件版本.Margin = New Padding(0)
        HCL_插件版本.Name = "HCL_插件版本"
        HCL_插件版本.Size = New Size(157, 32)
        HCL_插件版本.TabIndex = 12
        HCL_插件版本.TabStop = False
        HCL_插件版本.Text = "-"
        HCL_插件版本.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_加载状态标题
        '
        HCL_加载状态标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_加载状态标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_加载状态标题.Location = New Point(0, 309)
        HCL_加载状态标题.Margin = New Padding(0)
        HCL_加载状态标题.Name = "HCL_加载状态标题"
        HCL_加载状态标题.Size = New Size(82, 32)
        HCL_加载状态标题.TabIndex = 13
        HCL_加载状态标题.TabStop = False
        HCL_加载状态标题.Text = "加载状态"
        HCL_加载状态标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_加载状态
        '
        HCL_加载状态.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_加载状态.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_加载状态.Location = New Point(88, 309)
        HCL_加载状态.Margin = New Padding(0)
        HCL_加载状态.Name = "HCL_加载状态"
        HCL_加载状态.Size = New Size(157, 32)
        HCL_加载状态.TabIndex = 14
        HCL_加载状态.TabStop = False
        HCL_加载状态.Text = "-"
        HCL_加载状态.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_SDK引用标题
        '
        HCL_SDK引用标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_SDK引用标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_SDK引用标题.Location = New Point(0, 341)
        HCL_SDK引用标题.Margin = New Padding(0)
        HCL_SDK引用标题.Name = "HCL_SDK引用标题"
        HCL_SDK引用标题.Size = New Size(82, 32)
        HCL_SDK引用标题.TabIndex = 15
        HCL_SDK引用标题.TabStop = False
        HCL_SDK引用标题.Text = "Ext SDK 引用"
        HCL_SDK引用标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_SDK引用
        '
        HCL_SDK引用.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_SDK引用.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_SDK引用.Location = New Point(88, 341)
        HCL_SDK引用.Margin = New Padding(0)
        HCL_SDK引用.Name = "HCL_SDK引用"
        HCL_SDK引用.Size = New Size(157, 32)
        HCL_SDK引用.TabIndex = 16
        HCL_SDK引用.TabStop = False
        HCL_SDK引用.Text = "-"
        HCL_SDK引用.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_最低API标题
        '
        HCL_最低API标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_最低API标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_最低API标题.Location = New Point(0, 373)
        HCL_最低API标题.Margin = New Padding(0)
        HCL_最低API标题.Name = "HCL_最低API标题"
        HCL_最低API标题.Size = New Size(82, 32)
        HCL_最低API标题.TabIndex = 17
        HCL_最低API标题.TabStop = False
        HCL_最低API标题.Text = "最低 Ext API"
        HCL_最低API标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_最低API
        '
        HCL_最低API.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_最低API.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_最低API.Location = New Point(88, 373)
        HCL_最低API.Margin = New Padding(0)
        HCL_最低API.Name = "HCL_最低API"
        HCL_最低API.Size = New Size(157, 32)
        HCL_最低API.TabIndex = 18
        HCL_最低API.TabStop = False
        HCL_最低API.Text = "-"
        HCL_最低API.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件ID标题
        '
        HCL_插件ID标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件ID标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_插件ID标题.Location = New Point(0, 405)
        HCL_插件ID标题.Margin = New Padding(0)
        HCL_插件ID标题.Name = "HCL_插件ID标题"
        HCL_插件ID标题.Size = New Size(82, 32)
        HCL_插件ID标题.TabIndex = 19
        HCL_插件ID标题.TabStop = False
        HCL_插件ID标题.Text = "Ext 插件 ID"
        HCL_插件ID标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_插件ID
        '
        HCL_插件ID.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_插件ID.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件ID.Location = New Point(88, 405)
        HCL_插件ID.Margin = New Padding(0)
        HCL_插件ID.Name = "HCL_插件ID"
        HCL_插件ID.Size = New Size(157, 32)
        HCL_插件ID.TabIndex = 20
        HCL_插件ID.TabStop = False
        HCL_插件ID.Text = "-"
        HCL_插件ID.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_程序集版本标题
        '
        HCL_程序集版本标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_程序集版本标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_程序集版本标题.Location = New Point(0, 437)
        HCL_程序集版本标题.Margin = New Padding(0)
        HCL_程序集版本标题.Name = "HCL_程序集版本标题"
        HCL_程序集版本标题.Size = New Size(82, 32)
        HCL_程序集版本标题.TabIndex = 21
        HCL_程序集版本标题.TabStop = False
        HCL_程序集版本标题.Text = "程序集版本"
        HCL_程序集版本标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_程序集版本
        '
        HCL_程序集版本.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_程序集版本.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_程序集版本.Location = New Point(88, 437)
        HCL_程序集版本.Margin = New Padding(0)
        HCL_程序集版本.Name = "HCL_程序集版本"
        HCL_程序集版本.Size = New Size(157, 32)
        HCL_程序集版本.TabIndex = 22
        HCL_程序集版本.TabStop = False
        HCL_程序集版本.Text = "-"
        HCL_程序集版本.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' MB_资料链接1
        '
        MB_资料链接1.BackColor = Color.Transparent
        MB_资料链接1.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_资料链接1.BorderRadius = 6
        MB_资料链接1.BorderSize = 0
        MB_资料链接1.Font = New Font("Microsoft YaHei UI", 9F)
        MB_资料链接1.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_资料链接1.Location = New Point(0, 137)
        MB_资料链接1.Margin = New Padding(0)
        MB_资料链接1.Name = "MB_资料链接1"
        MB_资料链接1.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_资料链接1.Size = New Size(66, 26)
        MB_资料链接1.TabIndex = 23
        MB_资料链接1.Text = "项目主页"
        '
        ' MB_资料链接2
        '
        MB_资料链接2.BackColor = Color.Transparent
        MB_资料链接2.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_资料链接2.BorderRadius = 6
        MB_资料链接2.BorderSize = 0
        MB_资料链接2.Font = New Font("Microsoft YaHei UI", 9F)
        MB_资料链接2.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_资料链接2.Location = New Point(72, 137)
        MB_资料链接2.Margin = New Padding(0)
        MB_资料链接2.Name = "MB_资料链接2"
        MB_资料链接2.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_资料链接2.Size = New Size(66, 26)
        MB_资料链接2.TabIndex = 24
        MB_资料链接2.Text = "下载地址"
        '
        ' MB_资料链接3
        '
        MB_资料链接3.BackColor = Color.Transparent
        MB_资料链接3.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_资料链接3.BorderRadius = 6
        MB_资料链接3.BorderSize = 0
        MB_资料链接3.Font = New Font("Microsoft YaHei UI", 9F)
        MB_资料链接3.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_资料链接3.Location = New Point(144, 137)
        MB_资料链接3.Margin = New Padding(0)
        MB_资料链接3.Name = "MB_资料链接3"
        MB_资料链接3.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_资料链接3.Size = New Size(66, 26)
        MB_资料链接3.TabIndex = 25
        MB_资料链接3.Text = "问题反馈"
        '
        ' MB_资料链接4
        '
        MB_资料链接4.BackColor = Color.Transparent
        MB_资料链接4.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_资料链接4.BorderRadius = 6
        MB_资料链接4.BorderSize = 0
        MB_资料链接4.Font = New Font("Microsoft YaHei UI", 9F)
        MB_资料链接4.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_资料链接4.Location = New Point(0, 169)
        MB_资料链接4.Margin = New Padding(0)
        MB_资料链接4.Name = "MB_资料链接4"
        MB_资料链接4.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_资料链接4.Size = New Size(42, 26)
        MB_资料链接4.TabIndex = 26
        MB_资料链接4.Text = "源码"
        '
        ' MB_资料链接5
        '
        MB_资料链接5.BackColor = Color.Transparent
        MB_资料链接5.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_资料链接5.BorderRadius = 6
        MB_资料链接5.BorderSize = 0
        MB_资料链接5.Font = New Font("Microsoft YaHei UI", 9F)
        MB_资料链接5.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_资料链接5.Location = New Point(48, 169)
        MB_资料链接5.Margin = New Padding(0)
        MB_资料链接5.Name = "MB_资料链接5"
        MB_资料链接5.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_资料链接5.Size = New Size(58, 26)
        MB_资料链接5.TabIndex = 27
        MB_资料链接5.Text = "论坛"
        '
        ' MB_资料链接6
        '
        MB_资料链接6.BackColor = Color.Transparent
        MB_资料链接6.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_资料链接6.BorderRadius = 6
        MB_资料链接6.BorderSize = 0
        MB_资料链接6.Font = New Font("Microsoft YaHei UI", 9F)
        MB_资料链接6.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_资料链接6.Location = New Point(0, 201)
        MB_资料链接6.Margin = New Padding(0)
        MB_资料链接6.Name = "MB_资料链接6"
        MB_资料链接6.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_资料链接6.Size = New Size(142, 26)
        MB_资料链接6.TabIndex = 28
        MB_资料链接6.Text = "联系邮箱"
        '
        ' MB_更多链接
        '
        MB_更多链接.BackColor = Color.Transparent
        MB_更多链接.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_更多链接.BorderRadius = 6
        MB_更多链接.BorderSize = 0
        MB_更多链接.Font = New Font("Microsoft YaHei UI", 9F)
        MB_更多链接.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_更多链接.Location = New Point(148, 201)
        MB_更多链接.Margin = New Padding(0)
        MB_更多链接.Name = "MB_更多链接"
        MB_更多链接.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_更多链接.Size = New Size(72, 26)
        MB_更多链接.TabIndex = 29
        MB_更多链接.Text = "更多链接"
        '
        ' P_详情分隔线
        '
        P_详情分隔线.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        P_详情分隔线.BackColor = Color.Transparent
        P_详情分隔线.BackColor1 = Color.Transparent
        P_详情分隔线.BorderSize = 0
        P_详情分隔线.Location = New Point(0, 239)
        P_详情分隔线.Margin = New Padding(0)
        P_详情分隔线.Name = "P_详情分隔线"
        P_详情分隔线.Size = New Size(245, 1)
        P_详情分隔线.TabIndex = 30
        '
        ' HCL_文件位置标题
        '
        HCL_文件位置标题.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_文件位置标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_文件位置标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_文件位置标题.Location = New Point(0, 469)
        HCL_文件位置标题.Margin = New Padding(0)
        HCL_文件位置标题.Name = "HCL_文件位置标题"
        HCL_文件位置标题.Size = New Size(245, 32)
        HCL_文件位置标题.TabIndex = 31
        HCL_文件位置标题.TabStop = False
        HCL_文件位置标题.Text = "文件位置"
        HCL_文件位置标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' MDV_文件位置
        '
        MDV_文件位置.AccessibleDescription = "在资源管理器中打开文件位置"
        MDV_文件位置.AccessibleName = "文件位置"
        MDV_文件位置.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        MDV_文件位置.BackColor = Color.Transparent
        MDV_文件位置.BackColor1 = Color.Transparent
        MDV_文件位置.BasePath = Nothing
        MDV_文件位置.BlockSpacing = 0
        MDV_文件位置.Font = New Font("Microsoft YaHei UI", 9F)
        MDV_文件位置.InlineLineSpacing = 2
        MDV_文件位置.LinkUnderlineOffset = 0
        MDV_文件位置.Location = New Point(0, 501)
        MDV_文件位置.Margin = New Padding(0)
        MDV_文件位置.Name = "MDV_文件位置"
        MDV_文件位置.Size = New Size(245, 32)
        MDV_文件位置.TabIndex = 32
        '
        ' HCL_运行提示标题
        '
        HCL_运行提示标题.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_运行提示标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_运行提示标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_运行提示标题.Location = New Point(0, 533)
        HCL_运行提示标题.Margin = New Padding(0)
        HCL_运行提示标题.Name = "HCL_运行提示标题"
        HCL_运行提示标题.Size = New Size(245, 32)
        HCL_运行提示标题.TabIndex = 33
        HCL_运行提示标题.TabStop = False
        HCL_运行提示标题.Text = "使用提示"
        HCL_运行提示标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' HCL_运行提示
        '
        HCL_运行提示.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        HCL_运行提示.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_运行提示.BorderRadius = 8
        HCL_运行提示.Location = New Point(0, 565)
        HCL_运行提示.Margin = New Padding(0)
        HCL_运行提示.Name = "HCL_运行提示"
        HCL_运行提示.Padding = New Padding(10)
        HCL_运行提示.Size = New Size(245, 57)
        HCL_运行提示.TabIndex = 34
        HCL_运行提示.TabStop = False
        HCL_运行提示.Text = "从列表选择插件后，可查看接口、版本和加载信息。"
        HCL_运行提示.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' P_详情标题栏
        '
        P_详情标题栏.BackColor = Color.Transparent
        P_详情标题栏.BackColor1 = Color.Transparent
        P_详情标题栏.BorderSize = 0
        P_详情标题栏.Controls.Add(HCL_详情标题)
        P_详情标题栏.Controls.Add(MB_插件设置)
        P_详情标题栏.Controls.Add(HCL_插件状态)
        P_详情标题栏.Dock = DockStyle.Top
        P_详情标题栏.Location = New Point(25, 25)
        P_详情标题栏.Margin = New Padding(0)
        P_详情标题栏.Name = "P_详情标题栏"
        P_详情标题栏.Size = New Size(260, 40)
        P_详情标题栏.TabIndex = 0
        '
        ' HCL_详情标题
        '
        HCL_详情标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_详情标题.Font = New Font("Microsoft YaHei UI", 13F)
        HCL_详情标题.Location = New Point(0, 0)
        HCL_详情标题.Margin = New Padding(0)
        HCL_详情标题.Name = "HCL_详情标题"
        HCL_详情标题.Size = New Size(76, 40)
        HCL_详情标题.TabIndex = 0
        HCL_详情标题.TabStop = False
        HCL_详情标题.Text = "插件详情"
        HCL_详情标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' MB_插件设置
        '
        MB_插件设置.AccessibleName = "插件设置"
        MB_插件设置.BackColor = Color.Transparent
        MB_插件设置.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_插件设置.BorderRadius = 6
        MB_插件设置.BorderSize = 0
        MB_插件设置.Enabled = False
        MB_插件设置.Font = New Font("Segoe MDL2 Assets", 12F)
        MB_插件设置.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_插件设置.Location = New Point(76, 4)
        MB_插件设置.Margin = New Padding(0)
        MB_插件设置.Name = "MB_插件设置"
        MB_插件设置.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_插件设置.Size = New Size(32, 32)
        MB_插件设置.TabIndex = 1
        MB_插件设置.Text = ""
        MB_插件设置.ToolTipText = "打开插件设置"
        '
        ' HCL_插件状态
        '
        HCL_插件状态.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        HCL_插件状态.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件状态.BorderRadius = 8
        HCL_插件状态.Font = New Font("Microsoft YaHei UI", 9F)
        HCL_插件状态.Location = New Point(188, 6)
        HCL_插件状态.Margin = New Padding(0)
        HCL_插件状态.Name = "HCL_插件状态"
        HCL_插件状态.Size = New Size(72, 28)
        HCL_插件状态.TabIndex = 2
        HCL_插件状态.TabStop = False
        HCL_插件状态.Text = "未选择"
        HCL_插件状态.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.Center
        '
        ' 插件设置布局
        '
        插件设置布局.BackColor = Color.Transparent
        插件设置布局.BackColor1 = Color.Transparent
        插件设置布局.BorderSize = 0
        插件设置布局.Controls.Add(P_插件设置内容)
        插件设置布局.Controls.Add(P_插件设置标题栏)
        插件设置布局.Dock = DockStyle.Fill
        插件设置布局.Location = New Point(20, 97)
        插件设置布局.Name = "插件设置布局"
        插件设置布局.Size = New Size(1000, 718)
        插件设置布局.TabIndex = 4
        插件设置布局.Visible = False
        '
        ' P_插件设置内容
        '
        P_插件设置内容.BackColor = Color.Transparent
        P_插件设置内容.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        P_插件设置内容.BorderRadius = 10
        P_插件设置内容.BorderSize = 0
        P_插件设置内容.Dock = DockStyle.Fill
        P_插件设置内容.Location = New Point(0, 54)
        P_插件设置内容.Name = "P_插件设置内容"
        P_插件设置内容.Padding = New Padding(20)
        P_插件设置内容.Size = New Size(1000, 664)
        P_插件设置内容.TabIndex = 1
        '
        ' P_插件设置标题栏
        '
        P_插件设置标题栏.BackColor = Color.Transparent
        P_插件设置标题栏.BackColor1 = Color.Transparent
        P_插件设置标题栏.BorderSize = 0
        P_插件设置标题栏.Controls.Add(HCL_插件设置标题)
        P_插件设置标题栏.Controls.Add(MB_返回插件详情)
        P_插件设置标题栏.Dock = DockStyle.Top
        P_插件设置标题栏.Location = New Point(0, 0)
        P_插件设置标题栏.Name = "P_插件设置标题栏"
        P_插件设置标题栏.Padding = New Padding(0, 10, 0, 10)
        P_插件设置标题栏.Size = New Size(1000, 54)
        P_插件设置标题栏.TabIndex = 0
        '
        ' HCL_插件设置标题
        '
        HCL_插件设置标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_插件设置标题.Dock = DockStyle.Fill
        HCL_插件设置标题.ForeColor = Color.FromArgb(CByte(140), CByte(255), CByte(255), CByte(255))
        HCL_插件设置标题.Location = New Point(145, 10)
        HCL_插件设置标题.Margin = New Padding(2)
        HCL_插件设置标题.Name = "HCL_插件设置标题"
        HCL_插件设置标题.Padding = New Padding(16, 0, 0, 0)
        HCL_插件设置标题.Size = New Size(855, 34)
        HCL_插件设置标题.TabIndex = 1
        HCL_插件设置标题.Text = "插件设置"
        HCL_插件设置标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' MB_返回插件详情
        '
        MB_返回插件详情.BackColor = Color.Transparent
        MB_返回插件详情.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_返回插件详情.BorderColor = Color.Transparent
        MB_返回插件详情.BorderRadius = 10
        MB_返回插件详情.BorderSize = 0
        MB_返回插件详情.Dock = DockStyle.Left
        MB_返回插件详情.Font = New Font("Microsoft YaHei UI", 10F)
        MB_返回插件详情.ForeColor = Color.CornflowerBlue
        MB_返回插件详情.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_返回插件详情.HoverBorderColor = Color.Transparent
        MB_返回插件详情.Location = New Point(0, 10)
        MB_返回插件详情.Margin = New Padding(0)
        MB_返回插件详情.Name = "MB_返回插件详情"
        MB_返回插件详情.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_返回插件详情.PressedBorderColor = Color.CornflowerBlue
        MB_返回插件详情.Size = New Size(145, 34)
        MB_返回插件详情.TabIndex = 0
        MB_返回插件详情.Text = "← 返回插件详情"
        '
        ' HCL_说明
        '
        HCL_说明.AutoSize = True
        HCL_说明.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_说明.Dock = DockStyle.Bottom
        HCL_说明.ForeColor = Color.FromArgb(CByte(120), CByte(255), CByte(255), CByte(255))
        HCL_说明.Location = New Point(20, 815)
        HCL_说明.Margin = New Padding(2)
        HCL_说明.Name = "HCL_说明"
        HCL_说明.Padding = New Padding(0, 10, 0, 0)
        HCL_说明.Size = New Size(1000, 27)
        HCL_说明.TabIndex = 4
        HCL_说明.Text = "可将 *.3fui.dll 拖放到本页安装；同一事件按列表从上到下依次处理，拖动或上移/下移立即生效。"
        HCL_说明.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' 管理工具栏
        '
        管理工具栏.BackColor = Color.Transparent
        管理工具栏.BackColor1 = Color.Transparent
        管理工具栏.BorderSize = 0
        管理工具栏.Controls.Add(HCL_概览)
        管理工具栏.Controls.Add(FLP_管理操作)
        管理工具栏.Dock = DockStyle.Top
        管理工具栏.Location = New Point(20, 43)
        管理工具栏.Name = "管理工具栏"
        管理工具栏.Size = New Size(1000, 54)
        管理工具栏.TabIndex = 2
        '
        ' HCL_概览
        '
        HCL_概览.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_概览.ForeColor = Color.FromArgb(CByte(120), CByte(255), CByte(255), CByte(255))
        HCL_概览.Location = New Point(600, 10)
        HCL_概览.Margin = New Padding(2)
        HCL_概览.Name = "HCL_概览"
        HCL_概览.Padding = New Padding(15, 0, 0, 0)
        HCL_概览.Size = New Size(400, 34)
        HCL_概览.TabIndex = 1
        HCL_概览.Text = "0 个插件   0 个已启用   无需重启"
        HCL_概览.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleRight
        '
        ' FLP_管理操作
        '
        FLP_管理操作.BackColor = Color.Transparent
        FLP_管理操作.BackColor1 = Color.Transparent
        FLP_管理操作.BorderSize = 0
        FLP_管理操作.Controls.Add(MB_打开目录)
        FLP_管理操作.Controls.Add(MB_刷新)
        FLP_管理操作.Controls.Add(MB_切换启用)
        FLP_管理操作.Controls.Add(MB_上移)
        FLP_管理操作.Controls.Add(MB_下移)
        FLP_管理操作.Controls.Add(MB_重启应用)
        FLP_管理操作.Location = New Point(0, 10)
        FLP_管理操作.Margin = New Padding(0)
        FLP_管理操作.Name = "FLP_管理操作"
        FLP_管理操作.Size = New Size(590, 34)
        FLP_管理操作.TabIndex = 0
        '
        ' MB_打开目录
        '
        MB_打开目录.BackColor = Color.Transparent
        MB_打开目录.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_打开目录.BorderColor = Color.Transparent
        MB_打开目录.BorderRadius = 10
        MB_打开目录.BorderSize = 0
        MB_打开目录.Font = New Font("Microsoft YaHei UI", 10F)
        MB_打开目录.ForeColor = Color.CornflowerBlue
        MB_打开目录.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_打开目录.HoverBorderColor = Color.Transparent
        MB_打开目录.Location = New Point(0, 0)
        MB_打开目录.Margin = New Padding(0, 0, 10, 0)
        MB_打开目录.Name = "MB_打开目录"
        MB_打开目录.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_打开目录.PressedBorderColor = Color.CornflowerBlue
        MB_打开目录.Size = New Size(130, 34)
        MB_打开目录.TabIndex = 0
        MB_打开目录.Text = "打开插件目录"
        '
        ' MB_刷新
        '
        MB_刷新.BackColor = Color.Transparent
        MB_刷新.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_刷新.BorderColor = Color.Transparent
        MB_刷新.BorderRadius = 10
        MB_刷新.BorderSize = 0
        MB_刷新.Font = New Font("Microsoft YaHei UI", 10F)
        MB_刷新.ForeColor = Color.CornflowerBlue
        MB_刷新.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_刷新.HoverBorderColor = Color.Transparent
        MB_刷新.Location = New Point(140, 0)
        MB_刷新.Margin = New Padding(0, 0, 10, 0)
        MB_刷新.Name = "MB_刷新"
        MB_刷新.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_刷新.PressedBorderColor = Color.CornflowerBlue
        MB_刷新.Size = New Size(70, 34)
        MB_刷新.TabIndex = 1
        MB_刷新.Text = "刷新"
        '
        ' MB_切换启用
        '
        MB_切换启用.BackColor = Color.Transparent
        MB_切换启用.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_切换启用.BorderColor = Color.Transparent
        MB_切换启用.BorderRadius = 10
        MB_切换启用.BorderSize = 0
        MB_切换启用.Font = New Font("Microsoft YaHei UI", 10F)
        MB_切换启用.ForeColor = Color.YellowGreen
        MB_切换启用.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_切换启用.HoverBorderColor = Color.Transparent
        MB_切换启用.Location = New Point(220, 0)
        MB_切换启用.Margin = New Padding(0, 0, 10, 0)
        MB_切换启用.Name = "MB_切换启用"
        MB_切换启用.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_切换启用.PressedBorderColor = Color.YellowGreen
        MB_切换启用.Size = New Size(100, 34)
        MB_切换启用.TabIndex = 2
        MB_切换启用.Text = "启用插件"
        '
        ' MB_上移
        '
        MB_上移.BackColor = Color.Transparent
        MB_上移.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_上移.BorderColor = Color.Transparent
        MB_上移.BorderRadius = 10
        MB_上移.BorderSize = 0
        MB_上移.Font = New Font("Microsoft YaHei UI", 10F)
        MB_上移.ForeColor = Color.CornflowerBlue
        MB_上移.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_上移.HoverBorderColor = Color.Transparent
        MB_上移.Location = New Point(330, 0)
        MB_上移.Margin = New Padding(0, 0, 10, 0)
        MB_上移.Name = "MB_上移"
        MB_上移.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_上移.PressedBorderColor = Color.CornflowerBlue
        MB_上移.Size = New Size(65, 34)
        MB_上移.TabIndex = 3
        MB_上移.Text = "上移"
        '
        ' MB_下移
        '
        MB_下移.BackColor = Color.Transparent
        MB_下移.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_下移.BorderColor = Color.Transparent
        MB_下移.BorderRadius = 10
        MB_下移.BorderSize = 0
        MB_下移.Font = New Font("Microsoft YaHei UI", 10F)
        MB_下移.ForeColor = Color.CornflowerBlue
        MB_下移.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_下移.HoverBorderColor = Color.Transparent
        MB_下移.Location = New Point(405, 0)
        MB_下移.Margin = New Padding(0, 0, 10, 0)
        MB_下移.Name = "MB_下移"
        MB_下移.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_下移.PressedBorderColor = Color.CornflowerBlue
        MB_下移.Size = New Size(65, 34)
        MB_下移.TabIndex = 4
        MB_下移.Text = "下移"
        '
        ' MB_重启应用
        '
        MB_重启应用.BackColor = Color.Transparent
        MB_重启应用.BackColor1 = Color.FromArgb(CByte(40), CByte(220), CByte(220), CByte(220))
        MB_重启应用.BorderColor = Color.Transparent
        MB_重启应用.BorderRadius = 10
        MB_重启应用.BorderSize = 0
        MB_重启应用.Font = New Font("Microsoft YaHei UI", 10F)
        MB_重启应用.ForeColor = Color.Goldenrod
        MB_重启应用.HoverBackColor1 = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        MB_重启应用.HoverBorderColor = Color.Transparent
        MB_重启应用.Location = New Point(480, 0)
        MB_重启应用.Margin = New Padding(0)
        MB_重启应用.Name = "MB_重启应用"
        MB_重启应用.PressedBackColor1 = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        MB_重启应用.PressedBorderColor = Color.Goldenrod
        MB_重启应用.Size = New Size(110, 34)
        MB_重启应用.TabIndex = 5
        MB_重启应用.Text = "重启并应用"
        '
        ' HCL_页面标题
        '
        HCL_页面标题.AutoSize = True
        HCL_页面标题.AutoSizeMode = AutoSizeMode.GrowAndShrink
        HCL_页面标题.Dock = DockStyle.Top
        HCL_页面标题.ForeColor = Color.FromArgb(CByte(120), CByte(255), CByte(255), CByte(255))
        HCL_页面标题.Location = New Point(20, 20)
        HCL_页面标题.Margin = New Padding(2)
        HCL_页面标题.Name = "HCL_页面标题"
        HCL_页面标题.Size = New Size(1000, 23)
        HCL_页面标题.TabIndex = 0
        HCL_页面标题.Text = "<span style=""font-size:13; color:Silver"">插件管理</span>   查看插件状态、接口兼容性和事件处理顺序"
        HCL_页面标题.TextAlign = LakeUI.HtmlColorLabel.TextAlignEnum.MiddleLeft
        '
        ' 插件资料菜单
        '
        插件资料菜单.BackdropBlurPasses = 2
        插件资料菜单.BackdropBlurRadius = 30
        插件资料菜单.BackdropMode = LakeUI.ModernContextMenu.BackdropModeEnum.Auto
        插件资料菜单.BackdropNoiseOpacity = CByte(0)
        插件资料菜单.BackdropTintColor = Color.FromArgb(CByte(120), CByte(0), CByte(0), CByte(0))
        插件资料菜单.BorderColor = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        插件资料菜单.HoverBackColor = Color.FromArgb(CByte(60), CByte(220), CByte(220), CByte(220))
        插件资料菜单.HoverRadius = 5
        插件资料菜单.IconSize = 0
        插件资料菜单.ItemHeight = 28
        插件资料菜单.ItemPadding = New Padding(10, 0, 10, 0)
        插件资料菜单.MenuPadding = New Padding(0, 10, 0, 10)
        插件资料菜单.PressedBackColor = Color.FromArgb(CByte(80), CByte(220), CByte(220), CByte(220))
        '
        ' Form_v6_插件管理
        '
        AutoScaleDimensions = New SizeF(96F, 96F)
        AutoScaleMode = AutoScaleMode.Dpi
        BackColor = Color.FromArgb(CByte(24), CByte(24), CByte(24))
        ClientSize = New Size(1040, 862)
        Controls.Add(ModernPanel1)
        Font = New Font("Microsoft YaHei UI", 10F)
        ForeColor = Color.Silver
        FormBorderStyle = FormBorderStyle.None
        Name = "Form_v6_插件管理"
        Text = "插件管理"
        ModernPanel1.ResumeLayout(False)
        ModernPanel1.PerformLayout()
        管理内容布局.ResumeLayout(False)
        P_插件列表区域.ResumeLayout(False)
        P_空状态.ResumeLayout(False)
        TLP_空状态.ResumeLayout(False)
        MP_插件详情.ResumeLayout(False)
        P_详情滚动区.ResumeLayout(False)
        P_详情正文.ResumeLayout(False)
        P_详情标题栏.ResumeLayout(False)
        插件设置布局.ResumeLayout(False)
        P_插件设置标题栏.ResumeLayout(False)
        管理工具栏.ResumeLayout(False)
        FLP_管理操作.ResumeLayout(False)
        ResumeLayout(False)
    End Sub

    Public WithEvents ModernPanel1 As LakeUI.ModernPanel
    Friend WithEvents 插件设置布局 As LakeUI.ModernPanel
    Friend WithEvents P_插件设置内容 As LakeUI.ModernPanel
    Friend WithEvents P_插件设置标题栏 As LakeUI.ModernPanel
    Friend WithEvents HCL_插件设置标题 As LakeUI.HtmlColorLabel
    Friend WithEvents MB_返回插件详情 As LakeUI.ModernButton
    Friend WithEvents 管理内容布局 As LakeUI.ModernPanel
    Friend WithEvents P_插件列表区域 As LakeUI.ModernPanel
    Friend WithEvents UDLV_插件列表 As LakeUI.UltraDetailListView
    Friend WithEvents P_空状态 As LakeUI.ModernPanel
    Friend WithEvents TLP_空状态 As LakeUI.ModernPanel
    Friend WithEvents L_空状态标题 As LakeUI.HtmlColorLabel
    Friend WithEvents L_空状态说明 As LakeUI.HtmlColorLabel
    Friend WithEvents MP_插件详情 As LakeUI.ModernPanel
    Friend WithEvents P_详情标题栏 As LakeUI.ModernPanel
    Friend WithEvents HCL_详情标题 As LakeUI.HtmlColorLabel
    Friend WithEvents MB_插件设置 As LakeUI.ModernButton
    Friend WithEvents HCL_插件状态 As LakeUI.HtmlColorLabel
    Friend WithEvents P_详情滚动区 As LakeUI.ModernPanel
    Friend WithEvents P_详情正文 As LakeUI.ModernPanel
    Friend WithEvents HCL_插件名称 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件文件名 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件描述 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件作者标题 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件作者 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件贡献者标题 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件贡献者 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件许可标题 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件许可 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_接口类型标题 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_接口类型 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件版本标题 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件版本 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_加载状态标题 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_加载状态 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_SDK引用标题 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_SDK引用 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_最低API标题 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_最低API As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件ID标题 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_插件ID As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_程序集版本标题 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_程序集版本 As LakeUI.HtmlColorLabel
    Friend WithEvents MB_资料链接1 As LakeUI.ModernButton
    Friend WithEvents MB_资料链接2 As LakeUI.ModernButton
    Friend WithEvents MB_资料链接3 As LakeUI.ModernButton
    Friend WithEvents MB_资料链接4 As LakeUI.ModernButton
    Friend WithEvents MB_资料链接5 As LakeUI.ModernButton
    Friend WithEvents MB_资料链接6 As LakeUI.ModernButton
    Friend WithEvents MB_更多链接 As LakeUI.ModernButton
    Friend WithEvents P_详情分隔线 As LakeUI.ModernPanel
    Friend WithEvents HCL_文件位置标题 As LakeUI.HtmlColorLabel
    Friend WithEvents MDV_文件位置 As LakeUI.MarkDownViewer
    Friend WithEvents HCL_运行提示标题 As LakeUI.HtmlColorLabel
    Friend WithEvents HCL_运行提示 As LakeUI.HtmlColorLabel
    Friend WithEvents 插件资料菜单 As LakeUI.ModernContextMenu
    Friend WithEvents HCL_说明 As LakeUI.HtmlColorLabel
    Friend WithEvents 管理工具栏 As LakeUI.ModernPanel
    Friend WithEvents HCL_概览 As LakeUI.HtmlColorLabel
    Friend WithEvents FLP_管理操作 As LakeUI.ModernPanel
    Friend WithEvents MB_打开目录 As LakeUI.ModernButton
    Friend WithEvents MB_刷新 As LakeUI.ModernButton
    Friend WithEvents MB_切换启用 As LakeUI.ModernButton
    Friend WithEvents MB_上移 As LakeUI.ModernButton
    Friend WithEvents MB_下移 As LakeUI.ModernButton
    Friend WithEvents MB_重启应用 As LakeUI.ModernButton
    Friend WithEvents HCL_页面标题 As LakeUI.HtmlColorLabel
End Class
