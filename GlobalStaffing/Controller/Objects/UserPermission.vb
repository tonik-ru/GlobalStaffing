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

    Public Class UserPermissionView
        Public Sub New()
            Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
            Dim UP As UserPermission = ActiveCustomer.Permission
            Dim superUserOverride As Boolean = SessionBasket.CurrentVisitor.User.SuperUser OrElse ActiveCustomer.MasterUserID = SessionBasket.CurrentVisitor.User.ID

            activity = superUserOverride OrElse ActiveCustomer.Permission.AllowInvoices
            payee = superUserOverride OrElse ActiveCustomer.Permission.AllowProfiles
            recipient = superUserOverride OrElse ActiveCustomer.Permission.AllowRecipient
            payment = superUserOverride OrElse ActiveCustomer.Permission.AllowTransfer
            users = superUserOverride OrElse ActiveCustomer.Permission.AllowUsers
            nftAssets = superUserOverride OrElse ActiveCustomer.Permission.AllowNftAssets
            nftAssetsEdit = superUserOverride OrElse ActiveCustomer.Permission.AllowNftAssetsEdit
            reports = superUserOverride OrElse ActiveCustomer.Permission.AllowReports
            wallets = superUserOverride OrElse ActiveCustomer.Permission.AllowAccounts
            transferRules = superUserOverride OrElse ActiveCustomer.Permission.AllowTransferRules


            If ActiveCustomer.IsMasterCustomer Then
                globalKYC = superUserOverride OrElse ActiveCustomer.Permission.AllowMasterKYC
                globalUsers = superUserOverride OrElse ActiveCustomer.Permission.AllowMasterUsers
                globalTransactions = superUserOverride OrElse ActiveCustomer.Permission.AllowMasterTransactions
            End If
        End Sub

        Public Property payment As Boolean
        Public Property payee As Boolean
        Public Property recipient As Boolean
        Public Property activity As Boolean
        Public Property users As Boolean
        Public Property nftAssets As Boolean
        Public Property nftAssetsEdit As Boolean
        Public Property reports As Boolean
        Public Property wallets As Boolean
        Public Property transferRules As Boolean

        Public Property globalUsers As Boolean
        Public Property globalKYC As Boolean
        Public Property globalTransactions As Boolean
    End Class
End Class
