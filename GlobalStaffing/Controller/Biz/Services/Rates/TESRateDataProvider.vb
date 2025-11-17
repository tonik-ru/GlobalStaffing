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
    Public Class TESRateDataProvider
        Inherits BaseService
        Implements IRateDataProvider

        Private _cs As CoinService
        Private _syncObj As SemaphoreSlim = New SemaphoreSlim(1, 1)
        Private pairsCachePeriod As TimeSpan = TimeSpan.FromMinutes(5)

        Public Sub New()
            cache = ServiceFactory.GetJsonCache()

            _cs = ServiceFactory.GetCoinService()
        End Sub

        Public Async Function GetAllPairs() As Task(Of SymbolsList) Implements IRateDataProvider.GetAllPairs
            Dim symbols = Await cache.GetOrAddWithPollingAsync("AllTESSymbols_RDP", Function() GetAllPairsImp(), CInt(pairsCachePeriod.TotalMinutes)).ConfigureAwait(False)
            Return symbols
        End Function

        Private Async Function GetAllPairsImp() As Task(Of SymbolsList)
            Using client = ServiceFactory.GetTokensExchangeService()

                Dim allRates = Await client.GetRatesAsync(New ExchangeService.GetRatesRequest With {.Exchange = ExchangeService.Exchange.None}).ConfigureAwait(False)

                Dim lstCoins = Await _cs.GetAllItems().ConfigureAwait(False)
                Dim knownCoins = lstCoins.ToDictionary(Function(x) x.Code)

                'remove .Where if we need all pairs
                Dim knownSymbols = allRates.Rates.Where(Function(x) knownCoins.ContainsKey(x.BaseAsset) OrElse knownCoins.ContainsKey(x.QuoteAsset)).ToList()
                Dim res = New SymbolsList()
                res.Symbols = knownSymbols.Select(Function(x) New SymbolInfo With {.symbol = x.Symbol, .baseAsset = x.BaseAsset, .quoteAsset = x.QuoteAsset}).ToList()
                Return res
            End Using
        End Function

        Public Async Function GetRates() As Task(Of RatesList) Implements IRateDataProvider.GetRates
            Using client = ServiceFactory.GetTokensExchangeService()

                Dim lstPairs = Await GetAllPairs().ConfigureAwait(False)

                Dim allRates = Await client.GetRatesAsync(New ExchangeService.GetRatesRequest With {.Exchange = ExchangeService.Exchange.None}).ConfigureAwait(False)
                Dim allPairs = New Dictionary(Of String, SymbolInfo)()
                lstPairs.Symbols.ForEach(Sub(x) allPairs(x.symbol) = x)
                'Dim allPairs = lstPairs.Symbols.ToDictionary(Function(x) x.symbol)

                Dim validRates = allRates.Rates.Where(Function(x) allPairs.ContainsKey(x.Symbol)).ToList()

                Dim ratesList = New RatesList With {.Rates = New List(Of RateInfo)()}
                For Each item In validRates
                    Dim pair = allPairs(item.Symbol)

                    ratesList.Rates.Add(New RateInfo With
                                        {
                                            .BaseAsset = pair.baseAsset,
                                            .QuoteAsset = pair.quoteAsset,
                                            .Symbol = pair.symbol,
                                            .Rate = item.Rate
                                        })

                Next

                Return ratesList
            End Using
        End Function

        Public Function GetHistorySymbolRate(symbol As String, dt As Date) As Task(Of Decimal) Implements IRateDataProvider.GetHistorySymbolRate
            Throw New NotImplementedException()
        End Function
    End Class
End Namespace