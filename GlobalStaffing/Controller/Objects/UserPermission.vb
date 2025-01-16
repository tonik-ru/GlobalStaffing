<Serializable()>
Public Class UserPermission
    Public Property AllowTransfer As Boolean
    Public Property AllowProfiles As Boolean
    Public Property AllowRecipient As Boolean
    Public Property AllowInvoices As Boolean
    Public Property AllowInternalInvoices As Boolean
    Public Property AllowUsers As Boolean
    Public Property AllowDepositSchedule As Boolean
    Public Property AllowNftAssets As Boolean
    Public Property AllowNftAssetsEdit As Boolean
    Public Property AllowReportPL As Boolean
    Public Property AllowReportTransactions As Boolean
    Public Property AllowAccounts As Boolean
    Public Property AllowTransferRules As Boolean
    Public Property AllowMasterUsers As Boolean
    Public Property AllowMasterKYC As Boolean
    Public Property AllowMasterTransactions As Boolean

    Public Function AllowReports() As Boolean
        Return AllowReportPL OrElse AllowReportTransactions
    End Function
End Class
