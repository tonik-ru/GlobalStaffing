Imports System.Net
Imports System.Net.Http

Public Class restTickets
    Public Shared Function GetTickets(Request As HttpRequestMessage) As HttpResponseMessage
        'shoppingcartelite - import/update customers
        Dim apiKey As String = "p3xopepgzeqyflnmhh4z4t"
        Dim apiSecret As String = "gqukmdxb5gr3l4bnikwnum"
        Dim apiAccess As String = "/orfCtSZa9I9KIx8YrjObeNcIGcsXDPaMRvhC/SmNmA="

        Dim wc As New WebClient()
        wc.Headers.Add("sce-auth", apiKey & ":" & apiAccess & ":" & apiSecret & ":")
        wc.Headers(HttpRequestHeader.ContentType) = "application/json"
        Dim req2 = New With {
                .ProjectID = 2615,
                .ReportedFrom = Today.AddMonths(-1)
            }
        Dim DS As DataSet
        Try
            Dim r2 = wc.UploadString("https://api.shoppingcartelite.com/master/api/sceapi/GetTickets", Newtonsoft.Json.JsonConvert.SerializeObject(req2))
            DS = Newtonsoft.Json.JsonConvert.DeserializeObject(r2, GetType(DataSet))
        Catch ex As WebException
            Dim errText = New IO.StreamReader(ex.Response.GetResponseStream()).ReadToEnd()
            Throw New Exception(errText)
        End Try

        Dim list = DS.Tables(0).Select.Select(Function(x) New Ticket(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(list), Encoding.UTF8, "application/json")
        Return res
    End Function
End Class
