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
    Public Property type As eSearchType
    Public Property fromDate As DateTime
    Public Property toDate As DateTime
    Public Property profileID As Integer
    Public Property receipientID As Integer
    Public Property status As eSearchStatus
    Public Property invoice As String
    Public Property id As Integer
    Public Property minFiatAmount As Decimal
    Public Property maxFiatAmount As Decimal

    Public Property customerID As Integer 'for backoffice use


    Public Enum eSearchStatus
        None = 0
        Waiting = 1
        InQueue = 2
        Processing = 3
        Complete = 4
        Cancellled = 5
    End Enum

    Public Enum eSearchType
        None = 0
        Incoming = 1
        Refund = 2
        System = 3
        Transfer = 4
        Vendor = 5
    End Enum
End Class
