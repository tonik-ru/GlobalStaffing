Public Class test
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Response.Clear()

        Try
            Dim rate = New CoinRates()
            Using client = New Net.WebClient()
                Dim url As String = "https://www.binance.com/api/v3/avgPrice?symbol=USDCUSDT"

                Response.Write("calling exchange 1<br>")
                Response.Flush()

                Dim strResp1 = client.DownloadString(url)

                Response.Write("calling exchange 2<br>")
                Response.Flush()
                Dim strResp = client.DownloadStringTaskAsync(url).GetAwaiter.GetResult
                Response.Write("call complete<br>")
                Response.Flush()
                Dim jo = Newtonsoft.Json.JsonConvert.DeserializeObject(strResp)
                Response.Write("parsed<br>")
                Response.Flush()
                If jo IsNot Nothing AndAlso Not String.IsNullOrEmpty(jo("price").ToString()) Then
                    Dim value As Decimal = jo("price").ToObject(Of Decimal)

                    value = 1 / value

                    rate.Key = "USDTUSDC"
                    rate.Rate = value
                    rate.ExpirationTime = Now.AddMinutes(5) ' Stopwatch.GetTimestamp() + Stopwatch.Frequency * 91 ' rate expires in 91 second

                    Response.Write(value)
                    Response.Flush()
                End If
            End Using
        Catch ex As Exception
            Response.Write(ex.ToString)
        End Try


    End Sub

End Class