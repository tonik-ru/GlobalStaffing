Public Class TransactionViewCredit
    Public Property id As Integer
    Public Property createBy As String
    Public Property createDate As DateTime
    Public Property reason As String
    Public Property status As eTransactionStatus
    Public Property coinCode As String
    Public Property amount As Decimal
    Public Property toCustomerID As Integer
    Public Property toCustomerName As String
    Public Property toUser As String

    Public Sub New()
	End Sub
    Public Sub New(R As DataRow)

        id = R("id")
        createBy = R("createByName").ToString
        createDate = R("createDate")
        reason = R("reason").ToString
        status = R("confirmStatus")
        coinCode = R("coinCode").ToString.Replace("BB", "")
        amount = R("amount")
        toCustomerID = Val(R("toCustomerID"))
        toCustomerName = R("toCustomerName").ToString
        toUser = R("toUser").ToString
    End Sub

End Class
