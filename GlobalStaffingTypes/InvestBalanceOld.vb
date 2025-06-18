Public Class InvestBalanceOld
    Public Sub New()

    End Sub

    Public Sub New(R As DataRow)
        id = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        accountID = GlobalStaffing.Common.ConvertString(R("accountID"))
        balance = GlobalStaffing.Common.ConvertDecimal(R("balance"))
        accrued = GlobalStaffing.Common.ConvertDecimal(R("accrued"))
        pendingAccrual = GlobalStaffing.Common.ConvertDecimal(R("pendingAccrual"))
        dailyAccrual = GlobalStaffing.Common.ConvertDecimal(R("dailyAccrual"))
        marketAccrued = GlobalStaffing.Common.ConvertDecimal(R("marketAccrued"))
        marketPendingAccrual = GlobalStaffing.Common.ConvertDecimal(R("marketPendingAccrual"))
        marketDailyAccrual = GlobalStaffing.Common.ConvertDecimal(R("marketDailyAccrual"))
        nextPayoutDt = GlobalStaffing.Common.ConvertDate(R("nextPayoutDt"))
        lastAccrualDt = GlobalStaffing.Common.ConvertDate(R("lastAccrualDt"))
        updateDate = GlobalStaffing.Common.ConvertDate(R("updateDate"))

    End Sub

    Public Property id As Integer
    Public Property customerID As Integer
    Public Property accountID As String
    Public Property balance As Decimal
    Public Property accrued As Decimal
    Public Property pendingAccrual As Decimal
    Public Property dailyAccrual As Decimal
    Public Property marketAccrued As Decimal
    Public Property marketPendingAccrual As Decimal
    Public Property marketDailyAccrual As Decimal
    Public Property nextPayoutDt As Date
    Public Property lastAccrualDt As Date
    Public Property updateDate As DateTime

End Class
