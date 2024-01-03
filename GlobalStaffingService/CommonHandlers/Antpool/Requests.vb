Option Strict On
Namespace Antpool
    Public Class BaseRequest
        Public Property key As String
        Public Property nonce As String
        Public Property signature As String
    End Class

    Public Class GetWorkersRequest
        Inherits BaseRequest

        Public Property coin As String
        Public Property clientUserId As String
        Public Property groupId As String
        Public Property pageEnable As Integer
        Public Property page As Integer
        Public Property pageSize As Integer
    End Class

    Public Class GetHashrateRequest
        Inherits BaseRequest

        Public Property coin As String
        Public Property userId As String
    End Class

    Public Class GetAccountOverviewRequest
        Inherits BaseRequest

        Public Property coin As String
        Public Property userId As String
    End Class

    Public Class GetHashrateChartRequest
        Inherits BaseRequest

        Public Property coinType As String
        Public Property userId As String
        Public Property type As Integer
    End Class

    Public Class GetUserWorkerListRequest
        Inherits BaseRequest

        Public Property userId As String
        Public Property coinType As String
        Public Property workerStatus As Integer
        Public Property page As Integer
        Public Property pageSize As Integer
    End Class

    Public Class GetAccountBalanceRequest
        Inherits BaseRequest

        Public Property userId As String
        Public Property coin As String
    End Class
End Namespace