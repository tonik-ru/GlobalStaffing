Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

Public Class PendingTransactionHandler
    Inherits HandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try

        Catch ex As Exception
            Logger.Log("PendingTransactionHandler.RunAsync", ex)
        End Try
    End Function


End Class
