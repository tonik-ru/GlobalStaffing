Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffing.Biz.Model
Imports System.Net
Imports System.Threading
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffing.Core
Imports GlobalStaffing.Core.CacheManager

Namespace Biz.Services.Rates
    Public Class BinanceRateDataProvider
        Inherits BaseService
        Implements IRateDataProvider
        Private _client As Http.HttpClient
        Private _cs As CoinService
        Private _enUsCulture As Globalization.CultureInfo = Globalization.CultureInfo.GetCultureInfo("en-US")
        Private _syncObj As SemaphoreSlim = New SemaphoreSlim(1, 1)
        Private _ignoreCoins As HashSet(Of String) = New HashSet(Of String) From {"BEL"}

        Public Sub New()
            cache = ServiceFactory.GetJsonCache()

            _cs = ServiceFactory.GetCoinService()
        End Sub

        Private Function GetHttpClient() As Http.HttpClient
            If _client IsNot Nothing Then Return _client
            Using _syncObj.UseWait()
                If _client IsNot Nothing Then Return _client

                Dim handler = New Http.HttpClientHandler()
                Dim rawProxy = SessionBasket.ProxyZones(1).Select()(0)("proxy").ToString()
                handler.Proxy = HttpHelper.ParseProxyRawString(rawProxy)
                _client = New Http.HttpClient(handler)
                _client.Timeout = TimeSpan.FromSeconds(30)
            End Using

            Return _client
        End Function

        Public Async Function GetAllPairs() As Task(Of SymbolsList) Implements IRateDataProvider.GetAllPairs
            Dim symbols = Await cache.GetOrAddWithPollingAsync("AllBinaSymbols_RDP", Function() GetAllPairsImp(), 60 * 24 * 30).ConfigureAwait(False)
            Return symbols
        End Function

        Private Async Function GetAllPairsImp() As Task(Of SymbolsList)
            Dim url = "https://api.binance.com/api/v1/exchangeInfo"
            Dim strResp = Await GetHttpClient().GetStringAsync(url).TimeoutAfter(10000).ConfigureAwait(False)
            Dim data = Newtonsoft.Json.JsonConvert.DeserializeObject(Of BinanceExchangeInfoDto)(strResp)

            Dim lstCoins = Await _cs.GetAllItems().ConfigureAwait(False)
            Dim knownCoins = lstCoins.ToDictionary(Function(x) x.Code)

            Dim knownSymbols = data.symbols.Where(Function(x) knownCoins.ContainsKey(x.baseAsset) AndAlso knownCoins.ContainsKey(x.quoteAsset) AndAlso x.status <> "BREAK" AndAlso Not _ignoreCoins.Contains(x.baseAsset) AndAlso Not _ignoreCoins.Contains(x.quoteAsset)).ToList()
            Dim res = New SymbolsList()
            res.Symbols = knownSymbols.Select(Function(x) New SymbolInfo With {.symbol = x.symbol, .baseAsset = x.baseAsset, .quoteAsset = x.quoteAsset}).ToList()
            'res.SymbolsByKey = res.Symbols.ToDictionary(Function(x) CreatePairKey(x.baseAsset, x.quoteAsset))

            Return res
        End Function

        Public Async Function GetRates() As Task(Of RatesList) Implements IRateDataProvider.GetRates
            Dim url = "https://api.binance.com/api/v1/ticker/allBookTickers"
            Dim strResp = Await Executor.ExecuteWithRetryAsync(Function() GetHttpClient().GetStringAsync(url).TimeoutAfter(15000), 3).ConfigureAwait(False)
            Dim data = Newtonsoft.Json.JsonConvert.DeserializeObject(Of List(Of BinanceRateDto))(strResp)
            Dim lstPairs = Await GetAllPairs().ConfigureAwait(False)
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

            Return ratesList
        End Function

        Public Async Function GetHistorySymbolRate(symbol As String, dt As Date) As Task(Of Decimal) Implements IRateDataProvider.GetHistorySymbolRate
            Dim udt = TimeZoneInfo.ConvertTimeToUtc(dt)
            udt = udt.AddTicks(-(udt.Ticks Mod TimeSpan.TicksPerMinute))
            Dim epoch = New DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            Dim udtUnix = CLng((udt - epoch).TotalMilliseconds)

            Dim url = $"https://api.binance.com/api/v3/klines?symbol={symbol}&interval=1m&startTime={udtUnix}&limit=1"

            Dim strResp = Await GetHttpClient().GetStringAsync(url).TimeoutAfter(15000).ConfigureAwait(False)
            Dim jo = Newtonsoft.Json.JsonConvert.DeserializeObject(Of KLineDto)(strResp)
            If jo Is Nothing OrElse jo.Count = 0 Then Return 0

            Dim rate = Convert.ToDecimal(jo(0)(1), _enUsCulture)
            Return rate
        End Function
    End Class
End Namespace