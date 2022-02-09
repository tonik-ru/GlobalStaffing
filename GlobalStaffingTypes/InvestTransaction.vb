Public Class InvestTransaction
    Public Sub New(R As DataRow)
        id = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        accountID = GlobalStaffing.Common.ConvertInteger(R("accountID"))
        'appID = GlobalStaffing.Common.ConvertInteger(R("appID"))
        fromWallet = GlobalStaffing.Common.ConvertString(R("fromWallet"))
        toWallet = GlobalStaffing.Common.ConvertString(R("toWallet"))
        coinCode = GlobalStaffing.Common.ConvertString(R("coinCode"))
        If R.Table.Columns.Contains("network") Then network = GlobalStaffing.Common.ConvertString(R("network"))
        amount = GlobalStaffing.Common.ConvertDecimal(R("amount"))
        amountFiat = GlobalStaffing.Common.ConvertDecimal(R("amountFiat"))
        txID = GlobalStaffing.Common.ConvertString(R("txID"))
        marketTxID = GlobalStaffing.Common.ConvertString(R("marketTxID"))
        confirmStatus = GlobalStaffing.Common.ConvertByte(R("confirmStatus"))
        confirmDate = GlobalStaffing.Common.ConvertDate(R("confirmDate"))
        typeID = GlobalStaffing.Common.ConvertInteger(R("typeID"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        createBy = GlobalStaffing.Common.ConvertInteger(R("createBy"))
        updateDate = GlobalStaffing.Common.ConvertDate(R("updateDate"))
        updateBy = GlobalStaffing.Common.ConvertInteger(R("updateBy"))
        lastError = GlobalStaffing.Common.ConvertString(R("lastError"))
        lostTxID = GlobalStaffing.Common.ConvertString(R("lostTxID"))
        withdrawAmount = GlobalStaffing.Common.ConvertDecimal(R("withdrawAmount"))
        withdrawAmountFiat = GlobalStaffing.Common.ConvertDecimal(R("withdrawAmountFiat"))
        withdrawFeeAmount = GlobalStaffing.Common.ConvertDecimal(R("withdrawFeeAmount"))
        withdrawFeeAmountFiat = GlobalStaffing.Common.ConvertDecimal(R("withdrawFeeAmountFiat"))
        If R.Table.Columns.Contains("transactionSpeeed") Then transactionSpeed = GlobalStaffing.Common.ConvertInteger(R("transactionSpeeed"))
        ParentTransactionID = GlobalStaffing.Common.ConvertInteger(R("ParentTransactionID"))
    End Sub

    Public Property id As Integer
    Public Property customerID As Integer
    Public Property accountID As Integer
    'Public Property appID As Integer
    Public Property fromWallet As String
    Public Property toWallet As String
    Public Property coinCode As String
    Public Property network As String
    Public Property amount As Decimal
    Public Property amountFiat As Decimal
    Public Property txID As String
    Public Property marketTxID As String
    Public Property confirmStatus As Byte
    Public Property confirmDate As DateTime
    Public Property typeID As eInvestTransactionType
    Public Property createDate As DateTime
    Public Property createBy As Integer
    Public Property updateDate As DateTime
    Public Property updateBy As Integer
    Public Property lastError As String
    Public Property lostTxID As String
    Public Property ParentTransactionID As Integer
    Public Property transactionSpeed As eTransferSpeed
    Public Property ParentTransaction As Transaction
    Public Property withdrawAmount As Decimal
    Public Property withdrawAmountFiat As Decimal
    Public Property withdrawFeeAmount As Decimal
    Public Property withdrawFeeAmountFiat As Decimal
End Class
