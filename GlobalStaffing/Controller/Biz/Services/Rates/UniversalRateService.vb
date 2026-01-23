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

        Private _ratesMaxAge As TimeSpan = TimeSpan.FromMinutes(5)
        Private _intermediateAssets As String() = {"USDT", "ETH", "BTC"}
        Private _providers As List(Of RateProviderType) = New List(Of RateProviderType)()
        Private _log As ILogger

        Public Sub New()
            cache = ServiceFactory.GetJsonCache()
            Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12

            _providers.Add(RateProviderType.TES)
            '_providers.Add(RateProviderType.Binance)
            '_providers.Add(RateProviderType.GateIo)

            '_log = ServiceFactory.GetLogger()
            _log = New TempFileLogger With {.Prefix = "Rates"}
        End Sub

        Dim busdLikeCoins As String() = {"", "USD", "WATT", "WCR", "WCP"} ' "BBWATT", "BBWCR", "BBWCP"
        Private Function NormalizeCoin(coinCode As String) As String
            coinCode = coinCode.ToUpper()
            If coinCode.StartsWith("BB") Then coinCode = coinCode.Substring(2)
            If coinCode = "WETH" Then coinCode = "ETH"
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
            Return $"{baseAsset.ToUpper()}-{quoteAsset.ToUpper()}"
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

            _log?.Info("UniversalRateService", $"{prov} rates loaded")
            Return ratesDict
        End Function

        Public Async Function GetExistingRates(Optional prov As RateProviderType? = Nothing) As Task(Of RatesList) Implements IRatesService.GetExistingRates
            Dim res = New RatesList With {.Rates = New List(Of RateInfo)}
            For Each rp In _providers
                If prov IsNot Nothing AndAlso prov <> rp Then Continue For

                Dim allPairs = Await GetAllPairs(rp).ConfigureAwait(False)
                Dim ratesDict = Await GetRatesDict(rp).ConfigureAwait(False)

                For Each r In allPairs.Symbols
                    If res.Rates.Any(Function(x) x.BaseAsset = r.baseAsset AndAlso x.QuoteAsset = r.quoteAsset) Then Continue For
                    Dim curRate = 0D
                    If Not ratesDict.TryGetValue(r.symbol, curRate) Then Continue For

                    res.Rates.Add(New RateInfo With {.BaseAsset = r.baseAsset, .QuoteAsset = r.quoteAsset, .Symbol = r.symbol, .Rate = curRate})
                Next
            Next
            Return res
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
            ElseIf prov = RateProviderType.TES Then
                Return New TESRateDataProvider()
            End If
            Throw New NotImplementedException()
        End Function

        Private Async Function LoadRates(prov As RateProviderType) As Task(Of RatesList)
            Dim provider = GetRatesDataProvider(prov)
            Dim provRates = Await provider.GetRates().ConfigureAwait(False)
            Dim key = $"Rates_{prov}"
            Return provRates
        End Function

        Private Async Function GetAllPairs(prov As RateProviderType) As Task(Of SymbolsList)
            Dim symbols = Await cache.GetOrAddWithPollingAsync($"AllPairs_{prov}", Function() GetAllPairsImp(prov), 5 * 60).ConfigureAwait(False)
            Return symbols
        End Function

        Private Async Function GetAllPairsImp(prov As RateProviderType) As Task(Of SymbolsList)
            Dim provider = GetRatesDataProvider(prov)
            Dim provData = Await provider.GetAllPairs().ConfigureAwait(False)
            Dim res = New SymbolsList()
            res.Symbols = provData.Symbols.ToList()
            res.SymbolsByKey = New Dictionary(Of String, SymbolInfo)()
            For Each x In res.Symbols
                res.SymbolsByKey(CreatePairKey(x.baseAsset, x.quoteAsset)) = x
            Next
            Return res
        End Function

        Private Async Function FindExchangeRoute(fromCoin As String, toCoin As String) As Task(Of List(Of RouteItem))
            Dim route As List(Of RouteItem)
            For Each p In _providers
                route = Await FindExchangeRouteByProvider(fromCoin, toCoin, p).ConfigureAwait(False)
                If route IsNot Nothing Then Return route
            Next

            Throw New ApplicationException($"Route {fromCoin}->{toCoin} not found")
        End Function

        Private Async Function FindExchangeRouteByProvider(fromCoin As String, toCoin As String, prov As RateProviderType) As Task(Of List(Of RouteItem))
            Dim allPairs = Await GetAllPairs(prov).ConfigureAwait(False)

            _log?.Info($"FindExchangeRouteByProvider", $"Provider: {prov}, {fromCoin}->{toCoin}")
            Dim directPair = GetAvailableSymbol(fromCoin, toCoin, allPairs)
            If directPair IsNot Nothing Then
                Return New List(Of RouteItem) From {New RouteItem With {.Symbol = directPair, .FromCoinCode = fromCoin, .ToCoinCode = toCoin, .Provider = prov}}
            End If

            For Each intermediateAsset In _intermediateAssets
                Dim p1 = GetAvailableSymbol(fromCoin, intermediateAsset, allPairs)
                If p1 Is Nothing Then Continue For
                Dim p2 = GetAvailableSymbol(intermediateAsset, toCoin, allPairs)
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
            _log?.Info($"GetAvailableSymbol", $"{coin1},{coin2} {IIf(p Is Nothing, "NotFound", p?.symbol)}")
            Return p
        End Function

        Private Async Function ConvertAmountAsyncImp(fromCoinCode As String, toCoinCode As String, amount As Decimal, Optional dt As DateTime? = Nothing) As Task(Of Decimal)
            fromCoinCode = NormalizeCoin(fromCoinCode)
            toCoinCode = NormalizeCoin(toCoinCode)
            If fromCoinCode = toCoinCode Then Return amount

            Dim route = Await FindExchangeRoute(fromCoinCode, toCoinCode).ConfigureAwait(False)
            Dim prov = route(0).Provider
            Dim allRates As Dictionary(Of String, Decimal) = Nothing
            If dt.HasValue AndAlso DateTime.Now - dt.Value < TimeSpan.FromHours(1) Then
                dt = Nothing
            End If
            If Not dt.HasValue Then
                allRates = Await GetRatesDict(prov).ConfigureAwait(False)
            End If
            Dim rate = 1D ' BigDecimal.One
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
            If rate = 0 AndAlso (fromCoinCode = "KDA" OrElse toCoinCode = "KDA") Then Return 0
            If rate <= 0 Then Throw New gsException($"Conversion rate {fromCoinCode}->{toCoinCode} is not available. Will retry shortly.")
            Dim decimals = Await GetCoinRoundingDecimals(toCoinCode).ConfigureAwait(False)
            'Dim bigAmount = BigDecimal.Normalize(BigDecimal.Round(New BigDecimal(amount) * rate, decimals))
            'Return Decimal.Parse(bigAmount.ToString(), Globalization.CultureInfo.InvariantCulture)
            Return Math.Floor(rate * amount * CDec(Math.Pow(10, decimals))) / CDec(Math.Pow(10, decimals))
        End Function

        Public Function RefreshRates() As Task Implements IRatesService.RefreshRates
            Dim tasks = _providers.Select(Function(p) GetRatesDict(p, True)).ToArray()
            Return Task.WhenAll(tasks)
        End Function

        Private Async Function GetHistorySymbolRate(prov As RateProviderType, symbol As String, dt As Date) As Task(Of Decimal)
            Try
                Dim provider = GetRatesDataProvider(prov)
                Return Await provider.GetHistorySymbolRate(symbol, dt).ConfigureAwait(False)
            Catch ex As Exception
                Throw New ApplicationException($"GetHistorySymbolRate - {symbol} {prov} - {vbCrLf}{ex}")
            End Try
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