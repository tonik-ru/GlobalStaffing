Public Class InviteView
    Public Property id As Integer
    Public Property inviteData As String
    Public Property firstName As String
    Public Property lastName As String
    Public Property emailAddress As String
    Public Property createDate As DateTime
    Public Property expireDate As DateTime
    Public Property allowTransfer As Boolean
    Public Property allowProfiles As Boolean
    Public Property allowRecipient As Boolean
    Public Property allowInvoices As Boolean
    Public Property allowInternalInvoices As Boolean
    Public Property allowUsers As Boolean
    Public Property allowDepositSchedule As Boolean
    Public Property allowNftAssets As Boolean
    Public Property allowNftAssetsEdit As Boolean
    Public Property allowReportPL As Boolean
    Public Property allowReportTransactions As Boolean
    Public Property allowAccounts As Boolean
    Public Property allowTransferRules As Boolean

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        id = R("id")
        inviteData = HttpUtility.UrlEncode(Common.Encrypt(R("expireDate") & "," & R("id")))
        createDate = Common.ConvertDate(R("createDate"))
        expireDate = Common.ConvertDate(R("expireDate"))
        firstName = R("fname").ToString
        lastName = R("lname").ToString
        emailAddress = R("emailAddress").ToString
        allowTransfer = Common.ConvertBoolean(R("allowTransfer"))
        allowProfiles = Common.ConvertBoolean(R("allowProfiles"))
        allowRecipient = Common.ConvertBoolean(R("allowRecipient"))
        allowInvoices = Common.ConvertBoolean(R("allowInvoices"))
        allowInternalInvoices = Common.ConvertBoolean(R("allowInternalInvoices"))
        allowUsers = Common.ConvertBoolean(R("allowUsers"))
        allowDepositSchedule = Common.ConvertBoolean(R("allowDepositSchedule"))
        allowNftAssets = Common.ConvertBoolean(R("allowNftAssets"))
        allowNftAssetsEdit = Common.ConvertBoolean(R("allowNftAssetsEdit"))
        allowReportPL = Common.ConvertBoolean(R("allowReportPL"))
        allowReportTransactions = Common.ConvertBoolean(R("allowReportTransactions"))
        allowAccounts = Common.ConvertBoolean(R.Item("AllowAccounts"))
        allowTransferRules = Common.ConvertBoolean(R.Item("allowTransferRules"))
    End Sub
End Class
