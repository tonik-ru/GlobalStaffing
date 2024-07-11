Imports Org.BouncyCastle.Bcpg.OpenPgp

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
    Public Property type As String
    Public Property detail As String
    Public Property createDate As DateTime
    Public Property confirmDate As DateTime
    Public Property action As Integer
    Public Property thirdParty As Boolean

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow, Action As Integer, User As User, Customer As Customer)
        Me.id = R("id")
        Me.transactionID = R("transactionID")
        Me.customer = R("name")
        Me.triggerBy = R("user").ToString
        Me.amountFiat = R("fromAmountFiat")
        Me.type = R("type").ToString
        Me.detail = R("detail").ToString
        Me.createDate = R("createDate").ToString
        Me.confirmDate = R("confirmDate").ToString
        Me.amountCoin = R("fromAmount")
        Me.coinCode = R("fromCoinCode")

        Me.action = Action

        If User IsNot Nothing AndAlso User.ID <> Common.ConvertInteger(R("createBy")) Then
            thirdParty = True
        ElseIf Customer IsNot Nothing AndAlso Customer.Name <> Me.Customer Then
            thirdParty = True
        End If
    End Sub
End Class