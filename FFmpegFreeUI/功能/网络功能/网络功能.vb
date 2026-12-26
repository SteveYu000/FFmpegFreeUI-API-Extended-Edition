Partial Public Class 网络功能

    Public Shared ReadOnly Property SPAgent端点最后错误 As String
        Get
            Return 网络功能_v6_SPAgent端点.SPAgent端点最后错误
        End Get
    End Property

    Public Shared ReadOnly Property 是否正在获取SPAgent端点 As Boolean
        Get
            Return 网络功能_v6_SPAgent端点.是否正在获取SPAgent端点
        End Get
    End Property

    Public Shared Sub 启动时后台获取SPAgent端点()
        网络功能_v6_SPAgent端点.启动时后台获取SPAgent端点()
    End Sub

    Public Shared Function 获取SPAgent端点列表() As List(Of AgentSpEndpointInfo)
        Return 网络功能_v6_SPAgent端点.获取SPAgent端点列表()
    End Function

    Public Shared Function 创建Agent端点客户端() As AgentEndpointClient
        Dim 当前 = 设置_v6.实例对象.获取当前Agent端点()
        Return New AgentEndpointClient(当前?.BaseUrl, 当前?.ApiKey, 当前?.附加请求头, 当前?.附加请求Body)
    End Function

    Public Shared Sub 启动时检查新版本()
        网络功能_v6_软件版本检查.启动时检查新版本()
    End Sub

End Class
