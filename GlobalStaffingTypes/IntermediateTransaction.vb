Public Class IntermediateTransaction
    Public Sub New()

    End Sub
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        destinationProfileID = GlobalStaffing.Common.ConvertInteger(R("destinationProfileID"))
        intermediateProfileID = GlobalStaffing.Common.ConvertInteger(R("intermediateProfileID"))
        parentTransactionID = GlobalStaffing.Common.ConvertInteger(R("parentTransactionID"))
        dt = GlobalStaffing.Common.ConvertDate(R("dt"))
        amount = GlobalStaffing.Common.ConvertDecimal(R("amount"))
        txID = GlobalStaffing.Common.ConvertString(R("txID"))
        confirmStatus = CInt(GlobalStaffing.Common.ConvertByte(R("confirmStatus")))
        accountingSyncDate = GlobalStaffing.Common.ConvertDate(R("accountingSyncDate"))
        accountingError = GlobalStaffing.Common.ConvertString(R("accountingError"))
        accountingID = GlobalStaffing.Common.ConvertInteger(R("accountingID"))
        TransactionType = GlobalStaffing.Common.ConvertByte(R("transactionType"))
        intermediateWallet = GlobalStaffing.Common.ConvertString(R("intermediateWallet"))
    End Sub

    Enum eIntermediateTransactionType As Byte
        Starting
        Withdrawal
        Destination
        DeFi
    End Enum

    Public Property ID As Integer
    Public Property customerID As Integer
    Public Property destinationProfileID As Integer
    Public Property intermediateProfileID As Integer
    Public Property parentTransactionID As Integer
    Public Property dt As DateTime
    Public Property amount As Decimal
    Public Property txID As String
    Public Property confirmStatus As eTransactionStatus
    Public Property accountingSyncDate As DateTime
    Public Property accountingError As String
    Public Property accountingID As Integer
    Public Property TransactionType As eIntermediateTransactionType
    Public Property intermediateWallet As String
End Class
