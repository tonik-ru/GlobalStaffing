Imports System.Data.SqlClient
Imports System.Web.Script.Serialization

Public Class Handshake
    Inherits PageBase

    Public cacheVersion As String = ""


    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load

        Dim rndNum As Integer = New Random().Next(1000, 9999)
        cacheVersion = "?v=" & rndNum

    End Sub


End Class