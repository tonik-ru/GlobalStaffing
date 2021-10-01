Public Class ReservePoolSettlementRest

    Public Sub New(r As DataRow)
        ReserveId = Common.ConvertInteger(r("ReserveId"))
        CoinCode = Common.ConvertString(r("CoinCode"))
        Network = Common.ConvertString(r("Network"))
        AmountCoinRest = Common.ConvertLong(r("AmountCoinRest"))
        AmountFiatRest = Common.ConvertNumeric(r("AmountFiatRest"))
        FeeAmountFiatRest = Common.ConvertNumeric(r("FeeAmountFiatRest"))
    End Sub

    Public Property ReserveId As Integer
    Public Property CoinCode As String
    Public Property Network As String
    Public Property AmountCoinRest As Decimal
    Public Property AmountFiatRest As Double
    Public Property FeeAmountFiatRest As Double
End Class
