Public Class DepositTransaction
    Public Sub New()

    End Sub
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        scheduleID = GlobalStaffing.Common.ConvertInteger(R("scheduleID"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        startingBalance = GlobalStaffing.Common.ConvertDecimal(R("startingBalance"))
        transferAmount = GlobalStaffing.Common.ConvertDecimal(R("transferAmount"))
        confirmDate = GlobalStaffing.Common.ConvertDate(R("confirmDate"))
        confirmStatus = CInt(GlobalStaffing.Common.ConvertByte(R("confirmStatus")))
        exchangeTicketID = GlobalStaffing.Common.ConvertInteger(R("exchangeTicketID"))
        exchangeState = GlobalStaffing.Common.ConvertByte(R("exchangeState"))
        fromTransactionID = GlobalStaffing.Common.ConvertString(R("fromTransactionID"))
        toTransactionID = GlobalStaffing.Common.ConvertString(R("toTransactionID"))
    End Sub

    Public Property ID As Integer
    Public Property customerID As Integer
    Public Property scheduleID As Integer
    Public Property createDate As Date
    Public Property startingBalance As Decimal
    Public Property transferAmount As Decimal
    Public Property confirmDate As Date
    Public Property confirmStatus As eTransactionStatus
    Public Property exchangeTicketID As Integer
    Public Property exchangeState As Byte
    Public Property fromTransactionID As String
    Public Property toTransactionID As String

End Class
