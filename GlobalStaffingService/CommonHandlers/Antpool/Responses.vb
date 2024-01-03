Option Strict On
Namespace Antpool
    Public Class BaseResponse
        Public Property code As Integer
        Public Property message As String
    End Class

    Public Class BaseResponse(Of T)
        Inherits BaseResponse
        Public Property data As T
    End Class

    Public Class GetHashrateResponse
        Inherits BaseResponse(Of GetHashrateData)

    End Class

    Public Class GetHashrateData
        Public Property last10m As String
        Public Property last30m As String
        Public Property last1h As String
        Public Property last1d As String
        Public Property prev10m As String
        Public Property prev30m As String
        Public Property prev1h As String
        Public Property prev1d As String
        Public Property accepted As String
        Public Property stale As String
        Public Property dupelicate As String
        Public Property other As String
        Public Property totalWorkers As Integer
        Public Property activeWorkers As Integer
    End Class

    Public Class PaginatedResponse(Of T)
        Public Property page As Integer
        Public Property totalPage As Integer
        Public Property pageSize As Integer
        Public Property totalRecord As Integer
        Public Property rows As List(Of T)
    End Class

    Public Class GetWorkersDataResponse
        Inherits BaseResponse(Of PaginatedResponse(Of GetWorkersData))

    End Class

    Public Class GetWorkersData
        Public Property worker As String
        Public Property last10m As String
        Public Property last30m As String
        Public Property last1h As String
        Public Property last1d As String
        Public Property prev10m As String
        Public Property prev30m As String
        Public Property prev1h As String
        Public Property prev1d As String
        Public Property accepted As String
        Public Property stale As String
        Public Property dupelicate As String
        Public Property other As String
    End Class

    Public Class GetAccountOverviewData
        Public Property hsLast10m As String
        Public Property hsLast1d As String
        Public Property invalidWorkerNum As Integer
        Public Property totalAmount As String
        Public Property totalWorkerNum As Integer
        Public Property unpaidAmount As String
        Public Property yesterdayAmount As String
        Public Property inactiveWorkerNum As Integer
        Public Property hsLast1h As String
        Public Property userId As String
        Public Property activeWorkerNum As Integer
    End Class

    Public Class GetAccountOverviewResponse
        Inherits BaseResponse(Of GetAccountOverviewData)
    End Class

    Public Class GetHashrateChartData
        Public Property poolSpeedBeanList As List(Of PoolSpeedBeanList)
        Public Property unit As String
        Public Property coin As String
    End Class

    Public Class PoolSpeedBeanList
        Public Property [date] As Long
        Public Property speed As Double
    End Class

    Public Class GetHashrateChartResponse
        Inherits BaseResponse(Of List(Of GetHashrateChartData))
    End Class

    Public Class UserWorkerListItemData
        Public Property workerId As String
        Public Property hsLast10min As String
        Public Property hsLast1hour As String
        Public Property hsLast1h As String
        Public Property hsLast1d As String
        Public Property rejectRatio As String
        Public Property shareLastTime As String
    End Class

    Public Class UserWorkerListData
        Public Property coinType As String
        Public Property userId As String
        Public Property result As PaginatedResponse(Of UserWorkerListItemData)

    End Class

    Public Class GetUserWorkerListResponse
        Inherits BaseResponse(Of UserWorkerListData)

    End Class

    Public Class GetAccountBalanceData
        Public Property earn24Hours As String
        Public Property earnTotal As String
        Public Property paidOut As String
        Public Property balance As String
        Public Property settleTime As String
    End Class

    Public Class GetAccountBalanceResponse
        Inherits BaseResponse(Of GetAccountBalanceData)
    End Class
End Namespace