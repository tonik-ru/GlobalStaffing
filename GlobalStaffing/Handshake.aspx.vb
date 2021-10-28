Imports System.Data.SqlClient
Imports System.Web.Script.Serialization

Public Class Handshake
    Inherits PageBase

    Public cacheVersion As String = ""


    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load

        Dim C As New HttpCookie("sessionID")
        C.HttpOnly = False
        C.Path += ";SameSite=Strict"
        C.Value = Session.SessionID
        C.Expires = Now.AddDays(7)
        Response.Cookies.Add(C)

    End Sub


End Class