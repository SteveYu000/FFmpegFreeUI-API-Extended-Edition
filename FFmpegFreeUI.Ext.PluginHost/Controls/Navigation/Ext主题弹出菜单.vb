Imports System.Drawing
Imports System.Windows.Forms
Imports FFmpegFreeUI.Ext.PluginSdk
Imports LakeUI

' 每个子菜单都是独立的 Component，父菜单只持有引用，不负责 Dispose。
Friend NotInheritable Class Ext主题弹出菜单
    Implements IExtPopupMenu

    Private ReadOnly 菜单组 As New List(Of ModernContextMenu)
    Private ReadOnly 根菜单 As ModernContextMenu
    Private 来源 As Control
    Private 已释放 As Boolean

    Public Sub New(items As IReadOnlyList(Of ExtPopupMenuItem))
        Try
            根菜单 = 创建菜单(items, New HashSet(Of ExtPopupMenuItem)(ReferenceEqualityComparer.Instance))
        Catch
            Dispose()
            Throw
        End Try
    End Sub

    Private Function 创建菜单(items As IReadOnlyList(Of ExtPopupMenuItem), path As HashSet(Of ExtPopupMenuItem)) As ModernContextMenu
        If items.Count = 0 Then Throw New ArgumentException("菜单不能为空。", NameOf(items))
        Dim menu As New ModernContextMenu With {
            .BackdropMode = ModernContextMenu.BackdropModeEnum.Auto, .BackdropBlurPasses = 2,
            .BackdropBlurRadius = 30, .BackdropNoiseOpacity = 0, .BackdropTintColor = Color.FromArgb(120, Color.Black),
            .BorderColor = 表面(80), .SeparatorColor = 表面(80), .HoverBackColor = 表面(60),
            .PressedBackColor = 表面(80), .HoverRadius = 5, .IconSize = 0, .ItemHeight = 28,
            .ItemPadding = New Padding(10, 0, 10, 0), .DescriptionForeColor = 界面配色_v6.次要文本色
        }
        菜单组.Add(menu)
        For Each item In items
            If item Is Nothing OrElse Not path.Add(item) Then Throw New ArgumentException("菜单项不能为 null 或循环引用。", NameOf(items))
            Dim branch = item.Children IsNot Nothing
            If (Not item.IsSeparator AndAlso String.IsNullOrWhiteSpace(item.Text)) OrElse
               (item.IsHeader AndAlso item.IsSeparator) OrElse
               ((item.IsHeader OrElse item.IsSeparator) AndAlso (item.Execute IsNot Nothing OrElse branch OrElse item.Checked)) OrElse
               (branch AndAlso item.Execute IsNot Nothing) OrElse
               (Not branch AndAlso Not item.IsHeader AndAlso Not item.IsSeparator AndAlso item.Enabled AndAlso item.Execute Is Nothing) Then
                Throw New ArgumentException("菜单项需指定操作、子菜单、分组说明或分隔线中的一种。", NameOf(items))
            End If
            Dim entry As New ModernContextMenu.ModernMenuItem(item.Text) With {
                .IsSeparator = item.IsSeparator, .IsDescription = item.IsHeader OrElse Not item.Enabled,
                .Checked = item.Checked, .ToggleCheckOnClick = False
            }
            If branch Then
                Dim child = 创建菜单(item.Children, path)
                If item.Enabled Then entry.SubMenu = child
            ElseIf item.Enabled AndAlso item.Execute IsNot Nothing Then
                Dim execute = item.Execute
                AddHandler entry.Click, Sub()
                                            If Not 已释放 AndAlso 来源 IsNot Nothing AndAlso Not 来源.IsDisposed AndAlso 来源.Enabled Then execute()
                                        End Sub
            End If
            menu.Items.Add(entry)
            path.Remove(item)
        Next
        Return menu
    End Function

    Public Sub ShowBelow(anchor As IExtControl) Implements IExtPopupMenu.ShowBelow
        ArgumentNullException.ThrowIfNull(anchor)
        ShowAt(anchor, New Point(0, anchor.Control.Height))
    End Sub

    Public Sub ShowAt(anchor As IExtControl, location As Point) Implements IExtPopupMenu.ShowAt
        ObjectDisposedException.ThrowIf(已释放, Me)
        ArgumentNullException.ThrowIfNull(anchor)
        Dim view = anchor.Control
        ObjectDisposedException.ThrowIf(view.IsDisposed, view)
        If Not view.Enabled OrElse Not view.Visible OrElse Not view.IsHandleCreated Then Return
        If 来源 IsNot view Then
            If 来源 IsNot Nothing Then RemoveHandler 来源.Disposed, AddressOf 来源释放
            来源 = view
            AddHandler 来源.Disposed, AddressOf 来源释放
        End If
        ' 菜单不在控件树上，每次打开时与窗体组件使用同一主题和字体。
        For Each menu In 菜单组
            界面主题_v6.应用插件菜单主题(menu)
            menu.AnimationFPS = 设置_v6.实例对象.图形动画帧率
            If Not menu.MenuFont.FontFamily.Equals(view.Font.FontFamily) Then
                Dim old = menu.MenuFont
                menu.MenuFont = New Font(view.Font.FontFamily, old.Size, old.Style)
                old.Dispose()
            End If
            If Not menu.DescriptionFont.FontFamily.Equals(view.Font.FontFamily) Then
                Dim old = menu.DescriptionFont
                menu.DescriptionFont = New Font(view.Font.FontFamily, old.Size, old.Style)
                old.Dispose()
            End If
        Next
        根菜单.Show(view, location)
    End Sub

    Private Sub 来源释放(sender As Object, e As EventArgs)
        来源 = Nothing
        Close()
    End Sub

    Public Sub Close() Implements IExtPopupMenu.Close
        If Not 已释放 Then 根菜单.Close()
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        If 已释放 Then Return
        已释放 = True
        If 来源 IsNot Nothing Then RemoveHandler 来源.Disposed, AddressOf 来源释放
        来源 = Nothing
        For Each menu In 菜单组
            menu.AnimationDuration = 0
        Next
        For Each menu In 菜单组
            menu.Dispose()
        Next
        菜单组.Clear()
    End Sub
End Class
