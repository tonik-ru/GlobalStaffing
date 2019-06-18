Imports System.Threading.Tasks

Public Class CoinRates

    Private Shared Property CoinMarketCapApiKey As String

    Shared Sub New()
        Dim reader As New AppSettingsReader()
        CoinMarketCapApiKey = reader.GetValue("CoinMarketCapApiKey", GetType(String))
    End Sub

    Public Shared Function GetRateCoinMarketCap(FromCurrency As String, ToCurrency As String) As Decimal
        Return GetRateCoinMarketCapAsync(FromCurrency, ToCurrency).GetAwaiter().GetResult()
    End Function

    Public Shared Async Function GetRateCoinMarketCapAsync(FromCurrency As String, ToCurrency As String) As Threading.Tasks.Task(Of Decimal)
        Dim oldprot = Net.ServicePointManager.SecurityProtocol
        Try
            Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
            Dim client = New Net.WebClient()
            client.Headers().Add("X-CMC_PRO_API_KEY", CoinMarketCapApiKey) ' 4b479512-1f47-479e-8866-774cb9107ac4
            Dim url = "https://pro-api.coinmarketcap.com/v1/cryptocurrency/quotes/latest?symbol=" & FromCurrency & "&convert=" & ToCurrency
            Dim strResp = Await client.DownloadStringTaskAsync(url)
            Dim jo = Newtonsoft.Json.JsonConvert.DeserializeObject(strResp)
            If jo IsNot Nothing AndAlso jo("status")("error_code").Value = 0 AndAlso jo("data") IsNot Nothing Then
                Dim value As Double = jo("data")(FromCurrency)("quote")(ToCurrency)("price").Value
                Return value
            ElseIf jo IsNot Nothing AndAlso jo("status")("error_code").Value <> 0 Then
                Throw New Exception(jo("status")("error_message").Value.ToString())
            End If

            Throw New Exception("Unknown Error")
        Finally
            Net.ServicePointManager.SecurityProtocol = oldprot
        End Try

    End Function

    Public Shared Async Function GetAmountFromFiatAsync(coinCode As String, fiatCode As String, fiatAmount As Decimal) As Task(Of Decimal)
        Dim rate As Decimal = Await GetRateCoinMarketCapAsync(coinCode, fiatCode).ConfigureAwait(False)
        Return fiatAmount / rate
    End Function

    Public Shared Async Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, Amount As Decimal) As Task(Of Decimal)
        Dim rate As Decimal = Await GetRateCoinMarketCapAsync(coinCode, fiatCode).ConfigureAwait(False)
        Return Amount * rate
    End Function

End Class
