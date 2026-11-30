Option Strict On

Imports System.IO
Imports System.Net.Mail
Imports System.Reflection.Metadata
Imports System.Reflection.PortableExecutable
Imports System.Text.Json

''' <summary>扫描 DLL 时读取的可选插件说明，与插件是否启用无关。</summary>
Friend NotInheritable Class Ext插件元数据_v2
    Friend Const 资源名称 As String = "plugin-metadata.json"
    Private Const 最大资源长度 As Integer = 64 * 1024
    Private Shared ReadOnly 联系字段名称 As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
        {"email", "联系邮箱"}, {"homepage", "项目主页"}, {"download", "下载 / 更新"},
        {"issues", "问题反馈"}, {"sources", "源码"}, {"discord", "Discord"}
    }

    Public ReadOnly Property 描述 As String
    Public ReadOnly Property 作者 As String
    Public ReadOnly Property 贡献者 As String
    Public ReadOnly Property 许可证 As String
    Public ReadOnly Property 链接 As IReadOnlyList(Of KeyValuePair(Of String, Uri))

    Private Sub New(root As JsonElement)
        Dim links As New List(Of KeyValuePair(Of String, Uri))
        描述 = 读取文本(root, "description")
        作者 = 读取人员(root, "authors", links)
        贡献者 = 读取人员(root, "contributors", links)
        许可证 = 读取许可证(root)
        Dim projectLinks As New List(Of KeyValuePair(Of String, Uri))
        读取联系信息(root, "", projectLinks)
        projectLinks.AddRange(links)
        链接 = projectLinks.AsReadOnly()
    End Sub

    Friend Shared Function 读取(reader As PEReader, metadata As MetadataReader) As Ext插件元数据_v2
        For Each handle In metadata.ManifestResources
            Dim resource = metadata.GetManifestResource(handle)
            If Not resource.Implementation.IsNil OrElse Not metadata.StringComparer.Equals(resource.Name, 资源名称) Then Continue For

            Dim directory = reader.PEHeaders.CorHeader.ResourcesDirectory
            Dim block = reader.GetSectionData(directory.RelativeVirtualAddress)
            Dim length = Math.Min(block.Length, directory.Size)
            If resource.Offset < 0 OrElse resource.Offset > length - 4 Then
                Throw New InvalidDataException("资源偏移无效")
            End If
            Dim offset = CInt(resource.Offset)
            Dim data = block.GetReader(offset, length - offset)
            Dim count = data.ReadInt32()
            If count < 0 OrElse count > 最大资源长度 OrElse count > data.RemainingBytes Then
                Throw New InvalidDataException("资源长度无效或超过 64 KiB")
            End If
            Dim bytes = data.ReadBytes(count)
            Dim start = If(bytes.Length >= 3 AndAlso bytes(0) = &HEF AndAlso bytes(1) = &HBB AndAlso bytes(2) = &HBF, 3, 0)
            Using document = JsonDocument.Parse(New ReadOnlyMemory(Of Byte)(bytes, start, bytes.Length - start))
                If document.RootElement.ValueKind <> JsonValueKind.Object Then
                    Throw New InvalidDataException("资源内容必须是 JSON 对象")
                End If
                Return New Ext插件元数据_v2(document.RootElement)
            End Using
        Next
        Return Nothing
    End Function

    Private Shared Function 读取人员(root As JsonElement, field As String, links As List(Of KeyValuePair(Of String, Uri))) As String
        Dim people As JsonElement
        If Not root.TryGetProperty(field, people) OrElse people.ValueKind <> JsonValueKind.Array Then Return ""

        Dim names As New List(Of String)
        For Each person In people.EnumerateArray()
            Dim name = If(person.ValueKind = JsonValueKind.Object, 读取文本(person, "name"), 读取文本(person))
            If name.Length = 0 Then Continue For
            names.Add(name)
            If person.ValueKind = JsonValueKind.Object Then 读取联系信息(person, name & " · ", links)
        Next
        Return String.Join("、", names)
    End Function

    Private Shared Function 读取许可证(root As JsonElement) As String
        Dim value As JsonElement
        If Not root.TryGetProperty("license", value) Then Return ""
        If value.ValueKind <> JsonValueKind.Array Then Return 读取文本(value)
        Return String.Join("、", value.EnumerateArray().Select(Function(item) 读取文本(item)).Where(Function(text) text.Length > 0))
    End Function

    Private Shared Sub 读取联系信息(root As JsonElement, prefix As String, links As List(Of KeyValuePair(Of String, Uri)))
        Dim contact As JsonElement
        If Not root.TryGetProperty("contact", contact) OrElse contact.ValueKind <> JsonValueKind.Object Then Return

        For Each field In contact.EnumerateObject()
            Dim key = field.Name.Trim()
            If key.Length = 0 OrElse String.Equals(key, "update", StringComparison.OrdinalIgnoreCase) Then Continue For
            Dim value = 读取文本(field.Value)
            If value.Length = 0 Then Continue For

            Dim address As Uri = Nothing
            If String.Equals(key, "email", StringComparison.OrdinalIgnoreCase) Then
                Dim mailbox As MailAddress = Nothing
                If Not MailAddress.TryCreate(value, mailbox) OrElse Not String.Equals(value, mailbox.Address, StringComparison.Ordinal) Then Continue For
                If Not Uri.TryCreate("mailto:" & Uri.EscapeDataString(mailbox.User) & "@" & mailbox.Host, UriKind.Absolute, address) Then Continue For
            ElseIf Not Uri.TryCreate(value, UriKind.Absolute, address) OrElse
                (address.Scheme <> Uri.UriSchemeHttp AndAlso address.Scheme <> Uri.UriSchemeHttps) Then
                Continue For
            End If

            Dim label As String = Nothing
            If Not 联系字段名称.TryGetValue(key, label) Then label = key
            links.Add(New KeyValuePair(Of String, Uri)(prefix & label, address))
        Next
    End Sub

    Private Shared Function 读取文本(element As JsonElement, field As String) As String
        Dim value As JsonElement
        Return If(element.TryGetProperty(field, value), 读取文本(value), "")
    End Function

    Private Shared Function 读取文本(value As JsonElement) As String
        Return If(value.ValueKind = JsonValueKind.String, If(value.GetString(), "").Trim(), "")
    End Function
End Class
