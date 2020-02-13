
Public Class NetworkTransaction
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        transactionID = GlobalStaffing.Common.ConvertInteger(R("transactionID"))
        interTransactionID = GlobalStaffing.Common.ConvertInteger(R("interTransactionID"))
        dt = GlobalStaffing.Common.ConvertDate(R("dt"))
        networkFee = GlobalStaffing.Common.ConvertDecimal(R("networkFee"))
        amount = GlobalStaffing.Common.ConvertDecimal(R("amount"))
        txID = GlobalStaffing.Common.ConvertString(R("txID"))
        confirmStatus = CInt(GlobalStaffing.Common.ConvertByte(R("confirmStatus")))
        type = GlobalStaffing.Common.ConvertInteger(R("type"))
        toWallet = GlobalStaffing.Common.ConvertString(R("toWallet"))

    End Sub

    Public Property ID As Integer
    Public Property customerID As Integer
    Public Property transactionID As Integer
    Public Property interTransactionID As Integer
    Public Property dt As Date
    Public Property networkFee As Decimal
    Public Property amount As Decimal
    Public Property txID As String
    Public Property confirmStatus As eTransactionStatus
    Public Property type As Integer
    Public Property toWallet As String
End Class
