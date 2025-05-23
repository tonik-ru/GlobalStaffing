Public Class AccountsResult
    Public Property accounts As New List(Of Account.AccountView3)
    Public Property balanceFiat As Decimal
    Public Property balanceCoin As New Dictionary(Of String, Decimal)
End Class
