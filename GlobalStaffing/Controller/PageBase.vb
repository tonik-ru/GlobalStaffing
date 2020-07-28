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

    Private Sub PageBase_Disposed(sender As Object, e As EventArgs) Handles Me.Disposed
        Try
            CN.Dispose()
        Catch
        End Try
    End Sub

    Protected Function FindKey(ID As String) As String
        Return Request.Params.AllKeys.FirstOrDefault(Function(x) x.ToLower.EndsWith(ID.ToLower))
    End Function

    Public ReadOnly Property RandonString() As String
        Get
            Return (New Random).Next(5000, 99999999)
        End Get
    End Property
End Class
