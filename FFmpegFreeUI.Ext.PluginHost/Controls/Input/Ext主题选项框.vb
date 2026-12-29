Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

' LakeUI 按显示文字匹配提示，按索引发选择事件。这里将显示文字、禁用状态和稳定的插件值分开。
Friend NotInheritable Class Ext主题选项框
    Inherits Ext主题下拉框
    Implements IExtChoiceBox

    Private ReadOnly 选项控件 As 分组下拉框
    Private 已确认值 As String
    Private 值索引 As New Dictionary(Of String, Integer)(StringComparer.Ordinal)

    Public Sub New(items As ExtChoice(), options As ExtComboBoxOptions)
        MyBase.New(New 分组下拉框(), options)
        选项控件 = DirectCast(下拉, 分组下拉框)
        应用选项(items)
    End Sub

    Friend Shared Function 检查选项(items As IReadOnlyList(Of ExtChoice)) As ExtChoice()
        ArgumentNullException.ThrowIfNull(items)
        Dim copy = items.ToArray()
        Dim labels As New HashSet(Of String)(StringComparer.Ordinal)
        Dim values As New HashSet(Of String)(StringComparer.Ordinal)
        For Each item In copy
            If item Is Nothing OrElse String.IsNullOrWhiteSpace(item.Text) OrElse Not labels.Add(item.Text) Then
                Throw New ArgumentException("显示文字必须非空且唯一。", NameOf(items))
            End If
            If Not item.IsHeader AndAlso Not values.Add(If(item.Value, item.Text)) Then Throw New ArgumentException("选项的值不能重复。", NameOf(items))
        Next
        Return copy
    End Function

    Public ReadOnly Property Choices As IReadOnlyList(Of ExtChoice) Implements IExtChoiceBox.Choices
        Get
            Return 选项控件.选项
        End Get
    End Property

    Public Property SelectedValue As String Implements IExtChoiceBox.SelectedValue
        Get
            If SelectedIndex < 0 Then Return Nothing
            Dim item = Choices(SelectedIndex)
            Return If(item.Value, item.Text)
        End Get
        Set(value As String)
            Dim index As Integer
            If value Is Nothing Then
                SelectedIndex = -1
            ElseIf 值索引.TryGetValue(value, index) Then
                SelectedIndex = index
            Else
                Throw New ArgumentException("该值不在可选列表中。", NameOf(value))
            End If
        End Set
    End Property

    Protected Overrides Function 可接受(index As Integer) As Boolean
        Return index < 0 OrElse 选项控件.可选(index)
    End Function

    Protected Overrides Sub 选项已确认()
        Dim current = SelectedValue
        If String.Equals(已确认值, current, StringComparison.Ordinal) Then Return
        已确认值 = current
        If Not 静默 Then RaiseEvent SelectedValueChanged(Me, EventArgs.Empty)
    End Sub

    Protected Friend Overrides Sub 确认当前值()
        MyBase.确认当前值()
        已确认值 = SelectedValue
    End Sub

    Public Overrides Sub SetItems(items As IReadOnlyList(Of String))
        ArgumentNullException.ThrowIfNull(items)
        SetChoices(items.Select(Function(s) New ExtChoice(s)).ToArray())
    End Sub

    Public Sub SetChoices(items As IReadOnlyList(Of ExtChoice)) Implements IExtChoiceBox.SetChoices
        应用选项(检查选项(items))
    End Sub

    Private Sub 应用选项(items As ExtChoice())
        Dim previous = SelectedValue
        选项控件.选项 = Array.AsReadOnly(items)
        值索引.Clear()
        下拉.ItemToolTips.Clear()
        For i = 0 To items.Length - 1
            Dim item = items(i)
            If 选项控件.可选(i) Then 值索引.Add(If(item.Value, item.Text), i)
        Next
        下拉.ItemToolTips.AddRange(items.Where(Function(item) Not String.IsNullOrWhiteSpace(item.ToolTip)).
            Select(Function(item) New ModernComboBox.ToolTipEntry(item.Text, item.ToolTip)))
        替换列表(items.Select(Function(item) item.Text).ToArray(),
             Sub()
                 Dim index As Integer
                 If previous IsNot Nothing AndAlso 值索引.TryGetValue(previous, index) Then 下拉.SelectedIndex = index
             End Sub)
    End Sub

    Public Event SelectedValueChanged As EventHandler Implements IExtChoiceBox.SelectedValueChanged

    ' 复用原生弹层、模糊、滚动和命中测试，只改变不可选行的前景绘制。
    Private NotInheritable Class 分组下拉框
        Inherits ModernComboBox

        <System.ComponentModel.Browsable(False), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
        Friend Property 选项 As IReadOnlyList(Of ExtChoice) = Array.Empty(Of ExtChoice)()

        Friend Function 可选(index As Integer) As Boolean
            Return index >= 0 AndAlso index < 选项.Count AndAlso 选项(index).Enabled AndAlso Not 选项(index).IsHeader
        End Function

        Private Sub 移动(direction As Integer)
            Dim i = SelectedIndex + direction
            While i >= 0 AndAlso i < 选项.Count
                If 可选(i) Then
                    SelectedIndex = i
                    Return
                End If
                i += direction
            End While
        End Sub

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            If DroppedDown AndAlso (e.KeyCode = Keys.Down OrElse e.KeyCode = Keys.Up) Then
                移动(If(e.KeyCode = Keys.Down, 1, -1))
                e.Handled = True
                Return
            End If
            MyBase.OnKeyDown(e)
        End Sub

        Protected Overrides Sub OnMouseWheel(e As MouseEventArgs)
            If Not DroppedDown AndAlso e.Delta <> 0 Then
                移动(If(e.Delta < 0, 1, -1))
                Return
            End If
            MyBase.OnMouseWheel(e)
        End Sub

        Private Function 特殊行(index As Integer, ByRef rect As RectangleF, ByRef tint As Color) As Boolean
            If index < 0 OrElse index >= 选项.Count OrElse 可选(index) Then Return False
            tint = If(选项(index).IsHeader, 界面主题_v6.获取当前主题前景色(界面配色_v6.主要操作色), Color.FromArgb(145, tint))
            rect = New RectangleF(rect.X + DropDownPadding.Left + 4, rect.Y,
                                  Math.Max(0, rect.Width - DropDownPadding.Horizontal - 8), rect.Height)
            Return True
        End Function

        Protected Overrides Function RenderCustomDropDownItemGpu(context As D3D_PaintContext, itemIndex As Integer,
                                                                  itemRect As RectangleF, textColor As Color) As Boolean
            If Not 特殊行(itemIndex, itemRect, textColor) Then Return False
            context.DrawText(选项(itemIndex).Text, Font, textColor, itemRect,
                             Vortice.DirectWrite.TextAlignment.Leading, Vortice.DirectWrite.ParagraphAlignment.Center)
            Return True
        End Function

        Protected Overrides Function RenderCustomDropDownItemGpu12(context As D3D12_PaintContext, itemIndex As Integer,
                                                                    itemRect As RectangleF, textColor As Color) As Boolean
            If Not 特殊行(itemIndex, itemRect, textColor) Then Return False
            context.DrawText(选项(itemIndex).Text, Font, textColor, itemRect, D3D_D2DInterop.GetCurrentDpiScale(Me),
                             Vortice.DirectWrite.TextAlignment.Leading, Vortice.DirectWrite.ParagraphAlignment.Center)
            Return True
        End Function
    End Class
End Class
