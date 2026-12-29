Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

Friend NotInheritable Class Ext主题控件工厂
    Implements IExtPluginControlFactory

    Public Function CreateHorizontalLayout(Optional options As ExtLayoutOptions = Nothing) As IExtBoxLayout Implements IExtPluginControlFactory.CreateHorizontalLayout
        Return New Ext主题线性布局(True, If(options, New ExtLayoutOptions()))
    End Function

    Public Function CreateVerticalLayout(Optional options As ExtLayoutOptions = Nothing) As IExtBoxLayout Implements IExtPluginControlFactory.CreateVerticalLayout
        Return New Ext主题线性布局(False, If(options, New ExtLayoutOptions()))
    End Function

    Public Function CreateGridLayout(Optional options As ExtLayoutOptions = Nothing) As IExtGridLayout Implements IExtPluginControlFactory.CreateGridLayout
        Return New Ext主题网格布局(If(options, New ExtLayoutOptions()))
    End Function

    Public Function CreatePage(Optional options As ExtPageOptions = Nothing) As IExtPage Implements IExtPluginControlFactory.CreatePage
        Return New Ext主题页面(options?.AccessibleName)
    End Function

    Public Function CreateSection(title As String, Optional options As ExtSectionOptions = Nothing) As IExtSection Implements IExtPluginControlFactory.CreateSection
        If options IsNot Nothing AndAlso Not [Enum].IsDefined(options.Surface) Then Throw New ArgumentOutOfRangeException(NameOf(options.Surface))
        Return New Ext主题分区(title, options)
    End Function

    Private Shared Function 应用文字(Of T As {IExtControl, IExtTextAppearance})(item As T, options As ExtTextAppearanceOptions) As T
        Try
            If options?.FontSizeInPoints IsNot Nothing Then item.FontSizeInPoints = options.FontSizeInPoints
            If options?.ForeColor IsNot Nothing Then item.ForeColor = options.ForeColor
            Return item
        Catch
            item.Control.Dispose()
            Throw
        End Try
    End Function

    Public Function CreateButton(text As String, Optional options As ExtButtonOptions = Nothing) As IExtButton Implements IExtPluginControlFactory.CreateButton
        If options IsNot Nothing AndAlso Not [Enum].IsDefined(options.Style) Then Throw New ArgumentOutOfRangeException(NameOf(options.Style))
        Return 应用文字(New Ext主题按钮(text, If(options, New ExtButtonOptions())), options)
    End Function

    Public Function CreateLabel(text As String, Optional options As ExtLabelOptions = Nothing) As IExtLabel Implements IExtPluginControlFactory.CreateLabel
        If options IsNot Nothing AndAlso Not [Enum].IsDefined(options.TextAlign) Then Throw New ArgumentOutOfRangeException(NameOf(options.TextAlign))
        Return 应用文字(New Ext主题标签(text, If(options?.Tone, ExtControlTone.Default)) With {
            .ToolTip = options?.ToolTip, .TextAlign = If(options?.TextAlign, HorizontalAlignment.Left)
        }, options)
    End Function

    Public Function CreateTextBox(Optional options As ExtTextBoxOptions = Nothing) As IExtTextBox Implements IExtPluginControlFactory.CreateTextBox
        options = If(options, New ExtTextBoxOptions())
        If options.PreferredLineCount.HasValue AndAlso (options.PreferredLineCount < 1 OrElse options.PreferredLineCount > 100) Then
            Throw New ArgumentOutOfRangeException(NameOf(options.PreferredLineCount))
        End If
        Return 应用文字(New Ext主题文本框(options), options)
    End Function

    Public Function CreateComboBox(items As IReadOnlyList(Of String), Optional options As ExtComboBoxOptions = Nothing) As IExtComboBox Implements IExtPluginControlFactory.CreateComboBox
        ArgumentNullException.ThrowIfNull(items)
        Return New Ext主题下拉框(items, If(options, New ExtComboBoxOptions()))
    End Function

    Public Function CreateCheckBox(text As String, Optional options As ExtCheckBoxOptions = Nothing) As IExtCheckBox Implements IExtPluginControlFactory.CreateCheckBox
        If options IsNot Nothing AndAlso Not [Enum].IsDefined(options.Style) Then Throw New ArgumentOutOfRangeException(NameOf(options.Style))
        Return 应用文字(New Ext主题复选框(text, If(options, New ExtCheckBoxOptions())), options)
    End Function

    Public Function CreateChoiceBox(items As IReadOnlyList(Of ExtChoice), Optional options As ExtComboBoxOptions = Nothing) As IExtChoiceBox Implements IExtPluginControlFactory.CreateChoiceBox
        If options IsNot Nothing AndAlso options.Editable Then Throw New ArgumentException("带独立值的选项不可自由输入。", NameOf(options))
        Return New Ext主题选项框(Ext主题选项框.检查选项(items), If(options, New ExtComboBoxOptions()))
    End Function

    Public Function CreateListBox(items As IReadOnlyList(Of String), Optional height As Integer = 180) As IExtListBox Implements IExtPluginControlFactory.CreateListBox
        ArgumentNullException.ThrowIfNull(items)
        If items.Any(Function(item) item Is Nothing) Then Throw New ArgumentException("列表项不能为 null。", NameOf(items))
        If height < 1 Then Throw New ArgumentOutOfRangeException(NameOf(height))
        Return New Ext主题列表(items, height)
    End Function

    Public Function CreateTable(columns As IReadOnlyList(Of ExtTableColumn), Optional options As ExtTableOptions = Nothing) As IExtTable Implements IExtPluginControlFactory.CreateTable
        options = If(options, New ExtTableOptions())
        If Not [Enum].IsDefined(options.Style) Then Throw New ArgumentOutOfRangeException(NameOf(options.Style))
        If options.Height < 1 Then Throw New ArgumentOutOfRangeException(NameOf(options.Height))
        ArgumentNullException.ThrowIfNull(columns)
        Dim copy = columns.ToArray()
        If copy.Length = 0 OrElse copy.Any(Function(col) col Is Nothing OrElse col.Width < 1 OrElse col.Title Is Nothing) OrElse
           copy.Where(Function(col) col.Fill).Count() > 1 Then
            Throw New ArgumentException("至少需要一列，列宽必须为正，最多允许一列自动填充。", NameOf(columns))
        End If
        Return New Ext主题表格(copy, options)
    End Function

    Public Function CreateTextViewer(Optional options As ExtTextViewerOptions = Nothing) As IExtTextViewer Implements IExtPluginControlFactory.CreateTextViewer
        options = If(options, New ExtTextViewerOptions())
        If Not [Enum].IsDefined(options.Style) Then Throw New ArgumentOutOfRangeException(NameOf(options.Style))
        If options.PreferredLineCount < 1 OrElse options.PreferredLineCount > 100 Then Throw New ArgumentOutOfRangeException(NameOf(options.PreferredLineCount))
        Return 应用文字(New Ext主题文本视图(options), options)
    End Function

    Public Function CreateSlider(Optional minimum As Double = 0, Optional maximum As Double = 100, Optional [step] As Double = 1) As IExtSlider Implements IExtPluginControlFactory.CreateSlider
        If Not Double.IsFinite(minimum) Then Throw New ArgumentOutOfRangeException(NameOf(minimum))
        If Not Double.IsFinite(maximum - minimum) OrElse maximum <= minimum Then Throw New ArgumentOutOfRangeException(NameOf(maximum))
        If Not Double.IsFinite([step]) OrElse [step] < 0.001 Then Throw New ArgumentOutOfRangeException(NameOf([step]))
        Return New Ext主题滑块(minimum, maximum, [step])
    End Function

    Public Function CreateSwitch(Optional isChecked As Boolean = False) As IExtSwitch Implements IExtPluginControlFactory.CreateSwitch
        Return New Ext主题开关(isChecked)
    End Function

    Public Function CreateProgressBar(Optional maximum As Integer = 100) As IExtProgressBar Implements IExtPluginControlFactory.CreateProgressBar
        If maximum < 1 Then Throw New ArgumentOutOfRangeException(NameOf(maximum))
        Return New Ext主题进度条(maximum)
    End Function

    Public Function CreateProgressRing(Optional diameter As Integer = 24) As IExtProgressRing Implements IExtPluginControlFactory.CreateProgressRing
        If diameter < 1 OrElse diameter > 4096 Then Throw New ArgumentOutOfRangeException(NameOf(diameter))
        Return New Ext主题进度环(diameter)
    End Function

    Public Function CreateTabList() As IExtTabList Implements IExtPluginControlFactory.CreateTabList
        Return New Ext主题导航()
    End Function

    Public Function CreatePopupMenu(items As IReadOnlyList(Of ExtPopupMenuItem)) As IExtPopupMenu Implements IExtPluginControlFactory.CreatePopupMenu
        ArgumentNullException.ThrowIfNull(items)
        Return New Ext主题弹出菜单(items)
    End Function
