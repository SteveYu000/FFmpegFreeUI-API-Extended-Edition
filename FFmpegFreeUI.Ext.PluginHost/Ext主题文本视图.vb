Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI
Imports 总览流 = FFmpegFreeUI.预设数据_v6.滤镜排序单片结构.流类型

Friend NotInheritable Class Ext主题文本视图
    Inherits Ext主题文字编辑器
    Implements IExtTextViewer

    Private ReadOnly 文本框 As ModernTextBox
    Private ReadOnly 行数 As Integer
    Private 总览行 As ExtOverviewLine() = Array.Empty(Of ExtOverviewLine)()

    Public Sub New(options As ExtTextViewerOptions)
        MyBase.New(New ModernTextBox With {
            .MultiLine = True, .ReadOnly = True, .WordWrap = options.WordWrap, .MaxUndoCount = 0,
            .ShowLineNumbers = options.ShowLineNumbers.GetValueOrDefault(options.Style = ExtTextViewerStyle.Overview),
            .LineHeight = 20, .LineNumberBackColor = 表面(40), .LineNumberForeColor = Color.Silver,
            .BackColor = Color.Transparent, .BackColor1 = 表面(40), .BorderRadius = 10, .BorderSize = 0,
            .BorderColor = 表面(40), .BorderColorFocus = 表面(40), .Padding = New Padding(10, 8, 10, 8),
            .ScrollBarColor = 表面(40), .ScrollBarHoverColor = 表面(120), .ScrollBarTrackColor = 表面(20),
            .SelectionColor = 表面(40)
        }, 11)
        文本框 = DirectCast(Control, ModernTextBox)
        行数 = options.PreferredLineCount
        Style = options.Style
        If Style = ExtTextViewerStyle.CommandLine OrElse Style = ExtTextViewerStyle.Log Then
            文本框.SyntaxHighlighter = FFmpeg输出语法高亮器_v6.默认实例
            文本框.EnableSyntaxHighlight = True
        End If
        尺寸更新()
    End Sub

    Friend Overrides Function 首选高度() As Integer
        Return 像素(Control, 文本框.LineHeight) * 行数 + 文本框.DeviceLayout.Padding.Vertical
    End Function

    Public ReadOnly Property Style As ExtTextViewerStyle Implements IExtTextViewer.Style

    Public Property Text As String Implements IExtTextViewer.Text
        Get
            Return 文本框.Text
        End Get
        Set(value As String)
            If Style = ExtTextViewerStyle.Overview Then
                SetOverview(If(value, "").ReplaceLineEndings(vbLf).Split(ChrW(10)).Select(Function(s) New ExtOverviewLine(s)).ToArray())
            Else
                文本框.Text = If(value, "").ReplaceLineEndings(vbLf)
                If Style = ExtTextViewerStyle.Log Then ScrollToBottom() Else ScrollToTop()
            End If
        End Set
    End Property

    Public Sub SetOverview(lines As IReadOnlyList(Of ExtOverviewLine)) Implements IExtTextViewer.SetOverview
        If Style <> ExtTextViewerStyle.Overview Then Throw New InvalidOperationException("只有总览视图支持 SetOverview。")
        ArgumentNullException.ThrowIfNull(lines)
        呈现总览(lines.ToArray(), True)
    End Sub

    ' 复用预设管理的流分类、名称和警告规则。多行值不按冒号重新猜测名称。
    Private Sub 呈现总览(lines As ExtOverviewLine(), reset As Boolean)
        Dim document As New 预设管理_v6.总览文档()
        For Each line In lines
            If line Is Nothing OrElse line.Text Is Nothing Then Throw New ArgumentException("总览行不能为 null。", NameOf(lines))
            Select Case line.Category
                Case ExtOverviewCategory.Video : document.添加(line.Text, 总览流.视频)
                Case ExtOverviewCategory.Audio : document.添加(line.Text, 总览流.音频)
                Case ExtOverviewCategory.General : document.添加(line.Text, 总览流.未设定)
                Case Else : Throw New ArgumentOutOfRangeException(NameOf(line.Category))
            End Select
        Next
        总览行 = lines
        文本框.EnableSyntaxHighlight = False
        文本框.Text = String.Join(vbCrLf, document.文本行)
        文本框.SyntaxHighlighter = document
        文本框.EnableSyntaxHighlight = True
        If reset Then ScrollToTop()
    End Sub

    Public Sub AppendText(text As String, Optional scrollToEnd As Boolean? = Nothing) Implements IExtTextViewer.AppendText
        If Not String.IsNullOrEmpty(text) Then 追加(text, False, scrollToEnd)
    End Sub

    Public Sub AppendLine(text As String, Optional scrollToEnd As Boolean? = Nothing) Implements IExtTextViewer.AppendLine
        ArgumentNullException.ThrowIfNull(text)
        If text.Contains(ChrW(10)) OrElse text.Contains(ChrW(13)) Then Throw New ArgumentException("换行内容请用 AppendText。", NameOf(text))
        追加(text, True, scrollToEnd)
    End Sub

    Private Sub 追加(text As String, newLine As Boolean, scrollToEnd As Boolean?)
        Dim follow = scrollToEnd.GetValueOrDefault(Style = ExtTextViewerStyle.Log)
        文本框.PreserveScrollPosition = Not follow
        Try
            If Style = ExtTextViewerStyle.Overview Then
                Dim rows = 总览行.ToList()
                Dim parts = text.ReplaceLineEndings(vbLf).Split(ChrW(10))
                If Not newLine AndAlso rows.Count > 0 Then
                    Dim last = rows(rows.Count - 1)
                    rows(rows.Count - 1) = New ExtOverviewLine(last.Text & parts(0), last.Category)
                Else
                    If rows.Count = 1 AndAlso rows(0).Text.Length = 0 Then rows.Clear()
                    rows.Add(New ExtOverviewLine(parts(0)))
                End If
                For i = 1 To parts.Length - 1
                    rows.Add(New ExtOverviewLine(parts(i)))
                Next
                呈现总览(rows.ToArray(), False)
            ElseIf newLine Then
                ' LakeUI 逐行路径只构建新增行，不复制整段日志。
                文本框.AppendLine(text)
            Else
                文本框.AppendText(text.ReplaceLineEndings(vbLf))
            End If
            If follow Then ScrollToBottom()
        Finally
            文本框.PreserveScrollPosition = False
        End Try
    End Sub

    Public Sub ScrollToTop() Implements IExtTextViewer.ScrollToTop
        文本框.ScrollToTop()
    End Sub

    Public Sub ScrollToBottom() Implements IExtTextViewer.ScrollToBottom
        文本框.ScrollToBottom()
    End Sub
End Class
