Option Strict On
Imports System.Threading.Tasks
Imports System.Net
Imports GlobalStaffing.Biz.Model
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.Core
Imports Soss.Client
Imports GlobalStaffingCrypto.Core
Imports System.Threading
Imports GlobalStaffingCrypto.BlockchainAccess.Kaspa
Imports Microsoft.SqlServer.Server

Namespace Biz.Services.Rates
    Public Class BinanceRateService
        Inherits BaseService
        Implements IRatesService

        Private _client As Http.HttpClient
        Private _cs As CoinService
        Private _ratesMaxAge As TimeSpan = TimeSpan.FromMinutes(5)
        Private _intermediateAssets As String() = {"USDT", "ETH", "BTC"}
        Private _enUsCulture As Globalization.CultureInfo = Globalization.CultureInfo.GetCultureInfo("en-US")
        Private _syncObj As SemaphoreSlim = New SemaphoreSlim(1, 1)

        Public Sub New()
            cache = ServiceFactory.GetJsonCache()
            Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12

            _cs = ServiceFactory.GetCoinService()
        End Sub

        Private Function GetHttpClient() As Http.HttpClient
            If _client IsNot Nothing Then Return _client
            Using _syncObj.UseWait()
                If _client IsNot Nothing Then Return _client

                Dim handler = New Http.HttpClientHandler()
                Dim rawProxy = SessionBasket.ProxyZones(1).Select()(0)("proxy").ToString()
                handler.Proxy = ParseProxyRawString(rawProxy)
                _client = New Http.HttpClient(handler)
                _client.Timeout = TimeSpan.FromSeconds(30)
            End Using

            Return _client
        End Function

        Private Function ParseProxyRawString(rawProxy As String) As WebProxy
            If String.IsNullOrEmpty(rawProxy) Then Return Nothing

            Dim parts = rawProxy.Split(":"c)
            Dim creds = New NetworkCredential(parts(2), parts(3))
            Dim proxy = New WebProxy(parts(0) & ":" & parts(1)) With {.Credentials = creds}
            Return proxy
        End Function

        Dim busdLikeCoins As String() = {"", "USD", "WATT", "WCR", "WCP", "USDC"} ' "BBWATT", "BBWCR", "BBWCP"
        Private Function NormalizeCoin(coinCode As String) As String
            coinCode = coinCode.ToUpper()
            If coinCode.StartsWith("BB") Then coinCode = coinCode.Substring(2)
            If busdLikeCoins.Contains(coinCode) Then Return "USDT"
            Return coinCode
        End Function

        Public Function GetAmountFromFiatAsync(coinCode As String, fiatCode As String, fiatAmount As Decimal) As Task(Of Decimal) Implements IRatesService.GetAmountFromFiatAsync
            Return ConvertAmountAsyncImp(fiatCode, coinCode, fiatAmount)
        End Function

        Public Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, amount As Decimal) As Task(Of Decimal) Implements IRatesService.GetAmountFromCoinAsync
            Return ConvertAmountAsyncImp(coinCode, fiatCode, amount)
        End Function

        Public Function GetAmountFromCoinAsync(coinCode As String, fiatCode As String, amount As Decimal, dt As DateTime) As Task(Of Decimal) Implements IRatesService.GetAmountFromCoinAsync
            Return ConvertAmountAsyncImp(coinCode, fiatCode, amount, dt)
        End Function

        Public Function ConvertAmountAsync(fromCoinCode As String, toCoinCode As String, amount As Decimal) As Task(Of Decimal) Implements IRatesService.ConvertAmountAsync
            Return ConvertAmountAsyncImp(fromCoinCode, toCoinCode, amount, Nothing)
        End Function

        Private Function CreatePairKey(baseAsset As String, quoteAsset As String) As String
            Return $"{baseAsset}-{quoteAsset}"
        End Function

        Private Async Function GetCoinRoundingDecimals(coinCode As String) As Task(Of Integer)
            If String.Compare(coinCode, "BUSD", True) = 0 OrElse String.Compare(coinCode, "USDT", True) = 0 Then
                Return 2
            End If

            Dim cs = Biz.Services.ServiceFactory.GetCoinService()
            Dim toCoin = Await cs.GetByCodeAsync(coinCode).ConfigureAwait(False)
            Return toCoin.Decimals
        End Function

        Private Async Function GetRatesDict(Optional forceReload As Boolean = False) As Task(Of Dictionary(Of String, Decimal))
            Dim res = Await cache.GetOrAddWithPollingAsync("BinaRates", Function() GetRatesDictImp(), CInt(_ratesMaxAge.TotalMinutes), forceReload).ConfigureAwait(False)
            Return res
        End Function

        Private Async Function GetRatesDictImp() As Task(Of Dictionary(Of String, Decimal))
            Dim allRates = Await LoadRates().ConfigureAwait(False)
            Dim ratesDict = CreateRatesDict(allRates)
            Return ratesDict
        End Function

        Public Async Function GetExistingRates(Optional prov As RateProviderType? = Nothing) As Task(Of RatesList) Implements IRatesService.GetExistingRates
            Dim allRates = Await LoadRates().ConfigureAwait(False)
            Dim ratesDict = CreateRatesDict(allRates)
            cache.Insert("BinaRates", ratesDict, New CreatePolicy(_ratesMaxAge, True), True, False)
            Return allRates
        End Function

        Private Function CreateRatesDict(ratesList As RatesList) As Dictionary(Of String, Decimal)
            Dim res = New Dictionary(Of String, Decimal)
            For Each item In ratesList.Rates
                res(item.Symbol) = item.Rate
            Next
            Return res
        End Function

        'Private Async Function LoadRates(Optional forceReload As Boolean = False) As Task(Of Dictionary(Of String, Decimal))
        '    Dim ratesList = Await cache.GetOrAddWithPollingAsync("BinaRates", Function() LoadRatesImpOld(), CInt(_ratesMaxAge.TotalMinutes), forceReload).ConfigureAwait(False)
        '    Return ratesList
        'End Function

        Private Async Function LoadRates() As Task(Of RatesList)
            Dim url = "https://api.binance.com/api/v1/ticker/allBookTickers"
            Dim strResp = Await Executor.ExecuteWithRetryAsync(Function() GetHttpClient().GetStringAsync(url).TimeoutAfter(15000), 3).ConfigureAwait(False)
            Dim data = Newtonsoft.Json.JsonConvert.DeserializeObject(Of List(Of BinanceRateDto))(strResp)
            Dim lstPairs = Await GetAllBinancePairs().ConfigureAwait(False)
            Dim allPairs = lstPairs.Symbols.ToDictionary(Function(x) x.symbol)

            Dim validRates = data.Where(Function(x) allPairs.ContainsKey(x.symbol)).ToList()

            Dim ratesList = New RatesList With {.Rates = New List(Of RateInfo)()}
            For Each item In validRates
                Dim pair = allPairs(item.symbol)

                Dim rate = (item.bidPrice + item.askPrice) / 2D
                ratesList.Rates.Add(New RateInfo With
                                    {
                                        .BaseAsset = pair.baseAsset,
                                        .QuoteAsset = pair.quoteAsset,
                                        .Symbol = pair.symbol,
                                        .Rate = rate
                                    })

            Next

            Await AddGateIoRates(ratesList)

            Return ratesList
        End Function

        Private Async Function AddGateIoRates(ratesList As RatesList) As Task
            Dim url = "https://api.gateio.ws/api/v4/spot/tickers?currency_pair=KAS_USDT"
            Dim strResp = Await GetHttpClient().GetStringAsync(url).TimeoutAfter(10000).ConfigureAwait(False)
            Dim data = Newtonsoft.Json.JsonConvert.DeserializeObject(Of KLineGateIoDto)(strResp)

            For Each kl In data
                ratesList.Rates.Add(New RateInfo With
                                    {
                                        .BaseAsset = kl.currency_pair.Split("_"c)(0),
                                        .QuoteAsset = kl.currency_pair.Split("_"c)(1),
                                        .Symbol = kl.currency_pair,
                                        .Rate = Decimal.Parse(kl.last)
                                    })
            Next
        End Function

        'Private Async Function LoadRatesImpOld() As Task(Of Dictionary(Of String, Decimal))
        '    Dim url = "https://api.binance.com/api/v1/ticker/allBookTickers"
        '    Dim strResp = Await _client.GetStringAsync(url).TimeoutAfter(30000).ConfigureAwait(False)
        '    Dim data = Newtonsoft.Json.JsonConvert.DeserializeObject(Of List(Of BinanceRateDto))(strResp)
        '    Dim lstPairs = Await GetAllBinancePairs().ConfigureAwait(False)
        '    Dim allPairs = lstPairs.Symbols.ToDictionary(Function(x) x.symbol)

        '    Dim validRates = data.Where(Function(x) allPairs.ContainsKey(x.symbol)).ToList()

        '    Dim res2 = New Dictionary(Of String, Decimal)
        '    Dim ratesList = New RatesList With {.Rates = New List(Of RateInfo)()}
        '    For Each item In validRates
        '        Dim pair = allPairs(item.symbol)

        '        Dim rate = (item.bidPrice + item.askPrice) / 2D
        '        ratesList.Rates.Add(New RateInfo With
        '                            {
        '                                .BaseAsset = pair.baseAsset,
        '                                .QuoteAsset = pair.quoteAsset,
        '                                .Symbol = pair.symbol,
        '                                .Rate = rate
        '                            })

        '        'res2(CreatePairKey(pair.baseAsset, pair.quoteAsset)) = (item.bidPrice + item.askPrice) / 2D
        '        'res2(CreatePairKey(pair.quoteAsset, pair.baseAsset)) = 1 / ((item.bidPrice + item.askPrice) / 2D)

        '        res2(item.symbol) = rate
        '    Next

        '    Return res2
        'End Function

        Private Async Function GetAllBinancePairs() As Task(Of SymbolsList)
            Dim symbols = Await cache.GetOrAddWithPollingAsync("AllBinaSymbols", Function() GetAllBinancePairsImp(), 1440).ConfigureAwait(False)
            Return symbols
        End Function

        Private Async Function GetAllBinancePairsImp() As Task(Of SymbolsList)
            Dim url = "https://api.binance.com/api/v1/exchangeInfo"
            Dim strResp = Await GetHttpClient().GetStringAsync(url).TimeoutAfter(10000).ConfigureAwait(False)
            Dim data = Newtonsoft.Json.JsonConvert.DeserializeObject(Of BinanceExchangeInfoDto)(strResp)

            Dim lstCoins = Await _cs.GetAllItems().ConfigureAwait(False)
            Dim knownCoins = lstCoins.ToDictionary(Function(x) x.Code)

            Dim knownSymbols = data.symbols.Where(Function(x) knownCoins.ContainsKey(x.baseAsset) AndAlso knownCoins.ContainsKey(x.quoteAsset) AndAlso x.status <> "BREAK").ToList()
            Dim res = New SymbolsList()
            res.Symbols = knownSymbols.Select(Function(x) New SymbolInfo With {.symbol = x.symbol, .baseAsset = x.baseAsset, .quoteAsset = x.quoteAsset}).ToList()
            res.SymbolsByKey = res.Symbols.ToDictionary(Function(x) CreatePairKey(x.baseAsset, x.quoteAsset))

            'here we add GateIo symbols
            'this is a temp solution, we need a router class for mixing different exchanges
            res.Symbols.Add(New SymbolInfo With {.baseAsset = "KAS", .quoteAsset = "USDT", .symbol = "KAS_USDT"})
            res.SymbolsByKey(CreatePairKey("KAS", "USDT")) = New SymbolInfo With {.baseAsset = "KAS", .quoteAsset = "USDT", .symbol = "KAS_USDT"}

            Return res
        End Function

        Private Async Function FindExchangeRoute(fromCoin As String, toCoin As String) As Task(Of List(Of RouteItem))
            'fromCoin = NormalizeCoin(fromCoin)
            'toCoin = NormalizeCoin(toCoin)
            Dim allPairs = Await GetAllBinancePairs().ConfigureAwait(False)

            Dim directPair = GetAvailableSymbol(fromCoin, toCoin, allPairs)
            If directPair IsNot Nothing Then
                Return New List(Of RouteItem) From {New RouteItem With {.Symbol = directPair, .FromCoinCode = fromCoin, .ToCoinCode = toCoin}}
            End If

            For Each intermediateAsset In _intermediateAssets
                Dim p1 = GetAvailableSymbol(fromCoin, intermediateAsset, allPairs)
                'If p1 Is Nothing Then Throw New ApplicationException($"Pair {fromCoin}->{_intermediateAsset} not found")
                If p1 Is Nothing Then Continue For
                Dim p2 = GetAvailableSymbol(intermediateAsset, toCoin, allPairs)
                'If p2 Is Nothing Then Throw New ApplicationException($"Pair {_intermediateAsset}->{toCoin} not found")
                If p2 Is Nothing Then Continue For

                Return New List(Of RouteItem) From {
                    New RouteItem With {.Symbol = p1, .FromCoinCode = fromCoin, .ToCoinCode = intermediateAsset},
                    New RouteItem With {.Symbol = p2, .FromCoinCode = intermediateAsset, .ToCoinCode = toCoin}
                    }
            Next
            Throw New ApplicationException($"Route {fromCoin}->{toCoin} not found")
        End Function

        Private Function GetAvailableSymbol(coin1 As String, coin2 As String, symbols As SymbolsList) As SymbolInfo
            Dim p As SymbolInfo = Nothing
            If Not symbols.SymbolsByKey.TryGetValue(CreatePairKey(coin1, coin2), p) Then
                symbols.SymbolsByKey.TryGetValue(CreatePairKey(coin2, coin1), p)
            End If
            Return p
        End Function

        Private Async Function GetHistorySymbolRate(symbol As String, dt As Date) As Task(Of Decimal)
            Dim udt = TimeZoneInfo.ConvertTimeToUtc(dt)
            udt = udt.AddTicks(-(udt.Ticks Mod TimeSpan.TicksPerMinute))
            Dim epoch = New DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            Dim udtUnix = CLng((udt - epoch).TotalMilliseconds)

            Dim url = $"https://api.binance.com/api/v3/klines?symbol={symbol}&interval=1m&startTime={udtUnix}&limit=1"

            Try
                Dim strResp = Await GetHttpClient().GetStringAsync(url).TimeoutAfter(15000).ConfigureAwait(False)
                Dim jo = Newtonsoft.Json.JsonConvert.DeserializeObject(Of KLineDto)(strResp)
                If jo Is Nothing OrElse jo.Count = 0 Then Return 0

                Dim rate = Convert.ToDecimal(jo(0)(1), _enUsCulture)
                Return rate
            Catch ex As Exception
                Throw New Exception($"GetHistorySymbolRate - {url} - {vbCrLf}{ex.ToString }")
            End Try
        End Function

        Private Async Function ConvertAmountAsyncImp(fromCoinCode As String, toCoinCode As String, amount As Decimal, Optional dt As DateTime? = Nothing) As Task(Of Decimal)
            fromCoinCode = NormalizeCoin(fromCoinCode)
            toCoinCode = NormalizeCoin(toCoinCode)
            If fromCoinCode = toCoinCode Then Return amount

            Dim route = Await FindExchangeRoute(fromCoinCode, toCoinCode).ConfigureAwait(False)
            Dim allRates As Dictionary(Of String, Decimal) = Nothing
            If Not dt.HasValue Then
                allRates = Await GetRatesDict().ConfigureAwait(False)
            End If
            Dim rate = 1D 'BigDecimal.One
            For Each r In route
                Dim curRate = 0D
                If Not dt.HasValue Then
                    allRates.TryGetValue(r.Symbol.symbol, curRate)
                Else
                    curRate = Await GetHistorySymbolRate(r.Symbol.symbol, dt.Value).ConfigureAwait(False)
                End If
                If r.FromCoinCode = r.Symbol.quoteAsset AndAlso curRate > 0 Then
                    curRate = 1D / curRate
                End If
                rate = rate * curRate
            Next
            If rate <= 0 Then Throw New gsException($"Conversion rate {fromCoinCode}->{toCoinCode} is not available. Will retry shortly")
            Dim decimals = Await GetCoinRoundingDecimals(toCoinCode).ConfigureAwait(False)
            'Dim bigAmount = BigDecimal.Normalize(BigDecimal.Round(New BigDecimal(amount) * rate, decimals))

            'Return Decimal.Parse(bigAmount.ToString(), Globalization.CultureInfo.InvariantCulture)
            Return Math.Floor(rate * amount * CDec(Math.Pow(10, decimals))) / CDec(Math.Pow(10, decimals))
        End Function

        Public Function RefreshRates() As Task Implements IRatesService.RefreshRates
            Return GetRatesDict(True)
        End Function

        Public Async Function CanConvert(fromCoinCode As String, toCoinCode As String) As Task(Of Boolean) Implements IRatesService.CanConvert
            fromCoinCode = NormalizeCoin(fromCoinCode)
            toCoinCode = NormalizeCoin(toCoinCode)
            If fromCoinCode = toCoinCode Then Return True

            Try
                Await FindExchangeRoute(fromCoinCode, toCoinCode).ConfigureAwait(False)
            Catch ex As ApplicationException
                If ex.Message = $"Route {fromCoinCode}->{toCoinCode} not found" Then
                    Return False
                End If
            End Try
            Return True
        End Function
    End Class
End Namespace