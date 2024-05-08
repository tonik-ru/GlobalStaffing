Option Strict On

<Serializable>
Public Class BBRest
    Public Property CoinCode As String
    Public Property BalanceRest As Decimal
    Public Property SumPending As Decimal
    Public Property PoolId As Integer
    Public Property Network As String

    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        CoinCode = r.Field(Of String)("CoinCode")
        BalanceRest = r.Field(Of Decimal)("BalanceRest")
        PoolId = r.Field(Of Integer)("PoolId")
        Network = r.Field(Of String)("Network")
        SumPending = r.Field(Of Decimal)("SumPending")
    End Sub
End Class
