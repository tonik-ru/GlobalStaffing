Imports System.Data.SqlClient

Public Class WebForm1
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Dim company As String
        Dim code As String
        Dim flag As String

        company = Request.QueryString("realmId")
        code = Request.QueryString("code")
        flag = Request.QueryString("flag")

        If company <> "" AndAlso code <> "" Then
            Try
                Dim token As String = (New QbOnline.QbMain).GetTokenWithCode(company, code)

                Dim list As New List(Of SqlParameter)
                list.Add(New SqlParameter("@company", company))
                list.Add(New SqlParameter("@token", token))

                Select Case flag
                    Case 1, 2 'private /public
                        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveQBtoken", list.ToArray)

                        If DT.Rows.Count > 0 Then
                            SessionBasket.ResetQbClientCache(DT.Rows(0).Item("accountingCompanyPublic"))
                            SessionBasket.ResetQbClientCache(DT.Rows(0).Item("accountingCompanyPrivate"))
                        Else
                            Response.Write("<p>Tokent couldn't be updated for </p>" & company)
                        End If
                    Case 3 'sale
                        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveQBtoken", list.ToArray)
                        If DT.Rows.Count > 0 Then
                            Response.Write("<p>Tokent saved successfully </p>" & company)
                        Else
                            Response.Write("<p>Tokent couldn't be updated for </p>" & company)
                        End If
                End Select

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