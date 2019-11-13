Imports System.Data.SqlClient
Imports System.Net
Imports System.Threading.Tasks

Public Class CoinRates

    Private Shared Property CoinMarketCapApiKey As String
    Private Shared Cache As New Dictionary(Of String, CoinRates)
    Private Shared SyncCache As New Dictionary(Of String, Threading.SemaphoreSlim)
    Private Shared SyncObj As New Threading.SemaphoreSlim(1, 1)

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
        Dim we As Net.WebException = Nothing
        Try
            Dim Key = FromCurrency + "/" + ToCurrency
            Dim SyncKey As Threading.SemaphoreSlim = Nothing
            Await SyncObj.WaitAsync().ConfigureAwait(False)
            Try
                If Not SyncCache.TryGetValue(Key, SyncKey) Then
                    SyncKey = New Threading.SemaphoreSlim(1, 1)
                    SyncCache(Key) = SyncKey
                End If
            Finally
                SyncObj.Release()
            End Try
            Await SyncKey.WaitAsync()
            Try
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

                    Dim url = "https://www.binance.com/api/v3/avgPrice?symbol=" + FromCurrency + ToCurrency
                    Dim strResp = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)
                    Dim jo = Newtonsoft.Json.JsonConvert.DeserializeObject(strResp)
                    If jo IsNot Nothing AndAlso Not String.IsNullOrEmpty(jo("price").ToString()) Then
                        Dim value As Decimal = jo("price").ToObject(Of Decimal)
                        rate.Key = Key
                        rate.Rate = value
                        rate.ExpirationTime = Stopwatch.GetTimestamp() + Stopwatch.Frequency * 91 ' rate expires in 91 second
                        Cache(Key) = rate
                        Return value
                    End If
                    'client.Headers().Add("X-CMC_PRO_API_KEY", CoinMarketCapApiKey) ' 4b479512-1f47-479e-8866-774cb9107ac4
                    'Dim url = "https://pro-api.coinmarketcap.com/v1/cryptocurrency/quotes/latest?symbol=" & FromCurrency & "&convert=" & ToCurrency
                    'Dim strResp = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)

                    'Dim jo = Newtonsoft.Json.JsonConvert.DeserializeObject(strResp)
                    'If jo IsNot Nothing AndAlso jo("status")("error_code").Value = 0 AndAlso jo("data") IsNot Nothing Then
                    '    Dim value As Decimal = jo("data")(FromCurrency)("quote")(ToCurrency)("price").Value
                    '    rate.Key = Key
                    '    rate.Rate = value
                    '    rate.ExpirationTime = Stopwatch.GetTimestamp() + Stopwatch.Frequency * 61 ' rate expires in 61 second
                    '    Cache(Key) = rate
                    '    Return value
                    'ElseIf jo IsNot Nothing AndAlso jo("status")("error_code").Value <> 0 Then
                    '    Throw New Exception(jo("status")("error_message").Value.ToString())
                    'End If
                End Using
            Finally
                SyncKey.Release()
            End Try

            Throw New Exception($"Get rate {FromCurrency}/{ToCurrency} unknown error")
        Catch ex As Net.WebException
            If TypeOf ex?.Response Is Net.HttpWebResponse Then
                If DirectCast(ex.Response, Net.HttpWebResponse).StatusCode = 429 Then
                    we = ex
                    Exit Try
                End If
            End If
            Throw New Exception($"Get rate {FromCurrency}/{ToCurrency} error in GetRateCoinMarketCapAsync", ex)
        Finally
            Net.ServicePointManager.SecurityProtocol = oldprot
        End Try
        'If we IsNot Nothing Then
        '    Dim text As String = ""
        '    Try
        '        Dim sr As New IO.StreamReader(DirectCast(we.Response, Net.HttpWebResponse).GetResponseStream())
        '        text = Await sr.ReadToEndAsync().ConfigureAwait(False)
        '    Catch ex As Exception

        '    End Try
        '    Dim ser As New System.Web.Script.Serialization.JavaScriptSerializer
        '    Dim o As Dictionary(Of String, Object) = ser.DeserializeObject(text)
        '    Dim msg As String = Nothing
        '    Dim code As String = Nothing
        '    If o.ContainsKey("status") Then
        '        Dim status As Dictionary(Of String, Object) = o("status")
        '        If status.ContainsKey("error_code") Then
        '            code = status("error_code")?.ToString
        '        End If
        '        If status.ContainsKey("error_message") Then
        '            msg = status("error_message")?.ToString
        '        End If
        '    End If
        '    Throw New Exception($"Error in GetRateCoinMarketCapAsync: error_code={code} error_message='{msg}'", we)
        'End If
        Return Nothing
    End Function

    Public Shared Async Function GetAmountFromFiatAsync(coinCode As String, fiatCode As String, fiatAmount As Decimal) As Task(Of Decimal)
        If coinCode.ToLower = "usdc" AndAlso fiatCode.ToLower = "usd" Then Return fiatAmount
        If fiatCode.ToLower = "usd" Then fiatCode = "USDC"
        Dim rate As Decimal = Await GetRateCoinMarketCapAsync(coinCode, fiatCode).ConfigureAwait(False)
        Return fiatAmount / rate
    End Function

    Public Shared Async Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, Amount As Decimal) As Task(Of Decimal)
        If coinCode.ToLower = "usdc" AndAlso fiatCode.ToLower = "usd" Then Return Amount
        If fiatCode.ToLower = "usd" Then fiatCode = "USDC"
        Dim rate As Decimal = Await GetRateCoinMarketCapAsync(coinCode, fiatCode).ConfigureAwait(False)
        Return Math.Floor(Amount * rate * 100) / 100
    End Function

End Class
