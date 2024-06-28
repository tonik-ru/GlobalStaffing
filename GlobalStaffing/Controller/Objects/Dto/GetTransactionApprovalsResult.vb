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
    Public Property type As String
    Public Property detail As String
    Public Property createDate As DateTime
    Public Property confirmDate As DateTime
    Public Property action As Integer

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow, Action As Integer)
        Me.id = R("id")
        Me.transactionID = R("transactionID")
        Me.customer = R("name")
        Me.triggerBy = R("user").ToString
        Me.amountFiat = R("fromAmountFiat")
        Me.type = R("type").ToString
        Me.detail = R("detail").ToString
        Me.createDate = R("createDate").ToString
        Me.confirmDate = R("confirmDate").ToString
        Me.action = Action
    End Sub
End Class