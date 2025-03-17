Public Class GetTransactionsInput
    Public Property recentOnly As Boolean
    Public Property scheduleOnly As Boolean
    Public Property credits As Boolean
    Public Property qboSyncStatus As InvoiceBase.eApproveStatus
    Public Property includePendingRefund As Boolean

    Public Property walletAddress As String
    Public Property walletAddresses As List(Of String)
    Public Property coinCode As String
    Public Property multiCoin As Boolean
    Public Property accountID As Integer
    Public Property type As Integer
    Public Property fromDate As DateTime
    Public Property toDate As DateTime
    Public Property profileID As Integer
    Public Property status As Integer
    Public Property invoice As String
    Public Property id As Integer

    Public Property customerID As Integer 'for backoffice use
End Class
