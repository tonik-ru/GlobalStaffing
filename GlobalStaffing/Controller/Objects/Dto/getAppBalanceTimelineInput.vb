Public Class getAppBalanceTimelineInput
    Public Property accountID As Integer
    Public Property type As eType

    Public Enum eType
        None = 0
        Hourly = 1
        Daily = 2
        Monthly = 3
        Yearly = 4
        HourlyCandles = 5
    End Enum
End Class
