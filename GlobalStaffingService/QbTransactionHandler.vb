Public Class QbTransactionHandler
    Inherits HandlerBase

    Protected Overrides Function RunAsync() As Task
        Try

        Catch ex As Exception
            Logger.Log("QbTransactionHandler.CreateServiceFeeTransaction", ex)
        End Try 
    End Function
End Class
