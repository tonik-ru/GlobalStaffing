Public Class CreateTransactionResult
    Public Property authentication As UserAuthenticationResult
    Public Property errors As List(Of DataItem)
    Public Property transactionID As Integer
    Public Property profile As DestinationProfile
    Public Property sourcewallet As String
    Public Property blockchain As String
    Public Property neededApprovals As New List(Of TransactionApproval)
End Class
