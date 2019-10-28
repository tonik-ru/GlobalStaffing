<DailyStartTime("2 am")>
Public Class BalanceTrackingHandler
    Inherits HandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try

        Catch ex As Exception
            Logger.Log("BalanceTrackingHandler.RunAsync", ex)
        End Try
    End Function
End Class
