Option Strict On
Imports System.Threading.Tasks
Imports System.Net
Imports GlobalStaffing.Biz.Model
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.Core
Imports Soss.Client
Imports GlobalStaffingCrypto.Core
Imports System.Threading

Namespace Biz.Services.Rates
    Public Class UniversalRateService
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

        Private Async Function GetRatesDict(prov As RateProviderType, Optional forceReload As Boolean = False) As Task(Of Dictionary(Of String, Decimal))
            Dim res = Await cache.GetOrAddWithPollingAsync($"{prov}_Rates", Function() GetRatesDictImp(prov), CInt(_ratesMaxAge.TotalMinutes), forceReload).ConfigureAwait(False)
            Return res
        End Function

        Private Async Function GetRatesDictImp(prov As RateProviderType) As Task(Of Dictionary(Of String, Decimal))
            Dim allRates = Await LoadRates(prov).ConfigureAwait(False)
            Dim ratesDict = CreateRatesDict(allRates)
            Return ratesDict
        End Function

        Public Async Function LoadRatesAndCacheResult(prov As RateProviderType) As Task(Of RatesList)
            Dim allRates = Await LoadRates(prov).ConfigureAwait(False)
            Dim ratesDict = CreateRatesDict(allRates)
            cache.Insert($"{prov}_Rates", ratesDict, New CreatePolicy(_ratesMaxAge, True), True, False)
            Return allRates
        End Function

        Private Function CreateRatesDict(ratesList As RatesList) As Dictionary(Of String, Decimal)
            Dim res = New Dictionary(Of String, Decimal)
            For Each item In ratesList.Rates
                res(item.Symbol) = item.Rate
            Next
            Return res
        End Function

        Private Function GetRatesDataProvider(prov As RateProviderType) As IRateDataProvider
            If prov = RateProviderType.Binance Then
                Return New BinanceRateDataProvider()
            ElseIf prov = RateProviderType.GateIo Then
                Return New GateIoRateDataProvider()
            End If
            Throw New NotImplementedException()
        End Function

        Private Async Function LoadRates(prov As RateProviderType) As Task(Of RatesList)
            Dim provider = GetRatesDataProvider(prov)
            Dim provRates = Await provider.GetRates().ConfigureAwait(False)
            Return provRates
        End Function

        Private Async Function GetAllPairs(prov As RateProviderType) As Task(Of SymbolsList)
            Dim symbols = Await cache.GetOrAddWithPollingAsync($"AllPairs_{prov}", Function() GetAllPairsImp(prov), 1440).ConfigureAwait(False)
            Return symbols
        End Function

        Private Async Function GetAllPairsImp(prov As RateProviderType) As Task(Of SymbolsList)
            Dim provider = GetRatesDataProvider(prov)
            Dim provData = Await provider.GetAllPairs().ConfigureAwait(False)
            Dim res = New SymbolsList()
            res.Symbols = provData.Symbols.ToList()
            res.SymbolsByKey = res.Symbols.ToDictionary(Function(x) CreatePairKey(x.baseAsset, x.quoteAsset))
            Return res
        End Function

        Private Async Function FindExchangeRoute(fromCoin As String, toCoin As String) As Task(Of List(Of RouteItem))
            Dim route = Await FindExchangeRouteByProvider(fromCoin, toCoin, RateProviderType.Binance).ConfigureAwait(False)
            If route Is Nothing Then
                route = Await FindExchangeRouteByProvider(fromCoin, toCoin, RateProviderType.GateIo).ConfigureAwait(False)
            End If
            If route IsNot Nothing Then
                Return route
            Else
                Throw New ApplicationException($"Route {fromCoin}->{toCoin} not found")
            End If
        End Function

        Private Async Function FindExchangeRouteByProvider(fromCoin As String, toCoin As String, prov As RateProviderType) As Task(Of List(Of RouteItem))
            Dim allPairs = Await GetAllPairs(prov).ConfigureAwait(False)

            Dim directPair = GetAvailableSymbol(fromCoin, toCoin, allPairs)
            If directPair IsNot Nothing Then
                Return New List(Of RouteItem) From {New RouteItem With {.Symbol = directPair, .FromCoinCode = fromCoin, .ToCoinCode = toCoin, .Provider = prov}}
            End If

            For Each intermediateAsset In _intermediateAssets
                Dim p1 = GetAvailableSymbol(fromCoin, intermediateAsset, allPairs)
                'If p1 Is Nothing Then Throw New ApplicationException($"Pair {fromCoin}->{_intermediateAsset} not found")
                If p1 Is Nothing Then Continue For
                Dim p2 = GetAvailableSymbol(intermediateAsset, toCoin, allPairs)
                'If p2 Is Nothing Then Throw New ApplicationException($"Pair {_intermediateAsset}->{toCoin} not found")
                If p2 Is Nothing Then Continue For

                Return New List(Of RouteItem) From {
                    New RouteItem With {.Symbol = p1, .FromCoinCode = fromCoin, .ToCoinCode = intermediateAsset, .Provider = prov},
                    New RouteItem With {.Symbol = p2, .FromCoinCode = intermediateAsset, .ToCoinCode = toCoin, .Provider = prov}
                    }
            Next
            Return Nothing
        End Function

        Private Function GetAvailableSymbol(coin1 As String, coin2 As String, symbols As SymbolsList) As SymbolInfo
            Dim p As SymbolInfo = Nothing
            If Not symbols.SymbolsByKey.TryGetValue(CreatePairKey(coin1, coin2), p) Then
                symbols.SymbolsByKey.TryGetValue(CreatePairKey(coin2, coin1), p)
            End If
            Return p
        End Function

        Private Async Function ConvertAmountAsyncImp(fromCoinCode As String, toCoinCode As String, amount As Decimal, Optional dt As DateTime? = Nothing) As Task(Of Decimal)
            fromCoinCode = NormalizeCoin(fromCoinCode)
            toCoinCode = NormalizeCoin(toCoinCode)
            If fromCoinCode = toCoinCode Then Return amount

            Dim route = Await FindExchangeRoute(fromCoinCode, toCoinCode).ConfigureAwait(False)
            Dim prov = route(0).Provider
            Dim allRates As Dictionary(Of String, Decimal) = Nothing
            If Not dt.HasValue Then
                allRates = Await GetRatesDict(prov).ConfigureAwait(False)
            End If
            Dim rate = 1D
            For Each r In route
                Dim curRate = 0D
                If Not dt.HasValue Then
                    allRates.TryGetValue(r.Symbol.symbol, curRate)
                Else
                    curRate = Await GetHistorySymbolRate(prov, r.Symbol.symbol, dt.Value).ConfigureAwait(False)
                End If
                If r.FromCoinCode = r.Symbol.quoteAsset AndAlso curRate > 0 Then
                    curRate = 1D / curRate
                End If
                rate = rate * curRate
            Next
            If rate <= 0 Then Throw New Exception($"Conversion rate {fromCoinCode}->{toCoinCode} is not available. Will retry shortly")
            Dim decimals = Await GetCoinRoundingDecimals(toCoinCode).ConfigureAwait(False)
            Return Math.Floor(rate * amount * CDec(Math.Pow(10, decimals))) / CDec(Math.Pow(10, decimals))
        End Function

        Public Function RefreshRates() As Task Implements IRatesService.RefreshRates
            Dim t1 = GetRatesDict(RateProviderType.Binance, True)
            Dim t2 = GetRatesDict(RateProviderType.GateIo, True)
            Return Task.WhenAll(t1, t2)
        End Function

        Private Function GetHistorySymbolRate(prov As RateProviderType, symbol As String, dt As Date) As Task(Of Decimal)
            Dim provider = GetRatesDataProvider(prov)
            Return provider.GetHistorySymbolRate(symbol, dt)
        End Function
    End Class
End Namespace