Public Class Reserves
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim html As New StringBuilder

            Dim errors As Boolean = False

            If Page.IsPostBack Then

                Dim DS As DataSet = DB.ExecuteDS(CN, "spGetReservePool", Nothing)
                DS.Relations.Add(New DataRelation("Wallet", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("reserveID")))

                html.Append("<tr><th>Reserve</th><th>Coin</th><th>Wallet</th><th class='text-right'>Amount</th></tr>")
                For Each R As DataRow In DS.Tables(1).Rows
                    If cboAsset.SelectedValue <> "" AndAlso cboAsset.SelectedValue <> R("coinCode").ToString Then
                        Continue For
                    ElseIf txtBalance.Text <> "" AndAlso val(txtBalance.text) > Val(R("balance").ToString) Then
                        Continue For
                    End If

                    html.Append("<tr>
                        <td>" & R.GetParentRow("Wallet").Item("name").ToString & "</td>
                        <td>" & R("coinCode").ToString & "</td>
                        <td>" & R("Address").ToString & "</td>
                        <td class='text-right'>" & Val(R("balance").ToString) & "</td>
                        </tr>
                    ")
                Next
                html.Append("</table>")
                phList.Controls.Clear()
                phList.Controls.Add(New LiteralControl(html.ToString))
            End If


        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

End Class