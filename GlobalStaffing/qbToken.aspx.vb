Imports System.Data.SqlClient

Public Class WebForm1
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Dim company As String
        Dim code As String

        company = Request.QueryString("realmId")
        code = Request.QueryString("code")

        If company <> "" AndAlso code <> "" Then
            Try
                Dim token As String = (New QbOnline.QbMain).GetTokenWithCode(company, code)

                Dim list As New List(Of SqlParameter)
                list.Add(New SqlParameter("@company", company))
                list.Add(New SqlParameter("@token", token))
                DB.ExecuteDT(CN, "spSaveQBtoken", list.ToArray)
                Response.Clear()
            Catch ex As Exception
                Response.Write("<p>ERROR</p>" & ex.ToString)
            End Try
        Else
            Response.Clear()
            Response.Status = 410
            Response.End()
        End If

    End Sub
End Class