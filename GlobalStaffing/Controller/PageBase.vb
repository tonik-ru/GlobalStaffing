Imports System.Data.SqlClient

Public Class PageBase
    Inherits Page

    Protected ReadOnly CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

    Protected Property errorFields As New HashSet(Of String)
    Protected Property errorText As New List(Of String)
    Protected Property preserveInputValues As Boolean

    Protected ReadOnly Property Connection As SqlConnection
        Get
            Return CN
        End Get
    End Property

    Protected Function ErrorTag(id As String) As String
        If errorFields.Contains(id) Then
            Return " inputerror"
        Else
            Return ""
        End If
    End Function

    Protected Shadows ReadOnly Property Master As SiteMaster
        Get
            Return CType(Page.Master, SiteMaster)
        End Get
    End Property

    Protected Function InputValue(id As String, Optional DefaultValue As String = "") As String
        If preserveInputValues = False Then
            Return DefaultValue
        Else
            Return Request.Form(id)
        End If
    End Function

End Class
