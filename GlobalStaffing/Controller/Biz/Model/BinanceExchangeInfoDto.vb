Namespace Biz.Model
    Public Class BinanceExchangeInfoDto
        Public Property timezone As String
        Public Property serverTime As Long
        Public Property rateLimits As List(Of Ratelimit)
        Public Property exchangeFilters As List(Of Object)
        Public Property symbols As List(Of Symbol)
    End Class

    Public Class Ratelimit
        Public Property rateLimitType As String
        Public Property interval As String
        Public Property intervalNum As Integer
        Public Property limit As Integer
    End Class

    Public Class Symbol
        Public Property symbol As String
        Public Property status As String
        Public Property baseAsset As String
        Public Property baseAssetPrecision As Integer
        Public Property quoteAsset As String
        Public Property quotePrecision As Integer
        Public Property quoteAssetPrecision As Integer
        Public Property baseCommissionPrecision As Integer
        Public Property quoteCommissionPrecision As Integer
        Public Property orderTypes As List(Of String)
        Public Property icebergAllowed As Boolean
        Public Property ocoAllowed As Boolean
        Public Property quoteOrderQtyMarketAllowed As Boolean
        Public Property allowTrailingStop As Boolean
        Public Property cancelReplaceAllowed As Boolean
        Public Property isSpotTradingAllowed As Boolean
        Public Property isMarginTradingAllowed As Boolean
        Public Property filters As List(Of Filter)
        Public Property permissions As List(Of String)
    End Class

    Public Class Filter
        Public Property filterType As String
        Public Property minPrice As String
        Public Property maxPrice As String
        Public Property tickSize As String
        Public Property multiplierUp As String
        Public Property multiplierDown As String
        Public Property avgPriceMins As Integer
        Public Property minQty As String
        Public Property maxQty As String
        Public Property stepSize As String
        Public Property minNotional As String
        Public Property applyToMarket As Boolean
        Public Property limit As Integer
        Public Property minTrailingAboveDelta As Integer
        Public Property maxTrailingAboveDelta As Integer
        Public Property minTrailingBelowDelta As Integer
        Public Property maxTrailingBelowDelta As Integer
        Public Property maxNumOrders As Integer
        Public Property maxNumAlgoOrders As Integer
        Public Property maxPosition As String
    End Class


End Namespace