End Class

' 深色基准来自质量页、动态模糊页和编码队列的设计器，浅色映射交给主程序。
Friend Module Ext控件样式
    Friend Function 表面(alpha As Integer) As Color
        Return Color.FromArgb(alpha, 220, 220, 220)
    End Function

    Friend ReadOnly 提示色 As Color = Color.FromArgb(120, 255, 255, 255)

    Friend Function 语义色(tone As ExtControlTone) As Color
        Select Case tone
            Case ExtControlTone.Default : Return Color.Silver
            Case ExtControlTone.Secondary : Return 界面配色_v6.次要文本色
            Case ExtControlTone.Primary : Return 界面配色_v6.主要操作色
            Case ExtControlTone.Success : Return 界面配色_v6.成功提示色
            Case ExtControlTone.Warning : Return 界面配色_v6.等待提示色
            Case ExtControlTone.Danger : Return 界面配色_v6.危险操作色
            Case Else : Throw New ArgumentOutOfRangeException(NameOf(tone))
        End Select
    End Function

    Friend Function 纯文本(text As String) As String
        Return 界面主题_v6.标签纯文本(text)
    End Function

    Friend Function 新标签(Optional foreground As Color = Nothing) As HtmlColorLabel
        Return New HtmlColorLabel With {
            .BackColor = Color.Transparent, .BackColor1 = Color.Transparent, .BorderSize = 0,
            .ForeColor = If(foreground.IsEmpty, Color.Silver, foreground), .DisabledOverlayColor = Color.Transparent,
            .TextAlign = HtmlColorLabel.TextAlignEnum.MiddleLeft, .Padding = Padding.Empty
        }
    End Function
