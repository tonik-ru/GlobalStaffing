Public Class UnclaimedTransactionDto
    Public Property matchPercent As Integer
    Public Property id As Integer
    Public Property txId As String
    Public Property coinCode As String
    Public Property network As String
    Public Property amount As Decimal
    Public Property amountFiat As Decimal

    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("id")
        MatchPercent = r.Field(Of Integer)("MatchPercent")
        TxId = r.Field(Of String)("TxId")
        CoinCode = r.Field(Of String)("CoinCode")
        Network = r.Field(Of String)("Network")
        Amount = r.Field(Of Decimal)("Amount")
        AmountFiat = r.Field(Of Decimal)("AmountFiat")
    End Sub
End Class
