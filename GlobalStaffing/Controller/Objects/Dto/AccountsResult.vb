Public Class AccountsResult
    Public Property accounts As New List(Of Account.AccountView3)

    Public Property ownBalanceFiat As Decimal
    Public Property ownBalanceCoin As New Dictionary(Of String, Decimal)

    Public Property monitorBalanceFiat As Decimal
    Public Property monitorBalanceCoin As New Dictionary(Of String, Decimal)

End Class


