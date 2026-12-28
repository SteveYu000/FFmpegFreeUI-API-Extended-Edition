Imports System.Drawing
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

Friend NotInheritable Class Ext主题滑块
    Inherits Ext主题编辑器
    Implements IExtSlider

    Private ReadOnly 滑块 As ExcellentTrackBar

    Public Sub New(minimum As Double, maximum As Double, [step] As Double)
        MyBase.New(New ExcellentTrackBar With {
            .Minimum = minimum, .Maximum = maximum, .SmallChange = [step], .Value = minimum,
            .BackColor = 表面(20), .LabelColor = 提示色, .LabelLineColor = 提示色,
            .TrackColor = 提示色, .TrackFillColor = Color.Transparent, .ThumbBorderWidth = 0,
            .ThumbTextMode = ExcellentTrackBar.ThumbTextModeEnum.Value, .ThumbWidth = 42,
            .ThumbColor = 界面配色_v6.主要操作色
        })
        滑块 = DirectCast(Control, ExcellentTrackBar)
        AddHandler 滑块.ValueChanged, Sub()
                                      If Not 静默 Then RaiseEvent ValueChanged(Me, EventArgs.Empty)
                                  End Sub
        尺寸更新()
    End Sub

    Public ReadOnly Property Minimum As Double Implements IExtSlider.Minimum
        Get
            Return 滑块.Minimum
        End Get
    End Property

    Public ReadOnly Property Maximum As Double Implements IExtSlider.Maximum
        Get
            Return 滑块.Maximum
        End Get
    End Property

    Public Property Value As Double Implements IExtSlider.Value
        Get
            Return 滑块.Value
        End Get
        Set(value As Double)
            If Not Double.IsFinite(value) OrElse value < Minimum OrElse value > Maximum Then Throw New ArgumentOutOfRangeException(NameOf(value))
            滑块.Value = value
        End Set
    End Property

    Public Event ValueChanged As EventHandler Implements IExtSlider.ValueChanged
End Class

Friend NotInheritable Class Ext主题开关
    Inherits Ext主题编辑器
    Implements IExtSwitch

    Private ReadOnly 开关 As BooleanSwitch

    Public Sub New(isChecked As Boolean)
        MyBase.New(New BooleanSwitch With {
            .BackColor = Color.Transparent, .BorderColor = 提示色, .BorderSize = 2,
            .KnobColor = Color.Gainsboro, .KnobPadding = 4, .TrackColorOff = 表面(40),
            .TrackColorOn = Color.MediumSlateBlue, .Checked = isChecked
        })
        开关 = DirectCast(Control, BooleanSwitch)
        AddHandler 开关.CheckedChanged, Sub()
                                        If Not 静默 Then RaiseEvent CheckedChanged(Me, EventArgs.Empty)
                                    End Sub
        尺寸更新()
    End Sub

    Friend Overrides Function 最小输入宽度() As Integer
        Return 像素(Control, 55)
    End Function

    Friend Overrides Sub 尺寸更新()
        If Control.Parent Is Nothing Then Control.Size = New Size(最小输入宽度(), 首选高度())
        请求排版()
    End Sub

    Public Property Checked As Boolean Implements IExtSwitch.Checked
        Get
            Return 开关.Checked
        End Get
        Set(value As Boolean)
            开关.Checked = value
        End Set
    End Property

    Public Event CheckedChanged As EventHandler Implements IExtSwitch.CheckedChanged
End Class

Friend NotInheritable Class Ext主题进度条
    Inherits Ext主题编辑器
    Implements IExtProgressBar

    Private ReadOnly 进度 As ExcellentProgressBar

    Public Sub New(maximum As Integer)
        MyBase.New(New ExcellentProgressBar With {
            .Minimum = 0, .Maximum = maximum, .BackColor1 = Color.Transparent,
            .BorderRadius = 10, .FillColor = Color.FromArgb(180, Color.OliveDrab), .TrackColor = 表面(40)
        })
        进度 = DirectCast(Control, ExcellentProgressBar)
        尺寸更新()
    End Sub

    Public ReadOnly Property Maximum As Integer Implements IExtProgressBar.Maximum
        Get
            Return 进度.Maximum
        End Get
    End Property

    Public Property Value As Integer Implements IExtProgressBar.Value
        Get
            Return 进度.Value
        End Get
        Set(value As Integer)
            If value < 0 OrElse value > Maximum Then Throw New ArgumentOutOfRangeException(NameOf(value))
            进度.Value = value
        End Set
    End Property
End Class
