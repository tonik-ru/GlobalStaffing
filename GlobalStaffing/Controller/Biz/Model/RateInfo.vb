Option Strict On

Namespace Biz.Model
    Public Class RateInfo
        Public Property BaseAsset As String
        Public Property QuoteAsset As String
        Public Property Symbol As String
        Public Property Rate As Decimal
    End Class

    Public Class RatesList
        Public Property Rates As List(Of RateInfo)
    End Class

    Public Enum RateProviderType
        Binance
        GateIo
        TES
    End Enum
End Namespace