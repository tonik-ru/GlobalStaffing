Public Class ReservePoolUsageFee
    Public Property SettlementAmountCoin As Decimal
    Public Property FeeAmountFiat As Decimal

    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        SettlementAmountCoin = r.Field(Of Decimal)("SettlementAmountCoin")
        FeeAmountFiat = r.Field(Of Decimal)("FeeAmountFiat")
    End Sub
End Class
