Option Strict On
Imports System.Data.SqlClient

Namespace Biz
    Public Class DbConnectionFactory
        Public Shared Function CreateConnection() As SqlConnection
            Return New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        End Function
    End Class
End Namespace