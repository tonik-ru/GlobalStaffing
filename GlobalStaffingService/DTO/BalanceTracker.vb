Public Class BalanceTracker
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        lastCheckDt = GlobalStaffing.Common.ConvertDate(R("lastCheckDt"))
        lastError = GlobalStaffing.Common.ConvertString(R("lastError"))
        sendWyreID = GlobalStaffing.Common.ConvertInteger(R("sendWyreID"))
        plaidID = GlobalStaffing.Common.ConvertInteger(R("plaidID"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        wallet = GlobalStaffing.Common.ConvertString(R("wallet"))
    End Sub

    Public Property ID As Integer
    Public Property customerID As Integer
    Public Property lastCheckDt As Date
    Public Property lastError As String
    Public Property sendWyreID As Integer
    Public Property plaidID As Integer
    Public Property name As String
    Public Property wallet As String
End Class
