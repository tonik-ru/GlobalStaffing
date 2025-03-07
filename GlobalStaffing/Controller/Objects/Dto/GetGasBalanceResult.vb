Public Class GetGasBalanceResult
    Public Property balances As New List(Of balance)

    Public Class balance
        Public Property appID As Integer
        Public Property network As String
        Public Property coinCode As String
        Public Property coinBalance As Decimal
        Public Property fiatBalance As Decimal
        Public Property success As Boolean
        Public Property status As String
    End Class

End Class
