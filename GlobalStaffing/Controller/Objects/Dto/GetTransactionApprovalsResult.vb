Imports epinternal
Imports GlobalStaffing.Objects.Dto.Mpc

Public Class GetTransactionApprovalsResult
    Public Property approvals As List(Of TransactionApproval)
End Class


Public Class TransactionApproval
    Public Property id As Integer
    Public Property transactionID As Integer
    Public Property customer As String
    Public Property triggerBy As String
    Public Property amountFiat As Decimal
    Public Property amountCoin As Decimal
    Public Property coinCode As String
    Public Property createDate As DateTime
    Public Property confirmDate As DateTime
    Public Property userNote As String
    Public Property customerID As Integer
    Public Property accountID As Integer
    Public Property coldWallet As Boolean
    Public Property coldStorageID As String
    Public Property action As Integer
    Public Property thirdParty As Boolean
    Public Property recovery As mpcRecoveryDetails
    Public Property parentID As Integer

    Public Property classification As String
    Public Property source As String
    Public Property destination As String
    Public Property sourceBalanceFiat As Decimal


    Public Property type As String
    Public Property detail As String
    Public Property accountName As String

    Enum eAction
        None = 0
        AdminApprove = 1
        Sign = 2
        AdminRecovery = 3
        Wallet = 4
        TransferRule = 5
    End Enum


    Public Sub New()
    End Sub

    Public Sub New(R As DataRow, Action As eAction, User As User, Customer As Customer)
        Me.id = R("id")
        Me.classification = R("classification").ToString
        Me.source = R("source").ToString
        Me.destination = R("destination").ToString

        Me.customer = R("name").ToString
        Me.triggerBy = R("user").ToString
        Me.createDate = R("createDate").ToString

        Select Case Action
            Case eAction.AdminApprove, eAction.AdminRecovery, eAction.Sign
                Me.transactionID = Common.ConvertInteger(R("transactionID"))
                Me.amountFiat = Common.ConvertNumeric(R("fromAmountFiat"))
                Me.confirmDate = Common.ConvertDate(R("confirmDate"))
                Me.amountCoin = Common.ConvertNumeric(R("fromAmount"))
                Me.coinCode = R("fromCoinCode").ToString
                Me.customerID = Common.ConvertInteger(R("customerID"))
                Me.accountID = Common.ConvertInteger(R("accountID"))
                Me.coldWallet = Common.ConvertBoolean(R("coldWallet"))
                Me.coldStorageID = R("coldStorageID").ToString
                Me.sourceBalanceFiat = SessionBasket.AvailableFunds(R("customerID"), R("bankid").ToString, R("bankName").ToString).availableFiat
            Case eAction.TransferRule, eAction.Wallet
                Me.userNote = R("userNote").ToString
                Me.parentID = Common.ConvertInteger(R("parentID"))
        End Select

        Me.type = Me.classification
        Me.detail = Me.classification & " " & Me.destination
        Me.accountName = Me.source

        Me.action = Action

        If Action = eAction.AdminRecovery Then
            recovery = New mpcRecoveryDetails With {
                .id = R("id"),
                .appID = R("appID"),
                .admin1userID = R("admin1userID"),
                .admin2userID = R("admin2userID"),
                .admin1CompleteDate = Common.ConvertDate(R("admin1CompleteDate")),
                .admin2CompleteDate = Common.ConvertDate(R("admin2CompleteDate"))
            }

            If User.ID = recovery.admin1userID AndAlso recovery.admin1CompleteDate = DateTime.MinValue Then
                Dim secretKeyId = R("secretKeyID").ToString
                Dim secretKey = Common.GetVaultStringAsync(secretKeyId).GetAwaiter().GetResult()
                Dim wkDto = ObjectMapper.RestoreFromString(Of WalletKeyDto)(secretKey)
                recovery.data = wkDto.BackupKeys(0).SecretKeyEnc
            ElseIf User.ID = recovery.admin2userID AndAlso recovery.admin1CompleteDate > DateTime.MinValue Then
                recovery.data = R("admin1result").ToString
            End If

            Dim row = SessionBasket.mpcRecoveryAdmins.Select($"userid = {recovery.admin1userID}")(0)
            recovery.admin1Name = $"{row("fname").ToString } {row("lname").ToString }"
            recovery.admin1Key = row("publicKey").ToString

            row = SessionBasket.mpcRecoveryAdmins.Select($"userid = {recovery.admin2userID}")(0)
            recovery.admin2Name = $"{row("fname").ToString } {row("lname").ToString }"
            recovery.admin2Key = row("publicKey").ToString
        End If

        If User IsNot Nothing AndAlso User.ID <> Common.ConvertInteger(R("createBy")) Then
            thirdParty = True
        ElseIf Customer IsNot Nothing AndAlso Customer.Name <> Me.customer Then
            thirdParty = True
        End If
    End Sub

    Public Class mpcRecoveryDetails
        Public Property id As Integer
        Public Property appID As Integer

        Public Property data As String
        Public Property admin1CompleteDate As DateTime
        Public Property admin2CompleteDate As DateTime

        Public Property admin1userID As Integer
        Public Property admin1Name As String
        Public Property admin1Key As String
        Public Property admin2userID As Integer
        Public Property admin2Name As String
        Public Property admin2Key As String
    End Class

End Class