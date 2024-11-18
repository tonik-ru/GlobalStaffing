Public Class GetTransactionsRecentResult
    Public Property transactions As List(Of TransactionViewBase)
    Public Property nextUpdate As Integer
    Public Property lastOutgoingDate As DateTime
    Public Property lastIncomingDate As DateTime
    Public Property lastOutgoingAccointID As Integer
    Public Property lastIncomingAccountID As Integer
End Class
