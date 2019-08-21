Imports System.Threading.Tasks

Public Class CoinRates

    Private Shared Property CoinMarketCapApiKey As String

    Private Shared Cache As New Dictionary(Of String, CoinRates)

    Protected Property Key As String
    Protected Property Rate As Decimal
    Protected Property ExpirationTime As Long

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
            Dim Key = FromCurrency + "/" + ToCurrency
            Dim rate As CoinRates = Nothing
            If Cache.TryGetValue(Key, rate) Then
                If rate.ExpirationTime > Stopwatch.GetTimestamp() Then
                    Return rate.Rate
                End If
            Else
                rate = New CoinRates()
            End If

            Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
            Using client = New Net.WebClient()


                client.Headers().Add("X-CMC_PRO_API_KEY", CoinMarketCapApiKey) ' 4b479512-1f47-479e-8866-774cb9107ac4
                Dim url = "https://pro-api.coinmarketcap.com/v1/cryptocurrency/quotes/latest?symbol=" & FromCurrency & "&convert=" & ToCurrency
                Dim strResp = Await client.DownloadStringTaskAsync(url)
                Dim jo = Newtonsoft.Json.JsonConvert.DeserializeObject(strResp)
                If jo IsNot Nothing AndAlso jo("status")("error_code").Value = 0 AndAlso jo("data") IsNot Nothing Then
                    Dim value As Decimal = jo("data")(FromCurrency)("quote")(ToCurrency)("price").Value
                    rate.Key = Key
                    rate.Rate = value
                    rate.ExpirationTime = Stopwatch.GetTimestamp() + Stopwatch.Frequency * 61 ' rate expires in 61 second
                    Cache(Key) = rate
                    Return value
                ElseIf jo IsNot Nothing AndAlso jo("status")("error_code").Value <> 0 Then
                    Throw New Exception(jo("status")("error_message").Value.ToString())
                End If
            End Using

            Throw New Exception("Unknown Error")
        Finally
            Net.ServicePointManager.SecurityProtocol = oldprot
        End Try

    End Function

    Public Shared Async Function GetAmountFromFiatAsync(coinCode As String, fiatCode As String, fiatAmount As Decimal) As Task(Of Decimal)
        If coinCode.ToLower = "usdc" AndAlso fiatCode.ToLower = "usd" Then Return fiatAmount
        Dim rate As Decimal = Await GetRateCoinMarketCapAsync(coinCode, fiatCode).ConfigureAwait(False)
        Return fiatAmount / rate
    End Function

    Public Shared Async Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, Amount As Decimal) As Task(Of Decimal)
        If coinCode.ToLower = "usdc" AndAlso fiatCode.ToLower = "usd" Then Return Amount
        Dim rate As Decimal = Await GetRateCoinMarketCapAsync(coinCode, fiatCode).ConfigureAwait(False)
        Return Math.Floor(Amount * rate * 100) / 100
    End Function

End Class
