Public Class TransactionCredit
    Public Property id As Integer
    Public Property customerID As Integer
    Public Property toCustomerName As String
    Public Property fromCustomerName As String
    Public Property createBy As Integer
    Public Property createDate As DateTime
    Public Property reason As String
    Public Property status As eTransactionStatus
    Public Property confirmDate As DateTime
    Public Property coinCode As String
    Public Property amount As Decimal
    Public Property toCustomerID As Integer
    Public Property toWallet As String
    Public Property bbCoinBookID As Integer
    Public Property toTransactionID As Integer
    Public Property taskID As Integer
    Public Property mintWallet As String
    Public Property toTxID As String
    Public Property toConfirmStatus As eTransactionStatus
    Public Property bbCoinBookRefundId As Integer

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        id = R("id")
        customerID = R("customerID")
        toCustomerName = R("toCustomerName").ToString
        fromCustomerName = R("fromCustomerName").ToString
        createBy = Common.ConvertInteger(R("createBy"))
        createDate = R("createDate")
        reason = R("reason").ToString
        status = R("confirmStatus")
        confirmDate = Common.ConvertDate(R("confirmDate"))
        coinCode = R("coinCode")
        amount = R("amount")
        toCustomerID = Val(R("toCustomerID"))
        toWallet = R("toWallet").ToString
        bbCoinBookID = Common.ConvertInteger(R("bbCoinBookID"))
        toTransactionID = Common.ConvertInteger(R("toTransactionID"))
        toTxID = R("toTxID").ToString
        toConfirmStatus = Common.ConvertInteger(R("toConfirmStatus"))
        taskID = Common.ConvertInteger(R("taskId"))
        mintWallet = R("mintWallet").ToString
        bbCoinBookRefundId = Common.ConvertInteger(R("bbCoinBookRefundId"))
    End Sub
End Class