End Module

Friend MustInherit Class Ext主题文字控件
    Inherits Ext主题控件
    Implements IExtTextAppearance

    Protected Sub New(view As Control, Optional points As Single = 10)
        MyBase.New(view, points)
    End Sub

    Public Property ForeColor As Color? Implements IExtTextAppearance.ForeColor
        Get
            Return 文字颜色
        End Get
        Set(value As Color?)
            文字颜色 = value
        End Set
    End Property

    Public Property FontSizeInPoints As Single? Implements IExtTextAppearance.FontSizeInPoints
        Get
            Return 设定字号
        End Get
        Set(value As Single?)
            设定字号 = value
        End Set
    End Property
End Class

Friend NotInheritable Class Ext主题按钮
    Inherits Ext主题文字控件
    Implements IExtButton

    Private ReadOnly 按钮 As ModernButton
    Private 色调 As ExtControlTone
    Friend Property 顶栏项 As Boolean

    Public Sub New(text As String, options As ExtButtonOptions)
        MyBase.New(New ModernButton With {
            .Text = If(text, ""), .ToolTipText = If(options.ToolTip, ""), .BorderRadius = If(options.Style = ExtButtonStyle.Compact, 8, 10), .BorderSize = 0,
            .BackColor = Color.Transparent, .ForeColor = 语义色(options.Tone),
            .BackColor1 = If(options.Style = ExtButtonStyle.Toolbar, Color.Transparent, 表面(40)),
            .HoverBackColor1 = 表面(If(options.Style = ExtButtonStyle.Toolbar, 40, 60)),
            .PressedBackColor1 = 表面(If(options.Style = ExtButtonStyle.Toolbar, 60, 80)),
            .BorderColor = Color.Transparent, .HoverBorderColor = Color.Transparent,
            .PressedBorderColor = If(options.Style = ExtButtonStyle.Toolbar, 语义色(options.Tone), Color.Transparent)
        }, If(options.Style = ExtButtonStyle.Toolbar, 11.0F, 10.0F))
        按钮 = DirectCast(Control, ModernButton)
        Style = options.Style
        色调 = options.Tone
        AddHandler 按钮.Click, Sub() RaiseEvent Click(Me, EventArgs.Empty)
        尺寸更新()
    End Sub

    Friend Function 首选尺寸() As Size
        Dim size = 文字尺寸(Control, Text)
        Return New Size(Math.Max(像素(Control, 60), size.Width + 像素(Control, 28)),
                        Math.Max(像素(Control, If(Style = ExtButtonStyle.Toolbar, 35, If(Style = ExtButtonStyle.Compact, 30, 32))), size.Height + 像素(Control, 8)))
    End Function

    Friend Overrides Sub 尺寸更新()
        If 顶栏项 OrElse Control.Dock = DockStyle.Left Then
            Control.Width = 首选尺寸().Width
        ElseIf Control.Dock = DockStyle.Top OrElse Control.Dock = DockStyle.Bottom Then
            Control.Height = 首选尺寸().Height
        ElseIf Control.Parent Is Nothing Then
            Control.Size = 首选尺寸()
        End If
        请求排版()
    End Sub

    Public ReadOnly Property Style As ExtButtonStyle Implements IExtButton.Style
    Public Property Tone As ExtControlTone Implements IExtButton.Tone
        Get
            Return 色调
        End Get
        Set(value As ExtControlTone)
            界面主题_v6.更新插件前景(按钮, 语义色(value), Style = ExtButtonStyle.Toolbar)
            色调 = value
        End Set
    End Property
    Public Property Text As String Implements IExtButton.Text
        Get
            Return 按钮.Text
        End Get
        Set(value As String)
            按钮.Text = If(value, "")
            尺寸更新()
        End Set
    End Property
    Public Event Click As EventHandler Implements IExtButton.Click
