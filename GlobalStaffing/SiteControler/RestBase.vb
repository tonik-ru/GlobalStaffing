Imports System.Data.SqlClient
Imports System.Net.Http
Imports GlobalStaffing.Biz

Public Class RestBase
    Protected Shared Function OK(request As HttpRequestMessage, output As Object) As HttpResponseMessage
        Dim res = request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(ObjectMapper.Stringify(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Protected Shared ReadOnly Property CN As SqlConnection
        Get
            Return DbConnectionFactory.CreateConnection()
        End Get
    End Property
End Class
