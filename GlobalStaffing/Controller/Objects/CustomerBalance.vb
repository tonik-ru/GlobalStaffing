Public Class CustomerBalance
    Public Property AmountCoin As Decimal
    Public Property AmountFiat As Decimal
    Public Property AmountCoinPending As Decimal
    Public Property AmountFiatPending As Decimal

    Public Sub New(r As DataRow)
        AmountCoin = r.Field(Of Decimal)("amountCoin")
        AmountFiat = r.Field(Of Decimal)("amountFiat")
        AmountCoinPending = r.Field(Of Decimal)("amountCoinPending")
        AmountFiatPending = r.Field(Of Decimal)("amountFiatPending")
    End Sub
End Class
