Imports System.Net.Http

Public Class RestBase
    Protected Shared Function OK(request As HttpRequestMessage, output As Object) As HttpResponseMessage
        Dim res = request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
End Class
