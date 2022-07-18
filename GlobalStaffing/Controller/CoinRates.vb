Imports System.Data.SqlClient
Imports System.Net
Imports System.Threading.Tasks
Imports GlobalStaffing.Biz.Services.Rates
Imports Soss.Client

<Serializable>
Public Class CoinRates
    Private Shared _ratesService As IRatesService
    Private Shared Property CoinMarketCapApiKey As String
    Private Shared SyncObj As New Threading.SemaphoreSlim(1, 1)
    Private Shared sharedLock As New Object

    Public Property Key As String
    Public Property Rate As Decimal
    Public Property ExpirationTime As DateTime

    Shared Sub New()
        Dim reader As New AppSettingsReader()
        CoinMarketCapApiKey = reader.GetValue("CoinMarketCapApiKey", GetType(String))

        _ratesService = Biz.Services.ServiceFactory.GetRatesService()
    End Sub

    Public Sub New()

    End Sub

    Public Overrides Function ToString() As String
        Return Key & "-" & Rate
    End Function

    Public Shared Async Function RefreshRatesAsync() As Task(Of Dictionary(Of String, CoinRates))
        Dim output As New Dictionary(Of String, CoinRates)

        Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
        Dim key As String = "CoinRates"
        Dim doPoll As Boolean = False
        Try
            cache.Insert("lock-" & key, sharedLock, New CreatePolicy(1), False, False)

            Dim oldprot = Net.ServicePointManager.SecurityProtocol
            Try
                Using client = New Http.HttpClient()
                    Dim url As String = "https://api.binance.com/api/v1/ticker/allBookTickers"
                    Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12

                    Dim lookup = client.GetStringAsync(url)
                    Dim delay = Task.Delay(30000)

                    If Await Task.WhenAny(delay, lookup).ConfigureAwait(False) Is delay Then
                        Throw New System.TimeoutException("Timeout")
                    End If
                    Dim strResp = lookup.Result
                    Dim jo = Newtonsoft.Json.JsonConvert.DeserializeObject(strResp)
                    If jo IsNot Nothing Then
                        For Each item In jo
                            output.Add(item("symbol").value, New CoinRates With {.Key = item("symbol").value,
                                                                             .Rate = (Val(item("bidPrice").value) + Val(item("askPrice").value)) / 2,
                                                                             .ExpirationTime = Now.AddMinutes(5)})
                        Next
                    End If
                End Using

                cache.Insert(key, output, New CreatePolicy(5, True), True, False)

            Catch ex As Exception
                Throw New Exception("Populate Cache Error", ex)
            Finally
                cache.Remove("lock-" & key)
                Net.ServicePointManager.SecurityProtocol = oldprot
            End Try

        Catch ex As Soss.Client.ObjectExistsException
            doPoll = True
        Catch ex As Exception
            Throw New Exception("Error getting RefreshRatesAsync", ex)
        End Try
        If doPoll Then output = TryCast(Await SessionBasket.PollForCachedObjAsync(key), Dictionary(Of String, CoinRates))

        Return output
    End Function

    Private Shared Function GetRateCoinMarketCap(FromCurrency As String, ToCurrency As String) As Decimal
        'Return GetRateCoinMarketCapAsync(FromCurrency, ToCurrency).GetAwaiter().GetResult()
        Dim output As Dictionary(Of String, CoinRates) = Nothing

        If Web.HttpContext.Current IsNot Nothing Then
            output = CType(Web.HttpContext.Current.Items("_CoinRates"), Dictionary(Of String, CoinRates))
        End If

        If output Is Nothing Then
            Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
            Dim key As String = "CoinRates"
            output = TryCast(cache.Retrieve(key, False), Dictionary(Of String, CoinRates))  'loaded in GasPriceHandler

            If output Is Nothing Then
                output = RefreshRatesAsync.GetAwaiter.GetResult()
            End If
            If output Is Nothing Then
                Throw New Exception("Rates not available at this time")
            End If

            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items("_CoinRates") = output
            End If
        End If

        Dim R As CoinRates
        Dim reverse As Boolean = False
        If FromCurrency.ToUpper = "USDT" Then
            reverse = True
            FromCurrency = ToCurrency
            ToCurrency = "USDT"
        End If

        Try
            R = output(FromCurrency.ToUpper & ToCurrency.ToUpper)
        Catch ex As Exception
            Throw New Exception("Rates not found for: " & FromCurrency & ToCurrency)
        End Try

        If reverse Then
            Return 1 / R.Rate
        Else
            Return R.Rate
        End If

    End Function

    <Obsolete("not used anymore", True)>
    Public Shared Async Function GetRateCoinMarketCapAsync(FromCurrency As String, ToCurrency As String) As Threading.Tasks.Task(Of Decimal)
        Dim oldprot = Net.ServicePointManager.SecurityProtocol
        Dim we As Net.WebException = Nothing
        Try
            Dim Key As String = FromCurrency.ToUpper & "/" & ToCurrency.ToUpper
            Dim rate As CoinRates = Nothing
            Dim C = Soss.Client.CacheFactory.GetCache(SessionBasket.CacheName)

            rate = CType(C.Retrieve("Rate_" & Key, False), CoinRates)
            If rate IsNot Nothing Then 'AndAlso rate.ExpirationTime > Stopwatch.GetTimestamp() Then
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

                        Dim lookup = client.DownloadStringTaskAsync(url)
                        Dim delay = Task.Delay(30000)

                        If Await Task.WhenAny(delay, lookup).ConfigureAwait(False) Is delay Then
                            Throw New System.TimeoutException("Timeout")
                        End If
                        Dim strResp = lookup.Result

                        Dim jo = Newtonsoft.Json.JsonConvert.DeserializeObject(strResp)
                        If jo IsNot Nothing AndAlso Not String.IsNullOrEmpty(jo("price").ToString()) Then
                            Dim value As Decimal = jo("price").ToObject(Of Decimal)

                            If reverse Then
                                value = 1 / value
                            End If

                            rate.Key = Key
                            rate.Rate = value
                            'rate.ExpirationTime = Stopwatch.GetTimestamp() + Stopwatch.Frequency * 91 ' rate expires in 91 second
                            C.Insert("Rate_" & Key, rate, New CreatePolicy(2, True), True, False)
                            C.Insert("RateBackup_" & Key, rate, New CreatePolicy(5, True), True, False)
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
                Try
                    rate = CType(C.Retrieve("RateBackup_" & Key, False), CoinRates)
                    If rate IsNot Nothing Then
                        Return rate.Rate
                    End If
                Catch
                End Try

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
        Return Await _ratesService.GetAmountFromFiatAsync(coinCode, fiatCode, fiatAmount).ConfigureAwait(False)

        If coinCode.ToLower = "bbusdc" Then coinCode = "USDC"
        If coinCode.ToLower = "bbusdt" Then coinCode = "USDT"
        If coinCode.ToLower = "bbwatt" Then coinCode = "USDC"
        If coinCode.ToLower = "bbwcr" Then coinCode = "USDC"
        If coinCode.ToLower = "bbwcp" Then coinCode = "USDC"


        If (coinCode.ToLower = "usdc" OrElse coinCode.ToLower = "usd") AndAlso (fiatCode.ToLower = "usdc" OrElse fiatCode.ToLower = "usd") Then Return fiatAmount
        If fiatCode.ToLower = "usd" Then fiatCode = "USDC"
        'Dim rate As Decimal = Await GetRateCoinMarketCapAsync(coinCode, fiatCode).ConfigureAwait(False)
        'Return fiatAmount / rate
        Return Await ConvertAmountAsync(fiatCode, coinCode, fiatAmount).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, Amount As Decimal) As Task(Of Decimal)
        Return Await _ratesService.GetAmountFromCoinAsync(coinCode, fiatCode, Amount).ConfigureAwait(False)

        If Amount = 0 Then Return 0

        If coinCode.ToLower = "bbusdc" Then coinCode = "USDC"
        If coinCode.ToLower = "bbusdt" Then coinCode = "USDT"
        If coinCode.ToLower = "bbwatt" Then coinCode = "USDC"
        If coinCode.ToLower = "bbwcr" Then coinCode = "USDC"
        If coinCode.ToLower = "bbwcp" Then coinCode = "USDC"

        If coinCode.ToLower = "usdc" AndAlso fiatCode.ToLower = "usd" Then Return Amount
        If coinCode.ToLower = "usd" AndAlso fiatCode.ToLower = "usd" Then Return Amount
        If String.Compare(coinCode, fiatCode, True) = 0 Then Return Amount

        If fiatCode.ToLower = "usd" Then fiatCode = "USDC"
        'Dim rate As Decimal = Await GetRateCoinMarketCapAsync(coinCode, fiatCode).ConfigureAwait(False)
        'Return Math.Floor(Amount * rate * 100) / 100
        Return Await ConvertAmountAsync(coinCode, fiatCode, Amount).ConfigureAwait(False)
    End Function

    Public Shared Async Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, Amount As Decimal, dt As Date) As Task(Of Decimal)
        Return Await _ratesService.GetAmountFromCoinAsync(coinCode, fiatCode, Amount, dt).ConfigureAwait(False)

        If Amount = 0 Then Return 0

        If coinCode.ToLower = "bbusdc" Then coinCode = "USDC"
        If coinCode.ToLower = "bbusdt" Then coinCode = "USDT"
        If coinCode.ToLower = "bbwatt" Then coinCode = "USDC"
        If coinCode.ToLower = "bbwcr" Then coinCode = "USDC"
        If coinCode.ToLower = "bbwcp" Then coinCode = "USDC"

        If coinCode.ToLower = "usdc" AndAlso fiatCode.ToLower = "usd" Then Return Amount
        If coinCode.ToLower = "usd" AndAlso fiatCode.ToLower = "usd" Then Return Amount
        If String.Compare(coinCode, fiatCode, True) = 0 Then Return Amount

        If fiatCode.ToLower = "usd" Then fiatCode = "USDC"
        'Dim rate As Decimal = Await GetRateCoinMarketCapAsync(coinCode, fiatCode).ConfigureAwait(False)
        'Return Math.Floor(Amount * rate * 100) / 100
        Return Await GetHistoryCoinRate(coinCode, fiatCode, Amount, dt).ConfigureAwait(False) * Amount
    End Function

    Private Shared Async Function GetHistoryCoinRate(coinCode As String, fiatCode As String, amount As Decimal, dt As Date) As Task(Of Decimal)
        Dim udt As DateTime = Date.SpecifyKind(TimeZoneInfo.ConvertTimeToUtc(dt), DateTimeKind.Utc)
        udt = udt.AddMilliseconds(-udt.Millisecond).AddSeconds(-udt.Second)

        If coinCode.ToLower = "bbwatt" Then coinCode = "USDC"
        If coinCode.ToLower = "bbwcr" Then coinCode = "USDC"
        If coinCode.ToLower = "bbwcp" Then coinCode = "USDC"

        Dim url As String
        If coinCode.ToLower = "usdt" Then
            url = "https://api.binance.com/api/v3/klines?symbol=" & fiatCode & coinCode & "&interval=1m&startTime=" & (udt - #1970/1/1#).TotalMilliseconds & "&limit=1"
        Else
            url = "https://api.binance.com/api/v3/klines?symbol=" & coinCode & fiatCode & "&interval=1m&startTime=" & (udt - #1970/1/1#).TotalMilliseconds & "&limit=1"
        End If
        Dim oldprot = Net.ServicePointManager.SecurityProtocol
        Try
            Using client = New Http.HttpClient()
                Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12

                Dim lookup = client.GetStringAsync(url)
                Dim delay = Task.Delay(30000)

                If Await Task.WhenAny(delay, lookup).ConfigureAwait(False) Is delay Then
                    Throw New System.TimeoutException("Timeout")
                End If
                Dim strResp = lookup.Result
                Dim jo = Newtonsoft.Json.JsonConvert.DeserializeObject(strResp)
                If jo IsNot Nothing Then
                    If coinCode.ToLower = "usdt" Then
                        Return 1 / Convert.ToDecimal(jo(0)(1), Globalization.CultureInfo.GetCultureInfo("en-US"))
                    Else
                        Return Convert.ToDecimal(jo(0)(1), Globalization.CultureInfo.GetCultureInfo("en-US"))
                    End If
                End If
            End Using
        Catch ex As Exception
            Throw New Exception("Network Error", ex)
        Finally
            Net.ServicePointManager.SecurityProtocol = oldprot
        End Try
        Return 0
    End Function

    Public Shared Async Function ConvertAmountAsync(fromCoinCode As String, toCoinCode As String, fromAmount As Decimal) As Task(Of Decimal)
        Return Await _ratesService.ConvertAmountAsync(fromCoinCode, toCoinCode, fromAmount).ConfigureAwait(False)

        If fromAmount = 0 Then Return 0

        If fromCoinCode.ToLower = "bbusdc" Then fromCoinCode = "USDC"
        If fromCoinCode.ToLower = "bbusdt" Then fromCoinCode = "USDT"
        If toCoinCode.ToLower = "bbusdc" Then toCoinCode = "USDC"
        If toCoinCode.ToLower = "bbusdt" Then toCoinCode = "USDT"
        If fromCoinCode.ToLower = "bbwatt" Then fromCoinCode = "USDC"
        If fromCoinCode.ToLower = "bbwcr" Then fromCoinCode = "USDC"
        If fromCoinCode.ToLower = "bbwcp" Then fromCoinCode = "USDC"
        If toCoinCode.ToLower = "bbwatt" Then toCoinCode = "USDC"
        If toCoinCode.ToLower = "bbwcr" Then toCoinCode = "USDC"
        If toCoinCode.ToLower = "bbwcp" Then toCoinCode = "USDC"

        If fromCoinCode.ToLower = "usd" Then fromCoinCode = "USDC"
        If toCoinCode.ToLower = "usd" Then toCoinCode = "USDC"

        If fromCoinCode.ToLower = toCoinCode.ToLower Then Return fromAmount

        If fromCoinCode.ToLower = "usd" AndAlso toCoinCode.ToLower = "usdc" OrElse
                fromCoinCode.ToLower = "usdc" AndAlso toCoinCode.ToLower = "usd" Then Return fromAmount

        Dim rate As Decimal = 1

        Select Case fromCoinCode.ToLower
            Case "btc"
                If toCoinCode.ToLower <> "eth" Then
                    'BTCUSDC
                    'BTCUSDT
                    'BTCGBP
                    'BTCEUR
                    rate = GetRateCoinMarketCap(fromCoinCode, toCoinCode) ' Await GetRateCoinMarketCapAsync(fromCoinCode, toCoinCode).ConfigureAwait(False)
                Else
                    'BTCETH
                    rate = 1D / GetRateCoinMarketCap(toCoinCode, fromCoinCode) 'Await GetRateCoinMarketCapAsync(toCoinCode, fromCoinCode).ConfigureAwait(False)
                End If
            Case "eth"
                'ETHBTC
                'ETHUSDC
                'ETHUSDT
                'ETHGBP
                'ETHEUR
                rate = GetRateCoinMarketCap(fromCoinCode, toCoinCode) 'Await GetRateCoinMarketCapAsync(fromCoinCode, toCoinCode).ConfigureAwait(False)
            Case "usdc"
                If toCoinCode.ToLower = "usdt" Then
                    'USDCUSDT
                    rate = GetRateCoinMarketCap(fromCoinCode, toCoinCode) 'Await GetRateCoinMarketCapAsync(fromCoinCode, toCoinCode).ConfigureAwait(False)
                Else
                    If toCoinCode.ToLower = "btc" OrElse toCoinCode.ToLower = "eth" Then
                        'USDCBTC
                        'USDCETH
                        rate = 1D / GetRateCoinMarketCap(toCoinCode, fromCoinCode) '1D / Await GetRateCoinMarketCapAsync(toCoinCode, fromCoinCode).ConfigureAwait(False)
                    ElseIf toCoinCode.ToLower = "gbp" OrElse toCoinCode.ToLower = "eur" Then
                        'USDCGBP
                        'USDCEUR
                        rate = GetRateCoinMarketCap("ETH", toCoinCode) / GetRateCoinMarketCap("ETH", fromCoinCode)
                        'rate = Await GetRateCoinMarketCapAsync("ETH", toCoinCode).ConfigureAwait(False) / Await GetRateCoinMarketCapAsync("ETH", fromCoinCode).ConfigureAwait(False)
                    End If
                End If
            Case "usdt"
                If toCoinCode.ToLower = "usdc" Then
                    'USDTUSDC
                    rate = 1D / GetRateCoinMarketCap(toCoinCode, fromCoinCode) '1D / Await GetRateCoinMarketCapAsync(toCoinCode, fromCoinCode).ConfigureAwait(False)
                Else
                    If toCoinCode.ToLower = "btc" OrElse toCoinCode.ToLower = "eth" Then
                        'USDTBTC
                        'USDTETH
                        rate = 1D / GetRateCoinMarketCap(toCoinCode, fromCoinCode) '1D / Await GetRateCoinMarketCapAsync(toCoinCode, fromCoinCode).ConfigureAwait(False)
                    ElseIf toCoinCode.ToLower = "gbp" OrElse toCoinCode.ToLower = "eur" Then
                        'USDTGBP
                        'USDTEUR
                        rate = GetRateCoinMarketCap("ETH", toCoinCode) / GetRateCoinMarketCap("ETH", fromCoinCode)
                        'rate = Await GetRateCoinMarketCapAsync("ETH", toCoinCode).ConfigureAwait(False) / Await GetRateCoinMarketCapAsync("ETH", fromCoinCode).ConfigureAwait(False)
                    End If
                End If
            Case "gbp", "eth"
                If toCoinCode.ToLower = "btc" OrElse toCoinCode.ToLower = "eth" Then
                    'GBPBTC
                    'GBPETH
                    'EURBTC
                    'EURETH
                    rate = 1D / GetRateCoinMarketCap(toCoinCode, fromCoinCode) '1D / Await GetRateCoinMarketCapAsync(toCoinCode, fromCoinCode).ConfigureAwait(False)
                Else
                    'GBPUSDC
                    'GBPUSDT
                    'GBPEUR
                    'EURUSDC
                    'EURUSDT
                    'EURGBP
                    rate = GetRateCoinMarketCap("ETH", toCoinCode) / GetRateCoinMarketCap("ETH", fromCoinCode)
                    'rate = Await GetRateCoinMarketCapAsync("ETH", toCoinCode).ConfigureAwait(False) / Await GetRateCoinMarketCapAsync("ETH", fromCoinCode).ConfigureAwait(False)
                End If
            Case "trx", "ltc"
                rate = GetRateCoinMarketCap(fromCoinCode, toCoinCode) '1D / Await GetRateCoinMarketCapAsync(toCoinCode, fromCoinCode).ConfigureAwait(False)
        End Select

        Dim decimals = Await GetCoinRoundingDecimals(toCoinCode).ConfigureAwait(False)
        Return Math.Floor(fromAmount * rate * CDec(Math.Pow(10, decimals))) / CDec(Math.Pow(10, decimals))

        'Select Case toCoinCode.ToLower
        '    Case "btc" '1e8
        '        Return Math.Floor(fromAmount * rate * 100000000D) / 100000000D
        '    Case "eth" '1e18
        '        Return Math.Floor(fromAmount * rate * 1000000000000000000D) / 1000000000000000000D
        '    Case Else '1e2
        '        Return Math.Floor(fromAmount * rate * 100D) / 100D
        'End Select
    End Function

    Private Shared Async Function GetCoinRoundingDecimals(coinCode As String) As Task(Of Integer)
        If String.Compare(coinCode, "USDC", True) = 0 OrElse String.Compare(coinCode, "USDT", True) = 0 Then
            Return 2
        End If

        Dim cs = Biz.Services.ServiceFactory.GetCoinService()
        Dim toCoin = Await cs.GetByCodeAsync(coinCode).ConfigureAwait(False)
        Return toCoin.Decimals
    End Function

End Class
