Imports System.Data.SqlClient

Public Class WebForm1
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Dim company As String
        Dim code As String

        company = Request.QueryString("realmId")
        code = Request.QueryString("code")

        If company <> "" AndAlso code <> "" Then
            Response.Clear()
            Try
                Dim token As String = (New QbOnline.QbMain).GetTokenWithCode(company, code)

                IO.File.AppendAllText("c:\log\qboConnet.txt", Now & " ----- " & vbCrLf & "realmId: " & company & vbCrLf & "code: " & code & vbCrLf & "token:" & token & vbCrLf & vbCrLf)

                Dim list As New List(Of SqlParameter)
                list.Add(New SqlParameter("@company", company))
                list.Add(New SqlParameter("@token", token))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveQBtoken", list.ToArray)
                If DT.Rows.Count > 0 Then
                    Select Case DT.Rows(0).Item("type")
                        Case 1, 2 'private /public
                            If DT.Rows(0).Item("accountingCompanyPublic").ToString <> "" Then
                                SessionBasket.ResetQbClientCache(DT.Rows(0).Item("accountingCompanyPublic"))
                            End If
                            If DT.Rows(0).Item("accountingCompanyPrivate").ToString <> "" Then
                                SessionBasket.ResetQbClientCache(DT.Rows(0).Item("accountingCompanyPrivate"))
                            End If
                        Case 3 'sale
                            SessionBasket.Profiles = Nothing
                    End Select
                    Response.Write("<p>Tokent saved successfully. Company:</p>" & company)
                    Response.Write("<p><b>You must <u>Relogin</u> to start using this QBO Connection</b></p>")
                Else
                    Response.Write("<p>Tokent couldn't be updated: for </p>" & company)
                End If

            Catch ex As Exception
                Response.Write("<p>ERROR</p>" & ex.ToString)
            End Try
        Else
            Response.Clear()
            Response.StatusCode = 410
            Response.End()
        End If

    End Sub
End Class