End Class

Friend NotInheritable Class Ext主题标签
    Inherits Ext主题文字控件
    Implements IExtLabel

    Private 色调 As ExtControlTone
    Private 原文 As String
    Private 上次宽度 As Integer
    Public Sub New(text As String, tone As ExtControlTone)
        MyBase.New(新标签(语义色(tone)))
        色调 = tone
        AddHandler Control.EnabledChanged, Sub() 界面主题_v6.登记插件控件(Control)
        Me.Text = text
        AddHandler Control.SizeChanged, Sub()
                                            If Control.Width <> 上次宽度 AndAlso 自动行高 Then 尺寸更新()
                                        End Sub
        AddHandler Control.DockChanged, Sub()
                                            If 自动行高 Then 尺寸更新()
                                        End Sub
    End Sub

    Private ReadOnly Property 自动行高 As Boolean
        Get
            Return Control.Dock = DockStyle.Top OrElse Control.Dock = DockStyle.Bottom
        End Get
    End Property

    Public Property Text As String Implements IExtLabel.Text
        Get
            Return 原文
        End Get
        Set(value As String)
            原文 = If(value, "")
            Control.Text = 纯文本(原文)
            尺寸更新()
        End Set
    End Property

    Friend Overrides Sub 尺寸更新()
        If 自动行高 Then
            上次宽度 = Control.Width
            Control.Height = Ext主题分区.标签高度(Control, 上次宽度)
        ElseIf Control.Parent Is Nothing Then
            Control.Size = DirectCast(Control, HtmlColorLabel).GetPreferredSizeForText(Control.Text, New Size(像素(Control, 400), 0))
        End If
        请求排版()
    End Sub

    Public Property TextAlign As HorizontalAlignment Implements IExtLabel.TextAlign
        Get
            Return _对齐
        End Get
        Set(value As HorizontalAlignment)
            Dim label = DirectCast(Control, HtmlColorLabel)
            Select Case value
                Case HorizontalAlignment.Left : label.TextAlign = HtmlColorLabel.TextAlignEnum.MiddleLeft
                Case HorizontalAlignment.Center : label.TextAlign = HtmlColorLabel.TextAlignEnum.Center
                Case HorizontalAlignment.Right : label.TextAlign = HtmlColorLabel.TextAlignEnum.MiddleRight
                Case Else : Throw New ArgumentOutOfRangeException(NameOf(value))
            End Select
            _对齐 = value
        End Set
    End Property
    Private _对齐 As HorizontalAlignment

    Public Property ToolTip As String Implements IExtLabel.ToolTip
        Get
            Return DirectCast(Control, HtmlColorLabel).ToolTipText
        End Get
        Set(value As String)
            DirectCast(Control, HtmlColorLabel).ToolTipText = If(value, "")
            尺寸更新()
        End Set
    End Property

    Public Property Tone As ExtControlTone Implements IExtLabel.Tone
        Get
            Return 色调
        End Get
        Set(value As ExtControlTone)
            界面主题_v6.更新插件前景(Control, 语义色(value))
            色调 = value
        End Set
    End Property
End Class
