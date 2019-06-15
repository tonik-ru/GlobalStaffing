Imports System.Data.SqlClient

Public Class PageBase
    Inherits Page

    Protected ReadOnly CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

    Protected ReadOnly Property Connection As SqlConnection
        Get
            Return CN
        End Get
    End Property

    Protected Shadows ReadOnly Property Master As SiteMaster
        Get
            Return CType(Page.Master, SiteMaster)
        End Get
    End Property

End Class
