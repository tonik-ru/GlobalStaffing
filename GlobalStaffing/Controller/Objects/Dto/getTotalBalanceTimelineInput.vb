Public Class getTotalBalanceTimelineInput
    Public Property type As eType
    Public Property coinCodes As New List(Of String)
    Public Property appGroupIDs As New List(Of String)

    Public Enum eType
        None = 0
        Hourly = 1
        Daily = 2
        Monthly = 3
        Yearly = 4
        HourlyCandles = 5
    End Enum
End Class
