Option Strict On

Namespace Ticker
    Public Class CandleDto
        Public Property PairId As Integer
        Public Property Dt As DateTime
        Public Property Low As Decimal
        Public Property Open As Decimal
        Public Property High As Decimal
        Public Property Close As Decimal
    End Class
End Namespace