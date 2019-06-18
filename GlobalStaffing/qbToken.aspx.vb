Imports System.Data.SqlClient

Public Class WebForm1
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Dim company As String
        Dim token As String

        company = Request.QueryString("realmId")
        token = Request.QueryString("code")

        If company <> "" AndAlso token <> "" Then
            Dim list As New List(Of SqlParameter)
            list.Add(New SqlParameter("@company", company))
            list.Add(New SqlParameter("@token", token))
            DB.ExecuteDT(CN, "spSaveQBtoken", list.ToArray)
            Response.Clear()
        Else
            Response.Status = 410
            Response.End()
        End If

    End Sub
End Class