Option Strict On
Imports GlobalStaffing.Ticker

Namespace PriceTickerProviders
    Public Interface ITickerProvider
        Function LoadPriceTickers(symbol As String) As Task(Of List(Of CandleDto))
    End Interface
End Namespace