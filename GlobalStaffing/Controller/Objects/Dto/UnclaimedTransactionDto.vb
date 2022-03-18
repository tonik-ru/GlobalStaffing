Public Class UnclaimedTransactionDto
    Public Property MatchPercent As Integer
    Public Property Id As Integer
    Public Property TxId As String
    Public Property CoinCode As String
    Public Property Network As String
    Public Property Amount As Decimal
    Public Property AmountFiat As Decimal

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
