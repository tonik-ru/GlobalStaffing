Imports System.Data.SqlClient
Imports System.Net
Imports System.Threading.Tasks
Imports Soss.Client

<Serializable>
Public Class CoinRates

    Private Shared Property CoinMarketCapApiKey As String
    Private Shared SyncObj As New Threading.SemaphoreSlim(1, 1)
    Private Shared sharedLock As New Object

    Public Property Key As String
    Public Property Rate As Decimal
    Public Property ExpirationTime As Long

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
            Dim Key As String = FromCurrency & "/" & ToCurrency
            Dim rate As CoinRates = Nothing
            Dim C = Soss.Client.CacheFactory.GetCache(SessionBasket.CacheName)
            rate = CType(C.Retrieve("Rate_" & Key, False), CoinRates)
            If rate IsNot Nothing AndAlso rate.ExpirationTime > Stopwatch.GetTimestamp() Then
                Return rate.Rate
            End If

            rate = New CoinRates()
            Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
            Dim doPoll As Boolean = False
            Try
                C.Insert("lock-" & Key, sharedLock, New CreatePolicy(5), False, False)
                Try
                    Using client = New Net.WebClient()
                        Dim reverse As Boolean = False
                        If FromCurrency = "USDT" Then
                            reverse = True
                            FromCurrency = ToCurrency
                            ToCurrency = "USDT"
                        End If

                        Dim url As String
                        Select Case ToCurrency
                            Case "EUR", "GBP"
                                url = "https://www.binance.je/api/v3/avgPrice?symbol=" & FromCurrency.ToUpper & ToCurrency.ToUpper
                            Case Else
                                url = "https://www.binance.com/api/v3/avgPrice?symbol=" & FromCurrency.ToUpper & ToCurrency.ToUpper
                        End Select

                        Dim strResp = client.DownloadString(url)
                        Dim jo = Newtonsoft.Json.JsonConvert.DeserializeObject(strResp)
                        If jo IsNot Nothing AndAlso Not String.IsNullOrEmpty(jo("price").ToString()) Then
                            Dim value As Decimal = jo("price").ToObject(Of Decimal)

                            If reverse Then
                                value = 1 / value
                            End If

                            rate.Key = Key
                            rate.Rate = value
                            rate.ExpirationTime = Stopwatch.GetTimestamp() + Stopwatch.Frequency * 91 ' rate expires in 91 second
                            C.Insert("Rate_" & Key, rate, New CreatePolicy(2, True), True, False)
                        End If
                    End Using
                Catch ex As Exception
                    Throw New Exception("GetRateCoinMarketCapAsync Error - " & FromCurrency.ToUpper & ToCurrency.ToUpper, ex)
                Finally
                    C.Remove("lock-" & Key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                doPoll = True
            Catch ex As Exception
                Throw New Exception("Error getting coin rates", ex)
            End Try
            If doPoll Then rate = CType(Await SessionBasket.PollForCachedObjAsync("Rate_" & Key).ConfigureAwait(False), CoinRates)

            If rate Is Nothing Then
                Throw New Exception("Rate cannot be retrieved " & Key)
            End If
            Return rate.Rate

            'Throw New Exception($"Get rate {FromCurrency}/{ToCurrency} unknown error")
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
        Return Nothing
    End Function

    Public Shared Async Function GetAmountFromFiatAsync(coinCode As String, fiatCode As String, fiatAmount As Decimal) As Task(Of Decimal)
        If (coinCode.ToLower = "usdc" OrElse coinCode.ToLower = "usd") AndAlso (fiatCode.ToLower = "usdc" OrElse fiatCode.ToLower = "usd") Then Return fiatAmount
        If fiatCode.ToLower = "usd" Then fiatCode = "USDC"
        Dim rate As Decimal = Await GetRateCoinMarketCapAsync(coinCode, fiatCode).ConfigureAwait(False)
        Return fiatAmount / rate
    End Function

    Public Shared Async Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, Amount As Decimal) As Task(Of Decimal)
        If Amount = 0 Then Return 0

        If coinCode.ToLower = "usdc" AndAlso fiatCode.ToLower = "usd" Then Return Amount
        If coinCode.ToLower = "usd" AndAlso fiatCode.ToLower = "usd" Then Return Amount
        If String.Compare(coinCode, fiatCode, True) = 0 Then Return Amount

        If fiatCode.ToLower = "usd" Then fiatCode = "USDC"
        Dim rate As Decimal = Await GetRateCoinMarketCapAsync(coinCode, fiatCode).ConfigureAwait(False)
        Return Math.Floor(Amount * rate * 100) / 100
    End Function

End Class
