Imports System.Data.SqlClient
Imports System.Net.Http
Imports GlobalStaffing.Biz

Public Class RestBase
    Protected Shared Function OK(request As HttpRequestMessage, Optional output As Object = Nothing) As HttpResponseMessage
        Dim res = request.CreateResponse(Net.HttpStatusCode.OK)
        If output IsNot Nothing Then
            res.Content = New StringContent(ObjectMapper.Stringify(output), Encoding.UTF8, "application/json")
        End If
        Return res
    End Function

    Protected Shared Function Ambiguous(request As HttpRequestMessage, Optional output As Object = Nothing) As HttpResponseMessage
        Dim res = request.CreateResponse(Net.HttpStatusCode.Ambiguous)
        If output IsNot Nothing Then
            res.Content = New StringContent(ObjectMapper.Stringify(output), Encoding.UTF8, "application/json")
        End If
        Return res
    End Function

    Protected Shared ReadOnly Property CN As SqlConnection
        Get
            Return DbConnectionFactory.CreateConnection()
        End Get
    End Property
End Class
