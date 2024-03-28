Public Class getTotalBalanceTimelineResult
    Public Property labels As List(Of String)
    Public Property coins As List(Of timeLineCoin)

    Public Class timeLineCoin
        Public Property coin As String
        Public Property candles As New List(Of timeLineCandle)

        Public Property amountCoin As Decimal
        Public Property amountFiat As Decimal
    End Class

    Public Class timeLineCandle
        Public Property label As String
        Public Property amountCoin As Decimal
        Public Property amountFiat As Decimal
    End Class
End Class
