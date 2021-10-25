Option Strict On
Imports System.Data.SqlClient
Imports Soss.Client

Namespace Biz.Services
    Public Class BaseService
        Protected cache As NamedCache = ServiceFactory.GetCache()

        Protected ReadOnly Property CN As SqlConnection
            Get
                Return DbConnectionFactory.CreateConnection()
            End Get
        End Property

    End Class
End Namespace