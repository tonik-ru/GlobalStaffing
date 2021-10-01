Option Strict On

Public Class BBRest
    Public Property CoinCode As String
    Public Property BalanceRest As Decimal

    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        CoinCode = r.Field(Of String)("CoinCode")
        BalanceRest = r.Field(Of Decimal)("BalanceRest")
    End Sub
End Class
