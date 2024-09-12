Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffing.Biz.Model
Imports System.Net
Imports System.Threading
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffing.Core
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.Biz.Model.GateIo

Namespace Biz.Services.Rates
    Public Class GateIoRateDataProvider
        Inherits BaseService
        Implements IRateDataProvider

        Private _client As Http.HttpClient
        Private _cs As CoinService
        Private _syncObj As SemaphoreSlim = New SemaphoreSlim(1, 1)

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
            Dim symbols = Await cache.GetOrAddWithPollingAsync("AllGateIoSymbols_RDP", Function() GetAllPairsImp(), 60 * 24 * 30).ConfigureAwait(False)
            Return symbols
        End Function

        Private Async Function GetAllPairsImp() As Task(Of SymbolsList)
            Dim url = "https://api.gateio.ws/api/v4/spot/currency_pairs"
            Dim strResp = Await GetHttpClient().GetStringAsync(url).TimeoutAfter(10000).ConfigureAwait(False)
            Dim data = Newtonsoft.Json.JsonConvert.DeserializeObject(Of GetPairsReponse)(strResp)

            Dim lstCoins = Await _cs.GetAllItems().ConfigureAwait(False)
            Dim knownCoins = lstCoins.ToDictionary(Function(x) x.Code)

            'remove .Where if we need all pairs
            Dim knownSymbols = data.Where(Function(x) knownCoins.ContainsKey(x.base) AndAlso knownCoins.ContainsKey(x.quote) AndAlso x.trade_status = "tradable") _
                .Where(Function(x) x.id = "KAS_USDT") _
                .ToList()
            Dim res = New SymbolsList()
            res.Symbols = knownSymbols.Select(Function(x) New SymbolInfo With {.symbol = x.id, .baseAsset = x.base, .quoteAsset = x.quote}).ToList()
            Return res
        End Function

        Public Async Function GetRates() As Task(Of RatesList) Implements IRateDataProvider.GetRates
            Dim url = "https://api.gateio.ws/api/v4/spot/tickers"

            Dim lstPairs = Await GetAllPairs().ConfigureAwait(False)
            If lstPairs.Symbols.Count = 1 Then
                url = url + $"?currency_pair=" + lstPairs.Symbols(0).symbol
            End If

            Dim strResp = Await Executor.ExecuteWithRetryAsync(Function() GetHttpClient().GetStringAsync(url).TimeoutAfter(15000), 3).ConfigureAwait(False)
            Dim data = Newtonsoft.Json.JsonConvert.DeserializeObject(Of List(Of RateTick))(strResp)
            Dim allPairs = lstPairs.Symbols.ToDictionary(Function(x) x.symbol)

            Dim validRates = data.Where(Function(x) x.highest_bid.HasValue AndAlso allPairs.ContainsKey(x.currency_pair)).ToList()

            Dim ratesList = New RatesList With {.Rates = New List(Of RateInfo)()}
            For Each item In validRates
                Dim pair = allPairs(item.currency_pair)

                Dim rate = (item.lowest_ask + item.highest_bid) / 2D
                ratesList.Rates.Add(New RateInfo With
                                    {
                                        .BaseAsset = pair.baseAsset,
                                        .QuoteAsset = pair.quoteAsset,
                                        .Symbol = pair.symbol,
                                        .Rate = rate.Value
                                    })

            Next

            Return ratesList
        End Function

        Public Function GetHistorySymbolRate(symbol As String, dt As Date) As Task(Of Decimal) Implements IRateDataProvider.GetHistorySymbolRate
            Throw New NotImplementedException()
        End Function
    End Class
End Namespace